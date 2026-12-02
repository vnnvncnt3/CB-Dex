using System.Globalization;
using Cardbooth.Data;
using Cardbooth.Data.Rows;
using Cardbooth.Models;
using static Supabase.Postgrest.Constants;

namespace Cardbooth.Services;

public class SupabaseBookingService : IBookingService
{
    private readonly Supabase.Client _db;

    public SupabaseBookingService(Supabase.Client db) => _db = db;

    public async Task<BookingSubmitResult> SubmitAsync(BookingRequest request)
    {
        try
        {
            var result = await _db.Rpc<SubmitResultDto>("submit_booking_request",
                new Dictionary<string, object?>
                {
                    ["p_name"] = request.Name,
                    ["p_organization"] = request.Organization,
                    ["p_contact_number"] = request.ContactNumber,
                    ["p_event_date"] = request.EventDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                    ["p_start_time"] = request.StartTime.ToString("HH:mm:ss", CultureInfo.InvariantCulture),
                    ["p_end_time"] = request.EndTime.ToString("HH:mm:ss", CultureInfo.InvariantCulture),
                    ["p_venue"] = request.Venue,
                    ["p_card_design_id"] = request.CardDesign,
                    ["p_notes"] = request.Notes
                });

            if (result is null) return BookingSubmitResult.Fail(DbErrors.Generic);

            // The server owns id, reference code, status and timestamps; the client's guesses are ignored.
            var created = new BookingRequest
            {
                Id = result.Id,
                ReferenceCode = result.ReferenceCode,
                Name = request.Name,
                Organization = request.Organization,
                ContactNumber = request.ContactNumber,
                EventDate = request.EventDate,
                StartTime = request.StartTime,
                EndTime = request.EndTime,
                Venue = request.Venue,
                CardDesign = request.CardDesign,
                Notes = request.Notes,
                Status = BookingStatus.Pending,
                CreatedAt = RowMapper.ParseTimestamp(result.CreatedAt)
            };
            return BookingSubmitResult.Ok(created);
        }
        catch (Exception ex)
        {
            return BookingSubmitResult.Fail(DbErrors.Handle("submit_booking_request", ex));
        }
    }

    // Vendor only: Row Level Security returns nothing (or errors) for visitors.
    public async Task<IReadOnlyList<BookingRequest>> GetAllAsync()
    {
        try
        {
            var response = await _db.From<BookingRequestRow>()
                .Order("created_at", Ordering.Descending)
                .Get();
            return response.Models.Select(RowMapper.ToModel).ToList();
        }
        catch (Exception ex)
        {
            DbErrors.Handle("load booking_requests", ex);
            return [];
        }
    }

    // Exact reference code only; phone and partial-code search are intentionally gone.
    public async Task<IReadOnlyList<BookingRequest>> LookupAsync(string query)
    {
        var match = await GetByReferenceAsync(query);
        return match is null ? [] : [match];
    }

    public async Task<BookingRequest?> GetByReferenceAsync(string referenceCode)
    {
        var code = referenceCode?.Trim().ToUpperInvariant();
        if (string.IsNullOrEmpty(code)) return null;

        try
        {
            var rows = await _db.Rpc<List<LookupRowDto>>("lookup_booking",
                new Dictionary<string, object> { ["p_code"] = code });
            var row = rows?.FirstOrDefault();
            return row is null ? null : RowMapper.ToModel(row);
        }
        catch (Exception ex)
        {
            DbErrors.Handle("lookup_booking", ex);
            return null;
        }
    }

    public Task<ServiceResult> ApproveAsync(Guid requestId) => CallAsync("approve_booking_request", requestId);
    public Task<ServiceResult> DeclineAsync(Guid requestId) => CallAsync("decline_booking_request", requestId);
    public Task<ServiceResult> CancelApprovedAsync(Guid requestId) => CallAsync("cancel_approved_booking", requestId);

    private async Task<ServiceResult> CallAsync(string function, Guid requestId)
    {
        try
        {
            await _db.Rpc(function, new Dictionary<string, object> { ["p_id"] = requestId });
            return ServiceResult.Ok();
        }
        catch (Exception ex)
        {
            return ServiceResult.Fail(DbErrors.Handle(function, ex));
        }
    }
}