using SMM.Services.Files;

namespace SMM.Services.Profiles;

public interface IProfileService
{
    Task<ProfileDto> GetAsync(Guid userId, CancellationToken cancellationToken = default);

    Task<ProfileDto> UpdateAsync(Guid userId, UpdateProfileRequest request);

    Task<ProfileDto> SetPictureAsync(Guid userId, FileUpload file);

    Task RemovePictureAsync(Guid userId);

    Task<PagedResult<ProfileSummaryDto>> SearchAsync(ProfileSearchQuery query, CancellationToken cancellationToken = default);
}
