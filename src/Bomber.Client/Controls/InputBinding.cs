using System.Globalization;
namespace Bomber.Client.Controls;

/// <summary>What kind of physical input a binding names.</summary>
public enum BindingSource { Key, Mouse, PadButton, PadTrigger }

/// <summary>One physical input: a physical key, mouse button, canonical pad button or pad trigger axis.</summary>
/// <remarks>Codes are the engine's own identifiers (Godot <c>Key</c>, <c>MouseButton</c>, <c>JoyButton</c>,
/// <c>JoyAxis</c>), so saved bindings survive relabelling. Pad buttons are canonical positions, not printed letters.</remarks>
public readonly record struct InputBinding(BindingSource Source,long Code)
{
    /// <summary>The saved form, for example <c>key:74</c> or <c>trigger:5</c>.</summary>
    public override string ToString()=>Prefix(Source)+":"+Code.ToString(CultureInfo.InvariantCulture);

    public static bool TryParse(string text,out InputBinding binding)
    {
        binding=default;
        int colon=text.IndexOf(':');
        if(colon<=0)return false;
        BindingSource? source=text[..colon] switch {"key"=>BindingSource.Key,"mouse"=>BindingSource.Mouse,"button"=>BindingSource.PadButton,"trigger"=>BindingSource.PadTrigger,_=>null};
        if(source is null||!long.TryParse(text[(colon+1)..],NumberStyles.None,CultureInfo.InvariantCulture,out long code)||code<=0&&source!=BindingSource.PadButton)return false;
        binding=new(source.Value,code);
        return true;
    }

    private static string Prefix(BindingSource source)=>source switch
    {BindingSource.Key=>"key",BindingSource.Mouse=>"mouse",BindingSource.PadButton=>"button",_=>"trigger"};
}
