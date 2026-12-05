namespace Bomber.Client.Controls;

/// <summary>Turns a held analog direction into deliberate menu steps, independently of report frequency.</summary>
public sealed class MenuStickNavigation
{
    public const float PressThreshold=.45f,ReleaseThreshold=.3f;
    public const double InitialRepeatDelay=.4,RepeatInterval=.12;
    private const float RepeatPressThreshold=.55f,RepeatReleaseThreshold=.50f,AxisSwitchRatio=1.25f;
    private int _direction;
    private double _remaining;
    private bool _firmHold,_waitingForNeutral;

    // 1 left, 2 right, 3 up, 4 down; zero means no step this frame.
    public int Step(float x,float y,double delta)
    {
        if(!float.IsFinite(x)||!float.IsFinite(y)){ClearDirection();return 0;}
        float ax=Math.Abs(x),ay=Math.Abs(y);
        float magnitude=Math.Max(ax,ay);
        if(_waitingForNeutral)
        {
            // A resting pad can drift above the release threshold and still be below engage.
            if(magnitude<PressThreshold)_waitingForNeutral=false;
            return 0;
        }

        int candidate=magnitude<PressThreshold?0:ax>ay?(x<0?1:2):(y<0?3:4);
        float held=Strength(_direction,x,y);
        bool changingAxis=(candidate is 1 or 2)!=(_direction is 1 or 2);
        // A diagonal may keep its old axis only while that signed direction is still held.
        if(held>=ReleaseThreshold&&(candidate==0||changingAxis&&magnitude<held*AxisSwitchRatio))
            candidate=_direction;
        if(candidate==0){ClearDirection();return 0;}

        float strength=Strength(candidate,x,y);
        if(candidate!=_direction)
        {
            _direction=candidate;
            _firmHold=strength>=RepeatPressThreshold;
            _remaining=InitialRepeatDelay;
            return candidate;
        }
        if(!_firmHold)
        {
            _firmHold=strength>=RepeatPressThreshold;
            _remaining=InitialRepeatDelay;
            return 0;
        }
        if(strength<RepeatReleaseThreshold)
        {
            _firmHold=false;
            return 0;
        }

        if(double.IsFinite(delta)&&delta>0)_remaining-=delta;
        if(_remaining>0)return 0;
        // One step per poll, with no backlog after a long frame.
        _remaining=RepeatInterval;
        return candidate;
    }

    public void RequireNeutral()
    {
        ClearDirection();
        _waitingForNeutral=true;
    }
    public void Reset()
    {
        ClearDirection();
        _waitingForNeutral=false;
    }
    private void ClearDirection(){_direction=0;_remaining=0;_firmHold=false;}
    private static float Strength(int direction,float x,float y)=>direction switch
    {1=>-x,2=>x,3=>-y,4=>y,_=>0};
}
