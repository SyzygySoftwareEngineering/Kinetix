using System.Windows;
using Kinetix.Core.Interfaces;
using Kinetix.Core.Models;

namespace Kinetix.App.Features.Dock;

public sealed class FloatingDockService : IFloatingDockAdapter
{
    private FloatingDockWindow? dockWindow;
    private bool hidNativeTaskbar;

    public FloatingDockService()
    {
        AppDomain.CurrentDomain.ProcessExit += (_, _) => RestoreTaskbarSafe();
    }

    public void Apply(FloatingDockOptions options)
    {
        var disp = Application.Current?.Dispatcher;
        if (disp is null)
            return;

        disp.Invoke(() =>
        {
            if (options.HideNativeTaskbar && !hidNativeTaskbar)
            {
                Win32DockHelper.SetNativeTaskbarVisible(false);
                hidNativeTaskbar = true;
            }
            else if (!options.HideNativeTaskbar && hidNativeTaskbar)
            {
                Win32DockHelper.SetNativeTaskbarVisible(true);
                hidNativeTaskbar = false;
            }

            if (dockWindow is null)
            {
                dockWindow = new FloatingDockWindow();
                dockWindow.Closed += (_, _) =>
                {
                    dockWindow = null;
                    RestoreTaskbarSafe();
                };
                dockWindow.Show();
            }

            dockWindow.ApplyOptions(options);
        });
    }

    public void Stop()
    {
        RestoreTaskbarSafe();

        var disp = Application.Current?.Dispatcher;
        if (disp is null || dockWindow is null)
            return;

        if (disp.HasShutdownStarted || disp.HasShutdownFinished)
            return;

        disp.Invoke(() =>
        {
            if (dockWindow is not null)
            {
                var w = dockWindow;
                dockWindow = null;
                w.StopDock();
            }
        });
    }

    private void RestoreTaskbarSafe()
    {
        if (!hidNativeTaskbar)
            return;

        Win32DockHelper.SetNativeTaskbarVisible(true);
        hidNativeTaskbar = false;
    }
}
