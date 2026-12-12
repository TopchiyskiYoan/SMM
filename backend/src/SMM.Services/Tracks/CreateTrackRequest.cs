using System.ComponentModel.DataAnnotations;
using Limits = SMM.Data.Constants.DataConstants;

namespace SMM.Services.Tracks;

public class CreateTrackRequest
{
    [Required]
    [StringLength(Limits.Track.TitleMaxLength)]
    public string Title { get; set; } = string.Empty;

    [StringLength(Limits.Track.DescriptionMaxLength)]
    public string? Description { get; set; }

    public bool IsDemo { get; set; }
}
