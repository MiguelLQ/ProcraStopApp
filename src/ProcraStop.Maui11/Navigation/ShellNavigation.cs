using System.Diagnostics;

namespace ProcraStop.Maui11.Navigation;

/// <summary>
/// Compuerta de navegación Shell (patrón probado en la app .NET 10):
/// serializa navegaciones con una lease global y DESCARTA peticiones
/// concurrentes (doble toque) en vez de encolarlas. La lease puede
/// recuperarse tras una pausa de Android sin liberar una navegación nueva.
/// Skill procra-uiux → shell-navigation.md §3.
/// </summary>
public static class ShellNavigation
{
    private static readonly TimeSpan StaleNavigationThreshold = TimeSpan.FromSeconds(8);
    private static long _nextLease;
    private static long _activeLease;
    private static long _navigationStartedAt;

    /// <summary>
    /// Navega a la ruta indicada. Devuelve false si la petición fue
    /// descartada (navegación en curso) o si Shell no está disponible.
    /// </summary>
    public static async Task<bool> GoToAsync(string route, bool animate = true)
    {
        var lease = TryAcquireLease();
        if (lease == 0)
        {
            Trace.WriteLine($"[PS-NAV] omitido (navegación en curso): {route}");
            return false;
        }

        try
        {
            var shell = Shell.Current;
            if (shell is null)
                return false;

            await shell.GoToAsync(route, animate);
            Trace.WriteLine($"[PS-NAV] ok: {route}");
            return true;
        }
        catch (Exception exception)
        {
            Trace.WriteLine($"[PS-NAV] error {route}: {exception}");
            return false;
        }
        finally
        {
            Interlocked.CompareExchange(ref _activeLease, 0, lease);
        }
    }

    public static void RecoverAfterResume()
    {
        Interlocked.Exchange(ref _activeLease, 0);
        Interlocked.Exchange(ref _navigationStartedAt, 0);
        Trace.WriteLine("[PS-NAV] compuerta recuperada tras reanudar");
    }

    private static long TryAcquireLease()
    {
        var lease = Interlocked.Increment(ref _nextLease);
        if (Interlocked.CompareExchange(ref _activeLease, lease, 0) == 0)
        {
            Interlocked.Exchange(ref _navigationStartedAt, Environment.TickCount64);
            return lease;
        }

        var startedAt = Interlocked.Read(ref _navigationStartedAt);
        var elapsed = Environment.TickCount64 - startedAt;
        if (startedAt <= 0 || elapsed < StaleNavigationThreshold.TotalMilliseconds)
            return 0;

        var staleLease = Interlocked.Read(ref _activeLease);
        if (Interlocked.CompareExchange(ref _activeLease, 0, staleLease) != staleLease)
            return 0;

        lease = Interlocked.Increment(ref _nextLease);
        if (Interlocked.CompareExchange(ref _activeLease, lease, 0) != 0)
            return 0;

        Interlocked.Exchange(ref _navigationStartedAt, Environment.TickCount64);
        Trace.WriteLine("[PS-NAV] compuerta obsoleta recuperada");
        return lease;
    }

    /// <summary>
    /// Retrocede solo si existe una página apilada o un modal (nunca
    /// desapila a ciegas).
    /// </summary>
    public static async Task<bool> GoBackAsync()
    {
        var shell = Shell.Current;
        if (shell is null)
            return false;

        var navigation = shell.Navigation;
        if (navigation.NavigationStack.Count > 1 || navigation.ModalStack.Count > 0)
            return await GoToAsync("..");

        return false;
    }
}
