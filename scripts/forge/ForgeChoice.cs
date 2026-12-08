using Godot;

namespace BlastCircuit.Forge;

/// <summary>An inline editor selector using the same input actions as the board.</summary>
public partial class ForgeChoice : Button
{
    private string[] _values = [];
    private int _pressedDirection = 1;
    public int Selected { get; private set; }
    public int ItemCount => _values.Length;
    public event Action? SelectionChanged;

    public override void _Ready()
    {
        GuiInput += input =>
        {
            if (input.IsActionPressed("ui_left", allowEcho: true)) { Change(-1); AcceptEvent(); }
            else if (input.IsActionPressed("ui_right", allowEcho: true)) { Change(1); AcceptEvent(); }
            else if (input is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left } click)
                _pressedDirection = click.Position.X < Size.X / 2 ? -1 : 1;
            else if (input.IsActionPressed("ui_accept"))
                _pressedDirection = 1;
        };
        Pressed += () =>
        {
            int direction = _pressedDirection;
            _pressedDirection = 1;
            Change(direction);
        };
    }

    public void Configure(string[] values)
    {
        if (values.Length == 0) throw new ArgumentException("An editor choice needs at least one value.", nameof(values));
        _values = values;
        Select(0);
    }

    public void Select(int index)
    {
        Selected = index;
        Text = $"‹  {_values[index]}  ›";
    }

    private void Change(int direction)
    {
        Select((Selected + direction + ItemCount) % ItemCount);
        SelectionChanged?.Invoke();
    }
}
