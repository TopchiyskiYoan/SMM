using System.Text.RegularExpressions;

namespace SMM.Services.Files;

public static partial class MediaFolders
{
    public const string Avatars = "avatars";
    public const string Covers = "covers";
    public const string Audio = "audio";

    private const string UrlPrefix = "/api/media/";

    private static readonly Dictionary<string, string> ContentTypes = new(StringComparer.Ordinal)
    {
        [".jpg"] = "image/jpeg",
        [".png"] = "image/png",
        [".webp"] = "image/webp",
        [".mp3"] = "audio/mpeg",
        [".wav"] = "audio/wav",
        [".ogg"] = "audio/ogg",
        [".m4a"] = "audio/mp4",
        [".flac"] = "audio/flac",
    };

    public static bool IsValid(string folder, string fileName) =>
        folder is Avatars or Covers or Audio && FileNamePattern().IsMatch(fileName);

    public static string GetContentType(string fileName) => ContentTypes[Path.GetExtension(fileName)];

    public static string ToUrl(string folder, string fileName) => $"{UrlPrefix}{folder}/{fileName}";

    public static bool TryParseUrl(string? url, out string folder, out string fileName)
    {
        folder = fileName = string.Empty;
        if (url is null || !url.StartsWith(UrlPrefix, StringComparison.Ordinal))
        {
            return false;
        }

        var parts = url[UrlPrefix.Length..].Split('/');
        if (parts.Length != 2 || !IsValid(parts[0], parts[1]))
        {
            return false;
        }

        (folder, fileName) = (parts[0], parts[1]);
        return true;
    }

    [GeneratedRegex(@"^[0-9a-f]{32}\.(jpg|png|webp|mp3|wav|ogg|m4a|flac)$")]
    private static partial Regex FileNamePattern();
}
