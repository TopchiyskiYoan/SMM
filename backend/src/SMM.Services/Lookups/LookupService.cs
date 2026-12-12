using Microsoft.EntityFrameworkCore;
using SMM.Data;

namespace SMM.Services.Lookups;

public class LookupService(SmmDbContext db) : ILookupService
{
    public async Task<IReadOnlyList<LookupItemDto>> GetGenresAsync(CancellationToken cancellationToken = default) =>
        await db.Genres
            .AsNoTracking()
            .OrderBy(g => g.Name)
            .Select(g => new LookupItemDto(g.Id, g.Name))
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<LookupItemDto>> GetInstrumentsAsync(CancellationToken cancellationToken = default) =>
        await db.Instruments
            .AsNoTracking()
            .OrderBy(i => i.Name)
            .Select(i => new LookupItemDto(i.Id, i.Name))
            .ToListAsync(cancellationToken);
}
