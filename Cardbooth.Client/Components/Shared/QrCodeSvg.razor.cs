using Cardbooth.Client.Services;
using Microsoft.AspNetCore.Components;

namespace Cardbooth.Client.Components.Shared;

public partial class QrCodeSvg
{
    private const int QuietZone = 2;

    private string? _lastValue;
    private bool[,] _matrix = new bool[21, 21];

    [Parameter, EditorRequired] public string Value { get; set; } = string.Empty;
    [Parameter] public string CssClass { get; set; } = "h-36 w-36 rounded-lg border border-neutral-200 bg-white p-1";
    [Parameter] public string AriaLabel { get; set; } = "Booking QR ticket code";

    private bool[,] Matrix => _matrix;
    private int MatrixSize => _matrix.GetLength(0);
    private int TotalModules => MatrixSize + (QuietZone * 2);

    protected override void OnParametersSet()
    {
        if (!string.Equals(_lastValue, Value, StringComparison.Ordinal))
        {
            _lastValue = Value;
            _matrix = QrCodeGenerator.Encode(Value);
        }
    }
}
