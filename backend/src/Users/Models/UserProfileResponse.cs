using Collections;

namespace Users;

public class UserProfileResponse
{
    public int Id { get; set; }
    public required string Username { get; set; }
    public string? AvatarUrl { get; set; }
    public bool IsFollowing { get; set; }
    public List<CollectionSummaryResponse> Collections { get; set; } = [];
}
