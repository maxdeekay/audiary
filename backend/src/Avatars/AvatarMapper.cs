namespace Avatars;

public static class AvatarMapper
{
    // The version changes with every upload, so browsers can cache each URL forever.
    public static string? ToUrl(int userId, DateTime? updatedAt) =>
        updatedAt is null ? null : $"/api/users/{userId}/avatar?v={updatedAt.Value.Ticks / TimeSpan.TicksPerMillisecond}";
}
