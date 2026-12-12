using SMM.Services.Tracks;

namespace SMM.Api.Models;

public class UpdateTrackForm : UpdateTrackRequest
{
    public IFormFile? Cover { get; set; }
}
