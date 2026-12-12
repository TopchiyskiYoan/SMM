using Microsoft.Extensions.Options;
using SMM.Data.Enums;
using SMM.Services.Files;
using SMM.Services.Profiles;
using SMM.Services.Tests.Infrastructure;

namespace SMM.Services.Tests;

public sealed class ProfileSearchTests : IDisposable
{
    private const int Jazz = 12;
    private const int Rock = 19;
    private const int Drums = 6;
    private const int Saxophone = 13;

    private readonly Data.SmmDbContext db = TestDb.Create();
    private readonly ProfileService service;

    public ProfileSearchTests()
    {
        var storage = new LocalFileStorage(Options.Create(new StorageOptions { RootPath = Path.GetTempPath() }));
        service = new ProfileService(db, storage);
    }

    [Fact]
    public async Task Search_WithoutFilters_ReturnsActiveNonAdminProfilesSortedByName()
    {
        await TestData.AddUserAsync(db, "Zara");
        await TestData.AddUserAsync(db, "Adam", "Producer");
        await TestData.AddUserAsync(db, "Banned Bob", status: AccountStatus.Banned);
        await TestData.AddUserAsync(db, "Admin Ann", "Administrator");

        var result = await service.SearchAsync(new ProfileSearchQuery());

        Assert.Equal(["Adam", "Zara"], result.Items.Select(p => p.DisplayName));
        Assert.Equal(2, result.TotalCount);
        Assert.Equal("Producer", result.Items[0].Role);
    }

    [Fact]
    public async Task Search_ByName_MatchesCaseInsensitivePartialText()
    {
        await TestData.AddUserAsync(db, "Ivan Petrov");
        await TestData.AddUserAsync(db, "Elena");

        var result = await service.SearchAsync(new ProfileSearchQuery { Query = "  PETR " });

        Assert.Equal(["Ivan Petrov"], result.Items.Select(p => p.DisplayName));
    }

    [Fact]
    public async Task Search_ByGenre_ReturnsOnlyProfilesWithThatGenre()
    {
        await TestData.AddUserAsync(db, "Jazz Cat", genreIds: [Jazz]);
        await TestData.AddUserAsync(db, "Rocker", genreIds: [Rock]);

        var result = await service.SearchAsync(new ProfileSearchQuery { GenreId = Jazz });

        Assert.Equal(["Jazz Cat"], result.Items.Select(p => p.DisplayName));
        Assert.Equal(["Jazz"], result.Items[0].Genres);
    }

    [Fact]
    public async Task Search_ByInstrument_ReturnsOnlyProfilesWithThatInstrument()
    {
        await TestData.AddUserAsync(db, "Drummer", instrumentIds: [Drums]);
        await TestData.AddUserAsync(db, "Sax", instrumentIds: [Saxophone]);

        var result = await service.SearchAsync(new ProfileSearchQuery { InstrumentId = Saxophone });

        Assert.Equal(["Sax"], result.Items.Select(p => p.DisplayName));
        Assert.Equal(["Saxophone"], result.Items[0].Instruments);
    }

    [Fact]
    public async Task Search_ByCity_IsCaseInsensitive()
    {
        await TestData.AddUserAsync(db, "Local", city: "Sofia");
        await TestData.AddUserAsync(db, "Remote", city: "Varna");

        var result = await service.SearchAsync(new ProfileSearchQuery { City = "sofia" });

        Assert.Equal(["Local"], result.Items.Select(p => p.DisplayName));
    }

    [Fact]
    public async Task Search_ByRole_ReturnsOnlyThatRole()
    {
        await TestData.AddUserAsync(db, "Studio A", "Studio");
        await TestData.AddUserAsync(db, "Player", "Musician");

        var result = await service.SearchAsync(new ProfileSearchQuery { Role = "Studio" });

        Assert.Equal(["Studio A"], result.Items.Select(p => p.DisplayName));
    }

    [Fact]
    public async Task Search_MultipleFilters_CombineWithAnd()
    {
        await TestData.AddUserAsync(db, "Sofia Jazz", city: "Sofia", genreIds: [Jazz]);
        await TestData.AddUserAsync(db, "Varna Jazz", city: "Varna", genreIds: [Jazz]);
        await TestData.AddUserAsync(db, "Sofia Rock", city: "Sofia", genreIds: [Rock]);

        var result = await service.SearchAsync(new ProfileSearchQuery { City = "Sofia", GenreId = Jazz });

        Assert.Equal(["Sofia Jazz"], result.Items.Select(p => p.DisplayName));
    }

    [Fact]
    public async Task Search_Paging_ReturnsRequestedPageAndTotal()
    {
        foreach (var name in new[] { "A", "B", "C", "D", "E" })
        {
            await TestData.AddUserAsync(db, name);
        }

        var result = await service.SearchAsync(new ProfileSearchQuery { Page = 2, PageSize = 2 });

        Assert.Equal(["C", "D"], result.Items.Select(p => p.DisplayName));
        Assert.Equal(5, result.TotalCount);
        Assert.Equal(2, result.Page);
        Assert.Equal(2, result.PageSize);
    }

    [Theory]
    [InlineData(0, 0, 1, 1)]
    [InlineData(-5, 500, 1, 50)]
    public async Task Search_OutOfRangePaging_IsClamped(int page, int pageSize, int expectedPage, int expectedPageSize)
    {
        var result = await service.SearchAsync(new ProfileSearchQuery { Page = page, PageSize = pageSize });

        Assert.Equal(expectedPage, result.Page);
        Assert.Equal(expectedPageSize, result.PageSize);
    }

    public void Dispose() => db.Dispose();
}
