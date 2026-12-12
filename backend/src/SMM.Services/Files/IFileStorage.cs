namespace SMM.Services.Files;

public interface IFileStorage
{
    /// <returns>The generated file name inside <paramref name="folder"/>.</returns>
    Task<string> SaveAsync(Stream content, string folder, string extension, CancellationToken cancellationToken = default);

    Stream? OpenRead(string folder, string fileName);

    Task DeleteAsync(string folder, string fileName);
}
