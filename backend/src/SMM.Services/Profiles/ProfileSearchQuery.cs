using System.ComponentModel.DataAnnotations;
using SMM.Data.Constants;

namespace SMM.Services.Profiles;

public class ProfileSearchQuery
{
    public const int DefaultPageSize = 12;
    public const int MaxPageSize = 50;

    [StringLength(100)]
    public string? Query { get; set; }

    public int? GenreId { get; set; }

    public int? InstrumentId { get; set; }

    [StringLength(100)]
    public string? City { get; set; }

    [AllowedValues(null, RoleNames.Musician, RoleNames.Producer, RoleNames.Studio, ErrorMessage = "Choose Musician, Producer or Studio.")]
    public string? Role { get; set; }

    public int Page { get; set; } = 1;

    public int PageSize { get; set; } = DefaultPageSize;
}
