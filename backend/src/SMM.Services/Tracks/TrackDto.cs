namespace SMM.Services.Tracks;

public record TrackOwnerDto(Guid UserId, string DisplayName, string? ProfilePictureUrl);

public record TrackDto(
    Guid Id,
    string Title,
    string? Description,
    bool IsDemo,
    string AudioUrl,
    string? CoverImageUrl,
    DateTime CreatedAt,
    TrackOwnerDto Owner);
