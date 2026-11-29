using Cardbooth.Client.Models;

namespace Cardbooth.Client.Services;

public interface IBookingService
{
    Task<BookingSubmitResult> SubmitAsync(BookingRequest request);
    Task<IReadOnlyList<BookingRequest>> GetAllAsync();
    Task<IReadOnlyList<BookingRequest>> LookupAsync(string query);
    Task<BookingRequest?> GetByReferenceAsync(string referenceCode);
    Task<ServiceResult> ApproveAsync(Guid requestId);
    Task<ServiceResult> DeclineAsync(Guid requestId);
    Task<ServiceResult> CancelApprovedAsync(Guid requestId);
}
