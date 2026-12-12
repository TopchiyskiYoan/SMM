using Microsoft.AspNetCore.Identity;
using SMM.Data;
using SMM.Data.Entities;
using SMM.Data.Enums;

namespace SMM.Services.Tests.Infrastructure;

public static class TestData
{
    public static async Task<ApplicationUser> AddUserAsync(
        SmmDbContext db,
        string displayName = "Test User",
        string role = "Musician",
        AccountStatus status = AccountStatus.Active,
        string? city = null,
        int[]? genreIds = null,
        int[]? instrumentIds = null)
    {
        var user = new ApplicationUser
        {
            Id = Guid.NewGuid(),
            UserName = $"{Guid.NewGuid():N}@test.dev",
            Email = $"{Guid.NewGuid():N}@test.dev",
            AccountStatus = status,
            Profile = new UserProfile
            {
                DisplayName = displayName,
                City = city,
                Genres = (genreIds ?? []).Select(id => new UserGenre { GenreId = id }).ToList(),
                Instruments = (instrumentIds ?? []).Select(id => new UserInstrument { InstrumentId = id }).ToList(),
            },
        };

        db.Users.Add(user);
        var roleId = db.Roles.Single(r => r.Name == role).Id;
        db.UserRoles.Add(new IdentityUserRole<Guid> { UserId = user.Id, RoleId = roleId });
        await db.SaveChangesAsync();
        db.ChangeTracker.Clear();

        return user;
    }
}
