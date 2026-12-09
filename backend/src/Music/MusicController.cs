using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;

namespace Music.Controllers;

[ApiController]
[Authorize]
[Route("api/music")]
public class MusicController(
    IMusicBrainzService musicBrainz,
    IDeezerService deezer,
    IOptions<MusicOptions> musicOptions) : ControllerBase
{
    [HttpGet("search")]
    public async Task<List<MusicSearchResultDTO>> Search([FromQuery] string q)
    {
        return musicOptions.Value.UseDeezer
            ? await deezer.Search(q)
            : await musicBrainz.Search(q);
    }
}
