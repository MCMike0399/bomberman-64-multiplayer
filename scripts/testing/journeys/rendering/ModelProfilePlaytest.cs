using Godot;
using Bomber.Client.Sessions;
using Bomber.Game.Matches;
using BlastCircuit.Arena.Models;
using BlastCircuit.Arena.Effects;
using BlastCircuit.Rendering;
namespace BlastCircuit.Testing;

public partial class PlaytestDriver
{
    private async Task ModelProfiles()
    {
        _root.StartLocal(new SessionSettings(Stage:"sunken-temple",Bots:0),1,practice:true);
        await WaitState(s=>s.GetProperty("phase").GetInt32()==1,"profile practice reaches fight",150);
        var player=_root.FindChildren("*","",true,false).OfType<BomberModel>()
            .Single(m=>m.IsVisibleInTree()&&m.GetViewport()==_root.GetViewport());
        var helmet=(MeshInstance3D)player.FindChild("HelmetShell",true,false);
        var torso=(MeshInstance3D)player.FindChild("Torso",true,false);
        var headSize=helmet.Mesh.GetAabb().Size;
        var bodySize=torso.Mesh.GetAabb().Size*torso.Scale.Abs();
        Check(headSize.Z/headSize.X>=.90f,"actual helmet mesh has a near-spherical side profile");
        var shellArrays=helmet.Mesh.SurfaceGetArrays(0);
        var shellVertices=shellArrays[(int)Mesh.ArrayType.Vertex].AsVector3Array();
        var shellNormals=shellArrays[(int)Mesh.ArrayType.Normal].AsVector3Array();
        var shellBounds=helmet.Mesh.GetAabb();var shellCenter=shellBounds.GetCenter();var shellRadii=shellBounds.Size*.5f;
        bool spherical=shellVertices.Length>0,normalSound=true;
        for(int i=0;i<shellVertices.Length;i++)
        {
            var local=shellVertices[i]-shellCenter;var unit=local/shellRadii;
            spherical&=Math.Abs(unit.LengthSquared()-1)<.001f;
            normalSound&=float.IsFinite(shellNormals[i].LengthSquared())&&Math.Abs(shellNormals[i].LengthSquared()-1)<.001f&&shellNormals[i].Dot(local)>0;
        }
        Check(spherical,"actual helmet vertices follow one continuous ellipsoid without a compressed front");
        Check(normalSound,"actual spherical helmet normals remain finite unit and outward");
        Check(bodySize.Z/bodySize.X>=.88f,"actual torso mesh retains depth in side profile");
        var face=(MeshInstance3D)player.FindChild("FaceSurface",true,false);
        Check(face.Mesh.GetAabb().Size.Z>.055f,"cream face has a curved volume and returning rim");
        var arrays=face.Mesh.SurfaceGetArrays(0);
        var vertices=arrays[(int)Mesh.ArrayType.Vertex].AsVector3Array();
        var normals=arrays[(int)Mesh.ArrayType.Normal].AsVector3Array();
        var indices=arrays[(int)Mesh.ArrayType.Index].VariantType==Variant.Type.Nil?Enumerable.Range(0,vertices.Length).ToArray():arrays[(int)Mesh.ArrayType.Index].AsInt32Array();
        bool sound=indices.Length>0&&indices.Length%3==0;
        for(int i=0;i<indices.Length;i+=3)
        {
            int a=indices[i],b=indices[i+1],c=indices[i+2];
            var cross=(vertices[b]-vertices[a]).Cross(vertices[c]-vertices[a]);
            sound&=cross.LengthSquared()>1e-12f&&cross.Dot(normals[a]+normals[b]+normals[c])<0;
        }
        Check(sound,"actual curved face mesh has nondegenerate outward clockwise triangles");
        await CheckGhostGripProfile(player);
        Event("model-profile-dimensions",new {helmet=headSize.ToString(),torso=bodySize.ToString()});
        var arenaCamera=_root.GetViewport().GetCamera3D()!;
        var closeup=new Camera3D {Fov=32,Near=.05f,Far=100};_root.AddChild(closeup);closeup.MakeCurrent();
        try
        {
            foreach(var (name,x,z) in new[]{("front",0f,1f),("right",1f,0f),("back",0f,-1f),("left",-1f,0f),("three-quarter",.7071f,.7071f)})
            {
                Input(0,new PlayerInput(x,z));await Frames(4);Input(0,default);await Frames(7);
                Check(Math.Abs(Player.GetProperty("fx").GetSingle()-x)<.01&&Math.Abs(Player.GetProperty("fz").GetSingle()-z)<.01,"real movement turns character toward "+name);
                var target=player.GlobalPosition+new Vector3(0,.85f,0);
                closeup.Position=target+new Vector3(0,1.2f,4.8f);closeup.LookAt(target);
                await Capture("model-profile-"+name);
            }
            var gripTarget=player.GlobalPosition+Vector3.Up*1.35f;
            closeup.LookAtFromPosition(gripTarget+new Vector3(-3.3f,.7f,5.3f),gripTarget);
            var left=(MeshInstance3D)player.FindChild("LeftGlove",true,false);
            var right=(MeshInstance3D)player.FindChild("RightGlove",true,false);
            var gloves=new[]{left,right};
            Input(0,new PlayerInput(0,0,A:true));
            bool clear=true,round=true;
            MeshInstance3D? shell=null;
            float minGap=float.PositiveInfinity;
            for(int frame=0;frame<20;frame++)
            {
                if(frame==14)Input(0,default);
                await Frames(1);
                if(player.CarryBlend>0)
                {
                    shell??=(MeshInstance3D)_root.FindChildren("*","",true,false).OfType<BombModel>()
                        .Single(b=>b.IsVisibleInTree()&&b.CarrierId!=null&&b.GetViewport()==player.GetViewport())
                        .FindChild("BombShell",true,false);
                    minGap=Mathf.Min(minGap,HelmetGap(helmet,shell));
                }
                foreach(var glove in gloves)
                {
                    var center=helmet.ToLocal(glove.GlobalPosition)-shellCenter;
                    clear&=(center/shellRadii).Length()>1;
                    var size=glove.GlobalBasis.Scale*glove.Mesh.GetAabb().Size;
                    round&=size.Y/size.X is >.8f and <1.15f;
                }
            }
            Check(float.IsFinite(minGap)&&minGap>0,$"the rendered bomb clears the helmet throughout the lift (gap {minGap:F3})");
            Check(clear&&round,"both floating gloves stay round and clear of the helmet during the lift");
            Check(Player.GetProperty("carrying").GetString()=="bomb"&&player.CarryBlend>.99f,
                "the inspection camera sees the active player finish the overhead lift");
            var leftGrip=player.ToLocal(left.GlobalPosition);
            var rightGrip=player.ToLocal(right.GlobalPosition);
            var socket=player.ToLocal(player.BombSocket);
            Check(leftGrip.X<socket.X-.24f&&rightGrip.X>socket.X+.24f&&
                leftGrip.DistanceTo(socket)<.45f&&rightGrip.DistanceTo(socket)<.45f,
                "the floating gloves cradle opposite sides of the carried bomb");
            await Capture("model-profile-overhead");
            Input(0,new PlayerInput(0,0,B:true));
            await WaitState(s=>s.GetProperty("players")[0].GetProperty("carrying").ValueKind==System.Text.Json.JsonValueKind.Null,
                "the local throw releases the carried bomb",15);
            Input(0,default);await Frames(16);
            Check(player.CarryBlend==0&&player.ToLocal(left.GlobalPosition).Y<.8f&&player.ToLocal(right.GlobalPosition).Y<.8f,
                "both floating hands settle below the helmet after throwing");
        }
        finally
        {
            Input(0,default);arenaCamera.MakeCurrent();closeup.QueueFree();
            _root.Back();await Frames(3);
        }
        await QuickThrowProfile(immediate:false);
        await QuickThrowProfile(immediate:true);
    }

    private static float HelmetGap(MeshInstance3D helmet,MeshInstance3D shell)
    {
        static float Radius(MeshInstance3D part)
        {
            var size=part.GlobalBasis.Scale*part.Mesh.GetAabb().Size;
            return Mathf.Max(size.X,Mathf.Max(size.Y,size.Z))*.5f;
        }
        return shell.GlobalPosition.DistanceTo(helmet.ToGlobal(helmet.Mesh.GetAabb().GetCenter()))-Radius(shell)-Radius(helmet);
    }

    private async Task QuickThrowProfile(bool immediate)
    {
        await HandlingPractice();
        var player=TraversalModel(0);
        var helmet=(MeshInstance3D)player.FindChild("HelmetShell",true,false);
        try
        {
            Input(0,new PlayerInput(0,0,A:true));await Frames(3);
            Input(0,default);
            int placed=_root.SnapshotCount;
            await WaitState(_=>_root.SnapshotCount>=placed+2&&HandlingBomb.GetProperty("state").GetInt32()==0,
                "the bomb rests at the player's feet",8);
            // Start on a snapshot boundary for a combined lift/throw, or one frame later for a visible pickup.
            if(!immediate)await Frames(1);
            var bomb=_root.FindChildren("*","",true,false).OfType<BombModel>()
                .Single(b=>b.IsVisibleInTree()&&b.GetViewport()==player.GetViewport());
            var shell=(MeshInstance3D)bomb.FindChild("BombShell",true,false);
            var resting=shell.GlobalPosition;
            Input(0,new PlayerInput(0,0,B:true));
            if(immediate)await Frames(1);
            else await WaitState(_=>bomb.CarrierId!=null&&player.CarryBlend>0,"ground pickup starts rendering",6);
            Check(player.CarryBlend<.5f,"quick throw interrupts the first half of the lift");
            Input(0,default);
            float pickupStep=resting.DistanceTo(shell.GlobalPosition);
            float minGap=float.PositiveInfinity;
            bool sawCarry=bomb.CarrierId!=null;
            for(int frame=0;frame<8;frame++)
            {
                await Frames(1);
                sawCarry|=bomb.CarrierId!=null;
                if(pickupStep<.01f)pickupStep=resting.DistanceTo(shell.GlobalPosition);
                if(HandlingBomb.GetProperty("state").GetInt32()==3)minGap=Mathf.Min(minGap,HelmetGap(helmet,shell));
            }
            Check(HandlingBomb.GetProperty("state").GetInt32()==3,"quick release enters real flight");
            Event("quick-throw-profile",new {immediate,sawCarry,pickupStep,minGap});
            Check(sawCarry!=immediate,"quick throw exercises the intended snapshot sequence");
            Check(pickupStep is >.01f and <.6f,$"pickup travels less than 0.6 cells on its first frame ({pickupStep:F3})");
            Check(float.IsFinite(minGap)&&minGap>0,$"quick throw clears the helmet on release (gap {minGap:F3})");
        }
        finally {Input(0,default);_root.Back();await Frames(3);}
    }

    private void CheckModelFades(Node3D poseFixture, ArtMaterials art, BomberModel host, BomberModel ghost)
    {
        static float Opacity(MeshInstance3D mesh)
        {
            var paint = (StandardMaterial3D)mesh.MaterialOverride;
            float alpha = paint.Transparency == BaseMaterial3D.TransparencyEnum.Disabled ? 1 : paint.AlbedoColor.A;
            return RenderingServer.GetCurrentRenderingMethod() == "forward_plus" ? alpha * (1 - mesh.Transparency) : alpha;
        }

        var names = new[] { "HelmetShell", "FaceSurface", "Torso", "LeftGlove", "RightGlove" };
        var parts = names.Select(name => (MeshInstance3D)ghost.FindChild(name, true, false)).ToArray();
        var original = parts.Select(part => part.MaterialOverride).ToArray();
        ghost.Pose(false, false, true);
        Check(parts.All(part => Mathf.IsEqualApprox(Opacity(part), .1f)), "ghost helmet, face, torso and gloves start at 10% opacity");
        ghost.Animate(.8f, 0);
        Check(parts.All(part => Mathf.IsEqualApprox(Opacity(part), .31f)), "ghost fades in over the first half of the rise");
        ghost.Animate(.8f, 0);
        Check(parts.All(part => Mathf.IsEqualApprox(Opacity(part), .52f)), "settled ghost stays translucent");
        Check(names.All(name => Opacity((MeshInstance3D)host.FindChild(name, true, false)) == 1),
            "the living host retains opaque shared materials");
        ghost.Pose(false, false, false);
        Check(parts.Select(part => part.MaterialOverride).SequenceEqual(original) && parts.All(part => Opacity(part) == 1),
            "revival restores the original opaque materials");

        ghost.SetPreviewTransparency(.8f);
        ghost.SetSuitColor(ArtMaterials.PlayerColors[2]);
        Check(parts.All(part => Mathf.IsEqualApprox(Opacity(part), .2f)), "disabled roster preview stays dim after recoloring");
        ghost.SetPreviewTransparency(0);
        Check(parts.All(part => Opacity(part) == 1) && parts[0].MaterialOverride == art.Toy(ArtMaterials.PlayerColors[2], .46f),
            "enabling a seat restores the newly selected suit");
        ghost.SetSuitColor(ArtMaterials.PlayerColors[1]);

        var splash = new ExitEffect(art, true);
        poseFixture.AddChild(splash);
        splash._Process(.4);
        var ring = splash.GetNode<MeshInstance3D>("Ripple");
        Check(Mathf.IsEqualApprox(Opacity(ring), .35f), "half-faded ripple preserves its initial 70% alpha");
        splash.Free();

        var kick = new KickBurst(art, Vector3.Forward);
        poseFixture.AddChild(kick);
        kick._Process(.11);
        Check(kick.GetChildren().OfType<MeshInstance3D>().All(ray => Mathf.IsEqualApprox(Opacity(ray), .5f)),
            "kick rays fade halfway through their lifetime");
        kick.Free();

        var crush = new CrushEffect(art, Colors.White, true);
        poseFixture.AddChild(crush);
        crush._Process(CrushEffect.PuffAt + .37);
        var dust = crush.GetChildren().OfType<MeshInstance3D>().ToArray();
        Check(dust.Length > 0 && dust.All(mesh => Mathf.IsEqualApprox(Opacity(mesh), .5f)), "crush dust fades after impact");
        crush.Free();

        var burnout = new BurnoutEffect(art, Colors.White, 0);
        poseFixture.AddChild(burnout);
        burnout._Process(2.15);
        var smoke = burnout.GetChildren().OfType<MeshInstance3D>().Where(mesh => mesh.Visible).ToArray();
        Check(smoke.Any(mesh => Mathf.IsEqualApprox(Opacity(mesh), .25f)), "scorch fades from its original half opacity");
        Check(smoke.Any(mesh => Mathf.IsEqualApprox(Opacity(mesh), .92f * (1 - .29f / .45f))), "burnout smoke fades after the crumble");
        burnout.Free();
    }

    private async Task CheckGhostGripProfile(BomberModel reference)
    {
        var poseFixture = new Node3D();
        AddChild(poseFixture);
        poseFixture.GlobalPosition = reference.GlobalPosition + new Vector3(7f, 0, 1.2f);
        try
        {
            var art = new ArtMaterials();
            var host = new BomberModel(art, ArtMaterials.PlayerColors[0], "");
            var ghost = new BomberModel(art, ArtMaterials.PlayerColors[1], "");
            poseFixture.AddChild(host);
            poseFixture.AddChild(ghost);
            CheckModelFades(poseFixture, art, host, ghost);
            ghost.Pose(false, false, true);
            ghost.Animate(1.6f, 0);
            var shell = (MeshInstance3D)host.FindChild("HelmetShell", true, false);
            var bounds = shell.Mesh.GetAabb();
            foreach (float scale in new[] { .65f, 1f, 1.4f })
            {
                host.StatusScale = scale;
                host.Animate(1f / 30, 0);
                ghost.Animate(1f / 30, 0);
                ghost.ApplyGhostPose(host, .15f);
                var (left, right) = ghost.GripGloveCenters;
                left = shell.ToLocal(left) - bounds.GetCenter();
                right = shell.ToLocal(right) - bounds.GetCenter();
                var radii = bounds.Size * .5f;
                float leftShell = (left / radii).Length(), rightShell = (right / radii).Length();
                Check(left.X < -.7f * radii.X && right.X > .7f * radii.X &&
                    leftShell is > 1f and < 1.4f && rightShell is > 1f and < 1.4f,
                    $"both ghost gloves reach the helmet sides at host scale {scale}");
            }
            host.StatusScale = 1;
            host.Pose(false, true, false);
            for (int frame = 0; frame < 15; frame++)
            {
                host.Animate(1f / 30, 0);
                ghost.Position = host.Position;
                ghost.Rotation = Vector3.Zero;
                ghost.Animate(1f / 30, 0);
                ghost.ApplyGhostPose(host, 1f / 30);
            }
            Check(host.DizzyEyes, "the host rig is visibly knocked down");
            Check(ghost.BodyLowestPoint >= host.GlobalPosition.Y - .02f,
                "the ghost grip stays above the floor when the host is knocked down");
            if (!_headless)
            {
                var battle = GetViewport().GetCamera3D()!;
                var inspection = new Camera3D { Fov = 38, Near = .05f };
                AddChild(inspection);
                try
                {
                    var target = host.GlobalPosition + new Vector3(0, .68f, -.65f);
                    inspection.LookAtFromPosition(target + new Vector3(2.8f, 1.5f, 1.4f), target);
                    inspection.MakeCurrent();
                    await Capture("ghost-grip-knocked-down-inspection", 0);
                }
                finally
                {
                    battle.MakeCurrent();
                    inspection.QueueFree();
                }
            }
        }
        finally { poseFixture.Free(); }
    }
}
