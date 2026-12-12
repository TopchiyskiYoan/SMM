using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using SMM.Data;
using SMM.Data.Entities;
using SMM.Data.Enums;
using SMM.Services.Exceptions;

namespace SMM.Services.Accounts;

public class AccountService(
    SmmDbContext db,
    UserManager<ApplicationUser> userManager,
    SignInManager<ApplicationUser> signInManager) : IAccountService
{
    public const string InvalidCredentialsMessage = "Invalid email or password.";
    public const string LockedOutMessage = "This account is temporarily locked after too many failed attempts. Try again later.";
    public const string BlockedMessage = "This account has been suspended.";

    private static readonly Lazy<string> DummyPasswordHash = new(() =>
        new PasswordHasher<ApplicationUser>().HashPassword(new ApplicationUser(), Guid.NewGuid().ToString()));

    public async Task<CurrentUserDto> RegisterAsync(RegisterRequest request)
    {
        var email = request.Email.Trim();
        var user = new ApplicationUser
        {
            UserName = email,
            Email = email,
            Profile = new UserProfile { DisplayName = request.DisplayName.Trim() },
        };

        await using var transaction = await db.Database.BeginTransactionAsync();

        var created = await userManager.CreateAsync(user, request.Password);
        if (!created.Succeeded)
        {
            throw new ServiceValidationException(MapIdentityErrors(created.Errors));
        }

        var roleAdded = await userManager.AddToRoleAsync(user, request.Role);
        if (!roleAdded.Succeeded)
        {
            throw new InvalidOperationException($"Could not assign role '{request.Role}'.");
        }

        await transaction.CommitAsync();

        await signInManager.SignInAsync(user, isPersistent: false);

        return new CurrentUserDto(user.Id, email, user.Profile.DisplayName, request.Role, null);
    }

    public async Task<CurrentUserDto> LoginAsync(LoginRequest request)
    {
        var user = await userManager.FindByEmailAsync(request.Email.Trim());
        if (user is null)
        {
            // Hash anyway so unknown emails take as long as wrong passwords.
            userManager.PasswordHasher.VerifyHashedPassword(new ApplicationUser(), DummyPasswordHash.Value, request.Password);
            throw new AuthenticationFailedException(InvalidCredentialsMessage);
        }

        var result = await signInManager.CheckPasswordSignInAsync(user, request.Password, lockoutOnFailure: true);
        if (result.IsLockedOut)
        {
            throw new AuthenticationFailedException(LockedOutMessage);
        }

        if (!result.Succeeded)
        {
            throw new AuthenticationFailedException(InvalidCredentialsMessage);
        }

        if (user.AccountStatus != AccountStatus.Active)
        {
            throw new ForbiddenException(BlockedMessage);
        }

        await signInManager.SignInAsync(user, request.RememberMe);

        return await GetCurrentUserAsync(user.Id);
    }

    public Task LogoutAsync() => signInManager.SignOutAsync();

    public async Task<CurrentUserDto> GetCurrentUserAsync(Guid userId)
    {
        var user = await db.Users
            .AsNoTracking()
            .Include(u => u.Profile)
            .FirstOrDefaultAsync(u => u.Id == userId)
            ?? throw new NotFoundException("User not found.");

        var roles = await userManager.GetRolesAsync(user);

        return new CurrentUserDto(
            user.Id,
            user.Email!,
            user.Profile?.DisplayName ?? user.Email!,
            roles.FirstOrDefault() ?? string.Empty,
            user.Profile?.ProfilePictureUrl);
    }

    private static Dictionary<string, string[]> MapIdentityErrors(IEnumerable<IdentityError> errors) =>
        errors
            .GroupBy(e => e.Code switch
            {
                _ when e.Code.StartsWith("Password", StringComparison.Ordinal) => "Password",
                "DuplicateEmail" or "DuplicateUserName" or "InvalidEmail" or "InvalidUserName" => "Email",
                _ => string.Empty,
            })
            .ToDictionary(g => g.Key, g => g.Select(e => e.Code is "DuplicateUserName" or "DuplicateEmail"
                ? "This email is already registered."
                : e.Description).Distinct().ToArray());
}
