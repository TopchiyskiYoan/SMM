using System.ComponentModel.DataAnnotations;
using Limits = SMM.Data.Constants.DataConstants;

namespace SMM.Services.Profiles;

public class UpdateProfileRequest
{
    [Required]
    [StringLength(Limits.UserProfile.DisplayNameMaxLength)]
    public string DisplayName { get; set; } = string.Empty;

    [StringLength(Limits.UserProfile.BiographyMaxLength)]
    public string? Biography { get; set; }

    [StringLength(Limits.UserProfile.CountryMaxLength)]
    public string? Country { get; set; }

    [StringLength(Limits.UserProfile.CityMaxLength)]
    public string? City { get; set; }

    public List<int> GenreIds { get; set; } = [];

    public List<int> InstrumentIds { get; set; } = [];
}
