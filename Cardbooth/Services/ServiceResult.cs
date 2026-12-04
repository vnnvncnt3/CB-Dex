using Cardbooth.Models;

namespace Cardbooth.Services;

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

public sealed record CardDesignSaveResult(bool Succeeded, CardDesignOption? Design = null, string? ErrorMessage = null)
{
    public static CardDesignSaveResult Ok(CardDesignOption design) => new(true, design);
    public static CardDesignSaveResult Fail(string message) => new(false, null, message);
}

public sealed record CardCategorySaveResult(bool Succeeded, CardCategoryOption? Category = null, string? ErrorMessage = null)
{
    public static CardCategorySaveResult Ok(CardCategoryOption category) => new(true, category);
    public static CardCategorySaveResult Fail(string message) => new(false, null, message);
}
