using Godot;
using BlastCircuit.Rendering;

namespace BlastCircuit.Arena.Stages;

/// <summary>Night-only lamps shared by every stage: window or lantern glass that
/// reads as unlit paint by day and glows warm after dark, plus an optional small
/// pool of light. The pools are off on Low, which keeps the emissive glass only.</summary>
public partial class TempleStageView
{
    private sealed record NightLampGlass(StandardMaterial3D Material,Color Day,Color Night,float Energy);
    private readonly List<NightLampGlass> _nightGlass=[];
    private readonly List<(OmniLight3D Light,float Energy)> _nightPools=[];

    /// <summary>Glass for a night lamp. Share one material across panes of the same lamp style.</summary>
    private StandardMaterial3D NightGlass(Color day,Color night,float energy=1.2f)
    {
        var material=new StandardMaterial3D{AlbedoColor=day,Roughness=.6f,EmissionEnabled=true,Emission=night,EmissionEnergyMultiplier=0};
        _nightGlass.Add(new(material,day,night,energy));
        return material;
    }

    /// <summary>A small warm, unshadowed light that only shines at Night on Medium/High.
    /// Omitted from scenery-free miniatures.</summary>
    private void NightPool(Node3D parent,string name,Vector3 position,float energy,float range,Color? color=null)
    {
        if(!IncludeScenery)return;
        var light=new OmniLight3D{Name=name,Position=position,LightColor=color??new Color("ffb860"),LightEnergy=0,
            OmniRange=range,OmniAttenuation=1.4f,ShadowEnabled=false};
        parent.AddChild(light);
        _nightPools.Add((light,energy));
    }

    private void ApplyNightLamps()
    {
        bool night=_lighting?.Label=="Night";
        foreach(var glass in _nightGlass)
        {
            glass.Material.AlbedoColor=night?glass.Night:glass.Day;
            glass.Material.EmissionEnergyMultiplier=night?glass.Energy:0;
        }
        bool pools=night&&GraphicsQuality.Current!=GraphicsPreset.Low;
        foreach(var (light,energy) in _nightPools){light.LightEnergy=pools?energy:0;light.Visible=pools;}
    }
}
