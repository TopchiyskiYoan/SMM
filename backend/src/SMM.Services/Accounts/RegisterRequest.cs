using System.ComponentModel.DataAnnotations;
using SMM.Data.Constants;
using Limits = SMM.Data.Constants.DataConstants;

namespace SMM.Services.Accounts;

public class RegisterRequest
{
    [Required]
    [EmailAddress]
    [StringLength(256)]
    public string Email { get; set; } = string.Empty;

    [Required]
    [StringLength(AccountRules.PasswordMaxLength, MinimumLength = AccountRules.PasswordMinLength)]
    public string Password { get; set; } = string.Empty;

    [Required]
    [Compare(nameof(Password), ErrorMessage = "Passwords do not match.")]
    public string ConfirmPassword { get; set; } = string.Empty;

    [Required]
    [StringLength(Limits.UserProfile.DisplayNameMaxLength)]
    public string DisplayName { get; set; } = string.Empty;

    [Required]
    [AllowedValues(RoleNames.Musician, RoleNames.Producer, RoleNames.Studio, ErrorMessage = "Choose Musician, Producer or Studio.")]
    public string Role { get; set; } = string.Empty;
}
