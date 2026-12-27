using System.Threading;
using System.Windows;
using Forms = System.Windows.Forms;

namespace Skerry;

public partial class App : Application
{
    private Mutex? _single;
    private Forms.NotifyIcon? _tray;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        _single = new Mutex(true, "Skerry.SingleInstance", out bool first);
        if (!first) { Shutdown(); return; }   // already running

        var island = new IslandWindow();
        var menu = new Forms.ContextMenuStrip();
        menu.Items.Add("Show / hide", null, (_, _) => island.ToggleHidden());
        menu.Items.Add("Reset position", null, (_, _) => island.ResetPosition());
        menu.Items.Add("Quit", null, (_, _) => Shutdown());
        _tray = new Forms.NotifyIcon
        {
            Icon = System.Drawing.SystemIcons.Application,
            Text = "Skerry",
            ContextMenuStrip = menu,
            Visible = true
        };
        island.Show();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _tray?.Dispose();   // removes the tray icon straight away
        base.OnExit(e);
    }
}
