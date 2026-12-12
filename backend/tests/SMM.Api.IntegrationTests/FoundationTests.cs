using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc;
using SMM.Api.IntegrationTests.Infrastructure;

namespace SMM.Api.IntegrationTests;

[Collection(ApiCollection.Name)]
public class FoundationTests(SmmApiFactory factory)
{
    [Fact]
    public async Task UnknownApiRoute_ForAnonymousUser_Returns401()
    {
        var client = factory.CreateHttpsClient();

        var response = await client.GetAsync("/api/does-not-exist");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task UnknownApiRoute_ForSignedInUser_ReturnsProblemDetails404()
    {
        var client = factory.CreateHttpsClient();
        await TestUsers.RegisterAsync(client);

        var response = await client.GetAsync("/api/does-not-exist");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.Equal(404, problem!.Status);
    }

    [Fact]
    public async Task Responses_IncludeSecurityHeaders()
    {
        var client = factory.CreateHttpsClient();

        var response = await client.GetAsync("/api/antiforgery/token");

        Assert.Equal("nosniff", response.Headers.GetValues("X-Content-Type-Options").Single());
        Assert.Equal("DENY", response.Headers.GetValues("X-Frame-Options").Single());
        Assert.Equal("no-referrer", response.Headers.GetValues("Referrer-Policy").Single());
        Assert.Equal("default-src 'none'; frame-ancestors 'none'", response.Headers.GetValues("Content-Security-Policy").Single());
    }

    [Fact]
    public async Task AntiforgeryToken_IsIssuedAsReadableSecureStrictCookie()
    {
        var client = factory.CreateHttpsClient();

        var response = await client.GetAsync("/api/antiforgery/token");

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        var cookie = HttpClientExtensions.GetSetCookieHeader(response, "XSRF-TOKEN");
        Assert.NotNull(cookie);
        Assert.Contains("secure", cookie, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("samesite=strict", cookie, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("httponly", cookie, StringComparison.OrdinalIgnoreCase);
    }
}
