namespace SMM.Services.Profiles;

public record ProfileSummaryDto(
    Guid UserId,
    string DisplayName,
    string? City,
    string? Country,
    string? ProfilePictureUrl,
    string Role,
    IReadOnlyList<string> Genres,
    IReadOnlyList<string> Instruments);
