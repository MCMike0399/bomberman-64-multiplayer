using Bomber.Client.Telemetry;
using Godot;
using System.Globalization;
namespace BlastCircuit.UI.Hud;

/// <summary>Read-only, device-local telemetry. Sampling stops entirely while hidden.</summary>
public partial class PerformanceBar : Control
{
    public const int BarHeight=32;
    private double _sampleSeconds;
    private int _frames;
    public int SampleCount {get;private set;}
    public double Fps {get;private set;}
    public double FrameMilliseconds {get;private set;}
    public double ProcessMilliseconds {get;private set;}
    public double VideoMemoryBytes {get;private set;}
    public long DrawCalls {get;private set;}
    private readonly TemperatureSampler _temperatures=new();
    public Temperatures Temperatures {get;private set;}
    public string CpuTemperatureText=>_values[6];
    public string GpuTemperatureText=>_values[7];
    private readonly string[] _captions=["FPS","FRAME","PROCESS","PHYSICS","VRAM","DRAWS","CPU TEMP","GPU TEMP"];
    private readonly string[] _values=["—","—","—","—","—","—","N/A","N/A"];

    public override void _Ready()
    {
        MouseFilter=MouseFilterEnum.Ignore;FocusMode=FocusModeEnum.None;
        AnchorRight=1;OffsetBottom=BarHeight;
        VisibilityChanged+=()=>
        {
            _sampleSeconds=0;_frames=0;
            if(!IsVisibleInTree())
            {
                _temperatures.Hide();Temperatures=default;
                _values[6]=_values[7]="N/A";
            }
            SetProcess(IsVisibleInTree());
        };
        SetProcess(IsVisibleInTree());
    }

    public override void _Process(double delta)
    {
        _temperatures.Poll(System.Environment.TickCount64);
        _sampleSeconds+=delta;_frames++;
        if(_sampleSeconds<.5)return;
        // Actual engine frames, rather than a fixed simulation tick or 1 / process time.
        FrameMilliseconds=_sampleSeconds/Math.Max(1,_frames)*1000;
        Fps=Engine.GetFramesPerSecond();
        ProcessMilliseconds=Performance.GetMonitor(Performance.Monitor.TimeProcess)*1000;
        var physics=Performance.GetMonitor(Performance.Monitor.TimePhysicsProcess)*1000;
        VideoMemoryBytes=Performance.GetMonitor(Performance.Monitor.RenderVideoMemUsed);
        DrawCalls=(long)Performance.GetMonitor(Performance.Monitor.RenderTotalDrawCallsInFrame);
        _values[0]=Number(Fps,"0");_values[1]=Milliseconds(FrameMilliseconds);
        _values[2]=Milliseconds(ProcessMilliseconds);_values[3]=Milliseconds(physics);
        // Some renderers return zero for unsupported memory counters. Never imply zero usage.
        _values[4]=VideoMemoryBytes>0?Number(VideoMemoryBytes/(1024*1024),"0")+" MiB":"N/A";
        _values[5]=DrawCalls.ToString(CultureInfo.InvariantCulture);
        Temperatures=_temperatures.Current;
        _values[6]=Temperature(Temperatures.Cpu);_values[7]=Temperature(Temperatures.Gpu);
        SampleCount++;_sampleSeconds=0;_frames=0;QueueRedraw();
    }

    private static string Temperature(double? value)=>value is double degrees?Number(degrees,"0")+" °C":"N/A";
    private static string Number(double value,string format)=>double.IsFinite(value)&&value>=0?value.ToString(format,CultureInfo.InvariantCulture):"N/A";
    private static string Milliseconds(double value)=>Number(value,"0.0")+" ms";

    public override void _Draw()
    {
        DrawRect(new Rect2(Vector2.Zero,Size),new Color(StudioTheme.Night,.94f));
        DrawLine(new(0,BarHeight-1),new(Size.X,BarHeight-1),new Color(StudioTheme.Clay,.7f));
        var font=ArcadeTheme.Body;float cell=(Size.X-90)/_captions.Length;
        int fontSize=cell<150?13:15;
        for(int i=0;i<_captions.Length;i++)
        {
            float x=12+i*cell;
            DrawString(font,new(x,21),_captions[i],fontSize:fontSize,modulate:StudioTheme.Muted);
            float labelWidth=font.GetStringSize(_captions[i],fontSize:fontSize).X;
            DrawString(font,new(x+labelWidth+8,21),_values[i],fontSize:fontSize,modulate:i==0?StudioTheme.Butter:StudioTheme.Cream);
            if(i>0)DrawLine(new(x-6,9),new(x-6,23),new Color(StudioTheme.Muted,.3f));
        }
        DrawString(font,new(Size.X-76,21),"F3 · Hide",fontSize:13,modulate:StudioTheme.Muted);
    }
}
