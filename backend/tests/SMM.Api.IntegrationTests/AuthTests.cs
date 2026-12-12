using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;
using SMM.Api.IntegrationTests.Infrastructure;
using SMM.Data.Entities;
using SMM.Data.Enums;

namespace SMM.Api.IntegrationTests;

[Collection(ApiCollection.Name)]
public class AuthTests(SmmApiFactory factory)
{
    [Fact]
    public async Task Register_WithValidData_SignsInWithHardenedCookie()
    {
        var client = factory.CreateHttpsClient();
        await client.RefreshAntiforgeryTokenAsync();
        var email = TestUsers.NewEmail();

        var response = await client.PostAsJsonAsync("/api/auth/register", TestUsers.RegisterBody(email, "Producer", "Beat Maker"));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var cookie = HttpClientExtensions.GetSetCookieHeader(response, "__Host-SMM.Auth");
        Assert.NotNull(cookie);
        Assert.Contains("httponly", cookie, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("secure", cookie, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("samesite=strict", cookie, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("path=/", cookie, StringComparison.OrdinalIgnoreCase);

        var me = await client.GetFromJsonAsync<CurrentUserResponse>("/api/auth/me");
        Assert.Equal(email, me!.Email);
        Assert.Equal("Beat Maker", me.DisplayName);
        Assert.Equal("Producer", me.Role);
    }

    [Fact]
    public async Task Register_WithoutRememberMe_LoginIssuesSessionCookie()
    {
        var client = factory.CreateHttpsClient();
        var user = await TestUsers.RegisterAsync(client);
        await TestUsers.LogoutAsync(client);

        var response = await TestUsers.LoginAsync(client, user.Email, user.Password);

        var cookie = HttpClientExtensions.GetSetCookieHeader(response, "__Host-SMM.Auth");
        Assert.NotNull(cookie);
        Assert.DoesNotContain("expires", cookie, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Register_DuplicateEmail_Returns400ForEmail()
    {
        var client = factory.CreateHttpsClient();
        var user = await TestUsers.RegisterAsync(client);
        var other = factory.CreateHttpsClient();
        await other.RefreshAntiforgeryTokenAsync();

        var response = await other.PostAsJsonAsync("/api/auth/register", TestUsers.RegisterBody(user.Email.ToUpperInvariant()));

        await AssertValidationErrorAsync(response, "Email");
    }

    [Theory]
    [InlineData("Short1A")]
    [InlineData("alllowercase123")]
    [InlineData("ALLUPPERCASE123")]
    [InlineData("NoDigitsInThisOne")]
    public async Task Register_WeakPassword_Returns400ForPassword(string password)
    {
        var client = factory.CreateHttpsClient();
        await client.RefreshAntiforgeryTokenAsync();

        var response = await client.PostAsJsonAsync("/api/auth/register", TestUsers.RegisterBody(TestUsers.NewEmail(), password: password));

        await AssertValidationErrorAsync(response, "Password");
    }

    [Fact]
    public async Task Register_TooLongPassword_Returns400ForPassword()
    {
        var client = factory.CreateHttpsClient();
        await client.RefreshAntiforgeryTokenAsync();

        var response = await client.PostAsJsonAsync("/api/auth/register", TestUsers.RegisterBody(TestUsers.NewEmail(), password: "Aa1" + new string('x', 200)));

        await AssertValidationErrorAsync(response, "Password");
    }

    [Fact]
    public async Task Register_PasswordConfirmationMismatch_Returns400()
    {
        var client = factory.CreateHttpsClient();
        await client.RefreshAntiforgeryTokenAsync();

        var response = await client.PostAsJsonAsync("/api/auth/register", new
        {
            email = TestUsers.NewEmail(),
            password = TestUsers.DefaultPassword,
            confirmPassword = TestUsers.DefaultPassword + "x",
            displayName = "Someone",
            role = "Musician",
        });

        await AssertValidationErrorAsync(response, "ConfirmPassword");
    }

    [Theory]
    [InlineData("Administrator")]
    [InlineData("administrator")]
    [InlineData("Moderator")]
    [InlineData("")]
    public async Task Register_WithRoleOutsideAllowedList_Returns400(string role)
    {
        var client = factory.CreateHttpsClient();
        await client.RefreshAntiforgeryTokenAsync();

        var response = await client.PostAsJsonAsync("/api/auth/register", TestUsers.RegisterBody(TestUsers.NewEmail(), role));

        await AssertValidationErrorAsync(response, "Role");
    }

    [Theory]
    [InlineData("not-an-email")]
    [InlineData("")]
    public async Task Register_InvalidEmail_Returns400(string email)
    {
        var client = factory.CreateHttpsClient();
        await client.RefreshAntiforgeryTokenAsync();

        var response = await client.PostAsJsonAsync("/api/auth/register", TestUsers.RegisterBody(email));

        await AssertValidationErrorAsync(response, "Email");
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task Register_BlankDisplayName_Returns400(string displayName)
    {
        var client = factory.CreateHttpsClient();
        await client.RefreshAntiforgeryTokenAsync();

        var response = await client.PostAsJsonAsync("/api/auth/register", TestUsers.RegisterBody(TestUsers.NewEmail(), displayName: displayName));

        await AssertValidationErrorAsync(response, "DisplayName");
    }

    [Fact]
    public async Task Login_WithCorrectCredentials_ReturnsCurrentUser()
    {
        var client = factory.CreateHttpsClient();
        var user = await TestUsers.RegisterAsync(client, "Studio", "Studio One");
        await TestUsers.LogoutAsync(client);

        var response = await TestUsers.LoginAsync(client, user.Email, user.Password);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var me = await response.Content.ReadFromJsonAsync<CurrentUserResponse>();
        Assert.Equal(user.Id, me!.Id);
        Assert.Equal("Studio", me.Role);
    }

    [Fact]
    public async Task Login_WrongPasswordAndUnknownEmail_ReturnIdenticalResponses()
    {
        var client = factory.CreateHttpsClient();
        var user = await TestUsers.RegisterAsync(client);
        await TestUsers.LogoutAsync(client);

        var wrongPassword = await TestUsers.LoginAsync(client, user.Email, "WrongPassw0rd");
        var unknownEmail = await TestUsers.LoginAsync(client, TestUsers.NewEmail(), "WrongPassw0rd");

        Assert.Equal(HttpStatusCode.Unauthorized, wrongPassword.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, unknownEmail.StatusCode);
        var first = await wrongPassword.Content.ReadFromJsonAsync<ProblemDetails>();
        var second = await unknownEmail.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.Equal("Invalid email or password.", first!.Detail);
        Assert.Equal(first.Detail, second!.Detail);
        Assert.Equal(first.Title, second.Title);
    }

    [Fact]
    public async Task Login_AfterFiveFailedAttempts_LocksAccountEvenForCorrectPassword()
    {
        var client = factory.CreateHttpsClient();
        var user = await TestUsers.RegisterAsync(client);
        await TestUsers.LogoutAsync(client);

        for (var i = 0; i < 5; i++)
        {
            var failed = await TestUsers.LoginAsync(client, user.Email, "WrongPassw0rd");
            Assert.Equal(HttpStatusCode.Unauthorized, failed.StatusCode);
        }

        var response = await TestUsers.LoginAsync(client, user.Email, user.Password);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.Contains("locked", problem!.Detail, StringComparison.OrdinalIgnoreCase);
        var me = await client.GetAsync("/api/auth/me");
        Assert.Equal(HttpStatusCode.Unauthorized, me.StatusCode);
    }

    [Fact]
    public async Task Login_FourFailuresThenSuccess_ResetsFailureCount()
    {
        var client = factory.CreateHttpsClient();
        var user = await TestUsers.RegisterAsync(client);
        await TestUsers.LogoutAsync(client);

        for (var i = 0; i < 4; i++)
        {
            await TestUsers.LoginAsync(client, user.Email, "WrongPassw0rd");
        }

        var response = await TestUsers.LoginAsync(client, user.Email, user.Password);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Theory]
    [InlineData(AccountStatus.Suspended)]
    [InlineData(AccountStatus.Banned)]
    public async Task Login_BlockedAccount_Returns403(AccountStatus status)
    {
        var client = factory.CreateHttpsClient();
        var user = await TestUsers.RegisterAsync(client);
        await TestUsers.LogoutAsync(client);
        await SetAccountStatusAsync(user.Id, status);

        var response = await TestUsers.LoginAsync(client, user.Email, user.Password);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Null(HttpClientExtensions.GetSetCookieHeader(response, "__Host-SMM.Auth"));
    }

    [Fact]
    public async Task BlockingAccount_EndsExistingSession()
    {
        var client = factory.CreateHttpsClient();
        var user = await TestUsers.RegisterAsync(client);
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/api/auth/me")).StatusCode);

        await SetAccountStatusAsync(user.Id, AccountStatus.Banned);

        var response = await client.GetAsync("/api/auth/me");
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Logout_EndsSession()
    {
        var client = factory.CreateHttpsClient();
        await TestUsers.RegisterAsync(client);

        var response = await TestUsers.LogoutAsync(client);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/auth/me")).StatusCode);
    }

    [Fact]
    public async Task Me_WithoutCookie_Returns401ProblemWithoutRedirect()
    {
        var client = factory.CreateHttpsClient();

        var response = await client.GetAsync("/api/auth/me");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Null(response.Headers.Location);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
    }

    [Fact]
    public async Task Post_WithoutAntiforgeryToken_Returns400()
    {
        var client = factory.CreateHttpsClient();

        var response = await client.PostAsJsonAsync("/api/auth/register", TestUsers.RegisterBody(TestUsers.NewEmail()));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Post_WithTokenIssuedBeforeLogin_Returns400UntilTokenRefreshed()
    {
        var client = factory.CreateHttpsClient();
        await client.RefreshAntiforgeryTokenAsync();
        var register = await client.PostAsJsonAsync("/api/auth/register", TestUsers.RegisterBody(TestUsers.NewEmail()));
        register.EnsureSuccessStatusCode();

        var withStaleToken = await client.PostAsync("/api/auth/logout", null);
        await client.RefreshAntiforgeryTokenAsync();
        var withFreshToken = await client.PostAsync("/api/auth/logout", null);

        Assert.Equal(HttpStatusCode.BadRequest, withStaleToken.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, withFreshToken.StatusCode);
    }

    [Fact]
    public async Task Login_SqlInjectionPayload_IsRejectedWithoutServerError()
    {
        var client = factory.CreateHttpsClient();

        var response = await TestUsers.LoginAsync(client, "' OR 1=1; --", "' OR '1'='1");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Register_ScriptInDisplayName_IsStoredVerbatimAndReturnedAsJson()
    {
        var client = factory.CreateHttpsClient();
        const string payload = "<script>alert('x')</script>";

        await TestUsers.RegisterAsync(client, displayName: payload);
        var response = await client.GetAsync("/api/auth/me");

        Assert.Equal("application/json", response.Content.Headers.ContentType?.MediaType);
        var me = await response.Content.ReadFromJsonAsync<CurrentUserResponse>();
        Assert.Equal(payload, me!.DisplayName);
    }

    private async Task SetAccountStatusAsync(Guid userId, AccountStatus status)
    {
        using var scope = factory.Services.CreateScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var user = await userManager.FindByIdAsync(userId.ToString());
        user!.AccountStatus = status;
        await userManager.UpdateAsync(user);
        await userManager.UpdateSecurityStampAsync(user);
    }

    private static async Task AssertValidationErrorAsync(HttpResponseMessage response, string field)
    {
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ValidationProblemDetails>();
        Assert.Contains(problem!.Errors.Keys, key => string.Equals(key, field, StringComparison.OrdinalIgnoreCase));
    }
}
