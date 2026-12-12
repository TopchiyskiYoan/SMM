using SMM.Services.Lookups;
using SMM.Services.Tests.Infrastructure;

namespace SMM.Services.Tests;

public class LookupServiceTests
{
    [Fact]
    public async Task GetGenresAsync_ReturnsSeededGenresSortedByName()
    {
        using var db = TestDb.Create();
        var service = new LookupService(db);

        var genres = await service.GetGenresAsync();

        Assert.Equal(20, genres.Count);
        Assert.Equal("Alternative", genres[0].Name);
        Assert.Equal("Techno", genres[^1].Name);
        Assert.Equal(genres.OrderBy(g => g.Name, StringComparer.Ordinal).Select(g => g.Name), genres.Select(g => g.Name));
    }

    [Fact]
    public async Task GetInstrumentsAsync_ReturnsSeededInstrumentsSortedByName()
    {
        using var db = TestDb.Create();
        var service = new LookupService(db);

        var instruments = await service.GetInstrumentsAsync();

        Assert.Equal(20, instruments.Count);
        Assert.Equal("Acoustic Guitar", instruments[0].Name);
        Assert.Equal("Vocals", instruments[^1].Name);
    }
}
