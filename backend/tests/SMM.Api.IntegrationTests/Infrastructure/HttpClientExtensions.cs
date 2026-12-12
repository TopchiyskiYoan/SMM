namespace SMM.Api.IntegrationTests.Infrastructure;

public static class HttpClientExtensions
{
    public const string AntiforgeryHeader = "X-XSRF-TOKEN";

    public static async Task RefreshAntiforgeryTokenAsync(this HttpClient client)
    {
        var response = await client.GetAsync("/api/antiforgery/token");
        response.EnsureSuccessStatusCode();

        var token = GetCookieValue(response, "XSRF-TOKEN")
            ?? throw new InvalidOperationException("XSRF-TOKEN cookie was not issued.");

        client.DefaultRequestHeaders.Remove(AntiforgeryHeader);
        client.DefaultRequestHeaders.Add(AntiforgeryHeader, token);
    }

    public static string? GetSetCookieHeader(HttpResponseMessage response, string cookieName)
    {
        if (!response.Headers.TryGetValues("Set-Cookie", out var values))
        {
            return null;
        }

        return values.FirstOrDefault(v => v.StartsWith(cookieName + "=", StringComparison.Ordinal));
    }

    public static string? GetCookieValue(HttpResponseMessage response, string cookieName)
    {
        var header = GetSetCookieHeader(response, cookieName);
        if (header is null)
        {
            return null;
        }

        var value = header.Split(';')[0][(cookieName.Length + 1)..];
        return Uri.UnescapeDataString(value);
    }
}
