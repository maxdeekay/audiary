using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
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

public class CollectionService(
    AppDbContext db,
    IMusicBrainzService musicBrainz,
    IDeezerService deezer,
    IOptions<MusicOptions> musicOptions) : ICollectionService
{
    private bool UseDeezer => musicOptions.Value.UseDeezer;

    public async Task<CollectionSummaryResponse> Create(CreateCollectionRequest request, int userId)
    {
        var collection = CollectionMapper.ToEntity(request, userId);
        db.Collections.Add(collection);
        await db.SaveChangesAsync();
        return CollectionMapper.ToSummary(collection);
    }

    public async Task<List<CollectionSummaryResponse>> GetAll(int userId)
    {
        var collections = await db.Collections
            .Where(c => c.UserId == userId)
            .Include(c => c.Albums)
                .ThenInclude(ca => ca.Album)
            .ToListAsync();

        return [.. collections.Select(CollectionMapper.ToSummary)];
    }

    public async Task<CollectionDetailResponse> GetCollection(int collectionId, int userId)
    {
        var collection = await db.Collections
            .Where(c => c.Id == collectionId && c.UserId == userId)
            .Include(c => c.Albums.OrderByDescending(ca => ca.AddedAt))
                .ThenInclude(ca => ca.Album)
            .FirstOrDefaultAsync()
                ?? throw new NotFoundException("Collection not found");

        return CollectionMapper.ToDetail(collection, UseDeezer);
    }

    public async Task<CollectionAlbumDetailResponse> GetCollectionAlbum(int collectionId, int albumId, int userId)
    {
        var collectionAlbum = await db.CollectionAlbums
            .Where(ca => ca.CollectionId == collectionId && ca.AlbumId == albumId && ca.Collection.UserId == userId)
            .Include(ca => ca.Album)
                .ThenInclude(a => a.Tracks)
            .Include(ca => ca.FavouriteTracks)
            .FirstOrDefaultAsync()
                ?? throw new NotFoundException("Album not found in collection");

        var album = collectionAlbum.Album;
        if (album.Tracks is null || album.Tracks.Count == 0)
        {
            var trackData = await FetchTracks(album);
            if (trackData.Count > 0)
            {
                album.Tracks = ToTracks(trackData, album);
                await db.SaveChangesAsync();
            }
        }

        return CollectionMapper.ToAlbumDetail(collectionAlbum, UseDeezer);
    }

    private Task<List<MusicTrackResult>> FetchTracks(Album album)
    {
        if (album.DeezerId is not null && (UseDeezer || album.MusicBrainzReleaseId is null))
            return deezer.FetchTracks(album.DeezerId);

        if (album.MusicBrainzReleaseId is not null)
            return musicBrainz.FetchTracks(album.MusicBrainzReleaseId);

        return Task.FromResult(new List<MusicTrackResult>());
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
        if (request.DeezerId is not null)
        {
            // Also matches legacy albums that the backfill linked to this Deezer id.
            var existing = await db.Albums.FirstOrDefaultAsync(a => a.DeezerId == request.DeezerId);
            if (existing is not null) return existing;

            var details = await deezer.GetAlbum(request.DeezerId)
                ?? throw new NotFoundException("Album not found on Deezer");
            var tracks = await deezer.FetchTracks(request.DeezerId);

            var album = new Album
            {
                DeezerId = details.Id,
                DeezerCoverUrl = details.CoverUrl,
                // Also set CoverUrl so the album still has a cover if we roll back to MusicBrainz.
                CoverUrl = details.CoverUrl ?? request.CoverUrl,
                Title = details.Title,
                Artist = details.Artist,
                Genre = details.Genre,
                ReleaseYear = details.ReleaseYear ?? 0,
            };
            album.Tracks = ToTracks(tracks, album);
            return album;
        }

        if (request.MusicBrainzId is not null)
        {
            return await db.Albums.FirstOrDefaultAsync(a => a.MusicBrainzId == request.MusicBrainzId)
                ?? new Album
                {
                    MusicBrainzId = request.MusicBrainzId,
                    Title = request.Title,
                    Artist = request.Artist,
                    CoverUrl = request.CoverUrl,
                    Genre = request.Genre,
                    ReleaseYear = request.ReleaseYear ?? 0,
                    MusicBrainzReleaseId = request.MusicBrainzReleaseId
                };
        }

        throw new BadRequestException("Either deezerId or musicBrainzId is required");
    }

    public async Task<CollectionDetailResponse> AddAlbum(int collectionId, AddAlbumRequest request, int userId)
    {
        var collection = await db.Collections
            .Where(c => c.Id == collectionId && c.UserId == userId)
            .Include(c => c.Albums)
                .ThenInclude(ca => ca.Album)
            .FirstOrDefaultAsync()
                ?? throw new NotFoundException("Collection not found");

        var album = await FindOrCreateAlbum(request);

        var collectionAlbum = new CollectionAlbum
        {
            Album = album,
            Position = collection.Albums.Count,
            AddedAt = DateTime.UtcNow
        };

        collection.Albums.Add(collectionAlbum);

        db.ActivityEvents.Add(new ActivityEvent
        {
            UserId = userId,
            Type = ActivityEventType.AlbumAdded,
            CollectionAlbum = collectionAlbum,
            CreatedAt = DateTime.UtcNow,
        });

        await db.SaveChangesAsync();

        return CollectionMapper.ToDetail(collection, UseDeezer);
    }

    public async Task DeleteAlbum(int collectionId, int albumId, int userId)
    {
        var collectionAlbum = await db.CollectionAlbums
            .Include(ca => ca.Album)
            .FirstOrDefaultAsync(ca => ca.CollectionId == collectionId && ca.AlbumId == albumId && ca.Collection.UserId == userId)
                ?? throw new NotFoundException("No collectionAlbum found");

        db.CollectionAlbums.Remove(collectionAlbum);
        await db.SaveChangesAsync();

        var albumStillInUse = await db.CollectionAlbums.AnyAsync(ca => ca.AlbumId == albumId);
        if (!albumStillInUse)
        {
            db.Albums.Remove(collectionAlbum.Album);
            await db.SaveChangesAsync();
        }
    }

    public async Task UpdateCollectionAlbum(int collectionId, int albumId, UpdateCollectionAlbumRequest request, int userId)
    {
        var collectionAlbum = await db.CollectionAlbums
            .FirstOrDefaultAsync(ca => ca.CollectionId == collectionId && ca.AlbumId == albumId && ca.Collection.UserId == userId)
                ?? throw new NotFoundException("Album not found in collection");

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

        await db.SaveChangesAsync();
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
        var collectionAlbum = await db.CollectionAlbums
            .Include(ca => ca.FavouriteTracks)
            .FirstOrDefaultAsync(ca => ca.Id == collectionAlbumId && ca.Collection.UserId == userId)
                ?? throw new NotFoundException("No collectionAlbum found");

        var existingTrack = collectionAlbum.FavouriteTracks.FirstOrDefault(fs => fs.TrackId == trackId);

        if (existingTrack is null)
            db.FavouriteTracks.Add(new FavouriteTrack { TrackId = trackId, CollectionAlbumId = collectionAlbumId });
        else
            throw new ConflictException("Track is already marked as favourite");

        await db.SaveChangesAsync();
    }

    public async Task DeleteFavouriteTrack(int collectionAlbumId, int trackId, int userId)
    {
        var collectionAlbum = await db.CollectionAlbums
            .Include(ca => ca.FavouriteTracks)
            .FirstOrDefaultAsync(ca => ca.Id == collectionAlbumId && ca.Collection.UserId == userId)
                ?? throw new NotFoundException("No collectionAlbum found");

        var favouriteTrack = collectionAlbum.FavouriteTracks.FirstOrDefault(ft => ft.TrackId == trackId)
            ?? throw new NotFoundException("No favourite track found");

        collectionAlbum.FavouriteTracks.Remove(favouriteTrack);
        await db.SaveChangesAsync();
    }
}
