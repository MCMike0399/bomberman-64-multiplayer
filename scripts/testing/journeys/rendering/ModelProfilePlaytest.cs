using Godot;
using Bomber.Client.Sessions;
using Bomber.Game.Matches;
using BlastCircuit.Arena.Models;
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
                    var radii=helmet.GlobalBasis.Scale*shellRadii;
                    float headRadius=Mathf.Max(radii.X,Mathf.Max(radii.Y,radii.Z));
                    var size=shell.GlobalBasis.Scale*shell.Mesh.GetAabb().Size;
                    float radius=Mathf.Max(size.X,Mathf.Max(size.Y,size.Z))*.5f;
                    minGap=Mathf.Min(minGap,shell.GlobalPosition.DistanceTo(helmet.ToGlobal(shellCenter))-radius-headRadius);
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
