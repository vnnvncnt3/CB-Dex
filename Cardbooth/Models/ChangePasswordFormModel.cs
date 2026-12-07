using System.ComponentModel.DataAnnotations;

namespace Cardbooth.Models;

public class ChangePasswordFormModel : IValidatableObject
{
    [Required(ErrorMessage = "Please enter your current password.")]
    public string CurrentPassword { get; set; } = string.Empty;

    [Required(ErrorMessage = "Please enter a new password.")]
    [MinLength(8, ErrorMessage = "New password must be at least 8 characters.")]
    [StringLength(128, ErrorMessage = "New password cannot exceed 128 characters.")]
    public string NewPassword { get; set; } = string.Empty;

    [Required(ErrorMessage = "Please confirm your new password.")]
    public string ConfirmPassword { get; set; } = string.Empty;

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (!string.IsNullOrEmpty(NewPassword) && !string.IsNullOrEmpty(ConfirmPassword)
            && !string.Equals(NewPassword, ConfirmPassword, StringComparison.Ordinal))
        {
            yield return new ValidationResult(
                "New password and confirmation do not match.",
                [nameof(ConfirmPassword)]);
        }

        if (!string.IsNullOrEmpty(CurrentPassword) && !string.IsNullOrEmpty(NewPassword)
            && string.Equals(CurrentPassword, NewPassword, StringComparison.Ordinal))
        {
            yield return new ValidationResult(
                "New password must be different from your current password.",
                [nameof(NewPassword)]);
        }
    }
}
