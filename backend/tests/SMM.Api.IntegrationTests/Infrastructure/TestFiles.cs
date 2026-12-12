using System.Net.Http.Headers;

namespace SMM.Api.IntegrationTests.Infrastructure;

public static class TestFiles
{
    public static readonly byte[] Png = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0, 0, 0, 0x0D, 0x49, 0x48, 0x44, 0x52, 1, 2, 3];
    public static readonly byte[] Jpeg = [0xFF, 0xD8, 0xFF, 0xE0, 0, 0x10, 0x4A, 0x46, 0x49, 0x46, 0, 1, 1, 0, 0, 1, 4, 5];
    public static readonly byte[] Mp3 = [.. "ID3"u8, 4, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 9, 9, 9];
    public static readonly byte[] Wav = [.. "RIFF"u8, 0x24, 0, 0, 0, .. "WAVEfmt "u8, 1, 2];
    public static readonly byte[] Text = "<html><script>alert(1)</script></html>"u8.ToArray();

    public static ByteArrayContent File(byte[] content, string contentType = "application/octet-stream")
    {
        var file = new ByteArrayContent(content);
        file.Headers.ContentType = new MediaTypeHeaderValue(contentType);
        return file;
    }

    public static byte[] Padded(byte[] header, int totalLength)
    {
        var result = new byte[totalLength];
        header.CopyTo(result, 0);
        return result;
    }
}
