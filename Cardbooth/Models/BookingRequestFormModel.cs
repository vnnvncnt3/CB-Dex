using System.ComponentModel.DataAnnotations;
using System.Text.RegularExpressions;

namespace Cardbooth.Models;

public partial class BookingRequestFormModel : IValidatableObject
{
    [Required(ErrorMessage = "Please enter your name.")]
    [StringLength(80, ErrorMessage = "Name cannot exceed 80 characters.")]
    public string Name { get; set; } = string.Empty;

    [Required(ErrorMessage = "Please enter your organization or event name.")]
    [StringLength(120, ErrorMessage = "Organization or event name cannot exceed 120 characters.")]
    public string Organization { get; set; } = string.Empty;

    [Required(ErrorMessage = "Please enter a contact number.")]
    [StringLength(20, ErrorMessage = "Contact number cannot exceed 20 characters.")]
    public string ContactNumber { get; set; } = string.Empty;

    [Required(ErrorMessage = "Please select an open date from the calendar.")]
    public DateOnly? EventDate { get; set; }

    [Required(ErrorMessage = "Please select a start time.")]
    public TimeOnly? StartTime { get; set; } = BookingRules.DefaultStartTime;

    [Required(ErrorMessage = "Please select an end time.")]
    public TimeOnly? EndTime { get; set; } = BookingRules.DefaultEndTime;

    [Required(ErrorMessage = "Please enter the event location or venue.")]
    [StringLength(160, ErrorMessage = "Venue cannot exceed 160 characters.")]
    public string Venue { get; set; } = string.Empty;

    [Required(ErrorMessage = "Please choose a card design.")]
    public string CardDesign { get; set; } = CardDesigns.DefaultId;

    [StringLength(500, ErrorMessage = "Notes cannot exceed 500 characters.")]
    public string? Notes { get; set; }

    // Synced from SiteSettings for the currently selected date so client validation matches custom/Sunday hours.
    public TimeOnly? AllowedOpenTime { get; set; }
    public TimeOnly? AllowedCloseTime { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        var today = DateOnly.FromDateTime(DateTime.Today);
        var earliestDate = today.AddDays(BookingRules.MinNoticeDays);

        if (EventDate is { } selectedDate && selectedDate < earliestDate)
        {
            yield return new ValidationResult(
                "Selected date is in the past or does not meet minimum notice.",
                [nameof(EventDate)]);
        }

        if (!string.IsNullOrWhiteSpace(ContactNumber))
        {
            var digits = ContactNumber.Replace(" ", string.Empty).Replace("-", string.Empty);
            if (!PhilippineMobileRegex().IsMatch(digits))
            {
                yield return new ValidationResult(
                    "Enter a valid Philippine mobile number (e.g., 09171234567 or +639171234567).",
                    [nameof(ContactNumber)]);
            }
        }

        if (StartTime is { } start && EndTime is { } end)
        {
            var (defaultOpen, defaultClose) = BookingRules.GetDefaultHours(EventDate);
            var open = AllowedOpenTime ?? defaultOpen;
            var close = AllowedCloseTime ?? defaultClose;

            if (start < open || end > close)
            {
                yield return new ValidationResult(
                    $"Event times must be within operating hours ({open:h:mm tt} to {close:h:mm tt}).",
                    [nameof(StartTime), nameof(EndTime)]);
            }
            else if (end <= start)
            {
                yield return new ValidationResult(
                    "End time must be after start time.",
                    [nameof(EndTime)]);
            }
        }

        if (string.IsNullOrWhiteSpace(CardDesign))
        {
            yield return new ValidationResult(
                "Please select a valid card design.",
                [nameof(CardDesign)]);
        }
    }

    public BookingRequest ToBookingRequest()
    {
        var id = Guid.NewGuid();
        return new BookingRequest
        {
            Id = id,
            ReferenceCode = BookingRequest.FormatReferenceCode(id),
            Name = Name.Trim(),
            Organization = Organization.Trim(),
            ContactNumber = ContactNumber.Trim(),
            EventDate = EventDate!.Value,
            StartTime = StartTime!.Value,
            EndTime = EndTime!.Value,
            Venue = Venue.Trim(),
            CardDesign = CardDesign,
            Notes = string.IsNullOrWhiteSpace(Notes) ? null : Notes.Trim(),
            Status = BookingStatus.Pending,
            CreatedAt = DateTime.UtcNow
        };
    }

    [GeneratedRegex(@"^(09|\+639)\d{9}$")]
    private static partial Regex PhilippineMobileRegex();
}
