using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media.Imaging;
using Encore.Core;
using Encore.Services;

namespace Encore.Menu;

public partial class AppRow
{
    private AppUsage _app;

    public AppRow(AppUsage app)
    {
        InitializeComponent();
        _app = app;
        Title.Text = app.Title;
        Picture.Source = Load(app.Path);
        Hold.Visibility = app.Kind == AppKind.App ? Visibility.Visible : Visibility.Collapsed;
        Kind.Text = app.Kind switch { AppKind.Game => "Your game", AppKind.System => "System", _ => "" };
        if (app.Name == "Encore")
            Kind.Text = "Encore";
    }

    public event Action<AppUsage>? Closing;

    public void Show(AppUsage app, bool held)
    {
        _app = app;
        Hold.IsChecked = held;
        Shut.Visibility = app is { HasWindow: true, Kind: AppKind.App } ? Visibility.Visible : Visibility.Hidden;
        Set(Processor, $"{app.Processor:0.0}%", app.Processor >= 5);
        Set(Graphics, $"{app.Graphics:0}%", app.Graphics >= 5);
        Set(Memory, app.Megabytes >= 1000 ? $"{app.Megabytes / 1024:0.0} GB" : $"{app.Megabytes:0} MB", app.Megabytes >= 1000);
    }

    private static void Set(TextBlock text, string value, bool high)
    {
        text.Text = value;
        text.SetResourceReference(TextBlock.ForegroundProperty, high ? "Brush.Text" : "Brush.Faint");
    }

    private static BitmapSource? Load(string? path)
    {
        if (path is null)
            return null;
        try
        {
            using var icon = System.Drawing.Icon.ExtractAssociatedIcon(path);
            if (icon is null)
                return null;
            var image = Imaging.CreateBitmapSourceFromHIcon(icon.Handle, Int32Rect.Empty, BitmapSizeOptions.FromEmptyOptions());
            image.Freeze();
            return image;
        }
        catch (Exception error) when (error is ArgumentException or IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    private void OnClose(object sender, RoutedEventArgs args) => Closing?.Invoke(_app);

    private void OnHold(object sender, RoutedEventArgs args)
    {
        var options = Runtime.Current.Settings.Focus;
        options.Apps = Hold.IsChecked == true
            ? [.. options.Apps, _app.Name]
            : options.Apps.Where(name => !name.Equals(_app.Name, StringComparison.OrdinalIgnoreCase)).ToList();
    }
}
