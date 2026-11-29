using Cardbooth.Client.Models;

namespace Cardbooth.Client.Services;

// TODO: Replace FakeBookingService with the Supabase implementation during database integration.
public class FakeBookingService : IBookingService
{
    private readonly FakeCardboothStore _store;

    public FakeBookingService(FakeCardboothStore store)
    {
        _store = store;
    }

    public Task<BookingSubmitResult> SubmitAsync(BookingRequest request) =>
        Task.FromResult(_store.SubmitRequest(request));

    public Task<IReadOnlyList<BookingRequest>> GetAllAsync() =>
        Task.FromResult(_store.GetAllRequests());

    public Task<IReadOnlyList<BookingRequest>> LookupAsync(string query) =>
        Task.FromResult(_store.LookupRequests(query));

    public Task<BookingRequest?> GetByReferenceAsync(string referenceCode) =>
        Task.FromResult(_store.GetRequestByReference(referenceCode));

    public Task<ServiceResult> ApproveAsync(Guid requestId) =>
        Task.FromResult(_store.ApproveRequest(requestId));

    public Task<ServiceResult> DeclineAsync(Guid requestId) =>
        Task.FromResult(_store.DeclineRequest(requestId));

    public Task<ServiceResult> CancelApprovedAsync(Guid requestId) =>
        Task.FromResult(_store.CancelApprovedRequest(requestId));
}
