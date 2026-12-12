using System.ComponentModel.DataAnnotations;
using SMM.Services.Tracks;

namespace SMM.Api.Models;

public class CreateTrackForm : CreateTrackRequest
{
    [Required]
    public IFormFile Audio { get; set; } = null!;

    public IFormFile? Cover { get; set; }
}
