using BlastCircuit.Rendering;
using Godot;
using static BlastCircuit.Rendering.ArtGeometry;

namespace BlastCircuit.Arena.Stages;

public partial class TempleStageView
{
    private readonly List<ShaderMaterial> _woodlandCanopyPaint=[];

    private void BuildWoodlandBorder()
    {
        var woodland=Prop(this,"MeadowWoodland",Vector3.Zero);
        var bark=_art.Color(new("524b3b"),.91f);
        var moss=_art.Color(new("516347"),.95f);
        var leafShadow=_art.Foliage(new("344f41"));
        var leafSun=_art.Foliage(new("55734a"));
        var pineShadow=_art.Foliage(new("304941"));
        var pineSun=_art.Foliage(new("426454"));
        _woodlandCanopyPaint.AddRange([leafShadow,leafSun,pineShadow,pineSun]);

        // The left grove wraps the working track. The right grove leaves a
        // wider gap at the wind pump, and the far crowns break around the valley.
        (float X,float Z,float Scale,bool Fir)[] trees=
        [
            (-4.8f,2.7f,1.10f,false),(-5.3f,5.4f,.98f,true),(-6.4f,7.1f,1.32f,false),
            (-5.9f,10.05f,1.12f,true),(-4.75f,13.45f,1.21f,false),(-3.55f,16.1f,.84f,false),
            (-5.20f,17.3f,.81f,true),
            (Width+3.7f,1.95f,1.25f,false),(Width+5.7f,4.45f,1.10f,true),
            (Width+5.9f,8.6f,1.16f,true),(Width+4.35f,11.8f,1.36f,false),
            (Width+3.62f,14.5f,1.03f,true),(Width+3.86f,16.65f,1.08f,false),
            (Width+5.6f,17.3f,.84f,true),
            (1.4f,-3.75f,1.27f,true),(4.6f,-1.85f,1.31f,false),(7.7f,-3.6f,1.02f,false),
            (Width-7.5f,-3.9f,1.13f,false),(Width-4.9f,-2.0f,1.19f,false),
            (Width-1.75f,-4.1f,1.18f,true)
        ];
        int index=0;
        foreach(var (x,z,scale,fir) in trees)
        {
            var tree=PresentationMath.Orient(Prop(woodland,fir?"WoodlandSpire":"WoodlandBroadleaf",
                new(x,HollowLandscapeHeight(x,z)-.09f,z),scale:scale),new(0,index++*2.39996f,0));
            var trunk=ShipLathe(tree,Vector3.Zero,
                [(-.16f,.35f),(.25f,.28f),(.75f,.19f),(1.91f,.11f),(2.41f,.10f)],
                bark,"meadow-woodland-trunk");
            trunk.Basis=PresentationMath.Rotation(new(0,.12f,fir?.045f:-.09f));
            if(fir)
            {
                var first=ShipLathe(tree,new(0,.47f,0),
                    [(0,.31f),(.30f,.84f),(.50f,.91f),(.74f,.75f),(1.64f,.23f),(1.81f,.10f)],
                    pineShadow,"meadow-woodland-fir-base");
                first.Scale=new(1,1,1.17f);
                var tip=ShipLathe(tree,new(.04f,1.58f,.02f),
                    [(0,.36f),(.29f,.66f),(.52f,.59f),(1.22f,.28f),(1.54f,.075f),(1.62f,.015f)],
                    pineSun,"meadow-woodland-fir-tip");
                tip.Basis=PresentationMath.Rotation(new(.065f,0,-.065f));
                first.CastShadow=tip.CastShadow=GeometryInstance3D.ShadowCastingSetting.Off;
            }
            else
            {
                PresentationMath.Orient(Box(tree,new(-.33f,1.53f,.08f),new(.21f,1.09f,.22f),bark,.077f),new(.1f,0,.62f));
                PresentationMath.Orient(Box(tree,new(.31f,1.67f,-.13f),new(.18f,1.12f,.18f),bark,.064f),new(-.32f,0,-.51f));
                AddWoodlandCrown(tree,new(-.55f,2.04f,.26f),new(1.64f,1.13f,1.40f),leafShadow,.21f);
                AddWoodlandCrown(tree,new(.59f,2.18f,-.29f),new(1.57f,1.26f,1.42f),leafShadow,2.1f);
                AddWoodlandCrown(tree,new(.03f,2.55f,-.05f),new(1.96f,1.37f,1.77f),leafSun,1.27f);
                AddWoodlandCrown(tree,new(-.47f,2.51f,.50f),new(1.05f,.86f,1.02f),leafSun,3.3f);
            }
            var ground=Bead(tree,new(.10f,-.01f,.12f),new(1.76f,.29f,1.46f),moss);
            ground.CastShadow=GeometryInstance3D.ShadowCastingSetting.Off;
        }

        var fernPaint=_art.Color(new("65814d"),.92f);
        var understory=_art.Color(new("3d563b"),.96f);
        foreach(var (x,z,spread) in new[]{(-3.9f,10.7f,.97f),(-3.3f,14.6f,1.20f),(-3.45f,17.2f,1.10f),
            (Width+3.5f,9.8f,1.07f),(Width+3.2f,12.7f,1.08f),(Width+3.2f,17.4f,1.14f)})
        {
            var shrub=PresentationMath.Orient(Prop(woodland,"WoodlandUnderstory",new(x,HollowLandscapeHeight(x,z),z),scale:spread),new(0,z*.65f,0));
            Bead(shrub,new(0,.28f,0),new(1.57f,.78f,1.32f),understory).CastShadow=GeometryInstance3D.ShadowCastingSetting.Off;
            Bead(shrub,new(-.42f,.23f,-.14f),new(.97f,.51f,.89f),fernPaint).CastShadow=GeometryInstance3D.ShadowCastingSetting.Off;
            Bead(shrub,new(.36f,.32f,.28f),new(1.01f,.61f,1.06f),leafShadow).CastShadow=GeometryInstance3D.ShadowCastingSetting.Off;
        }
        foreach(var (x,z) in new[]{(-4.1f,7.65f),(-4.0f,11.4f),(-3.95f,15.3f),
            (Width+3.85f,9.4f),(Width+4.03f,13.0f),(Width+3.6f,16.8f),(5.7f,-2.1f),(Width-6.7f,-1.9f)})
        {
            var fern=PresentationMath.Orient(Prop(woodland,"WoodlandFern",new(x,HollowLandscapeHeight(x,z),z)),new(0,x*.7f,0));
            for(int leaf=0;leaf<4;leaf++)
            {
                var (sin,cos)=PresentationMath.SinCos(leaf*Mathf.Tau/4+.28f);
                var frond=Bead(fern,new(sin*.23f,.23f,cos*.23f),new(.24f,.17f,.64f),fernPaint);
                frond.Basis=PresentationMath.Rotation(new(-.60f,leaf*Mathf.Tau/4+.28f,0),frond.Scale);
                frond.CastShadow=GeometryInstance3D.ShadowCastingSetting.Off;
            }
        }
    }

    private void AddWoodlandCrown(Node3D tree,Vector3 at,Vector3 scale,Material leaves,float yaw)
    {
        var crown=new MeshInstance3D{Name="WoodlandCrown",Mesh=OrchardCrownMesh(),Position=at,
            MaterialOverride=leaves,CastShadow=GeometryInstance3D.ShadowCastingSetting.Off,
            Basis=PresentationMath.Rotation(new(.09f,yaw,-.12f),scale)};
        tree.AddChild(crown);
    }
}
