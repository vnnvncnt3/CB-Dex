using System.Globalization;
using Cardbooth.Client.Models;
using Cardbooth.Client.Services;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;

namespace Cardbooth.Client.Components.Vendor;

public partial class BlockDateForm
{
    private BlockDateFormModel _form = new();
    private EditContext _editContext = default!;
    private string? _error;
    private string? _success;
    private bool _submitting;

    [Inject] private IBlockService BlockService { get; set; } = default!;

    [Parameter] public IReadOnlyList<BlockedDate> BlockedDates { get; set; } = [];
    [Parameter] public EventCallback OnDateBlocked { get; set; }

    private string MinDateValue =>
        DateOnly.FromDateTime(DateTime.Today).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

    private string DateValue =>
        _form.Date is { } date
            ? date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)
            : string.Empty;

    private string DateInputClass =>
        _editContext.GetValidationMessages(new FieldIdentifier(_form, nameof(BlockDateFormModel.Date))).Any()
            ? "field-input invalid"
            : "field-input";

    protected override void OnInitialized()
    {
        ResetForm();
    }

    private void ResetForm()
    {
        _form = new BlockDateFormModel();
        _editContext = new EditContext(_form);
    }

    private void OnDateChanged(ChangeEventArgs args)
    {
        var raw = args.Value?.ToString();
        _form.Date = DateOnly.TryParseExact(raw, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsed)
            ? parsed
            : null;
        _error = null;
        _success = null;
        _editContext.NotifyFieldChanged(FieldIdentifier.Create(() => _form.Date));
    }

    private async Task HandleValidSubmitAsync()
    {
        if (_submitting || _form.Date is not { } date) return;

        _submitting = true;
        _error = null;
        _success = null;

        try
        {
            var result = await BlockService.BlockAsync(date, _form.Reason);
            if (!result.Succeeded)
            {
                _error = result.ErrorMessage ?? "Could not block date.";
                return;
            }

            _success = $"Blocked {date.ToString("MMMM d, yyyy", CultureInfo.InvariantCulture)}.";
            ResetForm();
            await OnDateBlocked.InvokeAsync();
        }
        finally
        {
            _submitting = false;
        }
    }

    private async Task UnblockAsync(Guid blockedDateId)
    {
        _error = null;
        _success = null;

        var result = await BlockService.UnblockManualAsync(blockedDateId);
        if (!result.Succeeded)
        {
            _error = result.ErrorMessage ?? "Could not unblock date.";
            return;
        }

        _success = "Date unblocked.";
        await OnDateBlocked.InvokeAsync();
    }

    private static string SourceBadgeClass(BlockSource source) => source switch
    {
        BlockSource.ApprovedRequest => "inline-flex items-center rounded-full border border-type-water bg-type-water-soft px-2.5 py-0.5 text-xs font-bold text-neutral-950",
        _ => "inline-flex items-center rounded-full border border-neutral-400 bg-neutral-100 px-2.5 py-0.5 text-xs font-bold text-neutral-800"
    };

    private static string SourceLabel(BlockSource source) => source switch
    {
        BlockSource.ApprovedRequest => "Approved Booking",
        _ => "Manual Block"
    };
}
