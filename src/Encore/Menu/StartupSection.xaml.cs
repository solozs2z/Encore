using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using Encore.Controls;
using Encore.Services;
using Encore.Theming;

namespace Encore.Menu;

public partial class StartupSection
{
    private readonly RegistryArea _registry = new();

    public StartupSection()
    {
        InitializeComponent();
        Loaded += async (_, _) => await ShowAsync();
    }

    private async Task ShowAsync()
    {
        var apps = await Task.Run(() => StartupApps.Find(_registry));
        Count(apps);
        Rows.Children.Clear();
        foreach (var app in apps)
            Rows.Children.Add(Row(app));
        if (apps.Count == 0)
            Rows.Children.Add(new TextBlock { Text = "Nothing starts by itself.", Style = (Style)FindResource("Text.Muted") });
        Motion.Cascade(Rows);
    }

    private void Count(IReadOnlyList<StartupApp> apps)
    {
        var on = apps.Count(app => app.On);
        Headline.Text = on == 1 ? "1 app starts with Windows" : $"{on} apps start with Windows";
    }

    private SettingRow Row(StartupApp app)
    {
        var toggle = new ToggleButton { IsChecked = app.On, IsEnabled = app.CanChange };
        toggle.Click += async (_, _) =>
        {
            var on = toggle.IsChecked == true;
            if (!StartupApps.Set(_registry, app, on))
                toggle.IsChecked = !on;
            Count(await Task.Run(() => StartupApps.Find(_registry)));
        };
        return new SettingRow { Header = app.Title, Hint = app.CanChange ? app.Title == app.Name ? "" : app.Name : "Set up for everyone on this PC. Change it in Windows' own list.", Content = toggle };
    }

    private void OnWindows(object sender, RoutedEventArgs args) => Process.Start(new ProcessStartInfo("ms-settings:startupapps") { UseShellExecute = true })?.Dispose();
}
