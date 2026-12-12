using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;
using SMM.Api.IntegrationTests.Infrastructure;
using SMM.Data.Constants;
using SMM.Data.Entities;

namespace SMM.Api.IntegrationTests;

[Collection(ApiCollection.Name)]
public class TrackTests(SmmApiFactory factory)
{
    public record Owner(Guid UserId, string DisplayName, string? ProfilePictureUrl);

    public record TrackResponse(Guid Id, string Title, string? Description, bool IsDemo, string AudioUrl, string? CoverImageUrl, DateTime CreatedAt, Owner Owner);

    [Fact]
    public async Task Create_WithAudioAndCover_Returns201AndServesFiles()
    {
        var client = factory.CreateHttpsClient();
        var me = await TestUsers.RegisterAsync(client, displayName: "Track Owner");

        var response = await CreateTrackAsync(client, "First Song", TestFiles.Mp3, "song.mp3", TestFiles.Png, "cover.png", description: "Recorded live", isDemo: true);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var track = (await response.Content.ReadFromJsonAsync<TrackResponse>())!;
        Assert.Equal($"/api/tracks/{track.Id}", response.Headers.Location?.AbsolutePath);
        Assert.Equal("First Song", track.Title);
        Assert.Equal("Recorded live", track.Description);
        Assert.True(track.IsDemo);
        Assert.Equal(me.Id, track.Owner.UserId);
        Assert.Equal("Track Owner", track.Owner.DisplayName);

        var audio = await client.GetAsync(track.AudioUrl);
        Assert.Equal("audio/mpeg", audio.Content.Headers.ContentType?.MediaType);
        Assert.Equal(TestFiles.Mp3, await audio.Content.ReadAsByteArrayAsync());
        var cover = await client.GetAsync(track.CoverImageUrl);
        Assert.Equal("image/png", cover.Content.Headers.ContentType?.MediaType);
    }

    [Fact]
    public async Task Audio_SupportsRangeRequestsForSeeking()
    {
        var client = factory.CreateHttpsClient();
        await TestUsers.RegisterAsync(client);
        var track = await CreateAndReadAsync(client, "Seekable");

        var request = new HttpRequestMessage(HttpMethod.Get, track.AudioUrl);
        request.Headers.Range = new RangeHeaderValue(0, 2);
        var response = await client.SendAsync(request);

        Assert.Equal(HttpStatusCode.PartialContent, response.StatusCode);
        Assert.Equal("ID3"u8.ToArray(), await response.Content.ReadAsByteArrayAsync());
    }

    [Fact]
    public async Task ListByUser_ReturnsThatUsersTracksNewestFirstAndProfileCountsThem()
    {
        var client = factory.CreateHttpsClient();
        var me = await TestUsers.RegisterAsync(client);
        await CreateAndReadAsync(client, "Older");
        await CreateAndReadAsync(client, "Newer");
        var other = factory.CreateHttpsClient();
        await TestUsers.RegisterAsync(other);
        await CreateAndReadAsync(other, "Not mine");

        var tracks = await client.GetFromJsonAsync<List<TrackResponse>>($"/api/tracks?userId={me.Id}");

        Assert.Equal(["Newer", "Older"], tracks!.Select(t => t.Title));
        var profile = await client.GetFromJsonAsync<ProfileTests.ProfileResponse>($"/api/profiles/{me.Id}");
        Assert.Equal(2, profile!.TrackCount);
    }

    [Fact]
    public async Task ListByUser_WithoutUserId_Returns400()
    {
        var client = factory.CreateHttpsClient();
        await TestUsers.RegisterAsync(client);

        var response = await client.GetAsync("/api/tracks");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Get_UnknownTrack_Returns404()
    {
        var client = factory.CreateHttpsClient();
        await TestUsers.RegisterAsync(client);

        var response = await client.GetAsync($"/api/tracks/{Guid.NewGuid()}");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Update_ByOwner_ChangesFieldsAndCover()
    {
        var client = factory.CreateHttpsClient();
        await TestUsers.RegisterAsync(client);
        var track = await CreateAndReadAsync(client, "Draft", withCover: true);

        var form = new MultipartFormDataContent
        {
            { new StringContent("Final"), "title" },
            { new StringContent("Mastered"), "description" },
            { new StringContent("false"), "isDemo" },
            { TestFiles.File(TestFiles.Jpeg), "cover", "new.jpg" },
        };
        var response = await client.PutAsync($"/api/tracks/{track.Id}", form);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var updated = (await response.Content.ReadFromJsonAsync<TrackResponse>())!;
        Assert.Equal("Final", updated.Title);
        Assert.Equal("Mastered", updated.Description);
        Assert.EndsWith(".jpg", updated.CoverImageUrl);
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync(track.CoverImageUrl)).StatusCode);
    }

    [Fact]
    public async Task Update_RemoveCover_ClearsIt()
    {
        var client = factory.CreateHttpsClient();
        await TestUsers.RegisterAsync(client);
        var track = await CreateAndReadAsync(client, "With cover", withCover: true);

        var form = new MultipartFormDataContent
        {
            { new StringContent("With cover"), "title" },
            { new StringContent("true"), "removeCover" },
        };
        var updated = await (await client.PutAsync($"/api/tracks/{track.Id}", form)).Content.ReadFromJsonAsync<TrackResponse>();

        Assert.Null(updated!.CoverImageUrl);
    }

    [Fact]
    public async Task Update_ByAnotherUser_Returns403()
    {
        var owner = factory.CreateHttpsClient();
        await TestUsers.RegisterAsync(owner);
        var track = await CreateAndReadAsync(owner, "Mine");
        var intruder = factory.CreateHttpsClient();
        await TestUsers.RegisterAsync(intruder);

        var form = new MultipartFormDataContent { { new StringContent("Stolen"), "title" } };
        var response = await intruder.PutAsync($"/api/tracks/{track.Id}", form);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        var stored = await owner.GetFromJsonAsync<TrackResponse>($"/api/tracks/{track.Id}");
        Assert.Equal("Mine", stored!.Title);
    }

    [Fact]
    public async Task Delete_ByOwner_RemovesTrackAndFiles()
    {
        var client = factory.CreateHttpsClient();
        await TestUsers.RegisterAsync(client);
        var track = await CreateAndReadAsync(client, "Temporary", withCover: true);

        var response = await client.DeleteAsync($"/api/tracks/{track.Id}");

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync($"/api/tracks/{track.Id}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync(track.AudioUrl)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync(track.CoverImageUrl)).StatusCode);
    }

    [Fact]
    public async Task Delete_ByAnotherUser_Returns403()
    {
        var owner = factory.CreateHttpsClient();
        await TestUsers.RegisterAsync(owner);
        var track = await CreateAndReadAsync(owner, "Mine");
        var intruder = factory.CreateHttpsClient();
        await TestUsers.RegisterAsync(intruder);

        var response = await intruder.DeleteAsync($"/api/tracks/{track.Id}");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await owner.GetAsync($"/api/tracks/{track.Id}")).StatusCode);
    }

    [Fact]
    public async Task Delete_ByAdministrator_RemovesAnotherUsersTrack()
    {
        var owner = factory.CreateHttpsClient();
        await TestUsers.RegisterAsync(owner);
        var track = await CreateAndReadAsync(owner, "Reported");
        var admin = factory.CreateHttpsClient();
        await SignInAsAdministratorAsync(admin);

        var response = await admin.DeleteAsync($"/api/tracks/{track.Id}");

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
    }

    [Fact]
    public async Task Create_WithoutAudio_Returns400ForAudio()
    {
        var client = factory.CreateHttpsClient();
        await TestUsers.RegisterAsync(client);

        var form = new MultipartFormDataContent { { new StringContent("No audio"), "title" } };
        var response = await client.PostAsync("/api/tracks", form);

        await AssertValidationErrorAsync(response, "Audio");
    }

    [Fact]
    public async Task Create_WithoutTitle_Returns400ForTitle()
    {
        var client = factory.CreateHttpsClient();
        await TestUsers.RegisterAsync(client);

        var response = await CreateTrackAsync(client, "", TestFiles.Mp3, "song.mp3");

        await AssertValidationErrorAsync(response, "Title");
    }

    [Theory]
    [InlineData("song.mp3")]
    [InlineData("song.exe")]
    public async Task Create_WithNonAudioContent_Returns400ForAudio(string fileName)
    {
        var client = factory.CreateHttpsClient();
        await TestUsers.RegisterAsync(client);

        var response = await CreateTrackAsync(client, "Fake", TestFiles.Text, fileName);

        await AssertValidationErrorAsync(response, "Audio");
    }

    [Fact]
    public async Task Create_WithAudioOverTwentyMegabytes_Returns400()
    {
        var client = factory.CreateHttpsClient();
        await TestUsers.RegisterAsync(client);

        var response = await CreateTrackAsync(client, "Too big", TestFiles.Padded(TestFiles.Mp3, 20 * 1024 * 1024 + 1), "big.mp3");

        await AssertValidationErrorAsync(response, "Audio");
    }

    [Fact]
    public async Task Create_WithNonImageCover_Returns400ForCover()
    {
        var client = factory.CreateHttpsClient();
        await TestUsers.RegisterAsync(client);

        var response = await CreateTrackAsync(client, "Bad cover", TestFiles.Mp3, "song.mp3", TestFiles.Text, "cover.png");

        await AssertValidationErrorAsync(response, "Cover");
    }

    [Fact]
    public async Task Create_Anonymous_Returns401()
    {
        var client = factory.CreateHttpsClient();
        await client.RefreshAntiforgeryTokenAsync();

        var response = await CreateTrackAsync(client, "Anon", TestFiles.Mp3, "song.mp3");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    private async Task SignInAsAdministratorAsync(HttpClient client)
    {
        var user = await TestUsers.RegisterAsync(client);
        using (var scope = factory.Services.CreateScope())
        {
            var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
            var entity = await userManager.FindByIdAsync(user.Id.ToString());
            await userManager.RemoveFromRoleAsync(entity!, RoleNames.Musician);
            await userManager.AddToRoleAsync(entity!, RoleNames.Administrator);
        }

        await TestUsers.LogoutAsync(client);
        (await TestUsers.LoginAsync(client, user.Email, user.Password)).EnsureSuccessStatusCode();
        await client.RefreshAntiforgeryTokenAsync();
    }

    private static async Task<TrackResponse> CreateAndReadAsync(HttpClient client, string title, bool withCover = false)
    {
        var response = withCover
            ? await CreateTrackAsync(client, title, TestFiles.Mp3, "song.mp3", TestFiles.Png, "cover.png")
            : await CreateTrackAsync(client, title, TestFiles.Mp3, "song.mp3");
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<TrackResponse>())!;
    }

    private static Task<HttpResponseMessage> CreateTrackAsync(
        HttpClient client,
        string title,
        byte[] audio,
        string audioName,
        byte[]? cover = null,
        string? coverName = null,
        string? description = null,
        bool isDemo = false)
    {
        var form = new MultipartFormDataContent
        {
            { new StringContent(title), "title" },
            { new StringContent(isDemo.ToString()), "isDemo" },
            { TestFiles.File(audio), "audio", audioName },
        };
        if (description is not null)
        {
            form.Add(new StringContent(description), "description");
        }

        if (cover is not null)
        {
            form.Add(TestFiles.File(cover), "cover", coverName!);
        }

        return client.PostAsync("/api/tracks", form);
    }

    private static async Task AssertValidationErrorAsync(HttpResponseMessage response, string field)
    {
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ValidationProblemDetails>();
        Assert.Contains(problem!.Errors.Keys, key => string.Equals(key, field, StringComparison.OrdinalIgnoreCase));
    }
}
