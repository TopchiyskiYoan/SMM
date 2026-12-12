using Microsoft.EntityFrameworkCore;
using SMM.Data;
using SMM.Data.Seeding;

namespace SMM.Api.Infrastructure;

public static class DatabaseInitializer
{
    public static async Task MigrateAndSeedAsync(this WebApplication app)
    {
        using var scope = app.Services.CreateScope();
        var services = scope.ServiceProvider;

        await services.GetRequiredService<SmmDbContext>().Database.MigrateAsync();

        var options = app.Configuration.GetSection(SeedOptions.SectionName).Get<SeedOptions>() ?? new SeedOptions();
        await ActivatorUtilities.CreateInstance<DataSeeder>(services).SeedAsync(options);
    }
}
