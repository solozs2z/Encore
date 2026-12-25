using System.IO;
using System.Windows;
using System.Windows.Threading;
using Encore.Core;
using Encore.Services;
using Forms = System.Windows.Forms;

namespace Encore;

public partial class App
{
    private const int LoggedErrors = 20;

    private Mutex? _single;
    private EventWaitHandle? _wake;
    private Runtime? _runtime;
    private Forms.NotifyIcon? _tray;
    private int _errors;

    protected override void OnStartup(StartupEventArgs args)
    {
        base.OnStartup(args);
        if (args.Args is [SystemOrders.Command, .. var orders])
        {
            Shutdown(SystemOrders.RunAll(orders));
            return;
        }
        DispatcherUnhandledException += OnError;
        _wake = new EventWaitHandle(false, EventResetMode.AutoReset, @"Local\Encore.Wake");
        _single = new Mutex(true, @"Local\Encore.Single", out var first);
        var quiet = args.Args.Contains(Autostart.Quiet);
        if (!first)
        {
            if (!quiet)
                _wake.Set();
            Shutdown();
            return;
        }

        _runtime = Runtime.Start(Dispatcher, quiet);
        Autostart.Follow(new RegistryArea(), Environment.ProcessPath!);
        ThreadPool.RegisterWaitForSingleObject(_wake, (_, _) => Dispatcher.BeginInvoke(() => _runtime.OpenMenu()), null, Timeout.Infinite, false);
        CreateTray();
        _runtime.FrameTest.Finished += result => _tray!.ShowBalloonTip(5000, $"{result.Average:0} FPS on average", $"{result.Low:0} FPS in the slowest moments", Forms.ToolTipIcon.None);
    }

    protected override void OnExit(ExitEventArgs args)
    {
        _tray?.Dispose();
        _runtime?.Stop();
        _single?.Dispose();
        base.OnExit(args);
    }

    private void OnError(object sender, DispatcherUnhandledExceptionEventArgs args)
    {
        if (_runtime is null)
            return;
        args.Handled = true;
        if (++_errors > LoggedErrors)
            return;
        try
        {
            File.AppendAllText(Path.Combine(SettingsStore.Folder, "errors.log"), $"{DateTime.Now:s} {args.Exception}{Environment.NewLine}");
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
        }
    }

    private void CreateTray()
    {
        using var icon = GetResourceStream(new Uri("Assets/encore.ico", UriKind.Relative)).Stream;
        var menu = new Forms.ContextMenuStrip();
        menu.Items.Add("Open Encore", null, (_, _) => _runtime!.OpenMenu());
        menu.Items.Add("Quit", null, (_, _) => Shutdown());
        _tray = new Forms.NotifyIcon
        {
            Icon = new System.Drawing.Icon(icon),
            Text = "Encore",
            ContextMenuStrip = menu,
            Visible = true
        };
        _tray.MouseClick += (_, click) =>
        {
            if (click.Button == Forms.MouseButtons.Left)
                _runtime!.OpenMenu();
        };
    }
}
