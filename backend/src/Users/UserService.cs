using Microsoft.EntityFrameworkCore;
using Exceptions;
using Auth;
using Data;
using Feed;
using Collections;
using Avatars;

namespace Users;

public interface IUserService
{
    Task<AuthResponse> Create(AuthRequest request);
    Task<AuthResponse> Login(AuthRequest request);
    Task Follow(int userId, int targetUserId);
    Task UnFollow(int userId, int targetUserId);
    Task<List<UserSummaryResponse>> GetFollowing(int userId);
    Task<List<UserSearchResponse>> Search(int userId, string query);
    Task<UserProfileResponse> GetProfile(int userId, int targetUserId);
}

public class UserService(AppDbContext db, IJwtService jwtService, ICollectionService collectionService) : IUserService
{
    // Verified against when the username is unknown, so both failures take as long as a real check.
    private static readonly string DummyHash = BCrypt.Net.BCrypt.HashPassword("audiary-dummy-password");

    public async Task<AuthResponse> Create(AuthRequest request)
    {
        var user = await db.Users.AnyAsync(u => u.Username == request.Username);
        if (user)
            throw new ConflictException("A user with this username already exists");

        var newUser = new User
        {
            Username = request.Username,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.Password),
            CreatedAt = DateTime.UtcNow
        };

        db.Users.Add(newUser);
        await db.SaveChangesAsync();

        var token = jwtService.GenerateToken(newUser);

        return new AuthResponse
        {
            Token = token,
            User = new UserDTO
            {
                Id = newUser.Id,
                Username = newUser.Username
            }
        };
    }

    public async Task<AuthResponse> Login(AuthRequest request)
    {
        var user = await db.Users.FirstOrDefaultAsync(u => u.Username == request.Username);

        var match = BCrypt.Net.BCrypt.Verify(request.Password, user?.PasswordHash ?? DummyHash);
        if (user is null || !match)
            throw new UnauthorizedException("Invalid username or password");

        var token = jwtService.GenerateToken(user);

        return new AuthResponse
        {
            Token = token,
            User = new UserDTO
            {
                Id = user.Id,
                Username = user.Username
            }
        };
    }

    public async Task Follow(int userId, int targetUserId)
    {
        if (userId == targetUserId)
            throw new BadRequestException("You cannot follow yourself");

        var targetExists = await db.Users.AnyAsync(u => u.Id == targetUserId);
        if (!targetExists)
            throw new NotFoundException("User not found");

        // Following is idempotent; re-following must not bump the activity event to the top of the feed.
        var alreadyFollowing = await db.Follows.AnyAsync(f => f.FollowerId == userId && f.FollowingId == targetUserId);
        if (alreadyFollowing)
            return;

        var now = DateTime.UtcNow;

        db.Follows.Add(new Follow
        {
            FollowerId = userId,
            FollowingId = targetUserId,
            CreatedAt = now
        });

        var existingEvent = await db.ActivityEvents.FirstOrDefaultAsync(ae =>
            ae.UserId == userId
            && ae.TargetUserId == targetUserId
            && ae.Type == ActivityEventType.StartedFollowing);

        if (existingEvent is null)
        {
            db.ActivityEvents.Add(new ActivityEvent
            {
                UserId = userId,
                TargetUserId = targetUserId,
                Type = ActivityEventType.StartedFollowing,
                CreatedAt = now,
            });
        }
        else
        {
            existingEvent.CreatedAt = now;
        }

        try
        {
            await db.SaveChangesAsync();
        }
        catch (DbUpdateException ex) when (ex.IsUniqueViolation())
        {
            // A concurrent request already stored this follow and its event.
        }
    }

    public async Task UnFollow(int userId, int targetUserId)
    {
        await db.Follows
            .Where(f => f.FollowerId == userId && f.FollowingId == targetUserId)
            .ExecuteDeleteAsync();
    }

    public async Task<List<UserSummaryResponse>> GetFollowing(int userId)
    {
        return await db.Follows
            .Where(f => f.FollowerId == userId)
            .OrderBy(f => f.Following.Username)
            .Select(f => new UserSummaryResponse
            {
                Id = f.Following.Id,
                Username = f.Following.Username,
                AvatarUrl = AvatarMapper.ToUrl(f.Following.Id, f.Following.Avatar != null ? f.Following.Avatar.UpdatedAt : null),
                FollowedAt = f.CreatedAt
            })
            .ToListAsync();
    }

    public async Task<List<UserSearchResponse>> Search(int userId, string query)
    {
        // Escape LIKE wildcards so "_" or "%" in the query match literally instead of everything.
        var normalizedQuery = query.Trim()
            .Replace(@"\", @"\\").Replace("%", @"\%").Replace("_", @"\_");

        if (normalizedQuery.Length == 0)
            return [];

        return await db.Users
            .Where(u =>
                u.Id != userId &&
                EF.Functions.ILike(u.Username, $"%{normalizedQuery}%", @"\"))
            .OrderBy(u => u.Username)
            .Take(20)
            .Select(u => new UserSearchResponse
            {
                Id = u.Id,
                Username = u.Username,
                AvatarUrl = AvatarMapper.ToUrl(u.Id, u.Avatar != null ? u.Avatar.UpdatedAt : null),
                IsFollowing = db.Follows.Any(f => f.FollowerId == userId && f.FollowingId == u.Id)
            })
            .ToListAsync();
    }

    public async Task<UserProfileResponse> GetProfile(int userId, int targetUserId)
    {
        var user = await db.Users
            .AsNoTracking()
            .Where(u => u.Id == targetUserId)
            .Select(u => new UserProfileResponse
            {
                Id = u.Id,
                Username = u.Username,
                AvatarUrl = AvatarMapper.ToUrl(u.Id, u.Avatar != null ? u.Avatar.UpdatedAt : null),
                IsFollowing = db.Follows.Any(f => f.FollowerId == userId && f.FollowingId == u.Id)
            })
            .FirstOrDefaultAsync()
                ?? throw new NotFoundException("User not found");

        user.Collections = await collectionService.GetAll(targetUserId);
        return user;
    }
}
