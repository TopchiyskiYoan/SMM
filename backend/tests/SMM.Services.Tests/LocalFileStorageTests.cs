using Microsoft.Extensions.Options;
using SMM.Services.Files;

namespace SMM.Services.Tests;

public sealed class LocalFileStorageTests : IDisposable
{
    private readonly string root = Path.Combine(Path.GetTempPath(), "smm-storage-tests", Guid.NewGuid().ToString("N"));
    private readonly LocalFileStorage storage;

    public LocalFileStorageTests()
    {
        storage = new LocalFileStorage(Options.Create(new StorageOptions { RootPath = root }));
    }

    [Fact]
    public async Task SaveAsync_WritesFileWithGeneratedNameAndReturnsIt()
    {
        var fileName = await storage.SaveAsync(new MemoryStream([1, 2, 3]), MediaFolders.Covers, ".png");

        Assert.Matches("^[0-9a-f]{32}\\.png$", fileName);
        Assert.Equal([1, 2, 3], await File.ReadAllBytesAsync(Path.Combine(root, MediaFolders.Covers, fileName)));
    }

    [Fact]
    public async Task OpenRead_ReturnsSavedContent()
    {
        var fileName = await storage.SaveAsync(new MemoryStream([7, 8]), MediaFolders.Audio, ".mp3");

        await using var stream = storage.OpenRead(MediaFolders.Audio, fileName);

        var buffer = new MemoryStream();
        await stream!.CopyToAsync(buffer);
        Assert.Equal([7, 8], buffer.ToArray());
    }

    [Fact]
    public async Task DeleteAsync_RemovesFile()
    {
        var fileName = await storage.SaveAsync(new MemoryStream([1]), MediaFolders.Avatars, ".jpg");

        await storage.DeleteAsync(MediaFolders.Avatars, fileName);

        Assert.Null(storage.OpenRead(MediaFolders.Avatars, fileName));
    }

    [Theory]
    [InlineData("avatars", "../secret.txt")]
    [InlineData("avatars", "..\\secret.txt")]
    [InlineData("..", "0123456789abcdef0123456789abcdef.png")]
    [InlineData("other", "0123456789abcdef0123456789abcdef.png")]
    [InlineData("avatars", "0123456789abcdef0123456789abcdef.exe")]
    [InlineData("avatars", "ABCDEF0123456789ABCDEF0123456789.png")]
    public void OpenRead_RejectsNamesOutsideTheWhitelist(string folder, string fileName)
    {
        Directory.CreateDirectory(root);
        File.WriteAllText(Path.Combine(root, "secret.txt"), "secret");

        Assert.Null(storage.OpenRead(folder, fileName));
    }

    [Fact]
    public async Task SaveAsync_RejectsUnknownFolder()
    {
        await Assert.ThrowsAsync<ArgumentException>(() => storage.SaveAsync(new MemoryStream([1]), "../escape", ".png"));
    }

    public void Dispose()
    {
        if (Directory.Exists(root))
        {
            Directory.Delete(root, recursive: true);
        }
    }
}
