using Cardbooth.Client.Models;

namespace Cardbooth.Client.Services;

public sealed record ServiceResult(bool Succeeded, string? ErrorMessage = null)
{
    public static ServiceResult Ok() => new(true);
    public static ServiceResult Fail(string message) => new(false, message);
}

public sealed record BookingSubmitResult(bool Succeeded, BookingRequest? CreatedRequest = null, string? ErrorMessage = null)
{
    public static BookingSubmitResult Ok(BookingRequest request) => new(true, request);
    public static BookingSubmitResult Fail(string message) => new(false, null, message);
}
