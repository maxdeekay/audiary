using System.Text.Json;
using System.Text.Json.Serialization;
using Exceptions;

namespace Music;

public record DeezerAlbumCandidate(
    string Id, string Title, string Artist, string? CoverUrl, string? RecordType, int TrackCount);

public record DeezerAlbumDetails(
    string Id, string Title, string Artist, string? CoverUrl, string? Genre, int? ReleaseYear, string? Upc);

public interface IDeezerService
{
    Task<List<MusicSearchResultDTO>> Search(string query);
    Task<List<DeezerAlbumCandidate>> SearchAlbums(string query, int limit);
    Task<DeezerAlbumDetails?> GetAlbum(string albumId);
    Task<List<MusicTrackResult>> FetchTracks(string albumId);
}

/// <summary>
/// Deezer's public API (no key needed). Limit is ~50 requests / 5 s per IP.
/// Errors come back as HTTP 200 with an "error" object in the body, so they
/// are handled here rather than in an HTTP message handler.
/// </summary>
public class DeezerService(HttpClient http) : IDeezerService
{
    private const int QuotaExceeded = 4;
    private const int DataNotFound = 800;
    private static readonly TimeSpan[] RetryDelays = [TimeSpan.FromSeconds(1), TimeSpan.FromSeconds(3)];
    private static readonly HashSet<string> AlbumRecordTypes = ["album", "ep", "compile"];

    public async Task<List<MusicSearchResultDTO>> Search(string query)
    {
        var albums = await SearchAlbums(query, 30);

        return albums
            .Where(a => a.RecordType is null || AlbumRecordTypes.Contains(a.RecordType))
            .Select(a => new MusicSearchResultDTO
            {
                DeezerId = a.Id,
                Title = a.Title,
                Artist = a.Artist,
                CoverUrl = a.CoverUrl,
                TrackCount = a.TrackCount > 0 ? a.TrackCount : null,
                // Deezer search results carry no release date or genre names;
                // they are filled in from the album endpoint when the album is added.
            }).ToList();
    }

    public async Task<List<DeezerAlbumCandidate>> SearchAlbums(string query, int limit)
    {
        var response = await Get<DeezerList<DeezerAlbum>>(
            $"search/album?q={Uri.EscapeDataString(query)}&limit={limit}");

        return response?.Data?
            .Select(a => new DeezerAlbumCandidate(
                a.Id.ToString(), a.Title, a.Artist?.Name ?? "Unknown", a.CoverMedium, a.RecordType, a.TrackCount))
            .ToList() ?? [];
    }

    public async Task<DeezerAlbumDetails?> GetAlbum(string albumId)
    {
        var a = await Get<DeezerAlbum>($"album/{Uri.EscapeDataString(albumId)}");
        if (a is null) return null;

        return new DeezerAlbumDetails(
            a.Id.ToString(),
            a.Title,
            a.Artist?.Name ?? "Unknown",
            a.CoverMedium,
            a.Genres?.Data?.FirstOrDefault()?.Name,
            ParseYear(a.ReleaseDate),
            string.IsNullOrWhiteSpace(a.Upc) ? null : a.Upc.Trim());
    }

    public async Task<List<MusicTrackResult>> FetchTracks(string albumId)
    {
        // The album endpoint embeds at most 25 tracks, so use the dedicated tracklist endpoint.
        var response = await Get<DeezerList<DeezerTrack>>(
            $"album/{Uri.EscapeDataString(albumId)}/tracks?limit=500");

        return response?.Data?
            .OrderBy(t => t.DiskNumber).ThenBy(t => t.TrackPosition)
            // Number tracks continuously across discs, and store length in ms like MusicBrainz did.
            .Select((t, i) => new MusicTrackResult(t.Title, i + 1, t.Duration * 1000))
            .ToList() ?? [];
    }

    private async Task<T?> Get<T>(string path) where T : class
    {
        for (var attempt = 0; ; attempt++)
        {
            JsonElement root;
            try
            {
                root = await http.GetFromJsonAsync<JsonElement>(path);
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or JsonException)
            {
                throw Unavailable();
            }

            if (!root.TryGetProperty("error", out var error))
                return root.Deserialize<T>();

            var code = error.TryGetProperty("code", out var c) && c.TryGetInt32(out var v) ? v : 0;

            if (code == DataNotFound)
                return null;

            if (code == QuotaExceeded && attempt < RetryDelays.Length)
            {
                await Task.Delay(RetryDelays[attempt]);
                continue;
            }

            throw Unavailable();
        }
    }

    private static ServiceUnavailableException Unavailable() =>
        new("Music search is temporarily unavailable. Please try again in a moment.");

    private static int? ParseYear(string? date) =>
        date is { Length: >= 4 } && int.TryParse(date[..4], out var year) && year > 0 ? year : null;
}

file class DeezerList<T>
{
    [JsonPropertyName("data")]
    public List<T>? Data { get; set; }
}

file class DeezerAlbum
{
    [JsonPropertyName("id")]
    public long Id { get; set; }

    [JsonPropertyName("title")]
    public required string Title { get; set; }

    [JsonPropertyName("cover_medium")]
    public string? CoverMedium { get; set; }

    [JsonPropertyName("record_type")]
    public string? RecordType { get; set; }

    [JsonPropertyName("nb_tracks")]
    public int TrackCount { get; set; }

    [JsonPropertyName("release_date")]
    public string? ReleaseDate { get; set; }

    [JsonPropertyName("upc")]
    public string? Upc { get; set; }

    [JsonPropertyName("artist")]
    public DeezerArtist? Artist { get; set; }

    [JsonPropertyName("genres")]
    public DeezerList<DeezerGenre>? Genres { get; set; }
}

file class DeezerArtist
{
    [JsonPropertyName("name")]
    public required string Name { get; set; }
}

file class DeezerGenre
{
    [JsonPropertyName("name")]
    public required string Name { get; set; }
}

file class DeezerTrack
{
    [JsonPropertyName("title")]
    public required string Title { get; set; }

    [JsonPropertyName("duration")]
    public int Duration { get; set; }

    [JsonPropertyName("track_position")]
    public int TrackPosition { get; set; }

    [JsonPropertyName("disk_number")]
    public int DiskNumber { get; set; }
}
