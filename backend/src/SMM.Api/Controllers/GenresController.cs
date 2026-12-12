using Microsoft.AspNetCore.Mvc;
using SMM.Services.Lookups;

namespace SMM.Api.Controllers;

[ApiController]
[Route("api/genres")]
public class GenresController(ILookupService lookupService) : ControllerBase
{
    [HttpGet]
    public async Task<IReadOnlyList<LookupItemDto>> GetAll(CancellationToken cancellationToken) =>
        await lookupService.GetGenresAsync(cancellationToken);
}
