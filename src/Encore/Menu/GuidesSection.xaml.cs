using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using Encore.Controls;
using Encore.Services;
using Encore.Theming;

namespace Encore.Menu;

public partial class GuidesSection
{
    private static readonly CardMaker[] Shown = [CardMaker.Nvidia, CardMaker.Amd, CardMaker.Intel];

    private Guide _guide = Guides.All[CardMaker.Nvidia];

    public GuidesSection()
    {
        InitializeComponent();
        Makers.ItemsSource = Shown.Select(maker => Guides.All[maker].Name).ToArray();
        Makers.SelectedIndex = Math.Max(0, Array.IndexOf(Shown, Hardware.Current.Maker));
    }

    private void OnMaker(object sender, SelectionChangedEventArgs args)
    {
        if (Makers.SelectedIndex < 0)
            return;
        _guide = Guides.All[Shown[Makers.SelectedIndex]];
        var parts = Hardware.Current;
        var mine = new[] { parts.Card, parts.Processor }.Where(part => part.Contains(_guide.Name, StringComparison.OrdinalIgnoreCase)).ToList();
        Yours.Text = mine.Count > 0
            ? $"For your {string.Join(" and ", mine)}. Encore can't change these for you, so here's where to look."
            : $"Your PC has no {_guide.Name} parts, so you don't need this page.";
        App.Content = $"Open {_guide.App}";
        App.Visibility = _guide.InstalledApp is null ? Visibility.Collapsed : Visibility.Visible;
        Fill(CardTips, _guide.Card, _guide.CardTips);
        Fill(ProcessorTips, _guide.Processor, _guide.ProcessorTips);
    }

    private void Fill(StackPanel panel, string title, IReadOnlyList<GuideTip> tips)
    {
        panel.Children.Clear();
        if (tips.Count == 0)
            return;
        panel.Children.Add(new TextBlock { Text = title, Style = (Style)FindResource("Text.Title"), FontSize = 20, Margin = new Thickness(0, 0, 0, 6) });
        foreach (var tip in tips)
            panel.Children.Add(new SettingRow { Header = tip.Title, Hint = tip.Detail });
        Motion.Cascade(panel);
    }

    private void OnApp(object sender, RoutedEventArgs args)
    {
        if (_guide.InstalledApp is { } path)
            Process.Start(new ProcessStartInfo(path) { UseShellExecute = true })?.Dispose();
    }

    private void OnDriver(object sender, RoutedEventArgs args) => Process.Start(new ProcessStartInfo(_guide.DriverPage) { UseShellExecute = true })?.Dispose();
}
