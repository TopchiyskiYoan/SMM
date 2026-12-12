using System.Net;
using SMM.Api.IntegrationTests.Infrastructure;

namespace SMM.Api.IntegrationTests;

public class RateLimitedApiFactory : SmmApiFactory
{
    protected override int AuthPermitLimit => 3;
}

public class RateLimitingTests(RateLimitedApiFactory factory) : IClassFixture<RateLimitedApiFactory>
{
    [Fact]
    public async Task AuthEndpoints_OverPermitLimit_Return429()
    {
        var client = factory.CreateHttpsClient();
        var statuses = new List<HttpStatusCode>();

        for (var i = 0; i < 4; i++)
        {
            var response = await TestUsers.LoginAsync(client, TestUsers.NewEmail(), "WrongPassw0rd");
            statuses.Add(response.StatusCode);
        }

        Assert.Equal(
            [HttpStatusCode.Unauthorized, HttpStatusCode.Unauthorized, HttpStatusCode.Unauthorized, (HttpStatusCode)429],
            statuses);
    }
}
