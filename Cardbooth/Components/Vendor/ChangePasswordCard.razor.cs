using Cardbooth.Models;
using Cardbooth.Services;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;

namespace Cardbooth.Components.Vendor;

public partial class ChangePasswordCard
{
    private ChangePasswordFormModel _form = new();
    private EditContext _editContext = default!;
    private bool _saving;
    private string? _error;
    private string? _success;

    [Inject] private IAuthService AuthService { get; set; } = default!;

    protected override void OnInitialized()
    {
        _editContext = new EditContext(_form);
    }

    private async Task HandleSubmitAsync()
    {
        if (_saving) return;

        _saving = true;
        _error = null;
        _success = null;

        try
        {
            var result = await AuthService.ChangePasswordAsync(_form.CurrentPassword, _form.NewPassword);
            if (!result.Succeeded)
            {
                _error = result.ErrorMessage ?? "Could not update password.";
                return;
            }

            _form = new ChangePasswordFormModel();
            _editContext = new EditContext(_form);
            _success = "Admin password updated successfully.";
        }
        finally
        {
            _saving = false;
        }
    }
}
