using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using Encore.Core;
using Encore.Services;

namespace Encore.Menu;

public partial class SettingsPage
{
    private readonly RegistryArea _registry = new();

    public SettingsPage()
    {
        InitializeComponent();
        DataContext = Runtime.Current.Settings;
        var release = News.Read()[0];
        NewsTitle.Text = $"New in {release.Version}";
        foreach (var note in release.Notes)
            NewsRows.Children.Add(new TextBlock { Text = note, Style = (Style)FindResource("Text.Muted"), Margin = new Thickness(0, 0, 0, 7) });
        IsVisibleChanged += (_, _) => ShowWindows();
        About.Text = $"Encore {News.Version} is a free optimizer for Windows, made by solozs2z. It writes down what it changes, so you can put everything back. It never touches your games, and it isn't made or endorsed by Microsoft, NVIDIA, AMD, Intel or any game studio.";
        OnDiscord.Visibility = DiscordPresence.Ready ? Visibility.Visible : Visibility.Collapsed;
        Loudness.LostMouseCapture += (_, _) => Runtime.Current.Sounds.Play(Sound.Click);
    }

    private void ShowWindows()
    {
        Startup.IsChecked = Autostart.IsOn(_registry);
        StartMenu.IsChecked = Autostart.InStart();
    }

    private void OnStartup(object sender, RoutedEventArgs args)
    {
        Autostart.Set(_registry, Startup.IsChecked == true, Environment.ProcessPath!);
        ShowWindows();
    }

    private void OnStartMenu(object sender, RoutedEventArgs args)
    {
        Autostart.SetStart(StartMenu.IsChecked == true, Environment.ProcessPath!);
        ShowWindows();
    }

    private void OnData(object sender, RoutedEventArgs args) => Process.Start(new ProcessStartInfo(SettingsStore.Folder) { UseShellExecute = true })?.Dispose();

    private void OnGitHub(object sender, RoutedEventArgs args) => Process.Start(new ProcessStartInfo(Links.Home) { UseShellExecute = true })?.Dispose();

    private void OnQuit(object sender, RoutedEventArgs args) => Application.Current.Shutdown();
}
