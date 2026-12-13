namespace Bomber.Client.Controls;

/// <summary>Touch provides one seat and a keyboard provides two. Additional seats require independent gamepads.</summary>
public static class LocalControllerLayout
{
    public static int Capacity(int connectedPads,bool touchOnly=false) => Math.Min(8, (touchOnly?1:2) + Math.Max(0, connectedPads));
    internal static bool Eligible(int seat,int humanCount,bool touchOnly)
    {
        int sharedSeats=Capacity(0,touchOnly);
        return humanCount<=sharedSeats||seat>=sharedSeats;
    }
    public static int? GamepadIndex(int seat, int humanCount, int connectedPads,bool touchOnly=false)
    {
        if (humanCount is < 1 or > 8 || seat < 0 || seat >= humanCount) throw new ArgumentOutOfRangeException(nameof(seat));
        int sharedSeats=Capacity(0,touchOnly);
        int index = humanCount > sharedSeats ? seat - sharedSeats : seat;
        return index >= 0 && index < connectedPads ? index : null;
    }
}
