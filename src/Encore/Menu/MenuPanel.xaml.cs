using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
using Encore.Controls;
using Encore.Core;
using Encore.Services;
using Encore.Theming;

namespace Encore.Menu;

public sealed record MenuPage(string Name, string Icon, Func<UserControl> Create, bool Gap = false);

public partial class MenuPanel
{
    public const double SideWidth = 238;

    private const string Inside = "encore:";

    private static readonly MenuPage[] Pages =
    [
        new("Home", "House", () => new HomePage()),
        new("Optimizer", "Lightning", () => new OptimizerSection()),
        new("Tools", "SquaresFour", () => new ToolsPage()),
        new("Games", "GameController", () => new BoostSection()),
        new("Apps", "Stack", () => new AppsSection()),
        new("Startup", "Power", () => new StartupSection()),
        new("Clean up", "Broom", () => new CleanSection()),
        new("Share", "Export", () => new SharePage()),
        new("Guides", "Info", () => new GuidesSection()),
        new("Themes", "Palette", () => new ThemesPage(), true),
        new("Settings", "GearSix", () => new SettingsPage())
    ];

    private readonly Dictionary<int, UserControl> _pages = [];
    private int _current = -1;

    public MenuPanel()
    {
        InitializeComponent();
        Side.Width = new GridLength(SideWidth);
        Version.Text = News.Version;
    }

    private static Runtime Runtime => Runtime.Current;

    public void Open()
    {
        if (_current < 0)
        {
            Tabs.ItemsSource = Pages;
            Tabs.SelectedIndex = 0;
            Runtime.Game.Changed += ShowStatus;
            Runtime.Focus.Changed += ShowStatus;
            Dispatcher.BeginInvoke(System.Windows.Threading.DispatcherPriority.Loaded, () => Motion.Cascade(Tabs, -14, 0, 34));
        }
        ShowStatus();
        Motion.Enter(Brand, -14, 0, 420);
        Motion.Enter(Playing, 0, 12, 420, 260);
        Motion.Enter(Body, 0, 18, 420, 60);
        Motion.Enter(Heading, 0, 14, 420);
    }

    public static MenuPanel? Around(DependencyObject? element)
    {
        while (element is not null and not MenuPanel)
            element = VisualTreeHelper.GetParent(element);
        return element as MenuPanel;
    }

    public static SettingRow Row(Finding finding)
    {
        var row = new SettingRow { Header = finding.Title, Hint = finding.Detail };
        if (finding.Button is null || finding.Link is not { } link)
            return row;
        var button = new Button { Content = finding.Button };
        button.Click += (_, _) =>
        {
            if (link.StartsWith(Inside))
                Around(button)?.Go(link[Inside.Length..]);
            else
                Process.Start(new ProcessStartInfo(link) { UseShellExecute = true })?.Dispose();
        };
        row.Content = button;
        return row;
    }

    public void Go(string place)
    {
        var parts = place.Split('/', 2);
        var index = Array.FindIndex(Pages, page => page.Name == parts[0]);
        if (index < 0)
            return;
        Tabs.SelectedIndex = index;
        if (parts.Length == 2 && _pages.GetValueOrDefault(index) is ToolsPage tools)
            tools.Pick(parts[1]);
    }

    private void OnTab(object sender, SelectionChangedEventArgs args)
    {
        if (args.OriginalSource != Tabs || Tabs.SelectedIndex < 0 || Tabs.SelectedIndex == _current)
            return;
        var down = Tabs.SelectedIndex > _current;
        var first = _current < 0;
        _current = Tabs.SelectedIndex;
        if (!_pages.TryGetValue(_current, out var page))
            _pages[_current] = page = Pages[_current].Create();
        Body.Children.Clear();
        Body.Children.Add(page);
        Heading.Text = Pages[_current].Name;
        if (first)
            return;
        Motion.Enter(page, 0, down ? 26 : -26, 340);
        Motion.Enter(Heading, -16, 0, 340);
    }

    private void OnClose(object sender, RoutedEventArgs args) => Runtime.Home.Dismiss();

    private void OnMinimize(object sender, RoutedEventArgs args) => Runtime.Home.WindowState = WindowState.Minimized;

    private void OnGrow(object sender, RoutedEventArgs args)
    {
        var home = Runtime.Home;
        home.WindowState = home.WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;
        Grow.ToolTip = home.WindowState == WindowState.Maximized ? "Restore" : "Maximize";
    }

    private void ShowStatus()
    {
        var game = Runtime.Game.Open;
        Dot.SetResourceReference(Shape.FillProperty, game is null ? "Brush.Faint" : "Brush.Accent");
        Status.Text = game?.Name ?? "No game open";
        Boosting.Text = Runtime.Focus.Boosted is not null ? "Boost is on" : !Runtime.Settings.Focus.Enabled ? "Boost is turned off" : game is null ? "Boost turns on by itself" : "Boost is off for this game";
    }
}
