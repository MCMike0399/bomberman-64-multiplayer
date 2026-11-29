namespace Bomber.Client.Controls;

/// <summary>Gameplay actions a player can remap. Menu confirm/back, pause and pad movement stay fixed.</summary>
public enum BindingAction { Up, Down, Left, Right, Bomb, Carry, Aim, Remote, Stop }

/// <summary>An editable control profile: the two shared-keyboard seats and one profile per gamepad family.</summary>
public enum BindingScheme { Keyboard1, Keyboard2, Xbox, Nintendo, PlayStation, Generic }

/// <summary>Device-local action bindings with up to three inputs per action.</summary>
/// <remarks>
/// Both keyboard seats share one physical keyboard, so an input belongs to at most one action across
/// them; each gamepad family is its own group. Assigning an input therefore removes it from whichever
/// action held it, and the caller can tell the player what moved. Only actions that differ from the
/// defaults are persisted, so a later default change reaches players who never customised that action.
/// </remarks>
public sealed class ControlBindings
{
    public const int SlotsPerAction=3;
    private static readonly BindingAction[] KeyboardActions=Enum.GetValues<BindingAction>();
    private static readonly BindingAction[] PadActions=[BindingAction.Bomb,BindingAction.Carry,BindingAction.Aim,BindingAction.Remote,BindingAction.Stop];
    private readonly Func<BindingScheme,BindingAction,IReadOnlyList<InputBinding>> _defaults;
    private readonly Func<BindingScheme,InputBinding,bool> _reserved;
    private readonly Dictionary<(BindingScheme,BindingAction),List<InputBinding>> _bindings=[];
    public event Action? Changed;

    /// <param name="defaults">Factory bindings for each scheme and action.</param>
    /// <param name="reserved">Inputs no action may take, such as pause, fullscreen or capture controls.</param>
    public ControlBindings(Func<BindingScheme,BindingAction,IReadOnlyList<InputBinding>> defaults,Func<BindingScheme,InputBinding,bool> reserved)
    {
        _defaults=defaults;_reserved=reserved;
        foreach(var scheme in Enum.GetValues<BindingScheme>())ResetSilently(scheme);
    }

    public static bool IsKeyboard(BindingScheme scheme)=>scheme is BindingScheme.Keyboard1 or BindingScheme.Keyboard2;

    /// <summary>Remappable actions for a scheme. Gamepads always move with the stick and D-pad.</summary>
    public static IReadOnlyList<BindingAction> Actions(BindingScheme scheme)=>IsKeyboard(scheme)?KeyboardActions:PadActions;

    /// <summary>Mouse buttons alias the first keyboard seat only, matching mouse pointing.</summary>
    public static bool Accepts(BindingScheme scheme,BindingSource source)=>scheme switch
    {
        BindingScheme.Keyboard1=>source is BindingSource.Key or BindingSource.Mouse,
        BindingScheme.Keyboard2=>source==BindingSource.Key,
        _=>source is BindingSource.PadButton or BindingSource.PadTrigger
    };

    /// <summary>Whether a player may give this input to an action of the scheme.</summary>
    public bool CanAssign(BindingScheme scheme,InputBinding binding)=>Accepts(scheme,binding.Source)&&!_reserved(scheme,binding);

    public IReadOnlyList<InputBinding> this[BindingScheme scheme,BindingAction action]=>
        _bindings.TryGetValue((scheme,action),out var list)?list:[];

    public bool Contains(BindingScheme scheme,BindingAction action,InputBinding binding)=>this[scheme,action].Contains(binding);

    /// <summary>
    /// Puts <paramref name="binding"/> in <paramref name="slot"/> (appending when the slot is empty) and
    /// removes it from every other action in the same group. Returns the actions that lost it.
    /// </summary>
    public IReadOnlyList<(BindingScheme Scheme,BindingAction Action)> Assign(BindingScheme scheme,BindingAction action,int slot,InputBinding binding)
    {
        if(!Actions(scheme).Contains(action))throw new ArgumentException($"{scheme} has no {action} binding.",nameof(action));
        if(slot is <0 or >=SlotsPerAction)throw new ArgumentOutOfRangeException(nameof(slot));
        if(!CanAssign(scheme,binding))throw new ArgumentException($"{binding} cannot be bound for {scheme}.",nameof(binding));
        var target=_bindings[(scheme,action)];
        var displaced=new List<(BindingScheme,BindingAction)>();
        foreach(var other in Group(scheme))
            foreach(var otherAction in Actions(other))
            {
                if(other==scheme&&otherAction==action)continue;
                if(_bindings[(other,otherAction)].Remove(binding))displaced.Add((other,otherAction));
            }
        int existing=target.IndexOf(binding);
        if(slot<target.Count&&existing!=slot)
        {
            // Rebinding a slot to an input the action already has in another slot just moves it.
            target[slot]=binding;
            if(existing>=0)target.RemoveAt(existing);
        }
        else if(slot>=target.Count&&existing<0)target.Add(binding);
        Changed?.Invoke();
        return displaced;
    }

    /// <summary>Removes one slot's input. An action may be left unbound; the menu shows that plainly.</summary>
    public void Clear(BindingScheme scheme,BindingAction action,int slot)
    {
        if(!_bindings.TryGetValue((scheme,action),out var list)||slot<0||slot>=list.Count)return;
        list.RemoveAt(slot);Changed?.Invoke();
    }

    /// <summary>Restores one profile's defaults; a shared keyboard takes those keys back from the other seat.</summary>
    public void Reset(BindingScheme scheme)
    {
        ResetSilently(scheme);
        var restored=Actions(scheme).SelectMany(action=>_bindings[(scheme,action)]).ToHashSet();
        foreach(var other in Group(scheme).Where(s=>s!=scheme))
            foreach(var action in Actions(other))_bindings[(other,action)].RemoveAll(restored.Contains);
        Changed?.Invoke();
    }

    public bool IsDefault(BindingScheme scheme)=>Actions(scheme).All(action=>IsDefault(scheme,action));
    private bool IsDefault(BindingScheme scheme,BindingAction action)=>_bindings[(scheme,action)].SequenceEqual(_defaults(scheme,action));

    /// <summary>The first action in the scheme that uses this input, if any.</summary>
    public BindingAction? ActionFor(BindingScheme scheme,InputBinding binding)
    {
        foreach(var action in Actions(scheme))if(_bindings[(scheme,action)].Contains(binding))return action;
        return null;
    }

    public static string StorageKey(BindingScheme scheme,BindingAction action)=>$"{scheme}.{action}".ToLowerInvariant();

    /// <summary>Saved values for every customised action. An empty string records a deliberately unbound action.</summary>
    public IEnumerable<(string Key,string Value)> Overrides()
    {
        foreach(var scheme in Enum.GetValues<BindingScheme>())
            foreach(var action in Actions(scheme))
                if(!IsDefault(scheme,action))yield return (StorageKey(scheme,action),string.Join(' ',_bindings[(scheme,action)]));
    }

    /// <summary>
    /// Restores saved overrides. Unknown, reserved or wrong-device inputs are dropped; a value with no
    /// usable input keeps the default unless it was saved empty. A duplicate keeps its first action.
    /// </summary>
    public void Load(Func<string,string?> read)
    {
        foreach(var scheme in Enum.GetValues<BindingScheme>())ResetSilently(scheme);
        foreach(var scheme in Enum.GetValues<BindingScheme>())
            foreach(var action in Actions(scheme))
            {
                if(read(StorageKey(scheme,action)) is not {} text)continue;
                var parsed=new List<InputBinding>();
                foreach(var token in text.Split(' ',StringSplitOptions.RemoveEmptyEntries))
                    if(InputBinding.TryParse(token,out var binding)&&CanAssign(scheme,binding)&&!parsed.Contains(binding)&&parsed.Count<SlotsPerAction)
                        parsed.Add(binding);
                if(parsed.Count==0&&text.Trim().Length>0)continue;
                _bindings[(scheme,action)]=parsed;
            }
        foreach(var scheme in Enum.GetValues<BindingScheme>())
        {
            var seen=new HashSet<InputBinding>();
            foreach(var other in Group(scheme).Where(s=>s<scheme))foreach(var action in Actions(other))seen.UnionWith(_bindings[(other,action)]);
            foreach(var action in Actions(scheme))_bindings[(scheme,action)].RemoveAll(binding=>!seen.Add(binding));
        }
        Changed?.Invoke();
    }

    private static IEnumerable<BindingScheme> Group(BindingScheme scheme)=>IsKeyboard(scheme)?[BindingScheme.Keyboard1,BindingScheme.Keyboard2]:[scheme];

    private void ResetSilently(BindingScheme scheme)
    {
        foreach(var action in Actions(scheme))_bindings[(scheme,action)]=_defaults(scheme,action).Take(SlotsPerAction).ToList();
    }
}
