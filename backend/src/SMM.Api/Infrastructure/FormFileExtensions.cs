using SMM.Services.Files;

namespace SMM.Api.Infrastructure;

public static class FormFileExtensions
{
    public static FileUpload ToFileUpload(this IFormFile file) =>
        new(file.OpenReadStream(), file.FileName, file.Length);
}
