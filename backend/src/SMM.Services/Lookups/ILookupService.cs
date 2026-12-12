namespace SMM.Services.Lookups;

public interface ILookupService
{
    Task<IReadOnlyList<LookupItemDto>> GetGenresAsync(CancellationToken cancellationToken = default);

    Task<IReadOnlyList<LookupItemDto>> GetInstrumentsAsync(CancellationToken cancellationToken = default);
}
