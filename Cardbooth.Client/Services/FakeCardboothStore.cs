using System.Text;
using Cardbooth.Client.Models;

namespace Cardbooth.Client.Services;

// TODO: Replace FakeCardboothStore and all Fake* services with Supabase implementations during database integration.
public class FakeCardboothStore
{
    private readonly List<BookingRequest> _requests;
    private readonly List<BlockedDate> _blockedDates;
    private readonly List<CardDesignOption> _cardDesigns;
    private readonly IVendorNotificationService _notifications;

    public event Action? CardCatalogChanged;

    public bool IsVendorSignedIn { get; set; }
    public string? SignedInVendorEmail { get; set; }

    public FakeCardboothStore(IVendorNotificationService notifications)
    {
        _notifications = notifications;
        _cardDesigns = [.. CardDesigns.All];
        var approvedId1 = Guid.Parse("11111111-1111-1111-1111-111111111101");
        var approvedId2 = Guid.Parse("11111111-1111-1111-1111-111111111102");

        _requests =
        [
            new BookingRequest
            {
                Id = approvedId1,
                ReferenceCode = "CB-111101",
                Name = "Marco Reyes",
                Organization = "CR8 Cebu Holiday Kickoff",
                ContactNumber = "09170000001",
                EventDate = new DateOnly(2026, 12, 5),
                StartTime = new TimeOnly(13, 0),
                EndTime = new TimeOnly(19, 0),
                Venue = "3F, Ayala Malls Central Bloc, IT Park (CR8 Cebu)",
                CardDesign = "holiday-red",
                Notes = "Setup near the main pop-up corridor.",
                Status = BookingStatus.Approved,
                CreatedAt = new DateTime(2026, 11, 20, 9, 30, 0, DateTimeKind.Utc)
            },
            new BookingRequest
            {
                Id = approvedId2,
                ReferenceCode = "CB-111102",
                Name = "Andrea Lim",
                Organization = "USC Engineering Week Booth",
                ContactNumber = "09170000002",
                EventDate = new DateOnly(2026, 12, 12),
                StartTime = new TimeOnly(9, 0),
                EndTime = new TimeOnly(17, 0),
                Venue = "USC Talamban Campus",
                CardDesign = "lightning",
                Notes = "Covered walkway area.",
                Status = BookingStatus.Approved,
                CreatedAt = new DateTime(2026, 11, 22, 14, 15, 0, DateTimeKind.Utc)
            },
            new BookingRequest
            {
                Id = Guid.Parse("11111111-1111-1111-1111-111111111103"),
                ReferenceCode = "CB-111103",
                Name = "Paolo Tan",
                Organization = "CSIT Year-End Socials",
                ContactNumber = "09170000003",
                EventDate = new DateOnly(2026, 12, 19),
                StartTime = new TimeOnly(16, 0),
                EndTime = new TimeOnly(21, 0),
                Venue = "USC AS Building",
                CardDesign = "holiday-green",
                Notes = "Christmas party photo cards for students.",
                Status = BookingStatus.Pending,
                CreatedAt = new DateTime(2026, 11, 26, 11, 0, 0, DateTimeKind.Utc)
            },
            new BookingRequest
            {
                Id = Guid.Parse("11111111-1111-1111-1111-111111111104"),
                ReferenceCode = "CB-111104",
                Name = "Bea Mendoza",
                Organization = "IT Park Creators Meetup",
                ContactNumber = "09170000004",
                EventDate = new DateOnly(2026, 12, 19),
                StartTime = new TimeOnly(14, 0),
                EndTime = new TimeOnly(18, 0),
                Venue = "3F, Ayala Malls Central Bloc, IT Park (CR8 Cebu)",
                CardDesign = "psychic",
                Notes = "Same date conflict test request.",
                Status = BookingStatus.Pending,
                CreatedAt = new DateTime(2026, 11, 27, 8, 45, 0, DateTimeKind.Utc)
            },
            new BookingRequest
            {
                Id = Guid.Parse("11111111-1111-1111-1111-111111111105"),
                ReferenceCode = "CB-111105",
                Name = "Kevin Uy",
                Organization = "Cebu Collectors Night",
                ContactNumber = "09170000005",
                EventDate = new DateOnly(2026, 12, 20),
                StartTime = new TimeOnly(15, 0),
                EndTime = new TimeOnly(20, 0),
                Venue = "3F, Ayala Malls Central Bloc, IT Park (CR8 Cebu)",
                CardDesign = "fire",
                Notes = "Date is manually blocked for maintenance.",
                Status = BookingStatus.Pending,
                CreatedAt = new DateTime(2026, 11, 27, 13, 20, 0, DateTimeKind.Utc)
            },
            new BookingRequest
            {
                Id = Guid.Parse("11111111-1111-1111-1111-111111111106"),
                ReferenceCode = "CB-111106",
                Name = "Clara Santos",
                Organization = "Private Birthday Celebration",
                ContactNumber = "09170000006",
                EventDate = new DateOnly(2026, 12, 14),
                StartTime = new TimeOnly(18, 0),
                EndTime = new TimeOnly(21, 30),
                Venue = "Banilad, Cebu City",
                CardDesign = "fairy",
                Status = BookingStatus.Declined,
                CreatedAt = new DateTime(2026, 11, 21, 16, 10, 0, DateTimeKind.Utc)
            }
        ];

        _blockedDates =
        [
            new BlockedDate
            {
                Id = Guid.Parse("22222222-2222-2222-2222-222222222201"),
                Date = new DateOnly(2026, 12, 5),
                Reason = "Approved: CR8 Cebu Holiday Kickoff",
                Source = BlockSource.ApprovedRequest,
                BookingRequestId = approvedId1
            },
            new BlockedDate
            {
                Id = Guid.Parse("22222222-2222-2222-2222-222222222202"),
                Date = new DateOnly(2026, 12, 12),
                Reason = "Approved: USC Engineering Week Booth",
                Source = BlockSource.ApprovedRequest,
                BookingRequestId = approvedId2
            },
            new BlockedDate
            {
                Id = Guid.Parse("22222222-2222-2222-2222-222222222203"),
                Date = new DateOnly(2026, 12, 20),
                Reason = "Equipment maintenance & card stock restock",
                Source = BlockSource.Manual
            },
            new BlockedDate
            {
                Id = Guid.Parse("22222222-2222-2222-2222-222222222204"),
                Date = new DateOnly(2026, 12, 24),
                Reason = "Christmas Eve rest day",
                Source = BlockSource.Manual
            },
            new BlockedDate
            {
                Id = Guid.Parse("22222222-2222-2222-2222-222222222205"),
                Date = new DateOnly(2026, 12, 25),
                Reason = "Christmas Day holiday",
                Source = BlockSource.Manual
            }
        ];
    }

    public IReadOnlySet<DateOnly> GetUnavailableDates(int year, int month) =>
        _blockedDates
            .Where(b => b.Date.Year == year && b.Date.Month == month)
            .Select(b => b.Date)
            .ToHashSet();

    public bool IsDateAvailable(DateOnly date)
    {
        var earliest = DateOnly.FromDateTime(DateTime.Today).AddDays(BookingRules.MinNoticeDays);
        return date >= earliest && _blockedDates.All(b => b.Date != date);
    }

    public IReadOnlyList<BookingRequest> GetAllRequests() =>
        _requests.OrderByDescending(r => r.CreatedAt).ToList();

    public IReadOnlyList<BlockedDate> GetAllBlockedDates() =>
        _blockedDates.OrderBy(b => b.Date).ToList();

    public BookingSubmitResult SubmitRequest(BookingRequest request)
    {
        if (!IsDateAvailable(request.EventDate))
        {
            return BookingSubmitResult.Fail("That date is no longer available. Please choose another open date.");
        }

        if (!BookingRules.IsWithinOperatingHours(request.StartTime, request.EndTime))
        {
            return BookingSubmitResult.Fail("Event times must be within operating hours and end after start time.");
        }

        request.Status = BookingStatus.Pending;
        if (request.Id == Guid.Empty) request.Id = Guid.NewGuid();
        if (string.IsNullOrWhiteSpace(request.ReferenceCode))
        {
            request.ReferenceCode = BookingRequest.FormatReferenceCode(request.Id);
        }
        if (request.CreatedAt == default) request.CreatedAt = DateTime.UtcNow;

        _requests.Add(request);
        _notifications.Publish(
            NotificationKind.NewRequest,
            $"New Request: {request.Organization}",
            $"{request.Name} requested {request.EventDate:MMM d, yyyy} at {request.Venue}.",
            request.Id,
            request.EventDate);
        return BookingSubmitResult.Ok(request);
    }

    public ServiceResult ApproveRequest(Guid requestId)
    {
        var request = _requests.FirstOrDefault(r => r.Id == requestId);
        if (request is null) return ServiceResult.Fail("Booking request was not found.");
        if (request.Status != BookingStatus.Pending) return ServiceResult.Fail("Only pending requests can be approved.");

        if (_blockedDates.Any(b => b.Date == request.EventDate))
        {
            return ServiceResult.Fail("This date is already blocked or approved for another booking.");
        }

        request.Status = BookingStatus.Approved;
        _blockedDates.Add(new BlockedDate
        {
            Id = Guid.NewGuid(),
            Date = request.EventDate,
            Reason = $"Approved: {request.Organization}",
            Source = BlockSource.ApprovedRequest,
            BookingRequestId = request.Id
        });

        _notifications.Publish(
            NotificationKind.RequestApproved,
            $"Approved: {request.Organization}",
            $"{request.EventDate:MMM d, yyyy} is now blocked on the customer calendar.",
            request.Id,
            request.EventDate);
        return ServiceResult.Ok();
    }

    public ServiceResult DeclineRequest(Guid requestId)
    {
        var request = _requests.FirstOrDefault(r => r.Id == requestId);
        if (request is null) return ServiceResult.Fail("Booking request was not found.");
        if (request.Status != BookingStatus.Pending) return ServiceResult.Fail("Only pending requests can be declined.");

        request.Status = BookingStatus.Declined;
        _notifications.Publish(
            NotificationKind.RequestDeclined,
            $"Declined: {request.Organization}",
            $"{request.EventDate:MMM d, yyyy} remains open on the calendar.",
            request.Id,
            request.EventDate);
        return ServiceResult.Ok();
    }

    public ServiceResult BlockDate(DateOnly date, string reason)
    {
        if (date < DateOnly.FromDateTime(DateTime.Today))
        {
            return ServiceResult.Fail("Cannot block a date in the past.");
        }

        if (string.IsNullOrWhiteSpace(reason))
        {
            return ServiceResult.Fail("Please enter a reason for blocking this date.");
        }

        if (_blockedDates.Any(b => b.Date == date))
        {
            return ServiceResult.Fail("This date is already blocked.");
        }

        _blockedDates.Add(new BlockedDate
        {
            Id = Guid.NewGuid(),
            Date = date,
            Reason = reason.Trim(),
            Source = BlockSource.Manual
        });

        _notifications.Publish(
            NotificationKind.DateBlocked,
            $"Date Blocked: {date:MMM d, yyyy}",
            reason.Trim(),
            eventDate: date);
        return ServiceResult.Ok();
    }

    public ServiceResult UnblockManual(Guid blockedDateId)
    {
        var block = _blockedDates.FirstOrDefault(b => b.Id == blockedDateId);
        if (block is null) return ServiceResult.Fail("Blocked date entry was not found.");
        if (block.Source != BlockSource.Manual)
        {
            return ServiceResult.Fail("Only manual blocks can be removed. Cancel the approved booking instead.");
        }

        _blockedDates.Remove(block);
        _notifications.Publish(
            NotificationKind.DateUnblocked,
            $"Date Unblocked: {block.Date:MMM d, yyyy}",
            $"Removed manual block ({block.Reason}).",
            eventDate: block.Date);
        return ServiceResult.Ok();
    }

    public ServiceResult CancelApprovedRequest(Guid requestId)
    {
        var request = _requests.FirstOrDefault(r => r.Id == requestId);
        if (request is null) return ServiceResult.Fail("Booking request was not found.");
        if (request.Status != BookingStatus.Approved) return ServiceResult.Fail("Only approved requests can be cancelled.");

        request.Status = BookingStatus.Declined;
        var block = _blockedDates.FirstOrDefault(b =>
            b.Source == BlockSource.ApprovedRequest && b.BookingRequestId == requestId);
        if (block is not null)
        {
            _blockedDates.Remove(block);
        }

        _notifications.Publish(
            NotificationKind.BookingCancelled,
            $"Cancelled: {request.Organization}",
            $"{request.EventDate:MMM d, yyyy} has been released back to open.",
            request.Id,
            request.EventDate);
        return ServiceResult.Ok();
    }

    public IReadOnlyList<BookingRequest> LookupRequests(string query)
    {
        if (string.IsNullOrWhiteSpace(query)) return [];

        var trimmed = query.Trim();
        var normalizedPhone = NormalizePhone(trimmed);

        return _requests
            .Where(r =>
                string.Equals(r.DisplayReferenceCode, trimmed, StringComparison.OrdinalIgnoreCase) ||
                string.Equals(r.Id.ToString(), trimmed, StringComparison.OrdinalIgnoreCase) ||
                (trimmed.Length >= 4 && r.DisplayReferenceCode.Contains(trimmed, StringComparison.OrdinalIgnoreCase)) ||
                (normalizedPhone.Length >= 7 && NormalizePhone(r.ContactNumber) == normalizedPhone))
            .OrderByDescending(r => r.CreatedAt)
            .ToList();
    }

    public BookingRequest? GetRequestByReference(string referenceCode)
    {
        if (string.IsNullOrWhiteSpace(referenceCode)) return null;
        var trimmed = referenceCode.Trim();

        return _requests.FirstOrDefault(r =>
            string.Equals(r.DisplayReferenceCode, trimmed, StringComparison.OrdinalIgnoreCase) ||
            (Guid.TryParse(trimmed, out var guid) && r.Id == guid));
    }

    public IReadOnlyList<CardDesignOption> GetCardDesigns(bool includeInactive = false) =>
        includeInactive
            ? _cardDesigns.ToList()
            : _cardDesigns.Where(d => d.IsActive).ToList();

    public CardDesignOption? FindCardDesignById(string? id)
    {
        if (string.IsNullOrWhiteSpace(id)) return null;
        return _cardDesigns.FirstOrDefault(d => string.Equals(d.Id, id, StringComparison.OrdinalIgnoreCase))
               ?? CardDesigns.FindById(id);
    }

    public IReadOnlyDictionary<string, int> GetCardDesignUsageCounts()
    {
        var counts = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        foreach (var request in _requests)
        {
            if (string.IsNullOrWhiteSpace(request.CardDesign)) continue;
            counts[request.CardDesign] = counts.TryGetValue(request.CardDesign, out var current)
                ? current + 1
                : 1;
        }
        return counts;
    }

    public CardDesignSaveResult CreateCardDesign(CardDesignOption option)
    {
        if (string.IsNullOrWhiteSpace(option.Name))
        {
            return CardDesignSaveResult.Fail("Please enter a template name.");
        }

        var trimmedName = option.Name.Trim();
        if (_cardDesigns.Any(d => string.Equals(d.Name, trimmedName, StringComparison.OrdinalIgnoreCase)))
        {
            return CardDesignSaveResult.Fail($"A card design named \"{trimmedName}\" already exists.");
        }

        var baseSlug = Slugify(trimmedName);
        var slug = baseSlug;
        var suffix = 2;
        while (_cardDesigns.Any(d => string.Equals(d.Id, slug, StringComparison.OrdinalIgnoreCase)))
        {
            slug = $"{baseSlug}-{suffix++}";
        }

        var created = option with
        {
            Id = slug,
            Name = trimmedName,
            Description = string.IsNullOrWhiteSpace(option.Description) ? null : option.Description.Trim()
        };

        _cardDesigns.Add(created);
        CardCatalogChanged?.Invoke();
        return CardDesignSaveResult.Ok(created);
    }

    public CardDesignSaveResult UpdateCardDesign(CardDesignOption option)
    {
        var index = _cardDesigns.FindIndex(d => string.Equals(d.Id, option.Id, StringComparison.OrdinalIgnoreCase));
        if (index < 0)
        {
            return CardDesignSaveResult.Fail("Card design was not found.");
        }

        if (string.IsNullOrWhiteSpace(option.Name))
        {
            return CardDesignSaveResult.Fail("Please enter a template name.");
        }

        var trimmedName = option.Name.Trim();
        if (_cardDesigns.Any(d =>
                !string.Equals(d.Id, option.Id, StringComparison.OrdinalIgnoreCase) &&
                string.Equals(d.Name, trimmedName, StringComparison.OrdinalIgnoreCase)))
        {
            return CardDesignSaveResult.Fail($"Another card design named \"{trimmedName}\" already exists.");
        }

        var updated = option with
        {
            Name = trimmedName,
            Description = string.IsNullOrWhiteSpace(option.Description) ? null : option.Description.Trim()
        };

        if (!updated.IsActive && !HasOtherActiveNonHolidayDesign(updated.Id))
        {
            return CardDesignSaveResult.Fail("At least one active non-holiday card design must stay enabled for customers.");
        }

        _cardDesigns[index] = updated;
        CardCatalogChanged?.Invoke();
        return CardDesignSaveResult.Ok(updated);
    }

    public ServiceResult ToggleCardDesignActive(string id)
    {
        var index = _cardDesigns.FindIndex(d => string.Equals(d.Id, id, StringComparison.OrdinalIgnoreCase));
        if (index < 0)
        {
            return ServiceResult.Fail("Card design was not found.");
        }

        var existing = _cardDesigns[index];
        if (existing.IsActive && !HasOtherActiveNonHolidayDesign(existing.Id))
        {
            return ServiceResult.Fail("At least one active non-holiday card design must stay enabled for customers.");
        }

        _cardDesigns[index] = existing with { IsActive = !existing.IsActive };
        CardCatalogChanged?.Invoke();
        return ServiceResult.Ok();
    }

    public ServiceResult DeleteCardDesign(string id)
    {
        var existing = _cardDesigns.FirstOrDefault(d => string.Equals(d.Id, id, StringComparison.OrdinalIgnoreCase));
        if (existing is null)
        {
            return ServiceResult.Fail("Card design was not found.");
        }

        if (_requests.Any(r => string.Equals(r.CardDesign, id, StringComparison.OrdinalIgnoreCase)))
        {
            return ServiceResult.Fail("This design is referenced by existing bookings. Deactivate it instead so past bookings keep their card preview.");
        }

        if (existing.IsActive && !HasOtherActiveNonHolidayDesign(existing.Id))
        {
            return ServiceResult.Fail("At least one active non-holiday card design must remain available.");
        }

        _cardDesigns.Remove(existing);
        CardCatalogChanged?.Invoke();
        return ServiceResult.Ok();
    }

    private bool HasOtherActiveNonHolidayDesign(string excludedId) =>
        _cardDesigns.Any(d =>
            !string.Equals(d.Id, excludedId, StringComparison.OrdinalIgnoreCase) &&
            d.IsActive &&
            d.Category != CardDesignCategory.HolidaySpecial);

    private static string NormalizePhone(string raw)
    {
        var sb = new StringBuilder(raw.Length);
        foreach (var ch in raw)
        {
            if (char.IsDigit(ch)) sb.Append(ch);
        }

        var digits = sb.ToString();
        if (digits.StartsWith("639", StringComparison.Ordinal) && digits.Length == 12)
        {
            return "0" + digits[2..];
        }
        return digits;
    }

    private static string Slugify(string name)
    {
        var sb = new StringBuilder();
        var prevDash = false;
        foreach (var ch in name.Trim().ToLowerInvariant())
        {
            if (char.IsAsciiLetterOrDigit(ch))
            {
                sb.Append(ch);
                prevDash = false;
            }
            else if (!prevDash && sb.Length > 0)
            {
                sb.Append('-');
                prevDash = true;
            }
        }

        var result = sb.ToString().Trim('-');
        return string.IsNullOrEmpty(result) ? "custom-card" : result;
    }
}
