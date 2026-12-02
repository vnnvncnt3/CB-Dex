using System.Text.Json;
using Microsoft.JSInterop;
using Supabase.Gotrue;
using Supabase.Gotrue.Interfaces;

namespace Cardbooth.Data;

/// <summary>
/// Keeps the Supabase auth session in the browser's localStorage so a refresh doesn't sign the vendor out.
/// Blazor WASM exposes a synchronous JS runtime, which these synchronous callbacks need.
/// </summary>
public sealed class BrowserSessionPersistence : IGotrueSessionPersistence<Session>
{
    private const string StorageKey = "cbdex.supabase.session";
    private readonly IJSInProcessRuntime _js;

    public BrowserSessionPersistence(IJSInProcessRuntime js) => _js = js;

    public void SaveSession(Session session)
    {
        try { _js.InvokeVoid("localStorage.setItem", StorageKey, JsonSerializer.Serialize(session)); }
        catch { /* losing persistence only means signing in again after a refresh */ }
    }

    public Session? LoadSession()
    {
        try
        {
            var json = _js.Invoke<string?>("localStorage.getItem", StorageKey);
            return string.IsNullOrWhiteSpace(json) ? null : JsonSerializer.Deserialize<Session>(json);
        }
        catch { return null; }
    }

    public void DestroySession()
    {
        try { _js.InvokeVoid("localStorage.removeItem", StorageKey); }
        catch { /* nothing to clean up */ }
    }
}