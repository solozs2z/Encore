using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using Encore.Controls;
using Encore.Core;
using Encore.Menu;
using Encore.Native;
using Encore.Theming;

namespace Encore;

public partial class HomeWindow
{
    private const double WideAsStarted = 1260;
    private const double HighAsStarted = 810;
    private const double Narrowest = 1040;
    private const double Lowest = 690;
    private const double SizingBorder = 7;
    private const uint DarkFrame = 20;
    private const uint Corners = 33;
    private const uint FrameColor = 34;

    private readonly Runtime _runtime;
    private readonly ScaleTransform _zoom = new();
    private bool _open;

    public HomeWindow(Runtime runtime)
    {
        _runtime = runtime;
        InitializeComponent();
        Menu.LayoutTransform = _zoom;
        runtime.Theme.Attach(this);
        runtime.Theme.Changed += Dress;
        runtime.Settings.Look.PropertyChanged += (_, args) =>
        {
            if (args.PropertyName == nameof(LookOptions.MenuScale))
                Fit();
            Dress();
        };
        SourceInitialized += (_, _) => Dress();
        StateChanged += (_, _) => Room.Margin = new Thickness(WindowState == WindowState.Maximized ? SizingBorder : 0);
        Activated += (_, _) => Breathe();
        Deactivated += (_, _) => Breathe();
        IsVisibleChanged += (_, _) => Breathe();
        Closing += (_, args) =>
        {
            if (Dispatcher.HasShutdownStarted)
                return;
            args.Cancel = true;
            Dismiss();
        };
        Fit();
    }

    public void Open()
    {
        if (WindowState == WindowState.Minimized)
            WindowState = WindowState.Normal;
        if (!_open)
        {
            _open = true;
            Show();
            UpdateLayout();
            Menu.Open();
        }
        Activate();
    }

    public void Dismiss()
    {
        if (!_open)
            return;
        _open = false;
        _runtime.Store.QueueSave();
        Hide();
    }

    private void Breathe()
    {
        if (IsActive && IsVisible)
            Ambience.Start();
        else
            Ambience.Pause();
    }

    private void Dress()
    {
        var theme = _runtime.Theme.Current;
        var amount = _runtime.Settings.Look.Ambience;
        Ambience.Configure(theme.Ambience, amount * 0.6);
        if (IsActive)
            Ambience.Start();
        ShowSnow(theme.Snowy && amount > 0);
        var handle = new WindowInteropHelper(this).Handle;
        if (handle == IntPtr.Zero)
            return;
        var dark = theme.Base.R < 128 ? 1u : 0;
        var round = 2u;
        var color = (uint)(theme.Line.R | theme.Line.G << 8 | theme.Line.B << 16);
        _ = Win32.DwmSetWindowAttribute(handle, DarkFrame, ref dark, sizeof(uint));
        _ = Win32.DwmSetWindowAttribute(handle, Corners, ref round, sizeof(uint));
        _ = Win32.DwmSetWindowAttribute(handle, FrameColor, ref color, sizeof(uint));
    }

    private void ShowSnow(bool snowy)
    {
        if (snowy == (Snow.Visibility == Visibility.Visible))
            return;
        Snow.Visibility = snowy ? Visibility.Visible : Visibility.Collapsed;
        if (!snowy)
            return;
        Motion.Set(Snow, SnowCap.DepthProperty, 0.15);
        Motion.To(Snow, SnowCap.DepthProperty, 1, 9000);
    }

    private void Fit()
    {
        var area = SystemParameters.WorkArea;
        var scale = Math.Min(_runtime.Settings.Look.MenuScale, Math.Min(area.Width / Narrowest, area.Height / Lowest));
        MinWidth = Narrowest * scale;
        MinHeight = Lowest * scale;
        _zoom.ScaleX = _zoom.ScaleY = scale;
        Shelf.Width = MenuPanel.SideWidth * scale;
        if (WindowState != WindowState.Normal)
            return;
        var (width, height) = (Math.Min(area.Width, WideAsStarted * scale), Math.Min(area.Height, HighAsStarted * scale));
        if (IsLoaded)
        {
            Left = Math.Clamp(Left - (width - Width) / 2, area.Left, Math.Max(area.Left, area.Right - width));
            Top = Math.Clamp(Top - (height - Height) / 2, area.Top, Math.Max(area.Top, area.Bottom - height));
        }
        Width = width;
        Height = height;
    }
}
