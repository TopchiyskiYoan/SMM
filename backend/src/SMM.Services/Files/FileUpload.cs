namespace SMM.Services.Files;

public record FileUpload(Stream Content, string FileName, long Length);
