namespace Albums;

public class Album
{
    public int Id { get; set; }
    // Null only for albums saved through MusicBrainz that could not be matched to
    // Deezer; those keep working from their stored title, cover and tracks.
    public string? DeezerId { get; set; }
    // Barcode: a provider-neutral id (MusicBrainz, Apple, Spotify and Discogs can all
    // look albums up by it), so a future change of music source can match exactly.
    public string? Upc { get; set; }
    public required string Title { get; set; }
    public required string Artist { get; set; }
    public string? CoverUrl { get; set; }
    public string? Genre { get; set; }
    public int ReleaseYear { get; set; }
    public List<Track>? Tracks { get; set; }
}
