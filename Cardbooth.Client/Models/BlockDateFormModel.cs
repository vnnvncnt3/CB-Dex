using System.ComponentModel.DataAnnotations;

namespace Cardbooth.Client.Models;

public class BlockDateFormModel : IValidatableObject
{
    [Required(ErrorMessage = "Please select a date to block.")]
    public DateOnly? Date { get; set; }

    [Required(ErrorMessage = "Please enter a reason (e.g., Rest day, Maintenance).")]
    [StringLength(120, ErrorMessage = "Reason cannot exceed 120 characters.")]
    public string Reason { get; set; } = string.Empty;

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (Date is { } selectedDate && selectedDate < DateOnly.FromDateTime(DateTime.Today))
        {
            yield return new ValidationResult(
                "Cannot block a date in the past.",
                [nameof(Date)]);
        }
    }
}
