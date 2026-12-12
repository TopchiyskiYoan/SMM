using Microsoft.AspNetCore.Mvc;
using SMM.Services.Files;

namespace SMM.Api.Controllers;

[ApiController]
[Route("api/media")]
public class MediaController(IFileStorage storage) : ControllerBase
{
    [HttpGet("{folder}/{fileName}")]
    [ResponseCache(Duration = 86400, Location = ResponseCacheLocation.Client)]
    public IActionResult Get(string folder, string fileName)
    {
        var stream = storage.OpenRead(folder, fileName);
        if (stream is null)
        {
            return NotFound();
        }

        return File(stream, MediaFolders.GetContentType(fileName), enableRangeProcessing: true);
    }
}
