using Godot;
using Bomber.Client.Controls;
using Bomber.Game.Matches;
using Bomber.Game.Simulation.Rules;
using System.Text.Json;
using BlastCircuit.Arena.Effects;
using BlastCircuit.InputDevices;
using EngineInput=Godot.Input;
namespace BlastCircuit.Testing;

public partial class PlaytestDriver
{
    private static float AimNumber(JsonElement value,string key)=>value.GetProperty(key).GetSingle();
    private ThrowPreviewState PrecisionPreview=>_root.ThrowPreviews.Single();
    private async Task PrecisionCarrySetup()
    {
        await HandlingPractice();await GrappleWalk(0,8,18);
        // This entire row is deliberately clear in the stock stage. No fixture or actor writes.
        Input(0,new PlayerInput(1,0));await Frames(2);
        Input(0,new PlayerInput(0,0,A:true,B:true));await Frames(2);
        Input(0,new PlayerInput(0,0,B:true));await Frames(4);
        Check(Player.GetProperty("carrying").GetString()=="bomb","ordinary carry plus create lifts a bomb on the stock clear courtyard");
    }
    private async Task PrecisionAim()
    {
        Event("precision-aim-policy",new{stage="sunken-temple",ordinaryInput=true,stateMutation=false,camera="normal battle",preview="shared static terrain landing; moving contacts may interrupt"});
        await PrecisionCarrySetup();
        float x=AimNumber(Player,"x"),z=AimNumber(Player,"z");
        Input(0,new PlayerInput(0,0,B:true,Aim:true));await Frames(4);
        var initial=PrecisionPreview;
        Check(initial.Aiming&&initial.AimSet&&initial.End=="Landing"&&initial.LandingMarkerVisible,"explicit aim establishes a visible deliberate landing on clear floor");
        Check(_root.ThrowPreviews.Count==1&&initial.PlayerId==Player.GetProperty("id").GetString(),"guide belongs only to the controlled local carrier");
        await Capture("precision-aim-initial",0);
        float TargetZ()=>AimNumber(Player,"aimZ")*AimNumber(Player,"aimRange");
        float initialZ=TargetZ();
        Input(0,new PlayerInput(0,-1,B:true,Aim:true));
        await WaitState(_=>TargetZ()<initialZ-.01f,"first upward cursor nudge arrives in an authoritative snapshot",6);
        float nudge=initialZ-TargetZ();
        await Frames(6);float held=initialZ-TargetZ();
        Event("precision-aim-nudge",new{nudge,held});
        Check(nudge>.01f&&held>nudge*2&&held<1.8f,"a short cursor nudge is finer than holding the same direction");
        Check(Math.Abs(AimNumber(Player,"x")-x)<.02f&&Math.Abs(AimNumber(Player,"z")-z)<.02f,"moving the target plants the real carrier");
        Input(0,new PlayerInput(0,1,B:true,Aim:true));
        await WaitState(_=>TargetZ()>=initialZ-.05f,"down input brings the cursor back along the clear courtyard",20);
        Input(0,new PlayerInput(-1,0,B:true,Aim:true));
        await WaitState(_=>AimNumber(Player,"aimRange")<initial.AimRange-1,
            "left input moves the eastward target nearer",40);
        Input(0,new PlayerInput(0,0,B:true,Aim:true));await Frames(4);
        var near=PrecisionPreview;
        Check(near.AimRange<initial.AimRange-.8f&&near.End=="Landing","nearer cursor moves the selected landing inward on clear stock floor");
        await Capture("precision-aim-near",0);
        Input(0,new PlayerInput(1,0,B:true,Aim:true));
        await WaitState(_=>AimNumber(Player,"aimRange")>near.AimRange+2,
            "right input moves the target farther east",50);
        Input(0,new PlayerInput(0,0,B:true,Aim:true));await Frames(4);
        var far=PrecisionPreview;
        Event("precision-aim-range",new{near,far});
        Check(far.AimRange>near.AimRange+1.9f&&far.End=="Landing"&&far.X>near.X+1.4f,"holding right moves the landing guide right on the arena");
        await Capture("precision-aim-far",0);
        for(int pump=0;pump<3;pump++)
        {
            Input(0,new PlayerInput(0,0,A:true,B:true,Aim:true));await Frames(2);
            Input(0,new PlayerInput(0,0,B:true,Aim:true));await Frames(14);
        }
        var pumped=PrecisionPreview;
        Check(pumped.Pumps==3&&Math.Abs(pumped.X-far.X)<.03f&&Math.Abs(pumped.Z-far.Z)<.03f&&Math.Abs(pumped.Y-far.Y)<.03f,"three real pump presses enlarge power while preserving the deliberately selected landing");
        await Capture("precision-aim-pumped",0);
        float aimX=AimNumber(Player,"aimX"),aimZ=AimNumber(Player,"aimZ");
        Input(0,new PlayerInput(-1,0,B:true));await Frames(4);
        Input(0,new PlayerInput(0,0,B:true));await Frames(6);
        var retained=PrecisionPreview;
        Check(!retained.Aiming&&retained.AimSet&&AimNumber(Player,"x")<x-.3f,"releasing aim restores ordinary carrier movement and keeps deliberate intent");
        Check(Math.Abs(AimNumber(Player,"aimX")-aimX)<.001f&&Math.Abs(AimNumber(Player,"aimZ")-aimZ)<.001f&&Math.Abs(retained.AimRange-pumped.AimRange)<.001f,"walking after aim release preserves selected throw direction and range");
        Check(Math.Abs((retained.X-pumped.X)-(AimNumber(Player,"x")-x))<.06f&&retained.End=="Landing","retained landing guide follows the moved carrier without resetting direction");
        await Capture("precision-aim-retained",0);
        Input(0,default);await Frames(4);
        Check(Player.GetProperty("carrying").ValueKind==JsonValueKind.Null&&HandlingBomb.GetProperty("state").GetInt32()==3,"releasing carry commits the deliberate high lob");
        Check(_root.ThrowPreviews.Count==0,"local guide disappears immediately after the actual release");
        await Capture("precision-aim-flight",0);
        await WaitState(s=>s.GetProperty("bombs").GetArrayLength()==1&&HandlingBomb.GetProperty("state").GetInt32()==0,"deliberate stock courtyard lob reaches resting floor",100);
        Check(Math.Abs(AimNumber(HandlingBomb,"x")-retained.X)<.12f&&Math.Abs(AimNumber(HandlingBomb,"z")-retained.Z)<.12f&&Math.Abs(AimNumber(HandlingBomb,"y")-retained.Y)<.12f,"actual bomb landing matches the displayed static-floor preview in X Z and height");
        Check(!Player.GetProperty("stunned").GetBoolean(),"deliberate landing clears its stationary carrier without immunity");
        Event("precision-aim-landing",new{initial,near,far,pumped,retained,actual=HandlingBomb});
        await Capture("precision-aim-landing",0);
        Input(0,default);_root.Back();await Frames(3);
    }

    private async Task AimInputs()=>await WithControllerFocusRetries(AimInputsAttempt,"aim-inputs");
    private async Task AimInputsAttempt()
    {
        var hub=ControllerHub.Current;
        Event("aim-input-mode",new{source="ordinary synthetic keyboard/canonical events; Switch uses production native bridge",physicalInputClaim=false});
        try
        {
            foreach(var pad in new GamepadDevice?[]{null,QaPads[0],QaPads[1],QaPads[2]})
            {
                CtlReleaseAll();hub.OverrideDevicesForPlaytest(pad is null?[]:[pad]);
                // Stock movement reaches a clear courtyard before the ordinary device controls take over.
                await HandlingPractice();await GrappleWalk(0,8,18);
                Input(0,new PlayerInput(1,0));await Frames(2);Input(0,default);await Frames(2);
                _root.InjectInput(0,null);await ControllerFocusReady();_controllerFocusTrial=true;
                string name=pad?.Name??"Keyboard and mouse";
                float[] nativeAxes=new float[6];
                void Axis(JoyAxis axis,float value)
                {
                    if(pad is null)return;
                    if(pad.RuntimeId>=1000)
                    {
                        nativeAxes[(int)axis]=value;
                        hub.NativeAxesForPlaytest(pad.RuntimeId,nativeAxes);
                    }
                    else CtlAxis(pad.RuntimeId,axis,value);
                }
                if(pad is {RuntimeId:>=1000})
                {
                    float[] snapshot=[.15f,-.25f,.35f,-.45f,.55f,.65f];
                    hub.NativeAxesForPlaytest(pad.RuntimeId,snapshot);
                    for(int axis=0;axis<6;axis++)
                        Check(Math.Abs(Godot.Input.GetJoyAxis(pad.RuntimeId,(JoyAxis)axis)-snapshot[axis])<.0001f,
                            "Native production sampler routes canonical axis "+axis+" from a backend snapshot");
                    hub.NativeAxesForPlaytest(pad.RuntimeId,nativeAxes);
                    Event("native-axis-snapshot-test",new{source="synthetic backend values through production sampling/publication",physicalInputClaim=false,axes=6});
                }
                JoyButton primary=pad is null?JoyButton.A:ControllerProfile.BombButton(ControllerProfile.Family(pad.Name));
                JoyButton carry=pad is null?JoyButton.LeftShoulder:ControllerProfile.CarryButton(ControllerProfile.Family(pad.Name));
                bool mouse=pad is null;
                Godot.Vector2 pointer=GetViewport().GetVisibleRect().Size*.5f;
                void Click(MouseButton button,bool down)
                {
                    EngineInput.ParseInputEvent(new InputEventMouseButton {ButtonIndex=button,Pressed=down,Position=pointer,GlobalPosition=pointer});
                    EngineInput.FlushBufferedEvents();
                }
                void Carry(bool down){if(pad is null)Click(MouseButton.Right,down);else CtlButton(pad.RuntimeId,carry,down);}
                void Primary(bool down){if(pad is null)Click(MouseButton.Left,down);else CtlButton(pad.RuntimeId,primary,down);}
                if(!mouse)
                {
                    Axis(JoyAxis.RightX,1);await ControllerFrames(3);
                    Axis(JoyAxis.RightX,.3f);
                }
                Carry(true);Carry(false);await ControllerFrames(5);
                Check(Player.GetProperty("carrying").GetString()=="bomb"&&Player.GetProperty("latchedBombCarry").GetBoolean(),
                    name+": a brief carry tap readies a bomb that stays overhead after release");
                // The drawn ring is the static projected landing, including height compensation for
                // raised spots such as cover tops; it must sit where the player points.
                System.Numerics.Vector2 Ring()=>new(PrecisionPreview.X,PrecisionPreview.Z);
                bool At(System.Numerics.Vector2 expected)=>PrecisionPreview.End=="Landing"&&System.Numerics.Vector2.Distance(Ring(),expected)<.25f;
                System.Numerics.Vector2 Carrier()=>new(AimNumber(Player,"x"),AimNumber(Player,"z"));
                async Task<Godot.Vector2> MoveNativePointer(Godot.Vector2 requested)
                {
                    var viewport=GetViewport();
                    Check(viewport.GetVisibleRect().HasPoint(requested),"the intended mouse point is inside the game viewport");
                    // Match aim samples the native cursor, so confirm the window saw the warp.
                    const float toleranceSquared=4;
                    Godot.Vector2 observed=viewport.GetMousePosition();
                    int warps=0;
                    while(warps<2)
                    {
                        warps++;
                        viewport.WarpMouse(requested);
                        ulong deadline=Time.GetTicksMsec()+250;
                        do
                        {
                            await ControllerFrames(1);
                            observed=viewport.GetMousePosition();
                        }
                        while(observed.DistanceSquaredTo(requested)>toleranceSquared&&Time.GetTicksMsec()<deadline);
                        if(observed.DistanceSquaredTo(requested)<=toleranceSquared)break;
                    }
                    var desktop=DisplayServer.MouseGetPosition();
                    Event("aim-native-pointer",new {requestedX=requested.X,requestedY=requested.Y,
                        observedX=observed.X,observedY=observed.Y,desktopX=desktop.X,desktopY=desktop.Y,
                        windowFocus=GetWindow().HasFocus(),appFocus=hub.HasApplicationFocus,warps});
                    Check(observed.DistanceSquaredTo(requested)<=toleranceSquared,
                        name+$": native cursor reaches the requested viewport point ({observed} vs {requested})");
                    return observed;
                }
                async Task VerifyNativePointerStays(Godot.Vector2 expected)
                {
                    await ControllerFrames(4);
                    var observed=GetViewport().GetMousePosition();
                    Check(observed.DistanceSquaredTo(expected)<=4,
                        name+$": native cursor stays at the requested point during the aim check ({observed} vs {expected})");
                }
                System.Numerics.Vector2 target;
                if(mouse)
                {
                    // Real pointer motion over the drawn arena: the ring lands under the cursor.
                    async Task Point(System.Numerics.Vector2 at)
                    {
                        var screen=_root.ArenaScreenPoint(new(at.X,AimNumber(Player,"y"),at.Y));
                        var observed=await MoveNativePointer(screen);
                        var relative=observed-pointer;pointer=observed;
                        EngineInput.ParseInputEvent(new InputEventMouseMotion {Position=pointer,GlobalPosition=pointer,Relative=relative});
                        EngineInput.FlushBufferedEvents();
                        await VerifyNativePointerStays(observed);
                    }
                    float row=AimNumber(Player,"z"),start=AimNumber(Player,"x");
                    target=new(start+3,row);await Point(target);
                    Check(Player.GetProperty("aimSet").GetBoolean()&&!Player.GetProperty("aiming").GetBoolean()&&At(target),
                        name+$": moving the mouse places the landing ring under the cursor without planting ({Ring()} vs {target})");
                    target=new(start-2,row);await Point(target);
                    Check(At(target),name+$": the landing ring follows the mouse behind the carrier ({Ring()} vs {target})");
                    CtlKey(Key.L,true);CtlKey(Key.Shift,true);CtlKey(Key.D,true);
                    await ControllerFrames(6);
                    CtlKey(Key.D,false);CtlKey(Key.L,false);CtlKey(Key.Shift,false);await ControllerFrames(2);
                    Check(AimNumber(Player,"x")>start+.4f&&At(target),name+$": the former aim keys leave the carrier walking and the ring stays on the still cursor ({Ring()} vs {target})");
                }
                else
                {
                    var near=Carrier()+new System.Numerics.Vector2(1.65f,0);
                    Check(At(near),name+$": a fresh carry uses the light tilt instead of the earlier full tilt ({Ring()} vs {near})");
                    Axis(JoyAxis.RightX,.56f);await ControllerFrames(5);
                    target=Carrier()+new System.Numerics.Vector2(4,0);
                    Check(Player.GetProperty("aimSet").GetBoolean()&&!Player.GetProperty("aiming").GetBoolean()&&AimNumber(Player,"aimX")>.999f&&At(target),
                        name+$": partial right-stick tilt places the ring east without the trigger ({Ring()} vs {target})");
                    Axis(JoyAxis.RightX,-1);await ControllerFrames(4);
                    Check(AimNumber(Player,"aimX")<-.999f&&AimNumber(Player,"aimRange")>=BombThrowRules.MaxAimRange-.6f,name+": full right-stick tilt points behind the carrier near maximum reach");
                    Axis(JoyAxis.RightX,.56f);await ControllerFrames(4);target=Ring();
                    Axis(JoyAxis.RightX,.32f);await ControllerFrames(1);
                    Axis(JoyAxis.RightX,.22f);await ControllerFrames(1);
                    Axis(JoyAxis.RightX,0);await ControllerFrames(4);
                    Check(AimNumber(Player,"aimX")>.999f&&At(target),name+$": spring-back through partial tilt keeps the chosen target ({Ring()} vs {target})");
                    float before=AimNumber(Player,"x");
                    Axis(JoyAxis.TriggerRight,1);Axis(JoyAxis.LeftX,-1);Axis(JoyAxis.RightX,.56f);await ControllerFrames(6);
                    Axis(JoyAxis.TriggerRight,0);
                    Check(AimNumber(Player,"x")<before-.4f&&!Player.GetProperty("aiming").GetBoolean()&&AimNumber(Player,"aimX")>.999f,name+": pulling RT leaves the carrier walking and the right stick keeps pointing");
                    Axis(JoyAxis.LeftX,0);Axis(JoyAxis.RightX,0);await ControllerFrames(3);
                    target=Ring();
                    var elsewhere=_root.ArenaScreenPoint(new((float)Carrier().X,0,(float)Carrier().Y-3));
                    var observed=await MoveNativePointer(elsewhere);
                    EngineInput.ParseInputEvent(new InputEventMouseMotion
                        {Position=observed,GlobalPosition=observed,Relative=new(0,-60)});
                    EngineInput.FlushBufferedEvents();
                    await VerifyNativePointerStays(observed);
                    Check(At(target),name+": incidental mouse motion after centering leaves the stick target selected");
                }
                Carry(true);await ControllerFrames(2);Carry(false);await ControllerFrames(14);
                Check(HandlingBomb.GetProperty("pumps").GetInt32()==1&&At(target),name+$": pumping keeps the pointed target ({Ring()} vs {target})");
                await Capture("precision-input-"+(pad?.RuntimeId.ToString()??"keyboard")+"-pointer",0);
                Primary(true);Primary(false);await ControllerFrames(4);
                Check(Player.GetProperty("carrying").ValueKind==JsonValueKind.Null,name+": the primary tap throws the pointed bomb");
                await WaitState(s=>s.GetProperty("bombs").GetArrayLength()==1&&HandlingBomb.GetProperty("state").GetInt32()==0,name+": pointed bomb comes to rest",100);
                var rest=new System.Numerics.Vector2(AimNumber(HandlingBomb,"x"),AimNumber(HandlingBomb,"z"));
                Check(System.Numerics.Vector2.Distance(rest,target)<.35f,name+": the bomb lands at the pointed target");
                Event("aim-pointer-result",new{name,target=new{target.X,target.Y},rest=new{rest.X,rest.Y},physicalInputClaim=false});
                _controllerFocusTrial=false;CtlReleaseAll();_root.Back();await Frames(3);
            }
        }
        finally
        {
            _controllerFocusTrial=false;CtlReleaseAll();if(_root.ActiveSession!=null)_root.Back();hub.RestorePhysicalDevicesForPlaytest();await Frames(3);
        }
    }
}
