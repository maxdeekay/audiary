namespace Collections;

public class CreateCollectionRequest
{
    public required string Name { get; set; }
    public string? Description { get; set; }
}

public class AddAlbumRequest
{
    // Title, artist, cover, genre, year and tracks are all fetched from Deezer.
    public required string DeezerId { get; set; }
}

public class UpdateCollectionAlbumRequest
{
    public decimal? Rating { get; set; }
    public string? Comment { get; set; }
}
