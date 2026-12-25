using System.Windows;
using System.Windows.Controls;

namespace Encore.Controls;

public sealed class RowPanel : VirtualizingStackPanel
{
    protected override Size MeasureOverride(Size constraint)
    {
        var size = base.MeasureOverride(constraint);
        return new Size(Math.Min(size.Width, constraint.Width), size.Height);
    }
}
