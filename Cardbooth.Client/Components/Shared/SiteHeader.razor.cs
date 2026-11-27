using Microsoft.AspNetCore.Components;

namespace Cardbooth.Client.Components.Shared;

public partial class SiteHeader
{
    [Parameter] public bool ShowCustomerSections { get; set; } = true;
}
