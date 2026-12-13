using System.Numerics;
using Bomber.Game.Matches;

namespace Bomber.Client.Controls;

/// <summary>Each finger owns its initial control until lift, even across another button.</summary>
public sealed class TouchPad
{
    public enum Button { Move, Bomb, Carry, Remote, Stop }
    private readonly Dictionary<int,Button> _held = [];
    private readonly HashSet<Button> _taps = [];
    public Vector2 Stick { get; private set; }
    public bool Down(Button button) => _held.ContainsValue(button);

    public void Press(int finger, Button button, Vector2 stick)
    {
        if (Down(button) || !_held.TryAdd(finger,button)) return;
        if (button == Button.Move) Drag(finger,stick);
        else _taps.Add(button);
    }

    public void Drag(int finger, Vector2 stick)
    {
        if (_held.TryGetValue(finger,out var button) && button == Button.Move)
            Stick = stick.LengthSquared() > 1 ? Vector2.Normalize(stick) : stick;
    }

    public void Release(int finger, bool canceled)
    {
        if (!_held.Remove(finger,out var button)) return;
        if (button == Button.Move) Stick = default;
        if (canceled) _taps.Remove(button);
    }

    public PlayerInput Read(PlayerInput physical)
    {
        bool Active(Button button) => Down(button) || _taps.Contains(button);
        var touch = new PlayerInput(Stick.X,Stick.Y,Active(Button.Bomb),Active(Button.Carry),
            Active(Button.Remote),Stop:Active(Button.Stop));
        _taps.Clear();
        return InputPolicy.Resolve(physical,touch) with { LatchedBombCarry=physical.LatchedBombCarry };
    }

    public void Reset()
    {
        _held.Clear();
        _taps.Clear();
        Stick = default;
    }
}
