using Godot;
using BlastCircuit.Rendering;
using static BlastCircuit.Rendering.ArtGeometry;

namespace BlastCircuit.Arena.Stages;

public partial class TempleStageView
{
    private StandardMaterial3D? _hollowLanternPaint;
    private Node3D? _hollowMole;
    private Node3D? _meadowWindwheel;

    private void BuildMeadowReserve()
    {
        BuildWoodlandBorder();
        var bark=_art.Color(new("6c5645"),.95f);
        var umber=_art.Color(new("8b634d"),.85f);
        var chalk=_art.Color(new("bfaf8e"),.94f);
        var leaves=_art.Color(new("4e6b43"),.96f);
        var tips=_art.Color(new("71894e"),.93f);
        var roof=_art.Color(new("6e4435"),.91f);
        var foliage=new Vector3(1.48f,1.00f,1.40f);
        foreach(var (x,z,scale) in new[]{(-3.9f,5.2f,1.06f),(-3.2f,7.4f,.86f),(-4.45f,9.6f,1.18f),
            (Width+2.8f,11.5f,1.05f),(Width+3.2f,14.0f,.93f),(Width+4.45f,16.6f,1.21f)})
        {
            var tree=PresentationMath.Orient(Prop(this,"MeadowPollard",new(x,HollowLandscapeHeight(x,z),z),scale:scale),new(0,x*.38f,0));
            PresentationMath.Orient(Box(tree,new(0,.53f,0),new(.34f,1.12f,.37f),bark,.081f),new(0,0,-.13f));
            foreach(float side in new[]{-1,1})
            {
                PresentationMath.Orient(Box(tree,new(side*.24f,.98f,side*.06f),new(.19f,.71f,.20f),bark,.047f),new(0,0,side*-.57f));
                Bead(tree,new(side*.47f,1.27f,side*.15f),foliage,leaves);
                Bead(tree,new(side*.32f,1.64f,.13f),foliage*.80f,tips);
            }
            Bead(tree,new(0,1.80f,-.21f),foliage*.87f,leaves);
        }

        var pump=PresentationMath.Orient(Prop(this,"MeadowWindPump",new(Width+2.95f,HollowLandscapeHeight(Width+2.95f,6.3f),6.3f)),new(0,-.18f,0));
        Box(pump,new(0,.11f,0),new(2.12f,.23f,1.91f),chalk,.13f);
        Box(pump,new(0,.70f,0),new(1.71f,1.10f,1.49f),umber,.10f);
        Box(pump,new(0,.62f,.761f),new(.48f,.89f,.046f),bark,.03f);
        var hutGlass=NightGlass(new("3f4a47"),new("f2bd70"),1.25f);
        foreach(int side in new[]{-1,1})
        {
            Box(pump,new(side*.56f,.82f,.752f),new(.36f,.34f,.04f),bark,.02f);
            Box(pump,new(side*.56f,.82f,.768f),new(.26f,.24f,.03f),hutGlass,.015f).Name="MeadowPumpWindow";
        }
        Box(pump,new(.38f,1.16f,.86f),new(.05f,.05f,.26f),bark,.01f).Name="MeadowPumpLanternBracket";
        Box(pump,new(.38f,1.02f,.97f),new(.17f,.22f,.17f),hutGlass,.03f).Name="MeadowPumpLantern";
        Box(pump,new(.38f,1.15f,.97f),new(.22f,.05f,.22f),bark,.015f);
        NightPool(pump,"MeadowPumpLanternLight",new(.30f,1.0f,1.35f),1.15f,3.6f);
        foreach(int side in new[]{-1,1})
        {
            PresentationMath.Orient(Box(pump,new(side*.44f,1.35f,0),new(1.11f,.17f,1.80f),roof,.031f),new(0,0,-side*.44f));
            PresentationMath.Orient(Box(pump,new(side*.56f,1.84f,-.22f),new(.135f,1.26f,.15f),bark,.035f),new(.14f,0,side*.29f));
        }
        Box(pump,new(0,2.39f,-.22f),new(.76f,.24f,.67f),chalk,.05f);
        _meadowWindwheel=Prop(pump,"MeadowPumpWheel",new(0,2.42f,.14f));
        Bead(_meadowWindwheel,Vector3.Zero,new(.48f,.48f,.25f),umber);
        for(int i=0;i<6;i++)
        {
            var blade=Prop(_meadowWindwheel,"PumpVane",Vector3.Zero);
            PresentationMath.Orient(blade,new(0,0,i*Mathf.Tau/6));
            Box(blade,new(0,.72f,0),new(.10f,1.38f,.1f),bark);
            Box(blade,new(.095f,1.00f,.03f),new(.27f,.66f,.10f),chalk,.036f);
        }

        var flower=_art.Color(new("c4ac74"),.90f);
        var seed=_art.Color(new("9c8666"),.94f);
        foreach(int side in new[]{-1,1})
        for(int i=0;i<16;i++)
        {
            float z=3.8f+i*.77f;
            float x=(side<0?0:Width)+side*(1.88f+.58f*PresentationMath.Sin(i*.61f));
            float y=HollowLandscapeHeight(x,z);
            Bead(this,new(x,y+.07f,z),new(.48f,.28f,.56f),leaves);
            Bead(this,new(x-.12f,y+.21f,z+.08f),new(.13f,.13f,.14f),i%3==0?seed:flower);
            Bead(this,new(x+.15f,y+.23f,z-.11f),new(.13f,.13f,.14f),flower);
        }
        var track=Prop(this,"MeadowServiceTrack",Vector3.Zero);
        for(int step=0;step<12;step++)
        {
            float z=3.7f+step*.74f;
            float x=-2.75f+.29f*PresentationMath.Sin(z*.56f);
            var stone=Bead(track,new(x,HollowLandscapeHeight(x,z)+.015f,z),new(.56f,.11f,.44f),chalk);
            PresentationMath.Orient(stone,new(0,step*2.4f,0));
        }
        var gate=PresentationMath.Orient(Prop(this,"MeadowReserveGate",new(-2.85f,HollowLandscapeHeight(-2.85f,5.0f),5.0f)),new(0,-.36f,0));
        foreach(float x in new[]{-.65f,.65f})
            Box(gate,new(x,.52f,0),new(.12f,1.04f,.14f),bark,.035f);
        foreach(float y in new[]{.29f,.58f,.86f})
            Box(gate,new(0,y,0),new(1.27f,.12f,.11f),umber,.023f);
        PresentationMath.Orient(Box(gate,new(0,.55f,.055f),new(1.25f,.10f,.075f),bark,.019f),new(0,0,.44f));
    }

    private void BuildFieldOfGrassExterior()
    {
        var hay=new Node3D{Name="HayRick",Position=new(-.95f,HollowLandscapeHeight(-.95f,10.2f),10.2f)};_scenery!.AddChild(hay);
        var mesh=new SurfaceTool();mesh.Begin(Mesh.PrimitiveType.Triangles);
        const int sides=12;var rings=new Vector3[4,sides];
        for(int row=0;row<4;row++)for(int i=0;i<sides;i++)
        {
            var(s,c)=PresentationMath.SinCos(i*Mathf.Tau/sides);
            float radius=row==0?.67f:row==1?.72f:row==2?.50f:.23f;
            float y=row==0?.02f:row==1?.30f:row==2?.65f:.90f;
            rings[row,i]=new(c*radius+row*.035f,y,s*radius*.74f);
        }
        for(int i=0;i<sides;i++)
        {
            int j=(i+1)%sides;
            for(int row=0;row<3;row++)HollowQuad(mesh,rings[row,i],rings[row,j],rings[row+1,j],rings[row+1,i],(rings[row,i]+rings[row,j])/2-new Vector3(0,.4f,0));
            HollowTriangle(mesh,new(.105f,.90f,0),rings[3,i],rings[3,j],Vector3.Up);
            HollowTriangle(mesh,new(0,.02f,0),rings[0,j],rings[0,i],Vector3.Down);
        }
        mesh.Index();hay.AddChild(new MeshInstance3D{Name="HollowHayRickMesh",Mesh=mesh.Commit(),MaterialOverride=_art.Color(new("b2a15c"),.98f)});
        const float x=-2.9f,z=12.4f;
        float ground=HollowLandscapeHeight(x,z);
        Butterfly(_scenery,new(x,ground,z),.71f,new("b29869"),.4f,1.4f);
        Butterfly(_scenery,new(x-.47f,ground,z+1.23f),.57f,new("a89574"),2.9f,1.25f);

        BuildFireflies(new(-2.55f,HollowLandscapeHeight(-2.55f,12.8f)+1.14f,12.8f),
            new(Width+2.34f,HollowLandscapeHeight(Width+2.34f,11.2f)+.98f,11.2f));

        var wool=_art.Color(new("f7eed8"),.94f);
        var hoof=_art.Color(new("53454a"),.88f);
        foreach(var (sx,sz,yaw,size) in new[]{(-1.80f,13.5f,.82f,1f),(-1.29f,15.30f,-.87f,.77f)})
        {
            var sheep=Prop(_scenery,"GrazingSheep",new(sx,HollowLandscapeHeight(sx,sz),sz),yaw,size);
            foreach(int side in new[]{-1,1})
            {
                foreach(float foot in new[]{-.34f,.34f})
                    Bead(sheep,new(side*.22f,.19f,foot),new(.17f,.55f,.18f),hoof);
                Bead(sheep,new(0,.66f,side*.28f),new(.92f,.85f,.86f),wool);
            }
            Bead(sheep,new(0,.68f,0),new(1.04f,.95f,.86f),wool);
            var neck=Prop(sheep,"GrazingHead",new(0,.67f,.48f));
            Bead(neck,new(0,.01f,.30f),new(.54f,.52f,.62f),hoof);
            Bead(neck,new(0,.25f,.25f),new(.57f,.28f,.45f),wool);
            foreach(int side in new[]{-1,1})
            {
                Bead(neck,new(side*.31f,.12f,.21f),new(.32f,.14f,.18f),hoof);
                Bead(neck,new(side*.15f,.056f,.546f),Vector3.One*.07f,wool);
            }
            _sceneryMotion.Add(t=>neck.Basis=PresentationMath.Rotation(new(
                .94f-.97f*Mathf.SmoothStep(.40f,.94f,PresentationMath.Sin(t*.72f+sz*2)),.24f*PresentationMath.Sin(t*.85f),0)));
        }
    }

    private void BuildHollowStile()
    {
        if(!IncludeScenery)return;
        var stile=new Node3D{Name="HollowStile",Position=new(-1.05f,HollowLandscapeHeight(-1.05f,8.9f),8.9f),Basis=PresentationMath.Rotation(new(.03f,.15f,.12f))};AddChild(stile);
        var wood=_art.Toy(new("705039"),.9f);
        foreach(float x in new[]{-.5f,.5f})RoundedBox(stile,new(x,.6f,0),new(.18f,1.2f,.18f),wood,.7f);
        foreach(float y in new[]{.3f,.65f,1.0f})RoundedBox(stile,new(0,y,0),new(1.25f,.16f,.15f),wood,.7f);
        _hollowLanternPaint=new StandardMaterial3D{AlbedoColor=new("eab366"),EmissionEnabled=true,Emission=new("ffb450"),
            EmissionEnergyMultiplier=.08f,Roughness=.8f,ShadingMode=BaseMaterial3D.ShadingModeEnum.Unshaded,DisableFog=true};
        RoundedBox(stile,new(.46f,.95f,.16f),new(.28f,.38f,.25f),_hollowLanternPaint,.7f).Name="HollowStileLantern";
        _hollowLantern=new OmniLight3D{Name="HollowLanternLight",Position=new(.46f,1.05f,.28f),LightColor=new("ffb65c"),LightEnergy=0,OmniRange=3.0f,ShadowEnabled=false};stile.AddChild(_hollowLantern);
    }

    private void ApplyHollowLanternLighting(StageLighting? lighting)
    {
        bool night=lighting?.Label=="Night";
        if(_hollowLanternPaint is not null)_hollowLanternPaint.EmissionEnergyMultiplier=night?1.15f:.08f;
        if(_hollowLantern is not null)_hollowLantern.LightEnergy=night&&GraphicsQuality.Current!=GraphicsPreset.Low?1.1f:0;
    }

    private void BuildHollowBurrowPeek()
    {
        if(!IncludeScenery)return;
        float burrow=Width/2f+.3f;
        Bead(this,new(burrow,-1.45f,Depth+.28f),new(1.10f,.34f,.68f),_art.Color(new("9b6a45"),.98f)).Name="HollowBurrowMound";
        _hollowMole=new Node3D{Name="HollowBurrowMole",Position=new(burrow,-.89f,Depth+.40f)};AddChild(_hollowMole);
        var fur=_art.Toy(new("79563e"),.92f);var cream=_art.Toy(new("d2b68c"),.94f);
        Bead(_hollowMole,Vector3.Zero,new(.72f,.58f,.56f),fur).Name="HollowMoleHead";
        Bead(_hollowMole,new(0,-.045f,.26f),new(.31f,.20f,.20f),cream).Name="HollowMoleMuzzle";
        Bead(_hollowMole,new(0,.005f,.36f),new(.14f,.10f,.09f),_art.Toy(new("b67d68"),.9f));
        foreach(float x in new[]{-.16f,.16f})
        {
            Bead(_hollowMole,new(x,.12f,.235f),new(.115f,.13f,.065f),_art.Color(new("e9d8b7"),.95f));
            Bead(_hollowMole,new(x,.12f,.27f),new(.05f,.065f,.025f),_art.Color(new("352d26"),.95f));
        }
        foreach(float x in new[]{-.30f,.30f})Bead(_hollowMole,new(x,-.24f,.20f),new(.16f,.13f,.15f),cream);
    }

    private void ProcessHollowBurrowPeek()
    {
        if(_hollowMole is null)return;
        float phase=_fieldClock%24;
        float peek=Math.Clamp(1-HollowSmooth(6,8,phase)+HollowSmooth(22,24,phase),0,1);
        // Retraction passes behind the existing opaque cut face. The whole
        // creature stays below the lowest gameplay plane and has no collision.
        _hollowMole.Position=new(Width/2f+.3f+PresentationMath.Sin(_fieldClock*.65f)*.025f,-.94f+peek*.05f,Depth-.30f+peek*.70f);
        _hollowMole.Basis=PresentationMath.Rotation(new(0,PresentationMath.Sin(_fieldClock*.45f)*.10f,0));
    }
}
