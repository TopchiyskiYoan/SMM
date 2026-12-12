using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SMM.Data;

namespace SMM.Api.IntegrationTests.Infrastructure;

public class SmmApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    private readonly string databaseName = $"SMM_Tests_{Guid.NewGuid():N}";
    private readonly string storagePath = Path.Combine(Path.GetTempPath(), "smm-tests", Guid.NewGuid().ToString("N"));

    protected virtual int AuthPermitLimit => 1000;

    public string StoragePath => storagePath;

    private string ConnectionString
    {
        get
        {
            var template = Environment.GetEnvironmentVariable("SMM_TEST_CONNECTION")
                ?? "Server=(localdb)\\MSSQLLocalDB;Database={0};Trusted_Connection=True;MultipleActiveResultSets=True;Connect Timeout=60";
            return string.Format(template, databaseName);
        }
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("ConnectionStrings:DefaultConnection", ConnectionString);
        builder.UseSetting("Storage:RootPath", storagePath);
        builder.UseSetting("RateLimiting:Auth:PermitLimit", AuthPermitLimit.ToString());
        builder.UseSetting("RateLimiting:Auth:WindowSeconds", "60");
        builder.UseSetting("Auth:SecurityStampValidationMinutes", "0");
    }

    public HttpClient CreateHttpsClient() => CreateClient(new WebApplicationFactoryClientOptions
    {
        BaseAddress = new Uri("https://localhost"),
        AllowAutoRedirect = false,
        HandleCookies = true,
    });

    public async Task InitializeAsync()
    {
        using var scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<SmmDbContext>();
        await db.Database.MigrateAsync();
    }

    async Task IAsyncLifetime.DisposeAsync()
    {
        using (var scope = Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<SmmDbContext>();
            await db.Database.EnsureDeletedAsync();
        }

        if (Directory.Exists(storagePath))
        {
            Directory.Delete(storagePath, recursive: true);
        }

        await base.DisposeAsync();
    }
}

[CollectionDefinition(Name)]
public class ApiCollection : ICollectionFixture<SmmApiFactory>
{
    public const string Name = "Api";
}
