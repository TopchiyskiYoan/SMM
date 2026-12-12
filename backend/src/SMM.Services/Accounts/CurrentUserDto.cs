namespace SMM.Services.Accounts;

public record CurrentUserDto(Guid Id, string Email, string DisplayName, string Role, string? ProfilePictureUrl);
