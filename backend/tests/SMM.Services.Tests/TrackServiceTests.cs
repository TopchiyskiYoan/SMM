using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using SMM.Data.Entities;
using SMM.Data.Enums;
using SMM.Services.Exceptions;
using SMM.Services.Files;
using SMM.Services.Tests.Infrastructure;
using SMM.Services.Tracks;

namespace SMM.Services.Tests;

public sealed class TrackServiceTests : IDisposable
{
    private readonly string storageRoot = Path.Combine(Path.GetTempPath(), "smm-track-tests", Guid.NewGuid().ToString("N"));
    private readonly Data.SmmDbContext db = TestDb.Create();
    private readonly LocalFileStorage storage;
    private readonly TrackService service;

    public TrackServiceTests()
    {
        storage = new LocalFileStorage(Options.Create(new StorageOptions { RootPath = storageRoot }));
        service = new TrackService(db, storage);
    }

    [Fact]
    public async Task CreateAsync_StoresAudioAndCoverAndReturnsTrackWithOwner()
    {
        var user = await TestData.AddUserAsync(db, "Alex");

        var track = await service.CreateAsync(user.Id, Request("  My Song  ", "  About it "),
            TestFiles.Upload(TestFiles.Mp3Id3, "song.mp3"), TestFiles.Upload(TestFiles.Png, "cover.png"));

        Assert.Equal("My Song", track.Title);
        Assert.Equal("About it", track.Description);
        Assert.Matches("^/api/media/audio/[0-9a-f]{32}\\.mp3$", track.AudioUrl);
        Assert.Matches("^/api/media/covers/[0-9a-f]{32}\\.png$", track.CoverImageUrl);
        Assert.Equal(user.Id, track.Owner.UserId);
        Assert.Equal("Alex", track.Owner.DisplayName);
        Assert.Equal(2, CountStoredFiles());
    }

    [Fact]
    public async Task CreateAsync_WithoutCoverAndBlankDescription_StoresNulls()
    {
        var user = await TestData.AddUserAsync(db);

        var track = await service.CreateAsync(user.Id, Request("Song", "   "), TestFiles.Upload(TestFiles.Wav, "a.wav"), null);

        Assert.Null(track.CoverImageUrl);
        Assert.Null(track.Description);
    }

    [Fact]
    public async Task CreateAsync_InvalidAudio_ThrowsForAudioAndStoresNothing()
    {
        var user = await TestData.AddUserAsync(db);

        var error = await Assert.ThrowsAsync<ServiceValidationException>(() => service.CreateAsync(user.Id, Request("Song"),
            TestFiles.Upload(TestFiles.Text, "a.mp3"), TestFiles.Upload(TestFiles.Png, "c.png")));

        Assert.True(error.Errors.ContainsKey("Audio"));
        Assert.Equal(0, CountStoredFiles());
        Assert.Empty(db.Tracks);
    }

    [Fact]
    public async Task CreateAsync_InvalidCover_ThrowsForCoverAndStoresNothing()
    {
        var user = await TestData.AddUserAsync(db);

        var error = await Assert.ThrowsAsync<ServiceValidationException>(() => service.CreateAsync(user.Id, Request("Song"),
            TestFiles.Upload(TestFiles.Mp3Id3, "a.mp3"), TestFiles.Upload(TestFiles.Text, "c.png")));

        Assert.True(error.Errors.ContainsKey("Cover"));
        Assert.Equal(0, CountStoredFiles());
    }

    [Fact]
    public async Task GetByUserAsync_ReturnsOnlyThatUsersTracksNewestFirst()
    {
        var user = await TestData.AddUserAsync(db);
        var other = await TestData.AddUserAsync(db);
        AddTrack(user.Id, "Old", new DateTime(2026, 1, 1));
        AddTrack(user.Id, "New", new DateTime(2026, 6, 1));
        AddTrack(other.Id, "Other", new DateTime(2026, 7, 1));
        await db.SaveChangesAsync();

        var tracks = await service.GetByUserAsync(user.Id);

        Assert.Equal(["New", "Old"], tracks.Select(t => t.Title));
    }

    [Fact]
    public async Task GetByUserAsync_BlockedUser_ReturnsEmpty()
    {
        var user = await TestData.AddUserAsync(db, status: AccountStatus.Banned);
        AddTrack(user.Id, "Hidden", DateTime.UtcNow);
        await db.SaveChangesAsync();

        Assert.Empty(await service.GetByUserAsync(user.Id));
    }

    [Fact]
    public async Task GetAsync_UnknownTrack_ThrowsNotFound()
    {
        await Assert.ThrowsAsync<NotFoundException>(() => service.GetAsync(Guid.NewGuid()));
    }

    [Fact]
    public async Task GetAsync_TrackOfBlockedUser_ThrowsNotFound()
    {
        var user = await TestData.AddUserAsync(db, status: AccountStatus.Suspended);
        var track = AddTrack(user.Id, "Hidden", DateTime.UtcNow);
        await db.SaveChangesAsync();

        await Assert.ThrowsAsync<NotFoundException>(() => service.GetAsync(track.Id));
    }

    [Fact]
    public async Task UpdateAsync_ByOwner_UpdatesFields()
    {
        var user = await TestData.AddUserAsync(db);
        var created = await service.CreateAsync(user.Id, Request("Song"), TestFiles.Upload(TestFiles.Mp3Id3, "a.mp3"), null);

        var updated = await service.UpdateAsync(user.Id, created.Id,
            new UpdateTrackRequest { Title = " Renamed ", Description = "New text", IsDemo = true }, null);

        Assert.Equal("Renamed", updated.Title);
        Assert.Equal("New text", updated.Description);
        Assert.True(updated.IsDemo);
        Assert.Equal(created.AudioUrl, updated.AudioUrl);
    }

    [Fact]
    public async Task UpdateAsync_ByAnotherUser_ThrowsForbiddenAndKeepsTrack()
    {
        var owner = await TestData.AddUserAsync(db);
        var intruder = await TestData.AddUserAsync(db);
        var created = await service.CreateAsync(owner.Id, Request("Song"), TestFiles.Upload(TestFiles.Mp3Id3, "a.mp3"), null);

        await Assert.ThrowsAsync<ForbiddenException>(() => service.UpdateAsync(intruder.Id, created.Id,
            new UpdateTrackRequest { Title = "Hacked" }, null));

        Assert.Equal("Song", (await service.GetAsync(created.Id)).Title);
    }

    [Fact]
    public async Task UpdateAsync_UnknownTrack_ThrowsNotFound()
    {
        var user = await TestData.AddUserAsync(db);

        await Assert.ThrowsAsync<NotFoundException>(() => service.UpdateAsync(user.Id, Guid.NewGuid(),
            new UpdateTrackRequest { Title = "X" }, null));
    }

    [Fact]
    public async Task UpdateAsync_NewCover_ReplacesAndDeletesPreviousFile()
    {
        var user = await TestData.AddUserAsync(db);
        var created = await service.CreateAsync(user.Id, Request("Song"),
            TestFiles.Upload(TestFiles.Mp3Id3, "a.mp3"), TestFiles.Upload(TestFiles.Png, "c.png"));

        var updated = await service.UpdateAsync(user.Id, created.Id, new UpdateTrackRequest { Title = "Song" },
            TestFiles.Upload(TestFiles.Jpeg, "new.jpg"));

        Assert.EndsWith(".jpg", updated.CoverImageUrl);
        Assert.False(StoredFileExists(created.CoverImageUrl!));
        Assert.Equal(2, CountStoredFiles());
    }

    [Fact]
    public async Task UpdateAsync_RemoveCover_DeletesFile()
    {
        var user = await TestData.AddUserAsync(db);
        var created = await service.CreateAsync(user.Id, Request("Song"),
            TestFiles.Upload(TestFiles.Mp3Id3, "a.mp3"), TestFiles.Upload(TestFiles.Png, "c.png"));

        var updated = await service.UpdateAsync(user.Id, created.Id, new UpdateTrackRequest { Title = "Song", RemoveCover = true }, null);

        Assert.Null(updated.CoverImageUrl);
        Assert.False(StoredFileExists(created.CoverImageUrl!));
    }

    [Fact]
    public async Task DeleteAsync_ByOwner_RemovesTrackAndFiles()
    {
        var user = await TestData.AddUserAsync(db);
        var created = await service.CreateAsync(user.Id, Request("Song"),
            TestFiles.Upload(TestFiles.Mp3Id3, "a.mp3"), TestFiles.Upload(TestFiles.Png, "c.png"));

        await service.DeleteAsync(user.Id, isAdministrator: false, created.Id);

        Assert.False(await db.Tracks.AnyAsync());
        Assert.Equal(0, CountStoredFiles());
    }

    [Fact]
    public async Task DeleteAsync_ByAnotherUser_ThrowsForbidden()
    {
        var owner = await TestData.AddUserAsync(db);
        var intruder = await TestData.AddUserAsync(db);
        var created = await service.CreateAsync(owner.Id, Request("Song"), TestFiles.Upload(TestFiles.Mp3Id3, "a.mp3"), null);

        await Assert.ThrowsAsync<ForbiddenException>(() => service.DeleteAsync(intruder.Id, isAdministrator: false, created.Id));

        Assert.True(await db.Tracks.AnyAsync());
        Assert.Equal(1, CountStoredFiles());
    }

    [Fact]
    public async Task DeleteAsync_ByAdministrator_RemovesAnotherUsersTrack()
    {
        var owner = await TestData.AddUserAsync(db);
        var admin = await TestData.AddUserAsync(db, role: "Administrator");
        var created = await service.CreateAsync(owner.Id, Request("Song"), TestFiles.Upload(TestFiles.Mp3Id3, "a.mp3"), null);

        await service.DeleteAsync(admin.Id, isAdministrator: true, created.Id);

        Assert.False(await db.Tracks.AnyAsync());
    }

    [Fact]
    public async Task DeleteAsync_UnknownTrack_ThrowsNotFound()
    {
        await Assert.ThrowsAsync<NotFoundException>(() => service.DeleteAsync(Guid.NewGuid(), isAdministrator: true, Guid.NewGuid()));
    }

    private static CreateTrackRequest Request(string title, string? description = null) =>
        new() { Title = title, Description = description };

    private Track AddTrack(Guid userId, string title, DateTime createdAt)
    {
        var track = new Track { Id = Guid.NewGuid(), UserId = userId, Title = title, AudioUrl = "/api/media/audio/x.mp3", CreatedAt = createdAt };
        db.Tracks.Add(track);
        return track;
    }

    private int CountStoredFiles() =>
        Directory.Exists(storageRoot) ? Directory.GetFiles(storageRoot, "*", SearchOption.AllDirectories).Length : 0;

    private bool StoredFileExists(string url)
    {
        var parts = url.Split('/');
        return File.Exists(Path.Combine(storageRoot, parts[^2], parts[^1]));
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
