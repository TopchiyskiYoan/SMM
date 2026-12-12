using System.Net.Http.Json;

namespace SMM.Api.IntegrationTests.Infrastructure;

public record TestUser(Guid Id, string Email, string Password, string DisplayName, string Role);

public static class TestUsers
{
    public const string DefaultPassword = "Str0ngPassw0rd";

    public static string NewEmail() => $"user_{Guid.NewGuid():N}@test.dev";

    public static object RegisterBody(string email, string role = "Musician", string displayName = "Test Musician", string password = DefaultPassword) => new
    {
        email,
        password,
        confirmPassword = password,
        displayName,
        role,
    };

    /// <summary>Registers a new user, leaves the client signed in with a fresh antiforgery token.</summary>
    public static async Task<TestUser> RegisterAsync(HttpClient client, string role = "Musician", string displayName = "Test Musician")
    {
        await client.RefreshAntiforgeryTokenAsync();

        var email = NewEmail();
        var response = await client.PostAsJsonAsync("/api/auth/register", RegisterBody(email, role, displayName));
        response.EnsureSuccessStatusCode();

        var me = await response.Content.ReadFromJsonAsync<CurrentUserResponse>();
        await client.RefreshAntiforgeryTokenAsync();

        return new TestUser(me!.Id, email, DefaultPassword, displayName, role);
    }

    public static async Task<HttpResponseMessage> LoginAsync(HttpClient client, string email, string password)
    {
        await client.RefreshAntiforgeryTokenAsync();
        return await client.PostAsJsonAsync("/api/auth/login", new { email, password, rememberMe = false });
    }

    public static async Task<HttpResponseMessage> LogoutAsync(HttpClient client)
    {
        await client.RefreshAntiforgeryTokenAsync();
        return await client.PostAsync("/api/auth/logout", null);
    }
}

public record CurrentUserResponse(Guid Id, string Email, string DisplayName, string Role, string? ProfilePictureUrl);
