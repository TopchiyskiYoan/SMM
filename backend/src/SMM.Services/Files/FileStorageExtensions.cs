namespace SMM.Services.Files;

public static class FileStorageExtensions
{
    public static async Task DeleteByUrlAsync(this IFileStorage storage, string? url)
    {
        if (MediaFolders.TryParseUrl(url, out var folder, out var fileName))
        {
            await storage.DeleteAsync(folder, fileName);
        }
    }
}
