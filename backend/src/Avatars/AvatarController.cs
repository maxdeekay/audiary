using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Auth;

namespace Avatars.Controllers;

[ApiController]
[Authorize]
[Route("api/users")]
public class AvatarController(IAvatarService avatarService) : ControllerBase
{
    [HttpPost("avatar")]
    [RequestSizeLimit(AvatarService.MaxUploadBytes)]
    public async Task<AvatarResponse> Upload()
    {
        var userId = User.GetUserId();
        return await avatarService.Upload(userId, Request.Body, Request.ContentLength);
    }

    [HttpDelete("avatar")]
    public async Task<IActionResult> Remove()
    {
        var userId = User.GetUserId();
        await avatarService.Remove(userId);
        return NoContent();
    }

    // Anonymous because an <img> cannot send the bearer token.
    [HttpGet("{userId:int}/avatar")]
    [AllowAnonymous]
    public async Task<IActionResult> Get(int userId)
    {
        var image = await avatarService.Get(userId);
        Response.Headers.CacheControl = "public, max-age=31536000, immutable";
        Response.Headers.XContentTypeOptions = "nosniff";
        return File(image, "image/webp");
    }
}
