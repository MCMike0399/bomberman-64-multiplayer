using Bomber.Game.Simulation.Rules;
using Godot;
using BlastCircuit.Rendering;
using static BlastCircuit.Rendering.ArtGeometry;

namespace BlastCircuit.Arena.Stages;

public partial class TempleStageView
{
    private const float GutterOuterWaterline = -.96f;

    private void BuildCopperLockEnds(Material brick,Material cream,Material verdigris,Material brass,Material dark,Material mosaic)
    {
        var water=_gutterWater??throw new InvalidOperationException("Build the lock water before its channel ends.");
        // The full gate opening continues into a short real channel. Walls
        // and machine pedestals form one body with the lock, including on Low.
        foreach(int side in new[]{-1,1})
        {
            float x=side<0?-1.45f:Width+1.45f,endX=side<0?-3.35f:Width+3.35f;
            RoundedBox(this,new(x,-.7f,Depth/2f),new(4f,1.25f,Depth-1.4f),brick,.22f).Name="CopperLockChannelStub";
            Box(this,new(x,-.11f,Depth/2f),new(3.85f,.1f,Depth-2.8f),mosaic,.035f);
            foreach(float bankZ in new[]{1.3f,Depth-1.3f})
            {
                RoundedBox(this,new(x,-.17f,bankZ),new(4.0f,1.2f,.58f),brick,.2f);
                RoundedBox(this,new(x,.43f,bankZ),new(4.08f,.18f,.62f),cream,.65f);
            }
            // Low end-wall sections meet the arch/spillway opening directly.
            foreach(int end in new[]{-1,1})
            {
                float segment=(Depth-2.6f-3f)/2,z=end<0?1.3f+segment/2:Depth-1.3f-segment/2;
                RoundedBox(this,new(endX,-.15f,z),new(.8f,1.6f,segment),brick,.18f);
                RoundedBox(this,new(endX,.67f,z),new(.88f,.16f,segment+.08f),cream,.6f);
            }
            float gearZ=Depth/2f;
            RoundedBox(this,new(endX,.15f,gearZ-.65f),new(.95f,2.15f,1.2f),verdigris,.24f).Name="CopperLockAxlePedestal";
            RoundedBox(this,new(endX,.23f,gearZ-2.6f),new(1.15f,1.35f,1.15f),brick,.22f).Name="CopperLockCounterweightSeat";
            GutterWaterPlane(this,side<0?"CopperLockStubWaterWest":"CopperLockStubWaterEast",
                side<0?-3f:Width-1,side<0?1:Width+3f,1.6f,Depth-1.6f,.035f,water,14);
        }
        var culvert=Prop(this,"CopperLockInflow",new(-3.35f,-.05f,Depth/2f));
        culvert.Basis=PresentationMath.Rotation(new(0,Mathf.Pi/2,0));
        var arch=new SurfaceTool();arch.Begin(Mesh.PrimitiveType.Triangles);
        const int segments=16;const float outer=1.43f,inner=1.04f,depth=.56f,spring=.75f;
        Vector3 At(int i,float radius,float z)
        {
            var (sin,cos)=PresentationMath.SinCos(i*Mathf.Pi/segments);
            return new(cos*radius,spring+sin*radius,z);
        }
        for(int i=0;i<segments;i++)
        {
            foreach(float z in new[]{-depth,depth})
            {
                var a=At(i,outer,z);var b=At(i+1,outer,z);var c=At(i+1,inner,z);var d=At(i,inner,z);
                var normal=z>0?Vector3.Back:Vector3.Forward;
                GutterFlatTriangle(arch,a,b,c,normal);GutterFlatTriangle(arch,a,c,d,normal);
            }
            foreach(float radius in new[]{outer,inner})
            {
                var a=At(i,radius,-depth);var b=At(i+1,radius,-depth);var c=At(i+1,radius,depth);var d=At(i,radius,depth);
                var normal=(a+b)*.5f-new Vector3(0,spring,0);normal.Z=0;normal=normal.Normalized()*(radius==outer?1:-1);
                GutterFlatTriangle(arch,a,b,c,normal);GutterFlatTriangle(arch,a,c,d,normal);
            }
        }
        arch.Index();culvert.AddChild(new MeshInstance3D{Name="CopperLockCulvertArch",Mesh=arch.Commit(),MaterialOverride=cream});
        foreach(int side in new[]{-1,1})
            RoundedBox(culvert,new(side*(outer+inner)/2,spring/2,0),new(outer-inner,spring,depth*2),cream,.2f);
        var mouth=new List<Vector2>{new(-inner,0),new(inner,0),new(inner,spring)};
        for(int i=1;i<=segments;i++)
        {
            var (sin,cos)=PresentationMath.SinCos(i*Mathf.Pi/segments);
            mouth.Add(new(cos*inner,spring+sin*inner));
        }
        Plate(culvert,new(0,0,-.36f),mouth.ToArray(),.12f,dark).Name="CopperLockCulvertDepth";
        RoundedBox(culvert,new(0,-.15f,.35f),new(3.35f,.3f,2.35f),brick,.2f);
        culvert.AddChild(new MeshInstance3D{Name="CopperLockInflowWater",Mesh=GutterPlane(-1.03f,1.03f,-.23f,1.35f,6),
            MaterialOverride=_gutterWater,Position=new(0,.22f,0),CastShadow=GeometryInstance3D.ShadowCastingSetting.Off});
        GutterRing(culvert,new(0,1.44f,.64f),.24f,.09f,brass);

        var spillway=Prop(this,"CopperLockCurvedSpillway",new(Width+3f,0,Depth/2f));
        var waterSurface=new SurfaceTool();waterSurface.Begin(Mesh.PrimitiveType.Triangles);
        const int spillSteps=20;const float spillLength=1.75f,spillWidth=1.42f;
        Vector3 Spill(int step,float z)
        {
            float t=step/(float)spillSteps;
            return new(t*spillLength,.035f-.9f*t*t*(3-2*t),z);
        }
        for(int i=0;i<spillSteps;i++)
        {
            var a=Spill(i,-spillWidth);var b=Spill(i+1,-spillWidth);var c=Spill(i+1,spillWidth);var d=Spill(i,spillWidth);
            GutterFlatTriangle(waterSurface,a,b,c,Vector3.Up);GutterFlatTriangle(waterSurface,a,c,d,Vector3.Up);

        }
        waterSurface.Index();
        spillway.AddChild(new MeshInstance3D{Name="CopperLockCurvedWeirWater",Mesh=waterSurface.Commit(),MaterialOverride=_gutterWater,
            CastShadow=GeometryInstance3D.ShadowCastingSetting.Off});
        RoundedBox(spillway,new(.9f,-1.15f,0),new(2.3f,.3f,3.4f),brick,.2f);
    }

    private void BuildCopperLockCoreWater()
    {
        // A separate material and physical center keep the darker outer
        // channel distinct. Its local High variant reduces undersampling
        // on cream tower reflections without changing other stages.
        _gutterOceanWater=new ShaderMaterial{Shader=ArtMaterials.GutterOceanShaderFor(GraphicsQuality.Current),RenderPriority=-16};
        _gutterOceanWater.SetShaderParameter("seabed_height",-3.2f);
        _gutterOceanWater.SetShaderParameter("wind_strength",.35f);
        GutterWaterPlane(this,"CopperLockOuterWater",-55,Width+55,-55,Depth+55,GutterOuterWaterline,_gutterOceanWater,90);
        Box(this,new(Width/2f,-3.2f,Depth/2f),new(150,.05f,150),ArtMaterials.HiddenSeabed(new("254c47"),.94f)).Name="CopperLockSeabed";
    }

    private void ApplyGutterOceanLighting()
    {
        if(_gutterOceanWater==null||_lighting==null)return;
        _lighting.ApplyWater(_gutterOceanWater);
        // A darker outer channel separates it from the shallow jade court,
        // including the opaque Low tier. It remains real shared-preset water.
        foreach(string name in new[]{"deep_color","surface_color"})
        {
            Color color=_gutterOceanWater.GetShaderParameter(name).AsColor();
            _gutterOceanWater.SetShaderParameter(name,color.Darkened(.23f));
        }
    }

    private void BuildGutterExterior()
    {
        var brick=_art.Color(new("714c52"),.9f);
        var coping=_art.Color(new("c4b99e"),.86f);
        var patina=_art.Color(new("55746c"),.84f);
        var bank=Prop(this,"LockkeeperServiceBank",new(-4.75f,-.80f,Depth*.67f));
        Box(bank,new(0,-.62f,0),new(2.5f,1.16f,4.0f),brick,.18f);
        Box(bank,new(0,.01f,0),new(2.54f,.18f,4.03f),coping,.12f);
        Box(bank,new(-.18f,.87f,.29f),new(1.38f,1.66f,2.28f),brick,.13f);
        Box(bank,new(-.17f,1.77f,.29f),new(1.69f,.20f,2.53f),patina,.09f);
        Box(bank,new(-.18f,1.94f,.32f),new(1.38f,.20f,2.2f),patina,.07f);
        var windows=NightGlass(new("5b736f"),new("ffc284"),1.22f);
        Box(bank,new(.54f,.92f,.62f),new(.06f,.51f,.50f),windows,.012f);
        Box(bank,new(-.18f,.98f,1.44f),new(1.08f,.73f,.10f),patina,.046f);
        for(int pane=-1;pane<=1;pane++)
            Box(bank,new(-.18f+pane*.31f,.98f,1.50f),new(.24f,.53f,.04f),windows,.019f);
        NightPool(bank,"LockkeeperWindowLight",new(-.18f,1.01f,1.93f),.92f,2.68f);
        Box(bank,new(-.05f,.36f,-1.48f),new(1.12f,.48f,.81f),patina,.10f);
        Box(bank,new(.01f,.65f,-1.48f),new(1.18f,.16f,.85f),coping,.06f);
        foreach(float z in new[]{-1.9f,1.9f})
            Box(bank,new(.99f,.25f,z),new(.18f,.54f,.19f),patina,.035f);

        var foam=_art.Color(new("a8c5b8"),.88f);
        BuildLockkeeperFeed(bank,patina,coping);
        BuildGutterHarbor();
        var outfall=Prop(_scenery!,"LockOutfallWhitewater",new(Width+4.7f,-.925f,Depth*.5f));
        for(int i=0;i<10;i++)
        {
            float z=(i-4.5f)*.295f;
            var bubble=Bead(outfall,new(0,0,z),Vector3.One,foam);
            bubble.CastShadow=GeometryInstance3D.ShadowCastingSetting.Off;
            float phase=i*.177f;
            _sceneryMotion.Add(t=>
            {
                float age=(t*.63f+phase)%1;
                bubble.Position=new(age*1.72f,0,z*(.77f+age*.71f));
                float size=Mathf.Sin(age*Mathf.Pi);
                bubble.Scale=new(.53f*size,.023f,.21f*size);
            });
        }
    }

    private void BuildLockkeeperFeed(Node3D bank,Material copper,Material pale)
    {
        var pipe=Prop(bank,"LockkeeperIntakePipe",new(.42f,.64f,-.54f));
        ShipLathe(pipe,Vector3.Zero,[(-.48f,.19f),(.36f,.19f)],copper,"lockkeeper-pipe-vertical");
        Bead(pipe,new(0,.36f,0),Vector3.One*.38f,copper).Name="LockkeeperPipeElbow";
        var spout=ShipLathe(pipe,new(0,.36f,-.17f),
            [(-.69f,.18f),(.10f,.18f)],copper,"lockkeeper-pipe-outlet");
        PresentationMath.Orient(spout,new(Mathf.Pi/2,0,0));
        var collar=ShipLathe(pipe,new(0,.36f,-.78f),[(-.08f,.201f),(.08f,.201f)],pale,"lockkeeper-collar");
        PresentationMath.Orient(collar,new(Mathf.Pi/2,0,0));
        Bead(pipe,new(0,.36f,-.862f),new(.28f,.28f,.028f),_art.Color(new("304c45"),.9f)).Name="LockkeeperPipeMouth";

        var at=bank.Position+pipe.Position+new Vector3(0,.36f,-.85f);
        var paint=_art.Color(new("8cafaa"),.69f);
        var sheet=Bead(_scenery!,at+new Vector3(0,-.38f,-.045f),new(.19f,.74f,.15f),paint);
        sheet.Name="LockkeeperFeedWater";
        sheet.CastShadow=GeometryInstance3D.ShadowCastingSetting.Off;
        var foam=Bead(_scenery!,new(at.X,-.926f,at.Z-.12f),new(.46f,.024f,.54f),paint);
        foam.CastShadow=GeometryInstance3D.ShadowCastingSetting.Off;
        _sceneryMotion.Add(t=>
        {
            float pulse=Mathf.SmoothStep(.03f,.25f,t%4.9f)*(1-Mathf.SmoothStep(.85f,1.45f,t%4.9f));
            float flow=Math.Abs(_gutterFlow)/GutterRules.CurrentSpeed;
            sheet.Visible=flow>.08f&&pulse>.045f;
            foam.Visible=sheet.Visible;
            sheet.Scale=new(.19f*pulse,.74f,.15f*pulse);
            foam.Scale=new(.33f+.33f*pulse,.024f,.39f+.32f*pulse);
        });
    }
}
