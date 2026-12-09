namespace Music;

public enum MusicProvider
{
    MusicBrainz,
    Deezer
}

/// <summary>
/// Selects which provider powers search and track lookups. Switching back to
/// MusicBrainz is the rollback path while the Deezer migration is being verified.
/// Set with "Music:Provider" in appsettings or the Music__Provider env var.
/// </summary>
public class MusicOptions
{
    public const string Section = "Music";

    public MusicProvider Provider { get; set; } = MusicProvider.MusicBrainz;

    public bool UseDeezer => Provider == MusicProvider.Deezer;
}
