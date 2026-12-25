namespace Encore.Services;

public static class Toolbox
{
    public static IReadOnlyList<Tool> Find(Optimizer optimizer) => optimizer.Fixes.Select(Tool.From)
        .Concat(PingTools.Create())
        .Concat(TestTools.Create())
        .Concat(CleanTools.Create())
        .Concat(RepairTools.Create())
        .Concat(StoreApps.Create())
        .Concat(ShortcutTools.Create())
        .Where(tool => tool.Applies() || tool.Fix is not null && optimizer.CanUndoFix(tool.Key))
        .ToList();
}
