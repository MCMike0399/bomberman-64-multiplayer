using Godot;
using Bomber.Client.Sessions;
using Bomber.Game.Matches;
using Bomber.Game.Simulation.Rules;
using Bomber.Game.Simulation.Stages;
using BlastCircuit.Arena;
using BlastCircuit.Arena.Stages;

namespace BlastCircuit.Testing;

public partial class PlaytestDriver
{
    private async Task UpAndDownTour()
    {
        Input(0,default);Input(1,default);Input(2,default);
        _root.StartLocal(new SessionSettings(Stage:BlastStages.UpAndDown,Bots:0),1,practice:true);
        await WaitState(s=>s.GetProperty("phase").GetInt32()==1,"Up & Down practice starts",150);
        var stage=BlastStages.Get(BlastStages.UpAndDown);
        int rearRail=stage.Spawns[0].Z,frontRail=stage.Spawns[1].Z;
        var terrain=_root.GetChildren().OfType<ArenaView>().Single().FindChildren("*","",true,false).OfType<TempleStageView>().Single();
        var stonework=terrain.GetNode<Node3D>("UpAndDownStonework");
        var intoStage=terrain.GlobalTransform.AffineInverse();
        var crownCenter=intoStage*stonework.GetNode<Node3D>("CrownMosaic").GlobalPosition;
        Check(Math.Abs(crownCenter.Z-13)<.0001f,"visible crown sits farther inside the rear rail");
        Check(!AuditDescendants(stonework).OfType<MeshInstance3D>().Any(mesh=>
            ((intoStage*mesh.GlobalTransform)*mesh.Mesh.GetAabb()).HasPoint(new Vector3(crownCenter.X,2*TempleStageView.HeightScale,crownCenter.Z))),
            "the crown has open air at middle level instead of a solid central pier");
        var ray=AuditDescendants(terrain).OfType<MeshInstance3D>().Single(n=>n.Name=="LighthouseSoftBeamEast");
        var beamArrays=ray.Mesh.SurfaceGetArrays(0);var beamVertices=beamArrays[(int)Mesh.ArrayType.Vertex].AsVector3Array();
        var beamNormals=beamArrays[(int)Mesh.ArrayType.Normal].AsVector3Array();var beamIndices=beamArrays[(int)Mesh.ArrayType.Index].AsInt32Array();
        bool beamOutward=beamIndices.Length>0&&beamVertices.All(v=>v.IsFinite());
        for(int i=0;i<beamIndices.Length;i+=3)
        {
            int a=beamIndices[i],b=beamIndices[i+1],c=beamIndices[i+2];
            beamOutward&=(beamVertices[b]-beamVertices[a]).Cross(beamVertices[c]-beamVertices[a]).Dot(beamNormals[a]+beamNormals[b]+beamNormals[c])<0;
        }
        Check(beamOutward,"owned lighthouse cone has finite clockwise outward triangles without disabling culling");
        var sconces=AuditDescendants(terrain).OfType<Node3D>().Where(n=>n.Name=="WestPierSconce"||n.Name=="EastPierSconce").ToArray();
        Check(sconces.Length==2&&sconces.SelectMany(n=>n.GetChildren().OfType<MeshInstance3D>()).All(n=>
            ((terrain.GlobalTransform.AffineInverse()*n.GlobalTransform)*n.Mesh.GetAabb()).End.Y<2*TempleStageView.HeightScale),
            "both core pier-head sconces remain below the tier-two standing surface");
        foreach(var (x,z,tier) in new[]{(5.5f,10.5f,2),(11.5f,rearRail+.5f,4),(11.5f,rearRail-.5f,4),
            (1.5f,12.5f,4),(10.5f,6.5f,4),(11.5f,6.5f,4),(12.5f,16.5f,4),(13.5f,16.5f,4),(12.5f,16.5f,0),(10.5f,16.5f,0)})
        {
            float top=tier*TempleStageView.HeightScale;
            var faces=AuditDescendants(terrain).OfType<MeshInstance3D>().Where(m=>m.Mesh!=null).Count(m=>
            {
                var bounds=(terrain.GlobalTransform.AffineInverse()*m.GlobalTransform)*m.Mesh.GetAabb();
                return Math.Abs(bounds.End.Y-top)<.0001f&&x>bounds.Position.X&&x<bounds.End.X&&z>bounds.Position.Z&&z<bounds.End.Z;
            });
            Check(faces==1,$"Up & Down {x},{z} has one visible paving top instead of coplanar slab faces");
        }
        await Capture("up-and-down-battle-camera");
        if(!_headless)
        {
            var camera=_root.GetViewport().GetCamera3D()!;var pose=camera.Transform;
            camera.Position=new(37,31,43);camera.LookAt(new(12,1,13));
            await Capture("up-and-down-oblique-inspection");
            camera.Position=new(29,12,34);camera.LookAt(new(12,2,16));
            await Capture("up-and-down-underpasses-inspection");
            camera.Transform=pose;
        }
        async Task Go(int seat,int x,int z,float y)
        {
            bool arrived=false;
            for(int frame=0;frame<400;frame++)
            {
                var player=GrapplePlayer(seat);
                float dx=x+.5f-GrappleValue(player,"x"),dz=z+.5f-GrappleValue(player,"z");
                if(Math.Abs(dx)<.12f&&Math.Abs(dz)<.12f){arrived=true;break;}
                Input(seat,new PlayerInput(Math.Clamp(dx*5,-1,1),Math.Clamp(dz*5,-1,1)));await Frames(1);
            }
            Input(seat,default);await Frames(3);
            Check(arrived,$"P{seat+1} walks to {x},{z} through ordinary movement");
            Check(Math.Abs(GrappleValue(GrapplePlayer(seat),"y")-y)<.04f,$"Up & Down P{seat+1} reaches {x},{z} at elevation {y}");
            Check(!GrapplePlayer(seat).GetProperty("airborne").GetBoolean(),"connected stage route keeps ordinary foot support");
        }
        async Task Drop(PlayerInput input,string label)
        {
            Input(0,input);
            await WaitState(_=>GrapplePlayer(0).GetProperty("falling").GetBoolean(),label+" starts an ordinary drop",30);
            await Capture($"up-and-down-{label}-falling",0);
            await WaitState(_=>!GrapplePlayer(0).GetProperty("airborne").GetBoolean(),label+" regains foot support",45);
            Input(0,default);
            Check(GrapplePlayer(0).GetProperty("alive").GetBoolean()&&Math.Abs(GrappleValue(GrapplePlayer(0),"y")-2)<.01f,
                label+" lands alive on the middle pier");
            await Capture($"up-and-down-{label}-landed");
        }
        await Go(0,1,rearRail,4);await Go(0,1,frontRail+1,4);await Go(0,13,frontRail+1,4);
        await Go(0,13,14,4);await Go(0,12,14,4);await Go(0,12,frontRail+1,4);
        await Go(0,12,14,4);await Go(0,10,14,4);await Go(0,10,rearRail-1,4);
        await Go(0,5,rearRail-1,4);await Go(0,5,rearRail,4);
        await Drop(new PlayerInput(0,1),"rear-rail-drop");
        await Go(0,5,13,2);await Go(0,11,13,4);await Go(0,11,rearRail,4);
        await Go(0,21,rearRail,4);await Go(0,21,frontRail,4);await Go(0,18,frontRail,4);
        await Drop(new PlayerInput(0,-1),"front-rail-drop");
        await Go(0,18,13,2);await Go(0,11,13,4);await Go(0,11,rearRail,4);await Go(0,2,rearRail,4);
        foreach(int side in new[]{-1,1})
        {
            int rail=side<0?2:21;
            if(side>0)await Go(0,rail,rearRail,4);
            await Go(0,rail,12,4);
            await Drop(new PlayerInput(-side,0),$"side-drop-{side}");
            await Go(0,side<0?5:18,12,2);await Go(0,side<0?5:18,13,2);
            await Go(0,11,13,4);await Go(0,11,rearRail,4);
        }
        await Go(0,2,rearRail,4);
        await Go(0,11,rearRail,4);await Go(0,11,13,4);await Capture("up-and-down-green-crown");
        await Go(0,11,14,4);await Go(0,5,14,2);await Go(0,5,10,2);await Go(0,11,10,0);await Go(0,12,10,0);
        await UpAndDownHiddenBomberVisible(stonework,"up-and-down-low-deck");
        await Go(0,10,10,0);await Go(0,10,15,0);await Go(0,12,15,0);await Go(0,12,22,0);
        await Capture("up-and-down-low-under-ring");
        await Go(0,13,22,0);await Go(0,13,10,0);await Go(0,18,10,2);await Go(0,18,19,2);
        await UpAndDownHiddenBomberVisible(stonework,"up-and-down-pier-behind-ring");
        await Go(0,18,22,2);
        await Capture("up-and-down-pier-under-ring");
        await Go(0,18,21,2);await Go(0,11,21,0);await Go(0,11,23,0);
        await Go(0,11,9,0);await Go(0,5,9,2);await Go(0,5,21,2);
        await Go(0,11,21,0);await Go(0,11,9,0);await Go(0,18,9,2);
        await Go(0,18,21,2);
        Input(0,new PlayerInput(0,0,A:true));await Frames(2);Input(0,default);await Frames(2);
        Check(Math.Abs(State.GetProperty("bombs")[0].GetProperty("y").GetSingle()-2)<.01f,"bomb planted under the ring stays on the pier");
        await Go(0,18,23,2);
        Input(0,new PlayerInput(0,1));
        await WaitState(_=>GrapplePlayer(0).GetProperty("falling").GetBoolean(),"exposed pier edge starts a real fall",30);
        Input(0,default);await Capture("up-and-down-falling-to-water",0);
        await WaitState(s=>s.GetProperty("events").EnumerateArray().Any(e=>e.GetProperty("kind").GetString()=="death"&&e.GetProperty("reason").GetString()=="water"),"leaving the pier eliminates at the real water plane",100);
        _root.Back();await Frames(3);

        _root.StartLocal(new SessionSettings(Stage:BlastStages.UpAndDown,Bots:0,Wins:3,RoundSeconds:90,Ghosts:false),3,seed:64);
        await WaitState(s=>s.GetProperty("phase").GetInt32()==1,"normal three-human Up & Down battle starts",150);
        Check(Convert.FromBase64String(State.GetProperty("softBlocks").GetString()!).Sum(b=>System.Numerics.BitOperations.PopCount((uint)b))==36,"normal stage has thirty-six lower/middle cover blocks");
        await Capture("up-and-down-normal-cover");
        Check(AuditDescendants(_root).OfType<Node3D>().Count(n=>n.Name.ToString().StartsWith("UpAndDownBlock",StringComparison.Ordinal))==36,
            "all normal Up & Down destructible blocks use their own gray stone model");
        var block=AuditDescendants(_root).OfType<Node3D>().First(n=>n.Name.ToString().StartsWith("UpAndDownBlock",StringComparison.Ordinal));
        float blockTop=BombThrowRules.CoverHeight*TempleStageView.HeightScale;
        Check(block.GetChildren().OfType<MeshInstance3D>().Count(m=>Math.Abs((m.Transform*m.Mesh.GetAabb()).End.Y-blockTop)<.0001f)==1,
            "stone block rim owns its top without a coplanar body face");
        if(!_headless)
        {
            var camera=_root.GetViewport().GetCamera3D()!;var pose=camera.Transform;
            // Look from inside the ring; an exterior near-side camera lets the
            // high rail occlude precisely the lower block we need to inspect.
            camera.Position=new(7.5f,6.5f,20.5f);camera.LookAt(new Vector3(4.5f,3.1f,18.5f));
            await Capture("up-and-down-stone-blocks-inspection");camera.Transform=pose;
        }
        // Clear center lanes and flights stay available in ordinary cover-filled play.
        await Go(0,11,rearRail,4);await Go(0,11,13,4);await Go(0,5,13,2);await Go(0,5,14,2);
        bool Covered(int x,int z)
        {
            var bits=Convert.FromBase64String(State.GetProperty("softBlocks").GetString()!);
            int i=z*24+x;return (bits[i/8]&(1<<(i%8)))!=0;
        }
        var opening=Enumerable.Range(8,13).SelectMany(z=>new[]{4,6}.Select(x=>(X:x,Z:z)))
            .Where(c=>Math.Abs(c.Z-14)>=3&&Covered(c.X,c.Z)).OrderBy(c=>Math.Abs(c.Z-18)).First();
        await Go(0,5,opening.Z,2);
        Input(0,new PlayerInput(0,0,A:true));await Frames(2);Input(0,default);await Frames(2);
        await Go(0,5,14,2);
        await WaitState(_=>!Covered(opening.X,opening.Z),
            "ordinary bomb destroys an actual randomly placed pier stone block",120);
        Check(GrapplePlayer(0).GetProperty("alive").GetBoolean(),"clear pier aisle permits a safe retreat from the random cache");
        await Capture("up-and-down-stone-block-destroyed");
        await Go(0,5,9,2);await Go(0,11,9,0);
        int scrapeZ = Enumerable.Range(15, 5).First(z => Covered(11, z));
        await Go(0,12,9,0);await Go(0,12,scrapeZ-1,0);
        const float grazeX = 12.37f;
        float PlayerX() => GrappleValue(GrapplePlayer(0), "x");
        float PlayerZ() => GrappleValue(GrapplePlayer(0), "z");
        for (int frame = 0; frame < 90 && Math.Abs(grazeX - PlayerX()) > .01f; frame++)
        {
            Input(0, new PlayerInput(Math.Clamp((grazeX - PlayerX()) * 3f, -1, 1), 0));
            await Frames(1);
        }
        float before = PlayerX();
        Check(Math.Abs(before - grazeX) <= .01f, "P1 lines up a shallow stone-block graze");
        Input(0, new PlayerInput(0, 1));
        await WaitState(_ => PlayerZ() > scrapeZ + 1, "held forward movement clears the real low-deck block", 120);
        Input(0, default);
        var scraped = GrapplePlayer(0);
        Check(PlayerX() > before + .01f && PlayerX() < before + .09f &&
            !scraped.GetProperty("airborne").GetBoolean() && GrappleValue(scraped, "y") == 0,
            "corner scrape gently clears the stone block on the same supported deck");
        await Capture("up-and-down-stone-corner-cleared");
        await Go(2,11,rearRail,4);await Go(2,11,13,4);await Go(2,18,13,2);await Go(2,18,17,2);
        await WaitState(s=>s.GetProperty("phase").GetInt32()==2,"Up & Down reaches real timed sudden death",1300);
        Check(State.GetProperty("hurryMode").GetString()=="water"&&State.GetProperty("closedLeft").GetInt32()==0,"Up & Down floods instead of closing columns");
        await WaitState(_=>!GrapplePlayer(0).GetProperty("alive").GetBoolean(),"rising water actually eliminates the lowest-deck player",500);
        Check(GrapplePlayer(2).GetProperty("alive").GetBoolean()&&GrapplePlayer(1).GetProperty("alive").GetBoolean(),"middle and upper players outlive the lower deck");
        await CheckFloodPace(3.75f, "Up & Down");
        await Capture("up-and-down-lower-deck-flooded");
        await WaitState(_=>!GrapplePlayer(2).GetProperty("alive").GetBoolean(),"rising water reaches and eliminates the middle-pier player",1000);
        Check(GrapplePlayer(1).GetProperty("alive").GetBoolean(),"upper ring survives the middle-pier flood");
        await Capture("up-and-down-middle-piers-flooded");
        _root.Back();await Frames(3);
    }

    private async Task UpAndDownHiddenBomberVisible(Node3D stonework,string capture)
    {
        if (_headless) return;
        await Capture(capture, 8);
        using var image = Image.LoadFromFile(Path.Combine(_output, capture + ".png"));
        var camera = GetViewport().GetCamera3D()!;
        var center = TraversalModel(0).GlobalPosition;
        var pixelScale = (Vector2)image.GetSize() / camera.GetViewport().GetVisibleRect().Size;
        var first = camera.UnprojectPosition(center + new Vector3(-.55f, 1.45f, .25f)) * pixelScale;
        var last = camera.UnprojectPosition(center + new Vector3(.55f, .04f, .25f)) * pixelScale;
        int CountPinkGear(Image sample)
        {
            int count = 0;
            for (int y = (int)first.Y; y < (int)last.Y; y++)
            for (int x = (int)first.X; x < (int)last.X; x++)
            {
                var color = sample.GetPixel(x, y);
                // The white bomber's gear is pink, warmer than the violet walkways.
                if (color.R > color.B + .025f && color.R > color.G + .12f && color.B > color.G + .085f)
                    count++;
            }
            return count;
        }
        // Keep the live actor and camera still, disabling only the deck openings.
        const string openingCount = "court_cutaway_count";
        var active = AuditDescendants(stonework).OfType<MeshInstance3D>()
            .Select(mesh => mesh.MaterialOverride).OfType<ShaderMaterial>().Distinct()
            .Where(material => material.GetShaderParameter("cutaway_foreground_only").AsBool())
            .Select(material => (Material: material, Count: material.GetShaderParameter(openingCount))).ToArray();
        string control = capture + "-closed-control";
        try
        {
            foreach (var deck in active) deck.Material.SetShaderParameter(openingCount, 0);
            await Capture(control, 4);
        }
        finally
        {
            foreach (var deck in active) deck.Material.SetShaderParameter(openingCount, deck.Count);
        }
        using var closed = Image.LoadFromFile(Path.Combine(_output, control + ".png"));
        int pinkPixels = CountPinkGear(image), closedPixels = CountPinkGear(closed);
        Event("up-and-down-hidden-bomber-visibility", new {capture, actor = center.ToString(), pinkPixels, closedPixels});
        Check(pinkPixels >= closedPixels + 20, capture + " reveals the lower player's pink gear through the overhead deck");
    }
}
