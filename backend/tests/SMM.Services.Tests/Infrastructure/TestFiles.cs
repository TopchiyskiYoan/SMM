using SMM.Services.Files;

namespace SMM.Services.Tests.Infrastructure;

public static class TestFiles
{
    public static readonly byte[] Png = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0, 0, 0, 0x0D, 0x49, 0x48, 0x44, 0x52];
    public static readonly byte[] Jpeg = [0xFF, 0xD8, 0xFF, 0xE0, 0, 0x10, 0x4A, 0x46, 0x49, 0x46, 0, 1, 1, 0, 0, 1];
    public static readonly byte[] Webp = [.. "RIFF"u8, 0x24, 0, 0, 0, .. "WEBPVP8 "u8];
    public static readonly byte[] Mp3Id3 = [.. "ID3"u8, 4, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0];
    public static readonly byte[] Mp3Frame = [0xFF, 0xFB, 0x90, 0x64, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0];
    public static readonly byte[] Wav = [.. "RIFF"u8, 0x24, 0, 0, 0, .. "WAVEfmt "u8];
    public static readonly byte[] Ogg = [.. "OggS"u8, 0, 2, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0];
    public static readonly byte[] Flac = [.. "fLaC"u8, 0, 0, 0, 0x22, 0, 0, 0, 0, 0, 0, 0, 0];
    public static readonly byte[] M4a = [0, 0, 0, 0x20, .. "ftypM4A "u8, 0, 0, 0, 0];
    public static readonly byte[] Text = "this is not a media file"u8.ToArray();

    public static FileUpload Upload(byte[] content, string fileName) =>
        new(new MemoryStream(content), fileName, content.Length);

    public static FileUpload Upload(byte[] header, string fileName, long declaredLength) =>
        new(new MemoryStream(header), fileName, declaredLength);
}
