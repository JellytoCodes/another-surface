namespace AnotherSurface.Windows;

public static class DesktopOverlayOrder
{
    public static nint FindIconHost()
    {
        var progman = NativeMethods.FindWindowW("Progman", null);
        if (progman != 0 && NativeMethods.FindWindowExW(progman, 0, "SHELLDLL_DefView", null) != 0)
            return progman;
        nint worker = 0;
        while ((worker = NativeMethods.FindWindowExW(0, worker, "WorkerW", null)) != 0)
            if (NativeMethods.FindWindowExW(worker, 0, "SHELLDLL_DefView", null) != 0)
                return worker;
        return 0;
    }

    public static bool CoveredByForeground(nint window, nint iconHost)
    {
        var foreground = NativeMethods.GetForegroundWindow();
        if (foreground == 0 || foreground == window || foreground == iconHost ||
            foreground == NativeMethods.FindWindowW("Progman", null)) return false;
        return NativeMethods.GetWindowRect(foreground, out var front) &&
            NativeMethods.GetWindowRect(window, out var target) &&
            front.Left <= target.Left && front.Top <= target.Top &&
            front.Right >= target.Right && front.Bottom >= target.Bottom;
    }

    public static void PlaceAboveIcons(nint window, nint iconHost)
    {
        if (window == 0 || iconHost == 0 || !NativeMethods.IsWindow(iconHost)) return;
        var previous = NativeMethods.GetWindow(iconHost, NativeMethods.GwHwndPrevious);
        if (previous == window) return;
        NativeMethods.SetWindowPos(window, previous, 0, 0, 0, 0,
            NativeMethods.SwpNoActivate | NativeMethods.SwpNoMove | NativeMethods.SwpNoSize);
    }
}
