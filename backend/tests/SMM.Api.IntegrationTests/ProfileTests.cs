using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc;
using SMM.Api.IntegrationTests.Infrastructure;

namespace SMM.Api.IntegrationTests;

[Collection(ApiCollection.Name)]
public class ProfileTests(SmmApiFactory factory)
{
    public record Lookup(int Id, string Name);

    public record ProfileResponse(
        Guid UserId,
        string DisplayName,
        string? Biography,
        string? Country,
        string? City,
        string? ProfilePictureUrl,
        string Role,
        bool IsVerified,
        List<Lookup> Genres,
        List<Lookup> Instruments,
        int TrackCount,
        DateTime MemberSince);

    [Fact]
    public async Task GetProfile_ReturnsOwnAndOtherUsersProfiles()
    {
        var other = factory.CreateHttpsClient();
        var otherUser = await TestUsers.RegisterAsync(other, "Studio", "Other Studio");
        var client = factory.CreateHttpsClient();
        var me = await TestUsers.RegisterAsync(client, "Musician", "Me Myself");

        var own = await client.GetFromJsonAsync<ProfileResponse>($"/api/profiles/{me.Id}");
        var theirs = await client.GetFromJsonAsync<ProfileResponse>($"/api/profiles/{otherUser.Id}");

        Assert.Equal("Me Myself", own!.DisplayName);
        Assert.Equal("Musician", own.Role);
        Assert.Equal("Other Studio", theirs!.DisplayName);
        Assert.Equal("Studio", theirs.Role);
        Assert.Empty(theirs.Genres);
        Assert.Equal(0, theirs.TrackCount);
    }

    [Fact]
    public async Task GetProfile_UnknownId_Returns404()
    {
        var client = factory.CreateHttpsClient();
        await TestUsers.RegisterAsync(client);

        var response = await client.GetAsync($"/api/profiles/{Guid.NewGuid()}");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task GetProfile_Anonymous_Returns401()
    {
        var client = factory.CreateHttpsClient();

        var response = await client.GetAsync($"/api/profiles/{Guid.NewGuid()}");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task UpdateProfile_StoresFieldsGenresAndInstruments()
    {
        var client = factory.CreateHttpsClient();
        var me = await TestUsers.RegisterAsync(client);

        var response = await client.PutAsJsonAsync("/api/profiles/me", new
        {
            displayName = "Updated Name",
            biography = "I play jazz.",
            country = "Bulgaria",
            city = "Sofia",
            genreIds = new[] { 12, 19 },
            instrumentIds = new[] { 13 },
        });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var profile = await client.GetFromJsonAsync<ProfileResponse>($"/api/profiles/{me.Id}");
        Assert.Equal("Updated Name", profile!.DisplayName);
        Assert.Equal("Sofia", profile.City);
        Assert.Equal(["Jazz", "Rock"], profile.Genres.Select(g => g.Name));
        Assert.Equal(["Saxophone"], profile.Instruments.Select(i => i.Name));
        var current = await client.GetFromJsonAsync<CurrentUserResponse>("/api/auth/me");
        Assert.Equal("Updated Name", current!.DisplayName);
    }

    [Theory]
    [InlineData("""{"displayName":"","genreIds":[],"instrumentIds":[]}""", "DisplayName")]
    [InlineData("""{"displayName":"Ok","genreIds":[999],"instrumentIds":[]}""", "GenreIds")]
    [InlineData("""{"displayName":"Ok","genreIds":[],"instrumentIds":[1,2,3,4,5,6,7,8,9,10,11]}""", "InstrumentIds")]
    public async Task UpdateProfile_InvalidData_Returns400ForField(string json, string field)
    {
        var client = factory.CreateHttpsClient();
        await TestUsers.RegisterAsync(client);

        var response = await client.PutAsync("/api/profiles/me", new StringContent(json, System.Text.Encoding.UTF8, "application/json"));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ValidationProblemDetails>();
        Assert.Contains(problem!.Errors.Keys, k => string.Equals(k, field, StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public async Task UpdateProfile_WithoutAntiforgeryToken_Returns400()
    {
        var client = factory.CreateHttpsClient();
        await TestUsers.RegisterAsync(client);
        client.DefaultRequestHeaders.Remove(HttpClientExtensions.AntiforgeryHeader);

        var response = await client.PutAsJsonAsync("/api/profiles/me", new { displayName = "Hacked" });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Picture_UploadServeReplaceAndDelete()
    {
        var client = factory.CreateHttpsClient();
        var me = await TestUsers.RegisterAsync(client);

        var first = await UploadPictureAsync(client, TestFiles.Png, "me.png");
        Assert.Equal(HttpStatusCode.OK, first.StatusCode);
        var firstUrl = (await first.Content.ReadFromJsonAsync<ProfileResponse>())!.ProfilePictureUrl!;
        Assert.Matches("^/api/media/avatars/[0-9a-f]{32}\\.png$", firstUrl);

        var served = await client.GetAsync(firstUrl);
        Assert.Equal(HttpStatusCode.OK, served.StatusCode);
        Assert.Equal("image/png", served.Content.Headers.ContentType?.MediaType);
        Assert.Equal(TestFiles.Png, await served.Content.ReadAsByteArrayAsync());

        var second = await UploadPictureAsync(client, TestFiles.Jpeg, "me.jpeg");
        var secondUrl = (await second.Content.ReadFromJsonAsync<ProfileResponse>())!.ProfilePictureUrl!;
        Assert.EndsWith(".jpg", secondUrl);
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync(firstUrl)).StatusCode);
        Assert.Equal(secondUrl, (await client.GetFromJsonAsync<CurrentUserResponse>("/api/auth/me"))!.ProfilePictureUrl);

        var deleted = await client.DeleteAsync("/api/profiles/me/picture");
        Assert.Equal(HttpStatusCode.NoContent, deleted.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync(secondUrl)).StatusCode);
        Assert.Null((await client.GetFromJsonAsync<ProfileResponse>($"/api/profiles/{me.Id}"))!.ProfilePictureUrl);
    }

    [Theory]
    [InlineData("fake.png")]
    [InlineData("page.html")]
    [InlineData("vector.svg")]
    public async Task Picture_NonImageContent_Returns400(string fileName)
    {
        var client = factory.CreateHttpsClient();
        await TestUsers.RegisterAsync(client);

        var response = await UploadPictureAsync(client, TestFiles.Text, fileName);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Picture_OverFiveMegabytes_Returns400()
    {
        var client = factory.CreateHttpsClient();
        await TestUsers.RegisterAsync(client);

        var response = await UploadPictureAsync(client, TestFiles.Padded(TestFiles.Png, 5 * 1024 * 1024 + 1), "big.png");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Picture_BodyOverRequestLimit_IsRejectedWithoutServerError()
    {
        var client = factory.CreateHttpsClient();
        await TestUsers.RegisterAsync(client);

        var response = await UploadPictureAsync(client, TestFiles.Padded(TestFiles.Png, 8 * 1024 * 1024), "huge.png");

        Assert.True(response.StatusCode is HttpStatusCode.BadRequest or HttpStatusCode.RequestEntityTooLarge, $"Got {response.StatusCode}");
    }

    [Fact]
    public async Task Picture_MissingFile_Returns400()
    {
        var client = factory.CreateHttpsClient();
        await TestUsers.RegisterAsync(client);

        var response = await client.PutAsync("/api/profiles/me/picture", new MultipartFormDataContent());

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Theory]
    [InlineData("/api/media/avatars/..%2F..%2Fappsettings.json")]
    [InlineData("/api/media/..%2Favatars/0123456789abcdef0123456789abcdef.png")]
    [InlineData("/api/media/secrets/0123456789abcdef0123456789abcdef.png")]
    [InlineData("/api/media/avatars/0123456789abcdef0123456789abcdef.png")]
    [InlineData("/api/media/avatars/web.config")]
    public async Task Media_InvalidOrMissingFiles_Return404(string url)
    {
        var client = factory.CreateHttpsClient();
        await TestUsers.RegisterAsync(client);

        var response = await client.GetAsync(url);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Media_Anonymous_Returns401()
    {
        var owner = factory.CreateHttpsClient();
        await TestUsers.RegisterAsync(owner);
        var upload = await UploadPictureAsync(owner, TestFiles.Png, "me.png");
        var url = (await upload.Content.ReadFromJsonAsync<ProfileResponse>())!.ProfilePictureUrl!;

        var response = await factory.CreateHttpsClient().GetAsync(url);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    private static Task<HttpResponseMessage> UploadPictureAsync(HttpClient client, byte[] content, string fileName)
    {
        var form = new MultipartFormDataContent { { TestFiles.File(content, "image/png"), "file", fileName } };
        return client.PutAsync("/api/profiles/me/picture", form);
    }
}
