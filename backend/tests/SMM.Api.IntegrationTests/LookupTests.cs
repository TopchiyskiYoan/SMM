using System.Net;
using System.Net.Http.Json;
using SMM.Api.IntegrationTests.Infrastructure;

namespace SMM.Api.IntegrationTests;

[Collection(ApiCollection.Name)]
public class LookupTests(SmmApiFactory factory)
{
    public record LookupItem(int Id, string Name);

    [Theory]
    [InlineData("/api/genres")]
    [InlineData("/api/instruments")]
    public async Task Lookups_RequireAuthentication(string url)
    {
        var client = factory.CreateHttpsClient();

        var response = await client.GetAsync(url);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Genres_ReturnsSeededListSortedByName()
    {
        var client = factory.CreateHttpsClient();
        await TestUsers.RegisterAsync(client);

        var genres = await client.GetFromJsonAsync<List<LookupItem>>("/api/genres");

        Assert.Equal(20, genres!.Count);
        Assert.Equal("Alternative", genres[0].Name);
        Assert.Contains(genres, g => g.Name == "Drum & Bass");
    }

    [Fact]
    public async Task Instruments_ReturnsSeededListSortedByName()
    {
        var client = factory.CreateHttpsClient();
        await TestUsers.RegisterAsync(client);

        var instruments = await client.GetFromJsonAsync<List<LookupItem>>("/api/instruments");

        Assert.Equal(20, instruments!.Count);
        Assert.Equal("Acoustic Guitar", instruments[0].Name);
        Assert.Equal("Vocals", instruments[^1].Name);
    }
}
