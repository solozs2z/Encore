using System.Windows;
using System.Windows.Controls;
using Encore.Services;
using Encore.Theming;

namespace Encore.Menu;

public partial class ToolRow
{
    private ToolItem? _item;
    private bool _on;

    public ToolRow()
    {
        InitializeComponent();
        DataContextChanged += (_, args) =>
        {
            if (args.OldValue is ToolItem old)
                old.Changed -= Show;
            if (args.NewValue is ToolItem item)
            {
                item.Changed += Show;
                Show();
            }
        };
    }

    private void Show()
    {
        if (DataContext is not ToolItem item)
            return;
        var tool = item.Tool;
        if (_item == item && _on != (item.State == FixState.Done) && !item.Busy)
        {
            Motion.Set(Flash, OpacityProperty, _on ? 0.12 : 0.3);
            Motion.To(Flash, OpacityProperty, 0, 700);
        }
        if (_item != item || !item.Busy)
            (_item, _on) = (item, item.State == FixState.Done);
        Title.Text = tool.Title;
        Detail.Text = tool.Detail + Ending(tool);
        Safety.Text = tool.Safe ? "Safe" : "Not safe";
        Safety.SetResourceReference(TextBlock.ForegroundProperty, tool.Safe ? "Brush.Good" : "Brush.Bad");
        Bars.Level = (int)tool.Gain;
        Bars.Visibility = tool.Gain == Gain.None ? Visibility.Collapsed : Visibility.Visible;
        Boost.Visibility = tool.Fix is null && tool.Gain == Gain.None ? Visibility.Collapsed : Visibility.Visible;
        Boost.Text = tool.Gain switch { Gain.High => "High boost", Gain.Medium => "Medium boost", Gain.Low => "Low boost", _ => "No boost" };
        Boost.SetResourceReference(TextBlock.ForegroundProperty, tool.Gain switch { Gain.High or Gain.Medium => "Brush.Text", Gain.Low => "Brush.Muted", _ => "Brush.Faint" });
        var fixedAlready = tool.Fix is not null && item is { State: FixState.Done, CanUndo: false };
        Switch.Visibility = tool.Fix is not null && !fixedAlready ? Visibility.Visible : Visibility.Collapsed;
        Switch.IsChecked = item.State == FixState.Done;
        Action.Visibility = tool.Run is null ? Visibility.Collapsed : Visibility.Visible;
        Action.Content = item.Busy ? "Working" : item.Asking ? "Click again" : tool.Button;
        State.Visibility = fixedAlready ? Visibility.Visible : Visibility.Collapsed;
        State.Text = "Already set";
        Switch.IsEnabled = Action.IsEnabled = !item.Busy;
    }

    private static string Ending(Tool tool)
    {
        var dot = tool.Detail.EndsWith('.') ? " " : ". ";
        return tool.After switch
        {
            After.Restart => dot + "Restart your PC after.",
            After.SignOut => dot + "Sign out and in again after.",
            After.Explorer => dot + "Restart File Explorer if you don't see it.",
            _ => ""
        };
    }

    private void OnSwitch(object sender, RoutedEventArgs args) => (DataContext as ToolItem)?.Toggle();

    private void OnAction(object sender, RoutedEventArgs args) => (DataContext as ToolItem)?.Start();
}
