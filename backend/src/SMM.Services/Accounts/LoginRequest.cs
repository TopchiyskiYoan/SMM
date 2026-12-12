using System.ComponentModel.DataAnnotations;

namespace SMM.Services.Accounts;

public class LoginRequest
{
    [Required]
    [StringLength(256)]
    public string Email { get; set; } = string.Empty;

    [Required]
    [StringLength(AccountRules.PasswordMaxLength)]
    public string Password { get; set; } = string.Empty;

    public bool RememberMe { get; set; }
}
