using Godot;
using System.Text.Json;
using Bomber.Client.Controls;
using Bomber.Client.Sessions;
using BlastCircuit.App;
using BlastCircuit.InputDevices;
using BlastCircuit.UI.Menu;
namespace BlastCircuit.Testing;

public partial class PlaytestDriver
{
    /// <summary>Button mapping through the real page: capture, conflicts, reserved inputs, persistence and live play.</summary>
    private Task ButtonMapping()=>WithControllerFocusRetries(ButtonMappingAttempt,"button-mapping");
    private async Task ButtonMappingAttempt()
    {
        var hub=ControllerHub.Current;var map=hub.Controls;
        static T? Find<T>(Node node) where T:Node{foreach(var child in node.GetChildren()){if(child is T match)return match;if(Find<T>(child) is {} found)return found;}return null;}
        var page=Find<BindingsPanel>(_root)??throw new Exception("Missing Button mapping page");
        InputBinding K(Key key)=>ControlDefaults.Key(key);
        bool Is(BindingScheme scheme,BindingAction action,params InputBinding[] expected)=>map[scheme,action].SequenceEqual(expected);
        async Task Rebind(string slot,Func<Task> press)
        {
            await ActivateNamed(slot);Check(page.Capturing,"slot enters capture: "+slot);
            await press();
        }
        int OwnBombs(JsonElement state)=>state.GetProperty("bombs").EnumerateArray().Count(b=>b.GetProperty("ownerId").GetString()=="local-0");
        var pad=QaPads[0];
        try
        {
            hub.OverrideDevicesForPlaytest([]);
            _root.Navigate("Modes");await Frames(3);await ActivateNamed("OpenControls");
            Check(_root.ScreenName=="Controls","Controls page opens");
            await ActivateNamed("OpenBindings");
            Check(_root.ScreenName=="Bindings"&&page.Scheme==BindingScheme.Keyboard1,"Change bindings opens Button mapping on Keyboard 1");
            Check(Is(BindingScheme.Keyboard1,BindingAction.Bomb,K(Key.J),ControlDefaults.Mouse(MouseButton.Left))&&map.IsDefault(BindingScheme.Keyboard2),"bindings start at the documented defaults");
            Check(NamedButton("BindBomb0").Text=="J"&&NamedButton("BindBomb1").Text=="Left click"&&NamedButton("BindBomb2").Text=="+ Add","slots show the bound keys and one free slot");
            Check(NamedButton("ResetBindings").Disabled,"reset is unavailable while the profile is default");
            await Capture("button-mapping-keyboard");

            await Rebind("BindBomb0",async()=>{await Capture("button-mapping-capturing");await KeyPress(Key.U);});
            Check(!page.Capturing&&Is(BindingScheme.Keyboard1,BindingAction.Bomb,K(Key.U),ControlDefaults.Mouse(MouseButton.Left))&&NamedButton("BindBomb0").Text=="U",
                "pressing U replaces J in the bomb slot");
            Check(PlayerPreferences.Load(_root.PreferencesPath).Controls[BindingScheme.Keyboard1,BindingAction.Bomb].SequenceEqual(map[BindingScheme.Keyboard1,BindingAction.Bomb]),
                "the new binding is saved immediately");
            await Rebind("BindRemote0",()=>KeyPress(Key.U));
            Check(Is(BindingScheme.Keyboard1,BindingAction.Remote,K(Key.U),K(Key.R))&&Is(BindingScheme.Keyboard1,BindingAction.Bomb,ControlDefaults.Mouse(MouseButton.Left))
                &&page.StatusText.Contains("Moved from Bomb / throw"),"taking a used key moves it and says where it came from");
            await Rebind("BindBomb0",()=>KeyPress(Key.U));
            Check(Is(BindingScheme.Keyboard1,BindingAction.Bomb,K(Key.U))&&Is(BindingScheme.Keyboard1,BindingAction.Remote,K(Key.R)),"rebinding the bomb slot takes U back");
            await Rebind("BindCarry0",()=>KeyPress(Key.N));
            Check(Is(BindingScheme.Keyboard1,BindingAction.Carry,K(Key.N),ControlDefaults.Mouse(MouseButton.Right))&&Is(BindingScheme.Keyboard2,BindingAction.Bomb,K(Key.Enter),K(Key.Kp0))
                &&page.StatusText.Contains("Keyboard 2"),"both keyboard players share keys: N moves from Keyboard 2's bomb");
            await Rebind("BindRemote0",()=>KeyPress(Key.F3));
            Check(page.Capturing&&page.StatusText.Contains("reserved")&&!_root.Preferences.PerformanceMetrics,"reserved F3 is refused and does not toggle metrics");
            await KeyPress(Key.Escape);
            Check(!page.Capturing&&_root.ScreenName=="Bindings"&&Is(BindingScheme.Keyboard1,BindingAction.Remote,K(Key.R)),"Esc cancels capture without leaving the page");
            await Rebind("BindStop0",()=>KeyPress(Key.Delete));
            Check(map[BindingScheme.Keyboard1,BindingAction.Stop].Count==0&&NamedButton("BindStop0").Text=="+ Add"&&NamedButton("BindStop1").Disabled,"Delete clears a slot and leaves one free slot");
            Check(!NamedButton("ResetBindings").Disabled,"reset becomes available after a change");
            await Capture("button-mapping-edited");

            var saved=PlayerPreferences.Load(_root.PreferencesPath).Controls;
            Check(Enum.GetValues<BindingScheme>().All(s=>ControlBindings.Actions(s).All(a=>saved[s,a].SequenceEqual(map[s,a]))),"a fresh load restores every edited binding");
            await KeyPress(Key.Escape);
            Check(_root.ScreenName=="Controls","Esc returns to Controls");
            Check(Find<ControllerPanel>(_root) is {} controls&&HasLabel(controls,"U"),"the Controls card lists the new key");
            await Capture("button-mapping-controls");
            Check(ControlPrompts.Actions(ControllerFamily.Keyboard,0).StartsWith("U  BOMB")&&hub.BindingLabel(0,1).Contains("WASD + U/N"),"battle and roster prompts follow the remap");

            _root.Navigate("Modes");_root.StartLocal(new SessionSettings(Bots:0),1,practice:true);await Frames(5);
            await WaitState(s=>s.GetProperty("phase").GetInt32()==1,"practice reaches fight",180);
            await ControllerFocusReady();_controllerFocusTrial=true;
            CtlKey(Key.J,true);await ControllerFrames(2);CtlKey(Key.J,false);await ControllerFrames(10);
            Check(_root.LatestState is {} before&&OwnBombs(before)==0,"the old bomb key J no longer plants");
            CtlKey(Key.U,true);await ControllerFrames(2);CtlKey(Key.U,false);
            await WaitState(s=>OwnBombs(s)==1,"the remapped U key plants a bomb",60);
            await WaitState(s=>OwnBombs(s)==0,"the first bomb clears",240);
            _controllerFocusTrial=false;

            hub.OverrideDevicesForPlaytest([pad]);await Frames(3);
            Check(hub.Bindings?.DeviceIdForSeat(0)==pad.RuntimeId,"the hotplugged test pad owns the practice seat");
            await KeyPress(Key.Escape);Check(_root.ScreenName=="Pause","Esc opens the game menu");
            await ActivateNamed("PauseSettings");await ActivateNamed("SettingsBindings");
            Check(_root.ScreenName=="Bindings","Button mapping is reachable from the in-game Settings");
            page.Profile.GrabFocus();await Frames(1);
            for(int i=0;i<6&&page.Scheme!=BindingScheme.Xbox;i++)await KeyPress(Key.Right);
            Check(page.Scheme==BindingScheme.Xbox&&!NamedButton("BindUp0").IsVisibleInTree()&&NamedButton("BindBomb0").Text=="A","the Xbox profile hides movement and lists its buttons");
            await Rebind("BindBomb0",async()=>{CtlButton(pad.RuntimeId,JoyButton.RightShoulder,true);await Frames(1);CtlButton(pad.RuntimeId,JoyButton.RightShoulder,false);await Frames(2);});
            Check(Is(BindingScheme.Xbox,BindingAction.Bomb,ControlDefaults.Pad(JoyButton.RightShoulder))&&map[BindingScheme.Xbox,BindingAction.Stop].Count==0,"a pad button press binds and moves RB from Stop kick");
            await Rebind("BindStop0",async()=>{CtlAxis(pad.RuntimeId,JoyAxis.TriggerLeft,1);await Frames(2);CtlAxis(pad.RuntimeId,JoyAxis.TriggerLeft,0);await Frames(2);});
            Check(Is(BindingScheme.Xbox,BindingAction.Stop,ControlDefaults.Trigger(JoyAxis.TriggerLeft))&&NamedButton("BindStop0").Text=="LT","a trigger pull binds LT");
            await Rebind("BindRemote0",async()=>{CtlButton(pad.RuntimeId,JoyButton.Start,true);await Frames(1);CtlButton(pad.RuntimeId,JoyButton.Start,false);await Frames(2);});
            Check(!page.Capturing&&_root.ScreenName=="Bindings"&&Is(BindingScheme.Xbox,BindingAction.Remote,ControlDefaults.Pad(JoyButton.B)),"Start cancels capture on the page");
            await Rebind("BindStop0",async()=>{CtlButton(pad.RuntimeId,JoyButton.Back,true);await Frames(1);CtlButton(pad.RuntimeId,JoyButton.Back,false);await Frames(2);});
            Check(map[BindingScheme.Xbox,BindingAction.Stop].Count==0,"pad View clears a slot");
            Check(Is(BindingScheme.Nintendo,BindingAction.Bomb,ControlDefaults.Pad(JoyButton.B),ControlDefaults.Pad(JoyButton.A)),"other pad families keep their own bindings");
            await Capture("button-mapping-gamepad");
            CtlButton(pad.RuntimeId,JoyButton.Start,true);await Frames(1);CtlButton(pad.RuntimeId,JoyButton.Start,false);await Frames(2);
            Check(page.Back.HasFocus(),"Start focuses Back while browsing");

            await KeyPress(Key.Escape);Check(_root.ScreenName=="Settings","Back returns to the in-game Settings");
            await KeyPress(Key.Escape);Check(_root.ScreenName=="Pause","Settings still returns to the game menu");
            await ActivateNamed("ResumeGame");Check(_root.ScreenName=="Match","the match resumes");
            await ControllerFocusReady();_controllerFocusTrial=true;
            await Frames(10);
            CtlButton(pad.RuntimeId,JoyButton.A,true);await ControllerFrames(2);CtlButton(pad.RuntimeId,JoyButton.A,false);await ControllerFrames(10);
            Check(_root.LatestState is {} padBefore&&OwnBombs(padBefore)==0,"the old pad bomb button A no longer plants");
            CtlButton(pad.RuntimeId,JoyButton.RightShoulder,true);await ControllerFrames(2);CtlButton(pad.RuntimeId,JoyButton.RightShoulder,false);
            await WaitState(s=>OwnBombs(s)==1,"the remapped RB plants a bomb in the running match",60);
            _controllerFocusTrial=false;

            await KeyPress(Key.Escape);await ActivateNamed("PauseSettings");await ActivateNamed("SettingsBindings");
            Check(_root.ScreenName=="Bindings"&&page.Scheme==BindingScheme.Keyboard1,"reopening after keyboard navigation starts on Keyboard 1");
            page.SelectScheme(BindingScheme.Xbox);await Frames(2);await ActivateNamed("ResetBindings");
            Check(map.IsDefault(BindingScheme.Xbox)&&NamedButton("ResetBindings").Disabled,"reset restores the Xbox defaults");
            page.SelectScheme(BindingScheme.Keyboard1);await Frames(2);await ActivateNamed("ResetBindings");
            Check(map.IsDefault(BindingScheme.Keyboard1)&&!map.IsDefault(BindingScheme.Keyboard2),"resetting Keyboard 1 leaves Keyboard 2's own edit");
            page.SelectScheme(BindingScheme.Keyboard2);await Frames(2);await ActivateNamed("ResetBindings");
            Check(map.IsDefault(BindingScheme.Keyboard2)&&Is(BindingScheme.Keyboard2,BindingAction.Bomb,K(Key.N),K(Key.Enter),K(Key.Kp0)),"resetting Keyboard 2 returns N to its bomb");
            var file=new ConfigFile();file.Load(_root.PreferencesPath);
            Check(!file.HasSection("controls"),"defaults leave no saved overrides");
        }
        finally
        {
            _controllerFocusTrial=false;CtlReleaseAll();
            foreach(var scheme in Enum.GetValues<BindingScheme>())
                if(!map.IsDefault(scheme))map.Reset(scheme);
            hub.RestorePhysicalDevicesForPlaytest();_root.Navigate("Modes");
        }
    }

    private static bool HasLabel(Node node,string text)=>node.GetChildren().Any(child=>child is Label {Text:var t}&&t==text&&((Label)child).IsVisibleInTree()||HasLabel(child,text));
}
