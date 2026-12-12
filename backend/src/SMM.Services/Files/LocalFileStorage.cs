using Microsoft.Extensions.Options;

namespace SMM.Services.Files;

public class LocalFileStorage(IOptions<StorageOptions> options) : IFileStorage
{
    private readonly string root = Path.GetFullPath(options.Value.RootPath);

    public async Task<string> SaveAsync(Stream content, string folder, string extension, CancellationToken cancellationToken = default)
    {
        var fileName = $"{Guid.NewGuid():N}{extension}";
        if (!MediaFolders.IsValid(folder, fileName))
        {
            throw new ArgumentException($"Invalid media folder or extension: {folder}/{extension}");
        }

        Directory.CreateDirectory(Path.Combine(root, folder));

        await using var output = new FileStream(GetPath(folder, fileName), FileMode.CreateNew, FileAccess.Write);
        await content.CopyToAsync(output, cancellationToken);

        return fileName;
    }

    public Stream? OpenRead(string folder, string fileName)
    {
        if (!MediaFolders.IsValid(folder, fileName))
        {
            return null;
        }

        var path = GetPath(folder, fileName);
        return File.Exists(path) ? new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read) : null;
    }

    public Task DeleteAsync(string folder, string fileName)
    {
        if (MediaFolders.IsValid(folder, fileName))
        {
            File.Delete(GetPath(folder, fileName));
        }

        return Task.CompletedTask;
    }

    private string GetPath(string folder, string fileName) => Path.Combine(root, folder, fileName);
}
