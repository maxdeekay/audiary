namespace Music;

public class MusicSearchResultDTO
{
    public required string DeezerId { get; set; }
    public required string Title { get; set; }
    public required string Artist { get; set; }
    public string? CoverUrl { get; set; }
    public string? Genre { get; set; }
    public int? ReleaseYear { get; set; }
    public int? TrackCount { get; set; }
}

/// <summary>Length is in milliseconds.</summary>
public record MusicTrackResult(string Title, int? Position, int? Length);
