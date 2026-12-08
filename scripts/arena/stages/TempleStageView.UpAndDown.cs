using BlastCircuit.Rendering;
using Godot;
using Bomber.Game.Simulation.Rules;
using Bomber.Game.Simulation.Stages;
using static BlastCircuit.Rendering.ArtGeometry;

namespace BlastCircuit.Arena.Stages;

public partial class TempleStageView
{
    private readonly List<ShaderMaterial> _upAndDownCutawayStone = [];

    internal static bool IsUpAndDownPerimeter(int x, int z) =>
        x is 1 or 2 or 21 or 22 || z is 4 or 5 or 21 or 22;

    internal static int UpAndDownCrownStart(StageLayout layout) => Enumerable.Range(0,layout.Height)
        .First(z=>!IsUpAndDownPerimeter(10,z)&&layout.At(10,z).Tier==4&&layout.At(13,z).Tier==4);

    /// <summary>Original procedural stonework: suspended decks remain visibly open underneath.</summary>
    private void BuildUpAndDown()
    {
        _stone.SetShaderParameter("base_color",new Color("cbd5cf"));
        _stone.SetShaderParameter("mortar_color",new Color("879599"));
        _masonry.SetShaderParameter("base_color",new Color("9aa9a8"));
        _masonry.SetShaderParameter("mortar_color",new Color("596d75"));
        _bedrock.SetShaderParameter("base_color",new Color("71858b"));
        _bedrock.SetShaderParameter("mortar_color",new Color("415962"));
        _cobble.SetShaderParameter("base_color",new Color("9eae4a"));
        _cobble.SetShaderParameter("mortar_color",new Color("6b7c39"));
        var pale=_art.Color(new("e0e8db"));
        var purple=_art.Color(new("652b7e"),.58f);
        var purpleLight=_art.Color(new("cda6dd"),.6f);
        var violetDark=_art.Color(new("3b3556"));
        var brass=_art.Color(new("e6cf67"),.5f);
        Material deckStone=_stone, deckMasonry=_masonry, crownCobble=_cobble, friezeBedrock=_bedrock;
        Material deckPale=pale, deckPurple=purple, deckTread=purpleLight, crownBrass=brass;
        if (IncludeScenery)
        {
            deckStone=CutawayStone(_stone,_art.Stone(courtCutaway:true));
            deckMasonry=CutawayStone(_masonry,_art.Masonry(courtCutaway:true));
            crownCobble=CutawayStone(_cobble,_art.Stone(cobble:true,courtCutaway:true));
            friezeBedrock=CutawayStone(_bedrock,_art.Bedrock(courtCutaway:true));
            deckPale=RegisterCutaway(_art.CutawayColor(pale));
            deckPurple=RegisterCutaway(_art.CutawayColor(purple));
            deckTread=RegisterCutaway(_art.CutawayColor(purpleLight));
            crownBrass=RegisterCutaway(_art.CutawayColor(brass));
        }
        var stonework=new Node3D {Name="UpAndDownStonework"};AddChild(stonework);
        int pierStart=Enumerable.Range(0,Depth).First(z=>(Layout.At(5,z).Below??Layout.At(5,z)).Tier==2);
        int crownStart=UpAndDownCrownStart(Layout);
        float crownZ=crownStart+2;
        int lowDeckStart=Enumerable.Range(0,Depth).First(z=>Layout.AtHeight(12,z,0).IsPassable);
        var piers=new[]{(3,6,pierStart,23,2),(17,20,pierStart,23,2),(10,13,lowDeckStart,23,0)};
        // The crown is a suspended cap, with the descending flights and low deck visible beneath it.
        foreach(var (x0,x1,z0,z1,tier) in piers)Pier(x0,x1,z0,z1,tier);
        var crown=Box(stonework,new(12,4*HeightScale-.51f,crownZ),new(4,.66f,4),deckMasonry,.045f);
        crown.Name="Crown";
        for(int x=0;x<Width;x++)for(int z=0;z<Depth;z++)
        {
            var cell=Layout.At(x,z);
            if(cell.Below is {} lower)
            {
                Tile(x,z,cell,true);
                if(lower.IsPassable)Tile(x,z,lower,false);
            }
            else if(cell.IsPassable)Tile(x,z,cell,false);
        }
        // Inlaid green crown, inset from the pale stone coping; no collision prop.
        Box(stonework,new(12,4*HeightScale+.006f,crownZ),new(3.36f,.012f,3.36f),crownCobble,.01f).Name="CrownMosaic";
        for(int side=-1;side<=1;side+=2)
        {
            Box(stonework,new(12+side*1.72f,4*HeightScale+.015f,crownZ),new(.055f,.025f,3.5f),crownBrass,.008f);
            Box(stonework,new(12,4*HeightScale+.015f,crownZ+side*1.72f),new(3.5f,.025f,.055f),crownBrass,.008f);
        }
        // The four dark panels distinguish the low reward deck through the high ring.
        foreach(float x in new[]{10.55f,12.45f})foreach(float z in new[]{22.25f,23.25f})
        {
            Box(stonework,new(x,.008f,z),new(.82f,.016f,.72f),violetDark,.015f);
            Box(stonework,new(x,.021f,z),new(.65f,.012f,.55f),purple,.012f);
        }
        // Recessed square friezes, kept entirely below the playable surfaces.
        foreach(var (x0,x1,z0,z1,tier) in piers.Append((10,13,crownStart,crownStart+3,4)))
        {
            float y=tier*HeightScale-.43f;
            for(int x=x0;x<=x1;x++)
            {
                Frieze(new(x+.5f,y,z1+1.016f),0,tier>0);
                if(tier==4)Frieze(new(x+.5f,y,z0-.016f),Mathf.Pi,true);
            }
            for(int z=z0;z<=z1;z++)
            {
                Frieze(new(x0-.016f,y,z+.5f),-Mathf.Pi/2,tier>0);
                Frieze(new(x1+1.016f,y,z+.5f),Mathf.Pi/2,tier>0);
            }
        }

        // Two warm inset pier-head sconces sit below the tier-two standing surface.
        // They survive Low without adding lights, collision or rail silhouettes.
        _pierSconceGlow=new StandardMaterial3D {AlbedoColor=new("9b7847"),Roughness=.6f,
            EmissionEnabled=true,Emission=new("edb466"),EmissionEnergyMultiplier=0};
        foreach(float x in new[]{5f,19f})
        {
            var lamp=new Node3D {Name=x<12?"WestPierSconce":"EastPierSconce",Position=new(x,1.95f,24.025f)};stonework.AddChild(lamp);
            Box(lamp,Vector3.Zero,new(.46f,.66f,.055f),_art.Toy(new("a7814c"),.7f),.04f);
            Box(lamp,new(0,.015f,.04f),new(.27f,.43f,.035f),_pierSconceGlow,.035f);
        }

        ShaderMaterial RegisterCutaway(ShaderMaterial material)
        {
            material.SetShaderParameter("cutaway_foreground_only",true);
            _cutawayMaterials.Add(material);
            return material;
        }
        ShaderMaterial CutawayStone(ShaderMaterial source,ShaderMaterial material)
        {
            material.SetShaderParameter("base_color",source.GetShaderParameter("base_color"));
            material.SetShaderParameter("mortar_color",source.GetShaderParameter("mortar_color"));
            _upAndDownCutawayStone.Add(material);
            return RegisterCutaway(material);
        }
        void Pier(int x0,int x1,int z0,int z1,int tier)
        {
            float top=tier*HeightScale-.18f,bottom=-4.4f;
            float x=(x0+x1+1)/2f,z=(z0+z1+1)/2f,w=x1-x0+1,d=z1-z0+1;
            // A recessed core keeps the existing solid footprint; paired rounded
            // shafts recover the original silhouette without adding false routes.
            Box(stonework,new(x,(top+bottom)/2,z),new(w-1.15f,top-bottom,d-1.4f),_bedrock,.08f);
            Box(stonework,new(x,top-.28f,z),new(w,.4f,d),tier>0?deckMasonry:_masonry,.035f);
            foreach(float sx in new[]{x0+.7f,x1+.3f})foreach(float sz in new[]{z0+.7f,z1+.3f})
            {
                float radius=.63f;
                Cylinder(stonework,new(sx,(top+bottom)/2,sz),radius,top-bottom,_masonry);
                for(int flute=0;flute<12;flute++)
                {
                    float angle=flute*Mathf.Tau/12;
                    Cylinder(stonework,new(sx+Mathf.Cos(angle)*radius*.9f,(top+bottom)/2,sz+Mathf.Sin(angle)*radius*.9f),.055f,top-bottom-.25f,_stone);
                }
                foreach(float band in new[]{top-.48f,top-1.65f})Cylinder(stonework,new(sx,band,sz),radius+.035f,.16f,_stone);
            }
        }
        void Tile(int x,int z,CellDef cell,bool bridge)
        {
            float y=cell.Tier*HeightScale;
            if(cell.Kind==CellKind.Ramp)
            {
                float from=cell.RampFromTier*HeightScale,to=cell.RampToTier*HeightScale;
                float angle=Mathf.Atan2(to-from,1)*cell.RampDX;
                var ramp=new Node3D {Position=new(x+.5f,(from+to)/2,z+.5f),Rotation=new(0,0,angle)};
                stonework.AddChild(ramp);
                float length=Mathf.Sqrt(1+(to-from)*(to-from));
                Box(ramp,new(0,-.095f,0),new(length,.19f,.99f),deckPale,.015f);
                Box(ramp,new(0,.009f,0),new(length,.018f,.72f),deckPurple);
                for(int tread=0;tread<4;tread++)
                    Box(ramp,new((tread/4f-.5f)*length,.021f,0),new(.035f,.025f,.76f),deckTread,.006f);
                return;
            }
            float thickness=bridge?CellDef.DeckThickness*HeightScale:.18f;
            // The paving owns the visible top. Coplanar slab/cap faces used to
            // fight in both the battle camera and the scaled menu miniature.
            Box(stonework,new(x+.5f,y-(thickness+.06f)/2,z+.5f),new(1,thickness-.06f,1),cell.Tier>0?deckMasonry:_masonry,.012f);
            Box(stonework,new(x+.5f,y-.025f,z+.5f),new(.98f,.05f,.98f),cell.Tier>0?deckStone:_stone,.012f);
            if(bridge && IsUpAndDownPerimeter(x,z))
            {
                Box(stonework,new(x+.5f,y+.004f,z+.5f),new(.79f,.008f,.79f),deckPurple,.025f);
                Box(stonework,new(x+.5f,y+.012f,z+.14f),new(.59f,.012f,.024f),deckTread);
            }
            // Entry arrows are inlays: they explain the flights without adding rails.
            if(!bridge && cell.Tier is 0 or 2)
                for(int direction=-1;direction<=1;direction+=2)
                    if(Layout.AtHeight(x+direction,z,cell.Tier).Kind==CellKind.Ramp &&
                        Layout.CanCross(x,z,x+direction,z,cell.Tier))
                        Arrow(new(x+.5f,y+.018f,z+.5f),direction,cell.Tier>0);
        }
        void Arrow(Vector3 at,int direction,bool elevated)
        {
            Box(stonework,at,new(.72f,.018f,.66f),elevated?deckPurple:purple,.015f);
            var mesh=new SurfaceTool();mesh.Begin(Mesh.PrimitiveType.Triangles);
            Vector3[] points=[new(direction*.23f,0,0),new(-direction*.19f,0,-.22f),new(-direction*.19f,0,.22f)];
            if(direction>0)Array.Reverse(points);
            foreach(var point in points){mesh.SetNormal(Vector3.Up);mesh.AddVertex(point);}
            stonework.AddChild(new MeshInstance3D {Position=at+new Vector3(0,.014f,0),Mesh=mesh.Commit(),MaterialOverride=elevated?crownBrass:brass});
        }
        void Frieze(Vector3 position,float angle,bool elevated)
        {
            var root=new Node3D {Position=position,Rotation=new(0,angle,0)};stonework.AddChild(root);
            Box(root,Vector3.Zero,new(.7f,.47f,.028f),elevated?friezeBedrock:_bedrock,.025f);
            foreach(int side in new[]{-1,1})
            {
                Box(root,new(side*.31f,0,.026f),new(.065f,.46f,.035f),elevated?deckPale:pale,.01f);
                Box(root,new(0,side*.2f,.026f),new(.64f,.065f,.035f),elevated?deckPale:pale,.01f);
            }
            Box(root,new(0,0,.032f),new(.3f,.22f,.034f),elevated?deckMasonry:_masonry,.018f);
        }
    }

    /// <summary>Trim this display instance without modifying shared gameplay meshes.</summary>
    internal void FitUpAndDownMiniature(float scale)
    {
        if(Layout.Id!=BlastStages.UpAndDown)return;
        // Keep the captured sea template while scaling the wider terrain to fit the plinth.
        const float displayRadius=4.45f, templateRadius=displayRadius/(8.1f/26f);
        float seaScale=displayRadius/(templateRadius*scale), bottom=-.31f/scale;
        _water.Mesh=PrimitiveTemplates.Get("CylinderMesh",("top_radius",templateRadius),("bottom_radius",templateRadius),("height",.02f),("radial_segments",96));
        _water.Scale=new(seaScale,1,seaScale);
        _water.MaterialOverride=_art.Color(new("246c80"),.55f);
        Trim(this);
        void Trim(Node parent)
        {
            foreach(var child in parent.GetChildren())
            {
                if(child is MeshInstance3D {Mesh:not null} mesh && mesh!=_water && mesh.Visible)
                {
                    var bounds=mesh.Transform*mesh.Mesh.GetAabb();
                    if(bounds.End.Y<=bottom)mesh.Visible=false;
                    else if(bounds.Position.Y<bottom)
                    {
                        float ratio=(bounds.End.Y-bottom)/bounds.Size.Y;
                        var scale=mesh.Scale;scale.Y*=ratio;mesh.Scale=scale;
                        var position=mesh.Position;position.Y+=(bounds.End.Y-position.Y)*(1-ratio);mesh.Position=position;
                    }
                }
                Trim(child);
            }
        }
    }

    private Node3D CreateUpAndDownCover(Node3D root,int cell)
    {
        root.Name="UpAndDownBlock"+cell;
        // Reference-inspired gray stone cubes with a worn rim and recessed
        // square faces, rather than the temple's gold caps/diamond ornament.
        float height=BombThrowRules.CoverHeight*HeightScale;
        var stone=_art.Color(new("a5aaa3"),.9f);
        var edge=_art.Color(new("d1d4bf"),.88f);
        var recess=_art.Color(new("707d77"),.95f);
        Box(root,new(0,(height-.07f)/2,0),new(.8f,height-.07f,.8f),stone,.045f);
        Box(root,new(0,height-.035f,0),new(.84f,.07f,.84f),edge,.025f);
        foreach(int direction in new[]{-1,1})
        {
            Box(root,new(0,height*.49f,direction*.404f),new(.54f,height*.56f,.018f),recess,.018f);
            Box(root,new(direction*.404f,height*.49f,0),new(.018f,height*.56f,.54f),recess,.018f);
            Box(root,new(0,height*.49f,direction*.416f),new(.36f,height*.38f,.012f),stone,.012f);
            Box(root,new(direction*.416f,height*.49f,0),new(.012f,height*.38f,.36f),stone,.012f);
        }
        return root;
    }
}
