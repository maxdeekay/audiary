using Microsoft.EntityFrameworkCore;
using Exceptions;
using Data;
using Albums;
using Music;
using Users;
using Feed;

namespace Collections;

public interface ICollectionService
{
    Task<CollectionSummaryResponse> Create(CreateCollectionRequest request, int userId);
    Task<List<CollectionSummaryResponse>> GetAll(int userId);
    Task<CollectionDetailResponse> GetCollection(int collectionId, int userId);
    Task<CollectionAlbumDetailResponse> GetCollectionAlbum(int collectionId, int albumId, int userId);
    Task<CollectionDetailResponse> AddAlbum(int collectionId, AddAlbumRequest request, int userId);
    Task DeleteAlbum(int collectionId, int albumId, int userId);
    Task UpdateCollectionAlbum(int collectionId, int albumId, UpdateCollectionAlbumRequest request, int userId);
    Task AddFavouriteTrack(int collectionAlbumId, int trackId, int userId);
    Task DeleteFavouriteTrack(int collectionAlbumId, int trackId, int userId);
}

public class CollectionService(AppDbContext db, IDeezerService deezer) : ICollectionService
{
    private const int MaxNameLength = 100;
    private const int MaxDescriptionLength = 500;
    private const int MaxCommentLength = 2000;

    public async Task<CollectionSummaryResponse> Create(CreateCollectionRequest request, int userId)
    {
        request.Name = request.Name.Trim();
        if (request.Name.Length == 0)
            throw new BadRequestException("Name is required");
        if (request.Name.Length > MaxNameLength)
            throw new BadRequestException($"Name must be at most {MaxNameLength} characters");
        if (request.Description?.Length > MaxDescriptionLength)
            throw new BadRequestException($"Description must be at most {MaxDescriptionLength} characters");

        var collection = CollectionMapper.ToEntity(request, userId);
        db.Collections.Add(collection);
        await db.SaveChangesAsync();
        return CollectionMapper.ToSummary(collection);
    }

    public async Task<List<CollectionSummaryResponse>> GetAll(int userId)
    {
        return await db.Collections
            .Where(c => c.UserId == userId)
            .OrderBy(c => c.CreatedAt)
            .Select(c => new CollectionSummaryResponse
            {
                Id = c.Id,
                Name = c.Name,
                Description = c.Description,
                AlbumCount = c.Albums.Count,
                DeezerIds = c.Albums
                    .Where(ca => ca.Album.DeezerId != null)
                    .Select(ca => ca.Album.DeezerId!)
                    .ToList(),
                CreatedAt = c.CreatedAt
            })
            .ToListAsync();
    }

    public async Task<CollectionDetailResponse> GetCollection(int collectionId, int userId)
    {
        var collection = await db.Collections
            .AsNoTracking()
            .Where(c => c.Id == collectionId)
            .Include(c => c.User)
            .Include(c => c.Albums.OrderByDescending(ca => ca.AddedAt))
                .ThenInclude(ca => ca.Album)
            .FirstOrDefaultAsync()
                ?? throw new NotFoundException("Collection not found");

        return CollectionMapper.ToDetail(collection, userId);
    }

    public async Task<CollectionAlbumDetailResponse> GetCollectionAlbum(int collectionId, int albumId, int userId)
    {
        var collectionAlbum = await db.CollectionAlbums
            .Where(ca => ca.CollectionId == collectionId && ca.AlbumId == albumId)
            .Include(ca => ca.Collection)
                .ThenInclude(c => c.User)
            .Include(ca => ca.Album)
                .ThenInclude(a => a.Tracks)
            .Include(ca => ca.FavouriteTracks)
            .FirstOrDefaultAsync()
                ?? throw new NotFoundException("Album not found in collection");

        var album = collectionAlbum.Album;
        if (album.DeezerId is not null && (album.Tracks is null || album.Tracks.Count == 0))
            await FetchMissingTracks(album, album.DeezerId);

        return CollectionMapper.ToAlbumDetail(collectionAlbum, userId);
    }

    // Writes look entries up through this, so another user's entry is never found.
    private IQueryable<CollectionAlbum> OwnCollectionAlbums(int userId) =>
        db.CollectionAlbums.Where(ca => ca.Collection.UserId == userId);

    private async Task FetchMissingTracks(Album album, string deezerId)
    {
        List<MusicTrackResult> trackData;
        try
        {
            trackData = await deezer.FetchTracks(deezerId);
        }
        catch (ServiceUnavailableException)
        {
            // The album still opens without its tracklist; the next visit tries again.
            return;
        }

        // Another request may have stored the tracks while Deezer answered; there is no unique index to catch it.
        if (trackData.Count == 0)
            return;
        if (await db.Tracks.AnyAsync(t => t.AlbumId == album.Id))
        {
            await db.Entry(album).Collection(a => a.Tracks!).LoadAsync();
            return;
        }

        album.Tracks = ToTracks(trackData, album);
        await db.SaveChangesAsync();
    }

    private static List<Track> ToTracks(List<MusicTrackResult> trackData, Album album) =>
        [.. trackData.Select(t => new Track
        {
            Title = t.Title,
            Position = t.Position,
            Length = t.Length,
            AlbumId = album.Id,
            Album = album
        })];

    private async Task<Album> FindOrCreateAlbum(AddAlbumRequest request)
    {
        var existing = await db.Albums.FirstOrDefaultAsync(a => a.DeezerId == request.DeezerId);
        if (existing is not null) return existing;

        var details = await deezer.GetAlbum(request.DeezerId)
            ?? throw new NotFoundException("Album not found on Deezer");

        // Deezer may answer with a different id than the one asked for.
        existing = await db.Albums.FirstOrDefaultAsync(a => a.DeezerId == details.Id);
        if (existing is not null) return existing;

        var tracks = await deezer.FetchTracks(request.DeezerId);

        var album = new Album
        {
            DeezerId = details.Id,
            CoverUrl = details.CoverUrl,
            Title = details.Title,
            Artist = details.Artist,
            Genre = details.Genre,
            ReleaseYear = details.ReleaseYear ?? 0,
            Upc = details.Upc,
        };
        album.Tracks = ToTracks(tracks, album);
        db.Albums.Add(album);

        try
        {
            await db.SaveChangesAsync();
            return album;
        }
        catch (DbUpdateException ex) when (ex.IsUniqueViolation("IX_Albums_DeezerId"))
        {
            // Another request added the same album at the same moment.
            foreach (var track in album.Tracks)
                db.Entry(track).State = EntityState.Detached;
            db.Entry(album).State = EntityState.Detached;
            return await db.Albums.FirstAsync(a => a.DeezerId == details.Id);
        }
    }

    public async Task<CollectionDetailResponse> AddAlbum(int collectionId, AddAlbumRequest request, int userId)
    {
        var collectionExists = await db.Collections.AnyAsync(c => c.Id == collectionId && c.UserId == userId);
        if (!collectionExists)
            throw new NotFoundException("Collection not found");

        var albumInCollection = await db.CollectionAlbums
            .AnyAsync(ca => ca.CollectionId == collectionId && ca.Album.DeezerId == request.DeezerId);
        if (albumInCollection)
            throw new ConflictException("Album is already in this collection");

        var album = await FindOrCreateAlbum(request);

        var maxPosition = await db.CollectionAlbums
            .Where(ca => ca.CollectionId == collectionId)
            .MaxAsync(ca => (int?)ca.Position);

        var collectionAlbum = new CollectionAlbum
        {
            CollectionId = collectionId,
            Album = album,
            Position = maxPosition + 1 ?? 0,
            AddedAt = DateTime.UtcNow
        };

        db.CollectionAlbums.Add(collectionAlbum);

        db.ActivityEvents.Add(new ActivityEvent
        {
            UserId = userId,
            Type = ActivityEventType.AlbumAdded,
            CollectionAlbum = collectionAlbum,
            CreatedAt = DateTime.UtcNow,
        });

        await db.SaveChangesAsync();

        return await GetCollection(collectionId, userId);
    }

    public async Task DeleteAlbum(int collectionId, int albumId, int userId)
    {
        var collectionAlbum = await OwnCollectionAlbums(userId)
            .FirstOrDefaultAsync(ca => ca.CollectionId == collectionId && ca.AlbumId == albumId)
                ?? throw new NotFoundException("No collectionAlbum found");

        db.CollectionAlbums.Remove(collectionAlbum);
        await db.SaveChangesAsync();

        // Album rows are shared, so remove one only when no collection uses it; its tracks cascade in the database.
        await db.Albums
            .Where(a => a.Id == albumId && !db.CollectionAlbums.Any(ca => ca.AlbumId == albumId))
            .ExecuteDeleteAsync();
    }

    public async Task UpdateCollectionAlbum(int collectionId, int albumId, UpdateCollectionAlbumRequest request, int userId)
    {
        var collectionAlbum = await OwnCollectionAlbums(userId)
            .FirstOrDefaultAsync(ca => ca.CollectionId == collectionId && ca.AlbumId == albumId)
                ?? throw new NotFoundException("Album not found in collection");

        if (request.Rating is < 0 or > 10)
            throw new BadRequestException("Rating must be between 0 and 10");
        if (request.Comment?.Length > MaxCommentLength)
            throw new BadRequestException($"Comment must be at most {MaxCommentLength} characters");

        var now = DateTime.UtcNow;

        if (request.Rating is not null && request.Rating != collectionAlbum.Rating)
        {
            collectionAlbum.Rating = request.Rating;
            await UpsertActivityEvent(userId, collectionAlbum.Id, ActivityEventType.RatingChanged, now,
                rating: request.Rating);
        }

        if (request.Comment is not null && request.Comment != collectionAlbum.Comment)
        {
            collectionAlbum.Comment = request.Comment;
            await UpsertActivityEvent(userId, collectionAlbum.Id, ActivityEventType.CommentChanged, now,
                comment: request.Comment);
        }

        try
        {
            await db.SaveChangesAsync();
        }
        catch (DbUpdateException ex) when (ex.IsUniqueViolation("IX_ActivityEvents_CollectionAlbumId_Type"))
        {
            // A concurrent request inserted the same event first, so update that one instead.
            var added = db.ChangeTracker.Entries<ActivityEvent>()
                .Where(e => e.State == EntityState.Added)
                .ToList();
            foreach (var entry in added)
            {
                entry.State = EntityState.Detached;
                await UpsertActivityEvent(userId, collectionAlbum.Id, entry.Entity.Type, now,
                    entry.Entity.Rating, entry.Entity.Comment);
            }
            await db.SaveChangesAsync();
        }
    }

    private async Task UpsertActivityEvent(
        int userId,
        int collectionAlbumId,
        ActivityEventType type,
        DateTime now,
        decimal? rating = null,
        string? comment = null)
    {
        var existing = await db.ActivityEvents
            .FirstOrDefaultAsync(ae => ae.CollectionAlbumId == collectionAlbumId && ae.Type == type);

        if (existing is null)
        {
            db.ActivityEvents.Add(new ActivityEvent
            {
                UserId = userId,
                Type = type,
                CollectionAlbumId = collectionAlbumId,
                Rating = rating,
                Comment = comment,
                CreatedAt = now,
            });
        }
        else
        {
            existing.Rating = rating;
            existing.Comment = comment;
            existing.CreatedAt = now;
        }
    }

    public async Task AddFavouriteTrack(int collectionAlbumId, int trackId, int userId)
    {
        var collectionAlbum = await OwnCollectionAlbums(userId)
            .Include(ca => ca.FavouriteTracks)
            .FirstOrDefaultAsync(ca => ca.Id == collectionAlbumId)
                ?? throw new NotFoundException("No collectionAlbum found");

        var trackOnAlbum = await db.Tracks.AnyAsync(t => t.Id == trackId && t.AlbumId == collectionAlbum.AlbumId);
        if (!trackOnAlbum)
            throw new NotFoundException("Track not found on this album");

        if (collectionAlbum.FavouriteTracks.Any(ft => ft.TrackId == trackId))
            throw new ConflictException("Track is already marked as favourite");

        db.FavouriteTracks.Add(new FavouriteTrack { TrackId = trackId, CollectionAlbumId = collectionAlbumId });
        await db.SaveChangesAsync();
    }

    public async Task DeleteFavouriteTrack(int collectionAlbumId, int trackId, int userId)
    {
        var collectionAlbum = await OwnCollectionAlbums(userId)
            .Include(ca => ca.FavouriteTracks)
            .FirstOrDefaultAsync(ca => ca.Id == collectionAlbumId)
                ?? throw new NotFoundException("No collectionAlbum found");

        var favouriteTrack = collectionAlbum.FavouriteTracks.FirstOrDefault(ft => ft.TrackId == trackId)
            ?? throw new NotFoundException("No favourite track found");

        collectionAlbum.FavouriteTracks.Remove(favouriteTrack);
        await db.SaveChangesAsync();
    }
}
