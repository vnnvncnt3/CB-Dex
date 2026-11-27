using System.ComponentModel.DataAnnotations;

namespace Cardbooth.Client.Models;

public class VendorLoginFormModel
{
    [Required(ErrorMessage = "Please enter your vendor email.")]
    [EmailAddress(ErrorMessage = "Please enter a valid email address.")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Please enter your password.")]
    public string Password { get; set; } = string.Empty;
}
