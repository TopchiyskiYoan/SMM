using SMM.Services.Exceptions;
using SMM.Services.Files;
using SMM.Services.Tests.Infrastructure;

namespace SMM.Services.Tests;

public class FileValidatorTests
{
    public static TheoryData<string, string, string> ValidImages => new()
    {
        { nameof(TestFiles.Png), "photo.png", ".png" },
        { nameof(TestFiles.Jpeg), "photo.JPG", ".jpg" },
        { nameof(TestFiles.Jpeg), "photo.jpeg", ".jpg" },
        { nameof(TestFiles.Webp), "photo.webp", ".webp" },
    };

    public static TheoryData<string, string, string> ValidAudio => new()
    {
        { nameof(TestFiles.Mp3Id3), "song.mp3", ".mp3" },
        { nameof(TestFiles.Mp3Frame), "song.MP3", ".mp3" },
        { nameof(TestFiles.Wav), "song.wav", ".wav" },
        { nameof(TestFiles.Ogg), "song.ogg", ".ogg" },
        { nameof(TestFiles.Flac), "song.flac", ".flac" },
        { nameof(TestFiles.M4a), "song.m4a", ".m4a" },
    };

    [Theory]
    [MemberData(nameof(ValidImages))]
    public void ValidateImage_AcceptsRealSignatures(string sample, string fileName, string expectedExtension)
    {
        var upload = TestFiles.Upload(Sample(sample), fileName);

        var extension = FileValidator.ValidateImage(upload, "File");

        Assert.Equal(expectedExtension, extension);
        Assert.Equal(0, upload.Content.Position);
    }

    [Theory]
    [MemberData(nameof(ValidAudio))]
    public void ValidateAudio_AcceptsRealSignatures(string sample, string fileName, string expectedExtension)
    {
        var upload = TestFiles.Upload(Sample(sample), fileName);

        var extension = FileValidator.ValidateAudio(upload, "Audio");

        Assert.Equal(expectedExtension, extension);
        Assert.Equal(0, upload.Content.Position);
    }

    [Theory]
    [InlineData(nameof(TestFiles.Text), "photo.png")]
    [InlineData(nameof(TestFiles.Jpeg), "photo.png")]
    [InlineData(nameof(TestFiles.Png), "photo.svg")]
    [InlineData(nameof(TestFiles.Png), "photo.png.exe")]
    [InlineData(nameof(TestFiles.Png), "photo")]
    [InlineData(nameof(TestFiles.Wav), "photo.webp")]
    public void ValidateImage_RejectsMismatchedOrDisallowedFiles(string sample, string fileName)
    {
        var upload = TestFiles.Upload(Sample(sample), fileName);

        var error = Assert.Throws<ServiceValidationException>(() => FileValidator.ValidateImage(upload, "File"));

        Assert.True(error.Errors.ContainsKey("File"));
    }

    [Theory]
    [InlineData(nameof(TestFiles.Text), "song.mp3")]
    [InlineData(nameof(TestFiles.Png), "song.mp3")]
    [InlineData(nameof(TestFiles.Webp), "song.wav")]
    [InlineData(nameof(TestFiles.Mp3Id3), "song.exe")]
    public void ValidateAudio_RejectsMismatchedOrDisallowedFiles(string sample, string fileName)
    {
        var upload = TestFiles.Upload(Sample(sample), fileName);

        Assert.Throws<ServiceValidationException>(() => FileValidator.ValidateAudio(upload, "Audio"));
    }

    [Fact]
    public void ValidateImage_RejectsEmptyFile()
    {
        var upload = TestFiles.Upload([], "photo.png");

        Assert.Throws<ServiceValidationException>(() => FileValidator.ValidateImage(upload, "File"));
    }

    [Fact]
    public void ValidateImage_RejectsFileOverFiveMegabytes()
    {
        var upload = TestFiles.Upload(TestFiles.Png, "photo.png", FileValidator.MaxImageBytes + 1);

        Assert.Throws<ServiceValidationException>(() => FileValidator.ValidateImage(upload, "File"));
    }

    [Fact]
    public void ValidateImage_AcceptsFileOfExactlyFiveMegabytes()
    {
        var upload = TestFiles.Upload(TestFiles.Png, "photo.png", FileValidator.MaxImageBytes);

        Assert.Equal(".png", FileValidator.ValidateImage(upload, "File"));
    }

    [Fact]
    public void ValidateAudio_RejectsFileOverTwentyMegabytes()
    {
        var upload = TestFiles.Upload(TestFiles.Mp3Id3, "song.mp3", FileValidator.MaxAudioBytes + 1);

        Assert.Throws<ServiceValidationException>(() => FileValidator.ValidateAudio(upload, "Audio"));
    }

    [Fact]
    public void Limits_AreFiveAndTwentyMegabytes()
    {
        Assert.Equal(5 * 1024 * 1024, FileValidator.MaxImageBytes);
        Assert.Equal(20 * 1024 * 1024, FileValidator.MaxAudioBytes);
    }

    private static byte[] Sample(string name) =>
        (byte[])typeof(TestFiles).GetField(name)!.GetValue(null)!;
}
