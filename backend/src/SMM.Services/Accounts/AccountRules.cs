namespace SMM.Services.Accounts;

public static class AccountRules
{
    public const int PasswordMinLength = 10;
    public const int PasswordMaxLength = 128;
    public const int MaxFailedAccessAttempts = 5;
    public static readonly TimeSpan LockoutDuration = TimeSpan.FromMinutes(15);
}
