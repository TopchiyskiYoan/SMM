using SMM.Services.Files;

namespace SMM.Services.Tracks;

public interface ITrackService
{
    Task<IReadOnlyList<TrackDto>> GetByUserAsync(Guid userId, CancellationToken cancellationToken = default);

    Task<TrackDto> GetAsync(Guid trackId, CancellationToken cancellationToken = default);

    Task<TrackDto> CreateAsync(Guid userId, CreateTrackRequest request, FileUpload audio, FileUpload? cover);

    Task<TrackDto> UpdateAsync(Guid userId, Guid trackId, UpdateTrackRequest request, FileUpload? cover);

    Task DeleteAsync(Guid userId, bool isAdministrator, Guid trackId);
}
