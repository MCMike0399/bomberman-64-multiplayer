using Bomber.Client.Controls;

static class ControlBindingChecks
{
    static InputBinding Key(long code)=>new(BindingSource.Key,code);
    static InputBinding Pad(long code)=>new(BindingSource.PadButton,code);
    static readonly InputBinding Escape=Key(27),Mouse=new(BindingSource.Mouse,1),Start=Pad(6),Trigger=new(BindingSource.PadTrigger,5);

    static IReadOnlyList<InputBinding> Defaults(BindingScheme scheme,BindingAction action)=>(scheme,action) switch
    {
        (BindingScheme.Keyboard1,BindingAction.Bomb)=>[Key('J'),Mouse],
        (BindingScheme.Keyboard1,BindingAction.Carry)=>[Key('K')],
        (BindingScheme.Keyboard1,BindingAction.Remote)=>[Key('I'),Key('R')],
        (BindingScheme.Keyboard2,BindingAction.Bomb)=>[Key('N'),Key(13),Key(1000)],
        (BindingScheme.Keyboard2,BindingAction.Carry)=>[Key('M')],
        (BindingScheme.Xbox,BindingAction.Bomb)=>[Pad(0)],
        (BindingScheme.Nintendo,BindingAction.Bomb)=>[Pad(1),Pad(0)],
        _=>[]
    };

    static ControlBindings Create()=>new(Defaults,(scheme,binding)=>binding==Escape||binding==Start);

    public static void Run(Action<bool,string> check,Action<Action,string> throws)
    {
        var map=Create();
        check(map[BindingScheme.Keyboard2,BindingAction.Bomb].SequenceEqual([Key('N'),Key(13),Key(1000)])&&map.IsDefault(BindingScheme.Keyboard1)&&!map.Overrides().Any(),
            "Fresh bindings start from every default, including three-input actions, and save nothing");
        check(ControlBindings.Actions(BindingScheme.Xbox).SequenceEqual([BindingAction.Bomb,BindingAction.Carry,BindingAction.Remote,BindingAction.Stop])
            &&ControlBindings.Actions(BindingScheme.Keyboard2).Count==8,"Keyboards remap movement and actions; gamepads keep stick/D-pad movement");

        var moved=map.Assign(BindingScheme.Keyboard1,BindingAction.Bomb,0,Key('K'));
        check(map[BindingScheme.Keyboard1,BindingAction.Bomb].SequenceEqual([Key('K'),Mouse])&&map[BindingScheme.Keyboard1,BindingAction.Carry].Count==0
            &&moved.SequenceEqual([(BindingScheme.Keyboard1,BindingAction.Carry)]),"Assigning a used key replaces the slot, removes it from the old action and reports the move");
        map.Assign(BindingScheme.Keyboard2,BindingAction.Carry,1,Key('I'));
        check(map[BindingScheme.Keyboard2,BindingAction.Carry].SequenceEqual([Key('M'),Key('I')])&&map[BindingScheme.Keyboard1,BindingAction.Remote].SequenceEqual([Key('R')]),
            "Both keyboard seats share one keyboard: a key can only drive one seat's action");
        map.Assign(BindingScheme.Nintendo,BindingAction.Carry,0,Pad(0));
        check(map[BindingScheme.Xbox,BindingAction.Bomb].SequenceEqual([Pad(0)])&&map[BindingScheme.Nintendo,BindingAction.Bomb].SequenceEqual([Pad(1)]),
            "Gamepad families are independent profiles");
        map.Assign(BindingScheme.Keyboard2,BindingAction.Bomb,2,Key('N'));
        check(map[BindingScheme.Keyboard2,BindingAction.Bomb].SequenceEqual([Key(13),Key('N')]),"Rebinding a slot to an input the action already has moves it instead of duplicating it");
        map.Assign(BindingScheme.Xbox,BindingAction.Stop,2,Trigger);
        check(map[BindingScheme.Xbox,BindingAction.Stop].SequenceEqual([Trigger]),"An empty slot appends, and triggers bind like buttons");

        throws(()=>map.Assign(BindingScheme.Keyboard2,BindingAction.Bomb,0,Mouse),"Mouse buttons belong to the first keyboard seat");
        throws(()=>map.Assign(BindingScheme.Xbox,BindingAction.Bomb,0,Key('J')),"Gamepad profiles reject keys");
        throws(()=>map.Assign(BindingScheme.Keyboard1,BindingAction.Bomb,0,Escape),"Reserved keys cannot be bound");
        throws(()=>map.Assign(BindingScheme.Xbox,BindingAction.Bomb,0,Start),"Reserved pad buttons cannot be bound");
        throws(()=>map.Assign(BindingScheme.Xbox,BindingAction.Up,0,Pad(0)),"Gamepad movement is not remappable");
        throws(()=>map.Assign(BindingScheme.Keyboard1,BindingAction.Bomb,3,Key('J')),"Each action has three slots");

        var saved=map.Overrides().ToDictionary(o=>o.Key,o=>o.Value);
        check(saved.ContainsKey("keyboard1.bomb")&&saved["keyboard1.carry"]==""&&!saved.ContainsKey("keyboard2.up"),"Only customised actions are saved; a cleared action saves as deliberately unbound");
        var restored=Create();restored.Load(key=>saved.GetValueOrDefault(key));
        check(Enum.GetValues<BindingScheme>().All(s=>ControlBindings.Actions(s).All(a=>restored[s,a].SequenceEqual(map[s,a]))),"Saved bindings restore exactly");
        restored.Reset(BindingScheme.Keyboard1);
        check(restored.IsDefault(BindingScheme.Keyboard1)&&restored[BindingScheme.Keyboard1,BindingAction.Remote].SequenceEqual([Key('I'),Key('R')])
            &&restored[BindingScheme.Keyboard2,BindingAction.Carry].SequenceEqual([Key('M')])&&!restored.IsDefault(BindingScheme.Keyboard2),
            "Reset restores one profile and takes its default keys back from the other keyboard seat");

        var damaged=Create();
        damaged.Load(key=>key switch
        {
            "keyboard1.bomb"=>"key:27 nonsense key:76 key:76 mouse:2",
            "keyboard1.carry"=>"garbage",
            "keyboard2.bomb"=>"mouse:1 key:76",
            "xbox.bomb"=>"key:74",
            "xbox.aim"=>"button:0 trigger:5",
            "keyboard1.aim"=>"key:75",
            _=>null
        });
        check(damaged[BindingScheme.Keyboard1,BindingAction.Bomb].SequenceEqual([Key(76),new InputBinding(BindingSource.Mouse,2)]),"Loading drops reserved, malformed and repeated inputs");
        check(damaged[BindingScheme.Keyboard1,BindingAction.Carry].SequenceEqual([Key('K')])&&damaged[BindingScheme.Xbox,BindingAction.Bomb].SequenceEqual([Pad(0)]),
            "A saved value with no usable input keeps the default");
        check(!damaged.Overrides().Any(o=>o.Key.EndsWith(".aim"))&&damaged.ActionFor(BindingScheme.Xbox,Trigger)==null,
            "Saved aim modifiers are ignored while other saved commands still load");
        check(damaged[BindingScheme.Keyboard2,BindingAction.Bomb].Count==0,"A hand-edited duplicate keeps its first owner, here the first keyboard");
        check(InputBinding.TryParse("trigger:5",out var parsed)&&parsed==Trigger&&parsed.ToString()=="trigger:5"&&!InputBinding.TryParse("key:-4",out _)&&!InputBinding.TryParse("key:",out _),
            "The saved token format round-trips and rejects negative or missing codes");
    }
}
