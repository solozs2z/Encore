using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using Encore.Controls;
using Encore.Core;
using Encore.Theming;

namespace Encore.Menu;

public partial class ThemesPage
{
    private static readonly string[] Colors = ["", "#FF6B4A", "#F5B83D", "#7ED957", "#3FE0C5", "#5AB1FF", "#B79CFF", "#FF8FB8"];

    private static readonly (string Name, double Scale)[] Scales = [("Small", 0.9), ("Normal", 1), ("Large", 1.15), ("Huge", 1.3)];

    private readonly List<(Theme Theme, Rectangle Ring)> _cards = [];
    private readonly List<(string Color, Ellipse Ring, Ellipse Dot)> _dots = [];

    public ThemesPage()
    {
        InitializeComponent();
        Sizes.ItemsSource = Scales.Select(size => size.Name);
        Sizes.SelectedIndex = Array.IndexOf(Scales, Scales.MinBy(size => Math.Abs(size.Scale - Look.MenuScale)));
        DataContext = Look;
        foreach (var theme in Theme.All)
            Gallery.Children.Add(Card(theme));
        foreach (var color in Colors)
            Accents.Children.Add(Dot(color));
        Look.PropertyChanged += (_, _) => Mark();
        Mark();
        Loaded += (_, _) => Motion.Cascade(Gallery, 0, 24, 55);
    }

    private void OnSize(object sender, SelectionChangedEventArgs args)
    {
        if (IsLoaded)
            Look.MenuScale = Scales[Sizes.SelectedIndex].Scale;
    }

    private static LookOptions Look => Runtime.Current.Settings.Look;

    private void Mark()
    {
        var current = Runtime.Current.Theme.Current;
        foreach (var (theme, ring) in _cards)
            Motion.To(ring, OpacityProperty, theme == current ? 1 : 0, 160);
        foreach (var (color, ring, dot) in _dots)
        {
            Motion.To(ring, OpacityProperty, color == Look.Accent ? 1 : 0, 160);
            if (color.Length == 0)
                dot.Fill = new SolidColorBrush(current.Accent);
        }
    }

    private Button Card(Theme theme)
    {
        var ring = new Rectangle { RadiusX = 13, RadiusY = 13, StrokeThickness = 2, Margin = new Thickness(-4), Opacity = 0, IsHitTestVisible = false };
        ring.SetResourceReference(Shape.StrokeProperty, "Brush.Accent");
        _cards.Add((theme, ring));

        var name = new TextBlock { Text = theme.Name, Style = (Style)FindResource("Text.Section"), Margin = new Thickness(2, 11, 0, 0) };
        var note = new TextBlock { Text = theme.Note, Style = (Style)FindResource("Text.Muted"), FontWeight = FontWeights.Normal, FontSize = 13, Margin = new Thickness(2, 0, 0, 0) };
        var button = new Button
        {
            Style = (Style)FindResource("Button.Quiet"),
            Height = double.NaN,
            Padding = new Thickness(9),
            HorizontalContentAlignment = HorizontalAlignment.Stretch,
            Content = new StackPanel { Children = { new Grid { Children = { Miniature(theme), ring } }, name, note } }
        };
        button.Click += (_, _) => Look.Theme = theme.Id;
        return button;
    }

    private static Border Miniature(Theme theme)
    {
        static SolidColorBrush Paint(Color color, double opacity = 1)
        {
            var brush = new SolidColorBrush(color) { Opacity = opacity };
            brush.Freeze();
            return brush;
        }

        static Border Bar(double width, double height, Brush brush, Thickness margin) => new()
        {
            Width = width,
            Height = height,
            CornerRadius = new CornerRadius(height / 2),
            Background = brush,
            Margin = margin,
            HorizontalAlignment = HorizontalAlignment.Left,
            VerticalAlignment = VerticalAlignment.Center
        };

        var rows = new StackPanel { Margin = new Thickness(14, 24, 0, 0), Width = 92, HorizontalAlignment = HorizontalAlignment.Left };
        double[] widths = [44, 34, 50, 30];
        for (var i = 0; i < widths.Length; i++)
        {
            rows.Children.Add(new Border
            {
                Height = 20,
                CornerRadius = new CornerRadius(5),
                Background = i == 1 ? Paint(theme.Raised) : null,
                Child = new Grid
                {
                    Children =
                    {
                        Bar(widths[i], 5, Paint(i == 1 ? theme.Text : theme.Muted, i == 1 ? 1 : 0.7), new Thickness(8, 0, 0, 0)),
                        new Border { Width = 15, Height = 8, CornerRadius = new CornerRadius(4), Margin = new Thickness(0, 0, 7, 0), HorizontalAlignment = HorizontalAlignment.Right, Background = i == 2 ? Paint(theme.Text, 0.2) : Paint(theme.Accent) }
                    }
                }
            });
        }

        var detail = new StackPanel { Margin = new Thickness(126, 28, 16, 0) };
        detail.Children.Add(Bar(62, 9, Paint(theme.Text), new Thickness(0)));
        detail.Children.Add(Bar(104, 5, Paint(theme.Muted, 0.7), new Thickness(0, 9, 0, 0)));
        detail.Children.Add(new Border { Height = 34, CornerRadius = new CornerRadius(6), Margin = new Thickness(0, 11, 0, 0), Background = Paint(theme.Raised), Child = Bar(48, 5, Paint(theme.Accent), new Thickness(10, 0, 0, 0)) });

        var scene = new Grid { Children = { rows, detail } };
        if (theme.Snowy)
            scene.Children.Add(new SnowCap { Height = 17, VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(0, -10, 0, 0) });
        return new Border { Height = 150, CornerRadius = new CornerRadius(10), Background = Paint(theme.Base), BorderBrush = Paint(theme.Line), BorderThickness = new Thickness(1), Child = scene };
    }

    private Grid Dot(string color)
    {
        var ring = new Ellipse { Width = 30, Height = 30, StrokeThickness = 2, Opacity = 0 };
        ring.SetResourceReference(Shape.StrokeProperty, "Brush.Text");
        var dot = new Ellipse { Width = 20, Height = 20 };
        if (color.Length > 0)
            dot.Fill = new SolidColorBrush((Color)ColorConverter.ConvertFromString(color));
        _dots.Add((color, ring, dot));
        var holder = new Grid { Width = 34, Height = 34, Background = Brushes.Transparent, Cursor = Cursors.Hand, ToolTip = color.Length == 0 ? "The theme's own color" : null, Children = { ring, dot } };
        holder.MouseLeftButtonUp += (_, _) => Look.Accent = color;
        return holder;
    }
}
