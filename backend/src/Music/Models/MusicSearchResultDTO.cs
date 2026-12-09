namespace Music;

public class MusicSearchResultDTO
{
    // Exactly one provider id is set, depending on which provider produced the result.
    public string? DeezerId { get; set; }
    public string? MusicBrainzId { get; set; }
    public string? MusicBrainzReleaseId { get; set; }
    public required string Title { get; set; }
    public required string Artist { get; set; }
    public string? CoverUrl { get; set; }
    public string? Genre { get; set; }
    public int? ReleaseYear { get; set; }
}

/// <summary>Length is in milliseconds regardless of provider.</summary>
public record MusicTrackResult(string Title, int? Position, int? Length);
