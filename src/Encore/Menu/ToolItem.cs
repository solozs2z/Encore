using Encore.Services;

namespace Encore.Menu;

public sealed class ToolItem(Tool tool, Action<ToolItem> toggle, Action<ToolItem> start)
{
    public event Action? Changed;

    public Tool Tool { get; } = tool;
    public FixState State { get; private set; }
    public bool CanUndo { get; private set; }
    public bool Busy { get; private set; }
    public bool Asking { get; private set; }

    public void Update(FixState state, bool canUndo)
    {
        if ((State, CanUndo) == (state, canUndo) && !Busy)
            return;
        (State, CanUndo, Busy) = (state, canUndo, false);
        Changed?.Invoke();
    }

    public void Work(bool busy)
    {
        (Busy, Asking) = (busy, false);
        Changed?.Invoke();
    }

    public void Ask(bool asking)
    {
        Asking = asking;
        Changed?.Invoke();
    }

    public void Toggle() => toggle(this);

    public void Start() => start(this);
}
