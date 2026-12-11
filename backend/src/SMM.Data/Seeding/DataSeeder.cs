using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using SMM.Data.Constants;
using SMM.Data.Entities;

namespace SMM.Data.Seeding;

/// <summary>Creates the administrator and demo accounts. Passwords come from configuration only.</summary>
public class DataSeeder(SmmDbContext db, UserManager<ApplicationUser> userManager, ILogger<DataSeeder> logger)
{
    public const string AdminEmail = "admin@smm.dev";
    public const string MusicianEmail = "musician@smm.dev";
    public const string ProducerEmail = "producer@smm.dev";
    public const string StudioEmail = "studio@smm.dev";

    private static readonly DemoAccount[] DemoAccounts =
    [
        new(MusicianEmail, RoleNames.Musician, "Alex Rivera", "Bulgaria", "Sofia",
            "Guitarist and singer writing indie rock songs.", ["Rock", "Indie"], ["Electric Guitar", "Vocals"]),
        new(ProducerEmail, RoleNames.Producer, "Maya Beats", "Bulgaria", "Plovdiv",
            "Hip-hop and electronic producer.", ["Hip-Hop", "Electronic"], ["Synthesizer", "DJ Controller"]),
        new(StudioEmail, RoleNames.Studio, "Soundwave Studio", "Bulgaria", "Varna",
            "Recording, mixing and mastering studio.", ["Pop", "Rock"], []),
        new("ivan@smm.dev", RoleNames.Musician, "Ivan Petrov", "Bulgaria", "Sofia",
            "Jazz saxophonist.", ["Jazz", "Funk"], ["Saxophone"]),
        new("elena@smm.dev", RoleNames.Musician, "Elena Georgieva", "Bulgaria", "Plovdiv",
            "Classical violinist and pianist.", ["Classical"], ["Violin", "Piano"]),
        new("nikola@smm.dev", RoleNames.Musician, "Nikola Dimitrov", "Bulgaria", "Burgas",
            "Metal drummer looking for a band.", ["Metal", "Punk"], ["Drums"]),
        new("sara@smm.dev", RoleNames.Musician, "Sara Ivanova", "Bulgaria", "Sofia",
            "Pop vocalist and songwriter.", ["Pop", "R&B"], ["Vocals", "Keyboard"]),
        new("georgi@smm.dev", RoleNames.Musician, "Georgi Stoyanov", "Bulgaria", "Ruse",
            "Blues guitarist and harmonica player.", ["Blues", "Folk"], ["Acoustic Guitar", "Harmonica"]),
    ];

    public async Task SeedAsync(SeedOptions options)
    {
        if (string.IsNullOrWhiteSpace(options.AdminPassword))
        {
            logger.LogWarning("Seed:AdminPassword is not configured; the administrator account was not seeded.");
        }
        else
        {
            await CreateUserAsync(AdminEmail, options.AdminPassword, RoleNames.Administrator,
                new UserProfile { DisplayName = "SMM Administrator" });
        }

        if (string.IsNullOrWhiteSpace(options.DemoPassword))
        {
            logger.LogWarning("Seed:DemoPassword is not configured; demo accounts were not seeded.");
            return;
        }

        var genres = await db.Genres.ToDictionaryAsync(g => g.Name, g => g.Id);
        var instruments = await db.Instruments.ToDictionaryAsync(i => i.Name, i => i.Id);

        foreach (var account in DemoAccounts)
        {
            var profile = new UserProfile
            {
                DisplayName = account.DisplayName,
                Country = account.Country,
                City = account.City,
                Biography = account.Biography,
                Genres = account.Genres.Select(name => new UserGenre { GenreId = genres[name] }).ToList(),
                Instruments = account.Instruments.Select(name => new UserInstrument { InstrumentId = instruments[name] }).ToList(),
            };

            await CreateUserAsync(account.Email, options.DemoPassword, account.Role, profile);
        }
    }

    private async Task CreateUserAsync(string email, string password, string role, UserProfile profile)
    {
        if (await userManager.FindByEmailAsync(email) is not null)
        {
            return;
        }

        var user = new ApplicationUser { UserName = email, Email = email, Profile = profile };

        var created = await userManager.CreateAsync(user, password);
        if (!created.Succeeded)
        {
            throw new InvalidOperationException(
                $"Seeding {email} failed: {string.Join(" ", created.Errors.Select(e => e.Description))}");
        }

        await userManager.AddToRoleAsync(user, role);
    }

    private record DemoAccount(
        string Email,
        string Role,
        string DisplayName,
        string Country,
        string City,
        string Biography,
        string[] Genres,
        string[] Instruments);
}
