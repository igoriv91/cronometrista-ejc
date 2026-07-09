using System.Windows;
using WinForms = System.Windows.Forms;

namespace CronometristaEjc.Services;

/// <summary>
/// Posiciona a TimerWindow no 2º monitor; se não houver, cai no principal.
/// </summary>
public static class MonitorService
{
    public static void PosicionarNoSegundoMonitor(Window window)
    {
        var screens = WinForms.Screen.AllScreens;
        // 2º monitor = primeiro não-primário; fallback = principal.
        var alvo = screens.FirstOrDefault(s => !s.Primary) ?? WinForms.Screen.PrimaryScreen;
        if (alvo == null) return;

        var area = alvo.Bounds;
        window.WindowStartupLocation = WindowStartupLocation.Manual;
        window.WindowStyle = WindowStyle.None;
        window.ResizeMode = ResizeMode.NoResize;
        window.Left = area.Left;
        window.Top = area.Top;
        window.Width = area.Width;
        window.Height = area.Height;
        window.WindowState = WindowState.Maximized;
    }
}
