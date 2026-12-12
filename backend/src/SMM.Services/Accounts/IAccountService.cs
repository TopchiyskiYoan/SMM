namespace SMM.Services.Accounts;

public interface IAccountService
{
    Task<CurrentUserDto> RegisterAsync(RegisterRequest request);

    Task<CurrentUserDto> LoginAsync(LoginRequest request);

    Task LogoutAsync();

    Task<CurrentUserDto> GetCurrentUserAsync(Guid userId);
}
