using System.Diagnostics;

namespace ProcraStop.Maui11.Services;

public static class SafeUi
{
    public static async Task RunAsync(Func<Task> action, string context)
    {
        try { await action(); }
        catch (Exception exception) { Trace.WriteLine($"[PS-UI] {context}: {exception}"); }
    }
}
