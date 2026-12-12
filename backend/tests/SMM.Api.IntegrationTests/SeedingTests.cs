using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SMM.Api.IntegrationTests.Infrastructure;
using SMM.Data;
using SMM.Data.Constants;
using SMM.Data.Entities;
using SMM.Data.Seeding;

namespace SMM.Api.IntegrationTests;

public class SeedingApiFactory : SmmApiFactory;

public class EmptySeedingApiFactory : SmmApiFactory;

public class SeedingWithoutPasswordsTests(EmptySeedingApiFactory factory) : IClassFixture<EmptySeedingApiFactory>
{
    [Fact]
    public async Task SeedAsync_WithoutPasswords_CreatesNoUsers()
    {
        using var scope = factory.Services.CreateScope();
        var seeder = ActivatorUtilities.CreateInstance<DataSeeder>(scope.ServiceProvider);

        await seeder.SeedAsync(new SeedOptions());

        Assert.Equal(0, await scope.ServiceProvider.GetRequiredService<SmmDbContext>().Users.CountAsync());
    }
}

public class SeedingTests(SeedingApiFactory factory) : IClassFixture<SeedingApiFactory>
{
    private const string AdminPassword = "Adm1nPassword";
    private const string DemoPassword = "Dem0Password";

    [Fact]
    public async Task SeedAsync_IsIdempotent()
    {
        await SeedAsync(new SeedOptions { AdminPassword = AdminPassword, DemoPassword = DemoPassword });
        var countAfterFirstRun = await CountUsersAsync();
        await SeedAsync(new SeedOptions { AdminPassword = AdminPassword, DemoPassword = DemoPassword });

        Assert.Equal(countAfterFirstRun, await CountUsersAsync());

        using var scope = factory.Services.CreateScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var admin = await userManager.FindByEmailAsync(DataSeeder.AdminEmail);
        Assert.True(await userManager.IsInRoleAsync(admin!, RoleNames.Administrator));

        var db = scope.ServiceProvider.GetRequiredService<SmmDbContext>();
        var musician = await db.UserProfiles
            .Include(p => p.Genres)
            .Include(p => p.Instruments)
            .SingleAsync(p => p.User.Email == DataSeeder.MusicianEmail);
        Assert.NotEmpty(musician.Genres);
        Assert.NotEmpty(musician.Instruments);
    }

    [Theory]
    [InlineData(DataSeeder.AdminEmail, AdminPassword, RoleNames.Administrator)]
    [InlineData(DataSeeder.MusicianEmail, DemoPassword, RoleNames.Musician)]
    [InlineData(DataSeeder.ProducerEmail, DemoPassword, RoleNames.Producer)]
    [InlineData(DataSeeder.StudioEmail, DemoPassword, RoleNames.Studio)]
    public async Task SeededAccounts_CanSignIn(string email, string password, string role)
    {
        await SeedAsync(new SeedOptions { AdminPassword = AdminPassword, DemoPassword = DemoPassword });
        var client = factory.CreateHttpsClient();

        var response = await TestUsers.LoginAsync(client, email, password);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var me = await response.Content.ReadFromJsonAsync<CurrentUserResponse>();
        Assert.Equal(role, me!.Role);
    }

    private async Task SeedAsync(SeedOptions options)
    {
        using var scope = factory.Services.CreateScope();
        var seeder = ActivatorUtilities.CreateInstance<DataSeeder>(scope.ServiceProvider);
        await seeder.SeedAsync(options);
    }

    private async Task<int> CountUsersAsync()
    {
        using var scope = factory.Services.CreateScope();
        return await scope.ServiceProvider.GetRequiredService<SmmDbContext>().Users.CountAsync();
    }
}
