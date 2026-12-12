using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using SMM.Api.Infrastructure;
using SMM.Api.Models;
using SMM.Data.Constants;
using SMM.Services.Tracks;

namespace SMM.Api.Controllers;

[ApiController]
[Route("api/tracks")]
public class TracksController(ITrackService trackService) : ControllerBase
{
    [HttpGet]
    public async Task<IReadOnlyList<TrackDto>> GetByUser([FromQuery, BindRequired] Guid userId, CancellationToken cancellationToken) =>
        await trackService.GetByUserAsync(userId, cancellationToken);

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<TrackDto>> Get(Guid id, CancellationToken cancellationToken) =>
        await trackService.GetAsync(id, cancellationToken);

    [HttpPost]
    [RequestSizeLimit(UploadLimits.TrackRequestBytes)]
    [RequestFormLimits(MultipartBodyLengthLimit = UploadLimits.TrackRequestBytes)]
    public async Task<ActionResult<TrackDto>> Create([FromForm] CreateTrackForm form)
    {
        var track = await trackService.CreateAsync(User.GetUserId(), form, form.Audio.ToFileUpload(), form.Cover?.ToFileUpload());
        return CreatedAtAction(nameof(Get), new { id = track.Id }, track);
    }

    [HttpPut("{id:guid}")]
    [RequestSizeLimit(UploadLimits.ImageRequestBytes)]
    [RequestFormLimits(MultipartBodyLengthLimit = UploadLimits.ImageRequestBytes)]
    public async Task<ActionResult<TrackDto>> Update(Guid id, [FromForm] UpdateTrackForm form) =>
        await trackService.UpdateAsync(User.GetUserId(), id, form, form.Cover?.ToFileUpload());

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id)
    {
        await trackService.DeleteAsync(User.GetUserId(), User.IsInRole(RoleNames.Administrator), id);
        return NoContent();
    }
}
