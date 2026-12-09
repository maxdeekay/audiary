using Users;

namespace Avatars;

public class Avatar
{
    public int UserId { get; set; }
    public User User { get; set; } = null!;
    public required byte[] Image { get; set; }
    public DateTime UpdatedAt { get; set; }
}
