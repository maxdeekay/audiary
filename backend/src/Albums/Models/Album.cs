namespace Albums;

public class Album
{
    public int Id { get; set; }
    public string? DeezerId { get; set; }
    public string? DeezerCoverUrl { get; set; }
    // Legacy MusicBrainz fields; kept until the Deezer migration is verified.
    // Null for albums added through Deezer.
    public string? MusicBrainzId { get; set; }
    public string? MusicBrainzReleaseId { get; set; }
    public required string Title { get; set; }
    public required string Artist { get; set; }
    public string? CoverUrl { get; set; }
    public string? Genre { get; set; }
    public int ReleaseYear { get; set; }
    public List<Track>? Tracks { get; set; }

    public string? DisplayCoverUrl(bool preferDeezer) =>
        preferDeezer ? DeezerCoverUrl ?? CoverUrl : CoverUrl;
}
