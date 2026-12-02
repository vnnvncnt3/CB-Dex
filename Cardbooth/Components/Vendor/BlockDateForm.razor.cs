using System.Globalization;
using Cardbooth.Models;
using Cardbooth.Services;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;

namespace Cardbooth.Components.Vendor;

public partial class BlockDateForm
{
    private const int PageSize = 10;
    private static readonly string[] DayNames = ["Sun", "Mon", "Tue", "Wed", "Thu", "Fri", "Sat"];
    private static readonly BlockSource?[] FilterOptions = [null, BlockSource.Manual, BlockSource.ApprovedRequest];

    private enum CalendarDayState { Open, Selected, Blocked, Past }

    private BlockDateFormModel _form = new();
    private EditContext _editContext = default!;
    private DateOnly _today;
    private DateOnly _firstMonth;
    private DateOnly _visibleMonth;
    private string? _error;
    private string? _success;
    private bool _submitting;
    private BlockSource? _sourceFilter;
    private string _searchQuery = string.Empty;
    private int _currentPage = 1;
    private DateOnly? _lastFocusedDate;

    [Inject] private IBlockService BlockService { get; set; } = default!;

    [Parameter] public IReadOnlyList<BlockedDate> BlockedDates { get; set; } = [];
    [Parameter] public DateOnly? FocusedDate { get; set; }
    [Parameter] public EventCallback OnDateBlocked { get; set; }

    private bool IsFocusedDateMissing =>
        FocusedDate is { } target && !BlockedDates.Any(b => b.Date == target);

    private IReadOnlyList<BlockedDate> FilteredBlocks
    {
        get
        {
            IEnumerable<BlockedDate> query = BlockedDates;

            if (_sourceFilter is { } source)
            {
                query = query.Where(b => b.Source == source);
            }

            if (!string.IsNullOrWhiteSpace(_searchQuery))
            {
                var term = _searchQuery.Trim();
                query = query.Where(b =>
                    b.Reason.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                    b.Date.ToString("MMM d, yyyy", CultureInfo.InvariantCulture).Contains(term, StringComparison.OrdinalIgnoreCase) ||
                    b.Date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture).Contains(term, StringComparison.OrdinalIgnoreCase));
            }

            return query.ToList();
        }
    }

    private int TotalPages => Math.Max(1, (int)Math.Ceiling(FilteredBlocks.Count / (double)PageSize));

    private IReadOnlyList<BlockedDate> PagedBlocks =>
        FilteredBlocks
            .Skip((Math.Clamp(_currentPage, 1, TotalPages) - 1) * PageSize)
            .Take(PageSize)
            .ToList();

    private int LeadingBlanks => (int)_visibleMonth.DayOfWeek;
    private int DaysInMonth => DateTime.DaysInMonth(_visibleMonth.Year, _visibleMonth.Month);
    private bool CanGoPrevious => _visibleMonth > _firstMonth;

    protected override void OnInitialized()
    {
        _today = DateOnly.FromDateTime(DateTime.Today);
        _firstMonth = new DateOnly(_today.Year, _today.Month, 1);
        _visibleMonth = _firstMonth;
        ResetForm();
    }

    protected override void OnParametersSet()
    {
        if (FocusedDate != _lastFocusedDate)
        {
            _lastFocusedDate = FocusedDate;
            if (FocusedDate is { } targetDate)
            {
                var targetMonth = new DateOnly(targetDate.Year, targetDate.Month, 1);
                if (targetMonth >= _firstMonth)
                {
                    _visibleMonth = targetMonth;
                }
                _sourceFilter = null;
                _searchQuery = string.Empty;
                var index = -1;
                for (var i = 0; i < FilteredBlocks.Count; i++)
                {
                    if (FilteredBlocks[i].Date == targetDate)
                    {
                        index = i;
                        break;
                    }
                }
                _currentPage = index >= 0 ? (index / PageSize) + 1 : 1;
            }
        }

        if (_currentPage > TotalPages)
        {
            _currentPage = TotalPages;
        }
    }

    private static string BlockItemClass(bool isFocused) => isFocused
        ? "flex flex-wrap items-center justify-between gap-2 rounded-lg bg-type-lightning-soft/55 px-2.5 py-2.5 text-sm ring-2 ring-inset ring-accent"
        : "flex flex-wrap items-center justify-between gap-2 py-2.5 text-sm";

    private void ResetForm()
    {
        _form = new BlockDateFormModel();
        _editContext = new EditContext(_form);
    }

    private void SetSourceFilter(BlockSource? source)
    {
        _sourceFilter = source;
        _currentPage = 1;
    }

    private void OnSearchChanged(ChangeEventArgs args)
    {
        _searchQuery = args.Value?.ToString() ?? string.Empty;
        _currentPage = 1;
    }

    private void PreviousPage()
    {
        if (_currentPage > 1) _currentPage--;
    }

    private void NextPage()
    {
        if (_currentPage < TotalPages) _currentPage++;
    }

    private string FilterButtonClass(BlockSource? option) => option == _sourceFilter
        ? "rounded-full bg-neutral-950 px-2.5 py-1 text-xs font-bold text-white"
        : "rounded-full border border-neutral-300 bg-neutral-50 px-2.5 py-1 text-xs font-semibold text-neutral-700 transition-colors hover:bg-neutral-100";

    private static string FilterLabel(BlockSource? source) => source switch
    {
        BlockSource.Manual => "Manual",
        BlockSource.ApprovedRequest => "Bookings",
        _ => "All"
    };

    private void PreviousMonth()
    {
        if (CanGoPrevious) _visibleMonth = _visibleMonth.AddMonths(-1);
    }

    private void NextMonth() => _visibleMonth = _visibleMonth.AddMonths(1);

    private void SelectCalendarDate(DateOnly date)
    {
        _form.Date = date;
        _error = null;
        _success = null;
        _editContext.NotifyFieldChanged(FieldIdentifier.Create(() => _form.Date));
    }

    private CalendarDayState GetDayState(DateOnly date)
    {
        if (date < _today) return CalendarDayState.Past;
        if (BlockedDates.Any(b => b.Date == date)) return CalendarDayState.Blocked;
        return date == _form.Date ? CalendarDayState.Selected : CalendarDayState.Open;
    }

    // Complete Tailwind class strings so Tailwind 3.4.17 scans every calendar day state.
    private static string GetDayClass(CalendarDayState state) => state switch
    {
        CalendarDayState.Selected => "bg-accent font-bold text-neutral-950 ring-2 ring-neutral-950",
        CalendarDayState.Open => "border border-neutral-200 bg-white text-neutral-950 hover:bg-type-lightning-soft",
        CalendarDayState.Blocked => "cursor-not-allowed bg-neutral-200 text-neutral-400 line-through",
        _ => "cursor-not-allowed text-neutral-300"
    };

    private string? GetDayTooltip(DateOnly date, CalendarDayState state) => state switch
    {
        CalendarDayState.Blocked => BlockedDates.FirstOrDefault(b => b.Date == date)?.Reason ?? "Already blocked",
        _ => null
    };

    private static string GetDayAriaLabel(DateOnly date, CalendarDayState state)
    {
        var text = date.ToString("MMMM d, yyyy", CultureInfo.InvariantCulture);
        return state switch
        {
            CalendarDayState.Selected => $"{text}, selected",
            CalendarDayState.Open => $"{text}, open to block",
            CalendarDayState.Blocked => $"{text}, already blocked",
            _ => $"{text}, past date"
        };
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
