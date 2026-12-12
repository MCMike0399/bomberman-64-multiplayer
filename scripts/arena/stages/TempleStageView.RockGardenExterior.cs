using Godot;
using BlastCircuit.Rendering;
using static BlastCircuit.Rendering.ArtGeometry;

namespace BlastCircuit.Arena.Stages;

public partial class TempleStageView
{
    /// <summary>A Green Garden-informed meadow around the stone enclosure: a brook
    /// with a timber bridge, a windmill, ruined columns, lanterns, flower beds,
    /// rounded trees and butterflies. Purely decorative, below and beyond the walls.</summary>
    private void BuildRockGardenExterior()
    {
        var scenery=_scenery!;
        const float ground=-.24f;
        MeadowGrass();
        BuildFireflies(new(-2.48f,ground+1.06f,9.2f),new(Width+2.67f,ground+1.05f,9.85f));
        var stone=_art.Color(new("b9b6a2"),.95f);var mossy=_art.Color(new("8f9a76"),.95f);
        var timber=_art.Color(new("8a6542"),.85f);var rail=_art.Color(new("b38a5a"),.8f);
        var pebble=_art.Color(new("9d9a8c"),.95f);

        // A brook behind the rear wall, with pebble banks and a small arched bridge.
        var brook=Box(scenery,new(Width/2f,ground,-3.4f),new(90,.04f,1.5f),_art.Color(new("4f9ec0"),.12f));brook.Name="Brook";
        Box(scenery,new(Width/2f,ground-.005f,-3.4f),new(90,.03f,2.1f),_art.Color(new("8fa58a"),.95f));
        for(int i=0;i<16;i++)
        {
            float x=-6+i*2.1f+(i%3)*.4f;
            Rock(scenery,new(x,ground-.05f,i%2==0?-2.45f:-4.35f),new Vector3(.32f,.18f,.28f)*(1+(i%4)*.2f),pebble,i,i*1.3f);
        }
        var bridge=Prop(scenery,"Footbridge",new(Width*.68f,ground,-3.4f));
        for(int plank=0;plank<9;plank++)
        {
            float z=-1.2f+plank*.3f,lift=.38f*Mathf.Cos((z/1.2f)*Mathf.Pi/2);
            Box(bridge,new(0,.06f+lift,z),new(1.15f,.07f,.27f),timber,.015f);
        }
        foreach(int side in new[]{-1,1})
        {
            for(int post=0;post<3;post++)
            {
                float z=-1.05f+post*1.05f,lift=.38f*Mathf.Cos((z/1.2f)*Mathf.Pi/2);
                Box(bridge,new(side*.55f,.32f+lift,z),new(.07f,.45f,.07f),timber);
            }
            Box(bridge,new(side*.55f,.62f,0),new(.06f,.06f,2.2f),rail,.01f);
        }

        var mill=Windmill(this,new(-3.6f,ground,2.4f),.55f,animate:false);
        mill.Basis=BlastCircuit.Rendering.PresentationMath.Rotation(new(0,.55f,0),Vector3.One*.8f);
        _orchardMillSails=mill.GetNode<Node3D>("WindmillSails");
        _orchardMillGlass=new StandardMaterial3D{AlbedoColor=new("6d735d"),Roughness=.65f,EmissionEnabled=true,Emission=new("efb76c")};
        mill.GetNode<MeshInstance3D>("WindmillWindow").MaterialOverride=_orchardMillGlass;
        NightPool(mill,"WindmillWindowLight",new(0,1.7f,1.15f),.7f,2.6f);
        BuildOrchardBranch();
        OrchardTree(scenery,new(-3.2f,ground,-1.4f),1.25f,new("5b9a4b"),.3f);
        OrchardTree(scenery,new(-4.4f,ground,6.2f),1.05f,new("6aa457"),1.9f);
        OrchardTree(scenery,new(-3.4f,ground,11.5f),1.2f,new("4f8f46"),3.3f);
        OrchardTree(scenery,new(Width+3.3f,ground,-1.8f),1.35f,new("4f8f46"),.9f);
        OrchardTree(scenery,new(Width+4.3f,ground,6.5f),1.1f,new("6aa457"),2.6f);
        OrchardTree(scenery,new(Width+3.6f,ground,13.8f),1.2f,new("5b9a4b"),4.1f);
        OrchardTree(scenery,new(Width*.32f,ground,-6.8f),1.4f,new("5b9a4b"),5.2f);
        OrchardTree(scenery,new(Width*.9f,ground,-7.6f),1.15f,new("6aa457"),.7f);

        StoneLantern(scenery,new(-1.5f,ground,-1.4f),.4f);
        StoneLantern(scenery,new(Width+1.5f,ground,-1.3f),-.3f);
        StoneLantern(scenery,new(-1.6f,ground,Depth+.9f),.1f);
        StoneLantern(scenery,new(Width+1.6f,ground,Depth+.9f),-.2f);

        // Beds and hedges hug the outside of the walls without rising above them.
        foreach(float z in new[]{3.5f,14f})
            Bush(scenery,new(Width+1.7f,ground,z),.9f,new("4c8a42"));
        Rock(scenery,new(-2.6f,ground,8.2f),new(.8f,.6f,.7f),pebble,3,.6f);
        Rock(scenery,new(Width+2.5f,ground,9.6f),new(.7f,.55f,.7f),pebble,1,2.2f);

        // Soft rolling hills fill the horizon instead of an endless flat lawn.
        Hill(scenery,new(Width/2f,-1.5f,-24),new(46,9,14),new("6f9f58"));
        Hill(scenery,new(-16,-1.2f,-13),new(16,7,20),new("5d914f"));
        Hill(scenery,new(Width+16,-1.2f,-15),new(18,8,20),new("6a9a55"));
        Hill(scenery,new(Width*.2f,-1.6f,-31),new(30,12,12),new("7aa866"));
    }

    private void OrchardTree(Node3D parent, Vector3 position, float scale, Color leaves, float phase)
    {
        var root = Prop(parent, "OrchardTree", position, phase, scale);
        var trunk = Taper(root, new(0, .45f, 0), .17f, .12f, .9f, _art.Color(new("76513c"), .9f), 10);
        trunk.Basis = PresentationMath.Rotation(new(0, 0, .075f));

        var crown = new MeshInstance3D
        {
            Name = "OrchardCrown",
            Position = new(0, 1.34f, 0),
            Mesh = OrchardCrownMesh(),
            MaterialOverride = WindPaint(leaves)
        };
        root.AddChild(crown);
        // The fruit inherits the same sway as the branch it grows on.
        var fruit=_art.Toy(new(phase<2?"d97047":"e3a34d"),.62f);
        foreach(var at in new[]{new Vector3(-.31f,.13f,.36f),new(.20f,.32f,.32f),new(.37f,.04f,-.31f),new(-.18f,.43f,-.16f)})
            Bead(crown,at,new(.16f,.20f,.17f),fruit).Name="OrchardApricot";
        var proportions = new Vector3(1.76f, 1.35f, 1.61f);
        _sceneryMotion.Add(t => crown.Basis = PresentationMath.Rotation(new(
            PresentationMath.Sin(t * .9f + phase) * .035f,
            0,
            PresentationMath.Sin(t * 1.3f + phase) * .045f), proportions));
        crown.Scale = proportions;
    }

    private static Mesh OrchardCrownMesh()
    {
        const string key = "orchard-crown";
        if (SceneryMeshes.TryGetValue(key, out var mesh)) return mesh;

        using var sphere = PrimitiveTemplates.Get("SphereMesh", ("radius", .5f), ("height", 1), ("radial_segments", 32), ("rings", 16));
        using var arrays = sphere.SurfaceGetArrays(0);
        var vertices = arrays[(int)Mesh.ArrayType.Vertex].AsVector3Array();
        var normals = arrays[(int)Mesh.ArrayType.Normal].AsVector3Array();
        var shoulder = new Vector3(.76f, .47f, -.45f);
        const float fullness = .24f;
        for (int i = 0; i < vertices.Length; i++)
        {
            // A broad shoulder grows out of the dome, with smooth normals across the blend.
            var direction = vertices[i].Normalized();
            float towardShoulder = Math.Max(0, direction.Dot(shoulder));
            float rise = fullness * towardShoulder * towardShoulder * towardShoulder;
            var gradient = shoulder * (3 * fullness * towardShoulder * towardShoulder);
            vertices[i] *= 1 + rise;
            normals[i] = (direction * (1 + rise + direction.Dot(gradient)) - gradient).Normalized();
        }
        arrays[(int)Mesh.ArrayType.Vertex] = vertices;
        arrays[(int)Mesh.ArrayType.Normal] = normals;
        arrays[(int)Mesh.ArrayType.Tangent] = default;
        var crown = new ArrayMesh();
        crown.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arrays);
        SceneryMeshes[key] = crown;
        return crown;
    }
}
