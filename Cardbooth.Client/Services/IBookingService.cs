using Cardbooth.Client.Models;

namespace Cardbooth.Client.Services;

public interface IBookingService
{
    Task<BookingSubmitResult> SubmitAsync(BookingRequest request);
    Task<IReadOnlyList<BookingRequest>> GetAllAsync();
    Task<ServiceResult> ApproveAsync(Guid requestId);
    Task<ServiceResult> DeclineAsync(Guid requestId);
    Task<ServiceResult> CancelApprovedAsync(Guid requestId);
}
