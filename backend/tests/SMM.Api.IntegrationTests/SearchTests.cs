using System.Net;
using System.Net.Http.Json;
using SMM.Api.IntegrationTests.Infrastructure;

namespace SMM.Api.IntegrationTests;

[Collection(ApiCollection.Name)]
public class SearchTests(SmmApiFactory factory)
{
    public record Summary(Guid UserId, string DisplayName, string? City, string? Country, string? ProfilePictureUrl, string Role, List<string> Genres, List<string> Instruments);

    public record SearchPage(List<Summary> Items, int Page, int PageSize, int TotalCount);

    [Fact]
    public async Task Search_ByNameGenreInstrumentCityAndRole_FindsMatchingMusicians()
    {
        var token = Guid.NewGuid().ToString("N")[..8];
        var musician = factory.CreateHttpsClient();
        var target = await TestUsers.RegisterAsync(musician, "Musician", $"Jazz {token}");
        await musician.PutAsJsonAsync("/api/profiles/me", new { displayName = $"Jazz {token}", city = "Plovdiv", genreIds = new[] { 12 }, instrumentIds = new[] { 13 } });
        var producer = factory.CreateHttpsClient();
        await TestUsers.RegisterAsync(producer, "Producer", $"Beats {token}");
        var searcher = factory.CreateHttpsClient();
        await TestUsers.RegisterAsync(searcher);

        var byName = await searcher.GetFromJsonAsync<SearchPage>($"/api/profiles/search?query={token}");
        var combined = await searcher.GetFromJsonAsync<SearchPage>($"/api/profiles/search?query={token}&genreId=12&instrumentId=13&city=plovdiv&role=Musician");
        var wrongRole = await searcher.GetFromJsonAsync<SearchPage>($"/api/profiles/search?query={token}&role=Studio");

        Assert.Equal(2, byName!.TotalCount);
        var match = Assert.Single(combined!.Items);
        Assert.Equal(target.Id, match.UserId);
        Assert.Equal(["Jazz"], match.Genres);
        Assert.Equal(["Saxophone"], match.Instruments);
        Assert.Empty(wrongRole!.Items);
    }

    [Theory]
    [InlineData("' OR 1=1 --")]
    [InlineData("%")]
    [InlineData("_")]
    [InlineData("'; DROP TABLE UserProfiles; --")]
    public async Task Search_WithInjectionOrWildcardText_TreatsItAsPlainText(string query)
    {
        var client = factory.CreateHttpsClient();
        await TestUsers.RegisterAsync(client);

        var response = await client.GetAsync($"/api/profiles/search?query={Uri.EscapeDataString(query)}");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var page = await response.Content.ReadFromJsonAsync<SearchPage>();
        Assert.Empty(page!.Items);
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/api/profiles/search")).StatusCode);
    }

    [Fact]
    public async Task Search_WithAdministratorRoleFilter_Returns400()
    {
        var client = factory.CreateHttpsClient();
        await TestUsers.RegisterAsync(client);

        var response = await client.GetAsync("/api/profiles/search?role=Administrator");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Search_PageSizeIsCappedAtFifty()
    {
        var client = factory.CreateHttpsClient();
        await TestUsers.RegisterAsync(client);

        var page = await client.GetFromJsonAsync<SearchPage>("/api/profiles/search?pageSize=1000");

        Assert.Equal(50, page!.PageSize);
        Assert.True(page.Items.Count <= 50);
    }

    [Fact]
    public async Task Search_Anonymous_Returns401()
    {
        var response = await factory.CreateHttpsClient().GetAsync("/api/profiles/search");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }
}
