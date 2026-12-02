using System.Text.Json;
using Supabase.Postgrest.Exceptions;

namespace Cardbooth.Data;

internal static class DbErrors
{
    public const string Generic = "Something went wrong. Please try again.";
    public const string Network = "Couldn't reach the server. Check your connection and try again.";

    /// <summary>Logs the real error to the browser console and returns a safe message for the UI.</summary>
    public static string Handle(string operation, Exception ex)
    {
        Console.WriteLine($"[db] {operation} failed: {ex}");
        return ToUserMessage(ex);
    }

    public static string ToUserMessage(Exception ex) => ex switch
    {
        PostgrestException pe => FromPostgrest(pe),
        HttpRequestException or TaskCanceledException or TimeoutException => Network,
        _ => Generic
    };

    // Only messages raised by our own SQL functions (error code P0001) are shown to users.
    private static string FromPostgrest(PostgrestException pe)
    {
        if (string.IsNullOrWhiteSpace(pe.Content)) return Generic;
        try
        {
            using var doc = JsonDocument.Parse(pe.Content);
            var root = doc.RootElement;
            if (root.ValueKind == JsonValueKind.Object
                && root.TryGetProperty("code", out var code) && code.GetString() == "P0001"
                && root.TryGetProperty("message", out var message))
            {
                return message.GetString() ?? Generic;
            }
        }
        catch (JsonException) { /* not JSON, fall through */ }
        return Generic;
    }

    public static bool HasCode(Exception ex, string code)
{
    if (ex is not PostgrestException { Content: { Length: > 0 } content }) return false;
    try
    {
        using var doc = JsonDocument.Parse(content);
        return doc.RootElement.ValueKind == JsonValueKind.Object
            && doc.RootElement.TryGetProperty("code", out var c)
            && c.GetString() == code;
    }
    catch (JsonException) { return false; }
}
}