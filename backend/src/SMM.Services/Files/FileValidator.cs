using SMM.Services.Exceptions;

namespace SMM.Services.Files;

/// <summary>Checks extension, size and the file's leading bytes so a renamed file cannot pass as media.</summary>
public static class FileValidator
{
    public const long MaxImageBytes = 5 * 1024 * 1024;
    public const long MaxAudioBytes = 20 * 1024 * 1024;

    private const int HeaderLength = 12;

    private static readonly Dictionary<string, (string Extension, Func<byte[], bool> Matches)> Images = new(StringComparer.OrdinalIgnoreCase)
    {
        [".jpg"] = (".jpg", IsJpeg),
        [".jpeg"] = (".jpg", IsJpeg),
        [".png"] = (".png", h => StartsWith(h, 0, [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A])),
        [".webp"] = (".webp", h => StartsWith(h, 0, "RIFF"u8) && StartsWith(h, 8, "WEBP"u8)),
    };

    private static readonly Dictionary<string, (string Extension, Func<byte[], bool> Matches)> AudioFiles = new(StringComparer.OrdinalIgnoreCase)
    {
        [".mp3"] = (".mp3", h => StartsWith(h, 0, "ID3"u8) || (h[0] == 0xFF && (h[1] & 0xE0) == 0xE0)),
        [".wav"] = (".wav", h => StartsWith(h, 0, "RIFF"u8) && StartsWith(h, 8, "WAVE"u8)),
        [".ogg"] = (".ogg", h => StartsWith(h, 0, "OggS"u8)),
        [".flac"] = (".flac", h => StartsWith(h, 0, "fLaC"u8)),
        [".m4a"] = (".m4a", h => StartsWith(h, 4, "ftyp"u8)),
    };

    public static string ValidateImage(FileUpload file, string field) =>
        Validate(file, field, Images, MaxImageBytes, "Upload a JPG, PNG or WebP image up to 5 MB.");

    public static string ValidateAudio(FileUpload file, string field) =>
        Validate(file, field, AudioFiles, MaxAudioBytes, "Upload an MP3, WAV, OGG, M4A or FLAC file up to 20 MB.");

    private static string Validate(
        FileUpload file,
        string field,
        Dictionary<string, (string Extension, Func<byte[], bool> Matches)> allowed,
        long maxBytes,
        string message)
    {
        if (file.Length <= 0 || file.Length > maxBytes || !allowed.TryGetValue(Path.GetExtension(file.FileName), out var type))
        {
            throw new ServiceValidationException(field, message);
        }

        var header = new byte[HeaderLength];
        var read = file.Content.ReadAtLeast(header, HeaderLength, throwOnEndOfStream: false);
        file.Content.Position = 0;

        if (read < HeaderLength || !type.Matches(header))
        {
            throw new ServiceValidationException(field, message);
        }

        return type.Extension;
    }

    private static bool IsJpeg(byte[] header) => StartsWith(header, 0, [0xFF, 0xD8, 0xFF]);

    private static bool StartsWith(byte[] header, int offset, ReadOnlySpan<byte> signature) =>
        header.AsSpan(offset).StartsWith(signature);
}
