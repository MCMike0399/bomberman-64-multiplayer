using Godot;
using Bomber.Game.Simulation.State;
namespace BlastCircuit.UI.Hud;

/// <summary>The round timer as a lit bomb: its fuse burns toward the bomb as the round runs out.</summary>
public partial class FuseClock : Control
{
    public string Caption {get;set;}="Round 1";
    public bool Infinite {get;set;}
    internal string Time {get;private set;}="2:00";
    internal float Fuse {get;private set;}=1;
    internal bool BurstVisible=>_expired&&_burstAge<BurstDuration;
    private const float BurstDuration=.7f;
    private RoundPhase _phase;
    private int _round;
    private bool _expired;
    private float _clock,_burstAge;

    public override void _Ready()=>MouseFilter=MouseFilterEnum.Ignore;
    internal void SetCountdown(int round,RoundPhase phase,float timeLeft,float duration,bool timedOut)
    {
        if(round!=_round){ResetCountdown();_round=round;}
        _phase=phase;
        if(!Infinite&&phase==RoundPhase.Over&&timedOut)_expired=true;
        Fuse=Infinite||duration<=0?1:Mathf.Clamp(timeLeft/duration,0,1);
        int seconds=Math.Max(0,(int)Math.Ceiling(timeLeft));
        // Snapshots round to tenths. The final active sample can display zero before authority expires.
        if(phase is RoundPhase.Fight or RoundPhase.Hurry)seconds=Math.Max(1,seconds);
        Time=Infinite?"∞":$"{seconds/60}:{seconds%60:00}";
        QueueRedraw();
    }
    internal void ResetCountdown(){_round=0;_expired=false;_burstAge=0;Fuse=1;}
    public override void _Process(double delta)
    {
        if(BurstVisible)_burstAge+=(float)delta;
        if(!IsVisibleInTree())return;
        _clock+=(float)delta;
        QueueRedraw();
    }
    public override void _Draw()
    {
        var ink=ArcadeTheme.Ink;
        var plateRect=new Rect2(34,22,Size.X-40,Size.Y-34);
        var plate=ArcadeTheme.Panel(new Color(ArcadeTheme.Night,.9f),ink,3,24,0);plate.ShadowColor=ink;plate.ShadowSize=1;plate.ShadowOffset=new(0,5);
        DrawStyleBox(plate,plateRect);
        bool hurry=_phase==RoundPhase.Hurry;
        var bomb=new Vector2(40,Size.Y/2+2)+(hurry?new Vector2(Mathf.Sin(_clock*41)*1.6f,Mathf.Cos(_clock*37)*1.2f):Vector2.Zero);
        if(!_expired)
        {
            const float radius=29;
            bool flash=hurry&&Mathf.PosMod(_clock,.5f)<.12f;
            ArcadeIcons.Bomb(this,bomb,radius,flash?new Color("ffb3a8"):hurry?ArcadeTheme.Red:new Color("34303f"),0);
            // Draw over the cap so the spark stays visible when the fuse is nearly gone.
            DrawFuse(bomb+new Vector2(.52f,-.62f)*radius,plateRect.End.X-18,plateRect.Position.Y);
        }
        else if(BurstVisible)DrawBurst(bomb,_burstAge/BurstDuration);

        var display=ArcadeTheme.Display;const int size=40;
        float textX=plateRect.Position.X+40,width=plateRect.End.X-12-textX;
        var digits=new Vector2(textX,plateRect.Position.Y+size+6);
        var color=hurry||_expired?new Color("ff8d80"):ArcadeTheme.Gold;
        DrawStringOutline(display,digits+new Vector2(0,4),Time,HorizontalAlignment.Center,width,size,10,ink);
        DrawStringOutline(display,digits,Time,HorizontalAlignment.Center,width,size,10,ink);
        DrawString(display,digits,Time,HorizontalAlignment.Center,width,size,color);
        var body=ArcadeTheme.Body;
        var captionAt=new Vector2(textX,plateRect.End.Y-9);
        DrawStringOutline(body,captionAt,Caption,HorizontalAlignment.Center,width,14,4,ink);
        DrawString(body,captionAt,Caption,HorizontalAlignment.Center,width,14,hurry?new Color("ffb3a8"):ArcadeTheme.Cream);
    }

    private void DrawFuse(Vector2 start,float endX,float fuseY)
    {
        var path=new List<Vector2> {start,new(start.X+14,fuseY-2)};
        for(float x=start.X+24;x<=endX;x+=6)path.Add(new(x,fuseY+Mathf.Sin(x*.21f)*1.5f));
        float total=0;
        for(int i=1;i<path.Count;i++)total+=path[i].DistanceTo(path[i-1]);
        float keep=total*Fuse,run=0;
        var lit=new List<Vector2> {start};
        for(int i=1;i<path.Count&&run<keep;i++)
        {
            float segment=path[i].DistanceTo(path[i-1]);
            lit.Add(run+segment<=keep?path[i]:path[i-1].Lerp(path[i],(keep-run)/segment));
            run+=segment;
        }
        for(int i=1;i<path.Count;i+=2)if(path[i].X>lit[^1].X+4)DrawCircle(path[i],1.2f,new Color(ArcadeTheme.Cream,.18f));
        if(lit.Count>1)
        {
            var rope=lit.ToArray();
            DrawPolyline(rope,ArcadeTheme.Ink,8,true);
            DrawPolyline(rope,new Color("c99a5b"),4,true);
        }
        if(!Infinite&&_phase!=RoundPhase.Over)
            ArcadeIcons.Spark(this,lit[^1],10+Mathf.Sin(_clock*23)*2.5f);
    }

    private void DrawBurst(Vector2 center,float progress)
    {
        float spread=1-(1-progress)*(1-progress);
        float flame=1-Mathf.SmoothStep(.2f,.68f,progress);
        float ring=17+23*spread;
        DrawArc(center,ring,0,Mathf.Tau,40,new Color(ArcadeTheme.Gold,(1-progress)*.8f),2.5f,true);
        if(flame>0)
        {
            var rays=new Vector2[24];
            for(int i=0;i<rays.Length;i++)
            {
                float radius=(i%2==0?30:19)*(.7f+.55f*spread);
                rays[i]=Vector2.FromAngle(i*Mathf.Tau/rays.Length+.18f)*radius;
            }
            DrawColoredPolygon(rays.Select(ray=>center+ray*1.09f).ToArray(),new Color(ArcadeTheme.Ink,flame));
            DrawColoredPolygon(rays.Select(ray=>center+ray).ToArray(),new Color(ArcadeTheme.Red,flame));
            DrawColoredPolygon(rays.Select(ray=>center+ray*.76f).ToArray(),new Color(ArcadeTheme.Gold,flame));
            DrawCircle(center,11*flame,new Color(ArcadeTheme.Cream,flame),antialiased:true);
        }
        for(int i=0;i<8;i++)
        {
            var direction=Vector2.FromAngle(i*Mathf.Tau/8+.38f);
            var tip=center+direction*(17+(i%2==0?25:19)*spread);
            DrawLine(tip-direction*7,tip,new Color(i%2==0?ArcadeTheme.Gold:ArcadeTheme.Red,1-progress),3,true);
        }
    }
}
