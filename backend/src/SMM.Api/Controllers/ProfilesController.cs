using Microsoft.AspNetCore.Mvc;
using SMM.Api.Infrastructure;
using SMM.Services;
using SMM.Services.Profiles;

namespace SMM.Api.Controllers;

[ApiController]
[Route("api/profiles")]
public class ProfilesController(IProfileService profileService) : ControllerBase
{
    [HttpGet("search")]
    public async Task<PagedResult<ProfileSummaryDto>> Search([FromQuery] ProfileSearchQuery filter, CancellationToken cancellationToken) =>
        await profileService.SearchAsync(filter, cancellationToken);

    [HttpGet("{userId:guid}")]
    public async Task<ActionResult<ProfileDto>> Get(Guid userId, CancellationToken cancellationToken) =>
        await profileService.GetAsync(userId, cancellationToken);

    [HttpPut("me")]
    public async Task<ActionResult<ProfileDto>> Update(UpdateProfileRequest request) =>
        await profileService.UpdateAsync(User.GetUserId(), request);

    [HttpPut("me/picture")]
    [RequestSizeLimit(UploadLimits.ImageRequestBytes)]
    [RequestFormLimits(MultipartBodyLengthLimit = UploadLimits.ImageRequestBytes)]
    public async Task<ActionResult<ProfileDto>> SetPicture(IFormFile file) =>
        await profileService.SetPictureAsync(User.GetUserId(), file.ToFileUpload());

    [HttpDelete("me/picture")]
    public async Task<IActionResult> RemovePicture()
    {
        await profileService.RemovePictureAsync(User.GetUserId());
        return NoContent();
    }
}
