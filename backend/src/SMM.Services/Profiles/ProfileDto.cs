using SMM.Services.Lookups;

namespace SMM.Services.Profiles;

public record ProfileDto(
    Guid UserId,
    string DisplayName,
    string? Biography,
    string? Country,
    string? City,
    string? ProfilePictureUrl,
    string Role,
    bool IsVerified,
    IReadOnlyList<LookupItemDto> Genres,
    IReadOnlyList<LookupItemDto> Instruments,
    int TrackCount,
    DateTime MemberSince);
