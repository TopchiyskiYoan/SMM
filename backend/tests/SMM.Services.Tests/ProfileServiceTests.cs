using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using SMM.Data.Entities;
using SMM.Data.Enums;
using SMM.Services.Exceptions;
using SMM.Services.Files;
using SMM.Services.Profiles;
using SMM.Services.Tests.Infrastructure;

namespace SMM.Services.Tests;

public sealed class ProfileServiceTests : IDisposable
{
    private const int RockId = 19;
    private const int JazzId = 12;
    private const int PianoId = 12;
    private const int VocalsId = 20;

    private readonly string storageRoot = Path.Combine(Path.GetTempPath(), "smm-profile-tests", Guid.NewGuid().ToString("N"));
    private readonly Data.SmmDbContext db = TestDb.Create();
    private readonly LocalFileStorage storage;
    private readonly ProfileService service;

    public ProfileServiceTests()
    {
        storage = new LocalFileStorage(Options.Create(new StorageOptions { RootPath = storageRoot }));
        service = new ProfileService(db, storage);
    }

    [Fact]
    public async Task GetAsync_ReturnsProfileWithGenresInstrumentsRoleAndTrackCount()
    {
        var user = await TestData.AddUserAsync(db, "Alex", "Producer", genreIds: [RockId, JazzId], instrumentIds: [PianoId]);
        db.Tracks.Add(new Track { UserId = user.Id, Title = "One", AudioUrl = "/api/media/audio/a.mp3" });
        await db.SaveChangesAsync();

        var profile = await service.GetAsync(user.Id);

        Assert.Equal("Alex", profile.DisplayName);
        Assert.Equal("Producer", profile.Role);
        Assert.Equal(["Jazz", "Rock"], profile.Genres.Select(g => g.Name));
        Assert.Equal(["Piano"], profile.Instruments.Select(i => i.Name));
        Assert.Equal(1, profile.TrackCount);
    }

    [Fact]
    public async Task GetAsync_UnknownUser_ThrowsNotFound()
    {
        await Assert.ThrowsAsync<NotFoundException>(() => service.GetAsync(Guid.NewGuid()));
    }

    [Theory]
    [InlineData(AccountStatus.Suspended)]
    [InlineData(AccountStatus.Banned)]
    public async Task GetAsync_BlockedAccount_ThrowsNotFound(AccountStatus status)
    {
        var user = await TestData.AddUserAsync(db, status: status);

        await Assert.ThrowsAsync<NotFoundException>(() => service.GetAsync(user.Id));
    }

    [Fact]
    public async Task UpdateAsync_TrimsTextAndStoresBlankOptionalFieldsAsNull()
    {
        var user = await TestData.AddUserAsync(db, city: "Sofia");

        var profile = await service.UpdateAsync(user.Id, new UpdateProfileRequest
        {
            DisplayName = "  New Name  ",
            Biography = "  Hello  ",
            Country = "   ",
            City = "",
        });

        Assert.Equal("New Name", profile.DisplayName);
        Assert.Equal("Hello", profile.Biography);
        Assert.Null(profile.Country);
        Assert.Null(profile.City);
    }

    [Fact]
    public async Task UpdateAsync_ReplacesGenresAndInstruments()
    {
        var user = await TestData.AddUserAsync(db, genreIds: [RockId], instrumentIds: [PianoId]);

        await service.UpdateAsync(user.Id, new UpdateProfileRequest
        {
            DisplayName = "Name",
            GenreIds = [JazzId],
            InstrumentIds = [VocalsId],
        });

        var stored = await db.UserProfiles.Include(p => p.Genres).Include(p => p.Instruments).SingleAsync(p => p.UserId == user.Id);
        Assert.Equal([JazzId], stored.Genres.Select(g => g.GenreId));
        Assert.Equal([VocalsId], stored.Instruments.Select(i => i.InstrumentId));
    }

    [Fact]
    public async Task UpdateAsync_DuplicateIds_AreStoredOnce()
    {
        var user = await TestData.AddUserAsync(db);

        var profile = await service.UpdateAsync(user.Id, new UpdateProfileRequest
        {
            DisplayName = "Name",
            GenreIds = [RockId, RockId],
            InstrumentIds = [VocalsId, VocalsId],
        });

        Assert.Single(profile.Genres);
        Assert.Single(profile.Instruments);
    }

    [Fact]
    public async Task UpdateAsync_UnknownGenreId_ThrowsValidationForGenreIds()
    {
        var user = await TestData.AddUserAsync(db);

        var error = await Assert.ThrowsAsync<ServiceValidationException>(() => service.UpdateAsync(user.Id,
            new UpdateProfileRequest { DisplayName = "Name", GenreIds = [RockId, 999] }));

        Assert.True(error.Errors.ContainsKey("GenreIds"));
    }

    [Fact]
    public async Task UpdateAsync_UnknownInstrumentId_ThrowsValidationForInstrumentIds()
    {
        var user = await TestData.AddUserAsync(db);

        var error = await Assert.ThrowsAsync<ServiceValidationException>(() => service.UpdateAsync(user.Id,
            new UpdateProfileRequest { DisplayName = "Name", InstrumentIds = [0] }));

        Assert.True(error.Errors.ContainsKey("InstrumentIds"));
    }

    [Fact]
    public async Task UpdateAsync_MoreThanTenGenres_ThrowsValidation()
    {
        var user = await TestData.AddUserAsync(db);

        var error = await Assert.ThrowsAsync<ServiceValidationException>(() => service.UpdateAsync(user.Id,
            new UpdateProfileRequest { DisplayName = "Name", GenreIds = Enumerable.Range(1, 11).ToList() }));

        Assert.True(error.Errors.ContainsKey("GenreIds"));
    }

    [Fact]
    public async Task UpdateAsync_ExactlyTenGenres_IsAccepted()
    {
        var user = await TestData.AddUserAsync(db);

        var profile = await service.UpdateAsync(user.Id,
            new UpdateProfileRequest { DisplayName = "Name", GenreIds = Enumerable.Range(1, 10).ToList() });

        Assert.Equal(10, profile.Genres.Count);
    }

    [Fact]
    public async Task SetPictureAsync_SavesFileAndSetsUrl()
    {
        var user = await TestData.AddUserAsync(db);

        var profile = await service.SetPictureAsync(user.Id, TestFiles.Upload(TestFiles.Png, "me.png"));

        Assert.Matches("^/api/media/avatars/[0-9a-f]{32}\\.png$", profile.ProfilePictureUrl);
        using var stored = storage.OpenRead(MediaFolders.Avatars, profile.ProfilePictureUrl!.Split('/')[^1]);
        Assert.NotNull(stored);
    }

    [Fact]
    public async Task SetPictureAsync_Replacing_DeletesPreviousFile()
    {
        var user = await TestData.AddUserAsync(db);
        var first = await service.SetPictureAsync(user.Id, TestFiles.Upload(TestFiles.Png, "a.png"));

        var second = await service.SetPictureAsync(user.Id, TestFiles.Upload(TestFiles.Jpeg, "b.jpg"));

        Assert.NotEqual(first.ProfilePictureUrl, second.ProfilePictureUrl);
        Assert.Null(storage.OpenRead(MediaFolders.Avatars, first.ProfilePictureUrl!.Split('/')[^1]));
    }

    [Fact]
    public async Task SetPictureAsync_InvalidFile_ThrowsAndKeepsCurrentPicture()
    {
        var user = await TestData.AddUserAsync(db);
        var current = await service.SetPictureAsync(user.Id, TestFiles.Upload(TestFiles.Png, "a.png"));

        await Assert.ThrowsAsync<ServiceValidationException>(() =>
            service.SetPictureAsync(user.Id, TestFiles.Upload(TestFiles.Text, "fake.png")));

        var profile = await service.GetAsync(user.Id);
        Assert.Equal(current.ProfilePictureUrl, profile.ProfilePictureUrl);
    }

    [Fact]
    public async Task RemovePictureAsync_DeletesFileAndClearsUrl()
    {
        var user = await TestData.AddUserAsync(db);
        var current = await service.SetPictureAsync(user.Id, TestFiles.Upload(TestFiles.Png, "a.png"));

        await service.RemovePictureAsync(user.Id);

        Assert.Null((await service.GetAsync(user.Id)).ProfilePictureUrl);
        Assert.Null(storage.OpenRead(MediaFolders.Avatars, current.ProfilePictureUrl!.Split('/')[^1]));
    }

    public void Dispose()
    {
        db.Dispose();
        if (Directory.Exists(storageRoot))
        {
            Directory.Delete(storageRoot, recursive: true);
        }
    }
}
