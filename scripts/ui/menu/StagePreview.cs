using BlastCircuit.Arena.Stages;
using Godot;
using Bomber.Game.Simulation.Stages;
using Bomber.Game.Simulation.Rules;
namespace BlastCircuit.UI.Menu;

public partial class StagePreview : Control
{
    public StageLayout Layout { get; set; } = null!;
    public override void _Ready(){MouseFilter=MouseFilterEnum.Ignore;ClipContents=true;Resized+=QueueRedraw;}
    public override void _Draw()
    {
        var ink=StudioTheme.Ink;var frame=StudioTheme.Panel(new Color("8fd9da"),ink,3,16);frame.ShadowColor=ink;frame.ShadowSize=1;frame.ShadowOffset=new(0,5);DrawStyleBox(frame,new Rect2(Vector2.Zero,Size));
        var area=new Rect2(16,12,Size.X-32,Size.Y-46);
        string detail=Layout.Id switch
        {
            BlastStages.SunkenTemple=>"5 levels",
            BlastStages.RockGarden=>"Walled garden",
            BlastStages.UpAndDown=>"3 levels",
            BlastStages.TopRules=>"Castle bridges",
            BlastStages.BlizzardBattle=>"Wind & avalanches",
            BlastStages.FieldOfGrass=>"Hidden bombs",
            BlastStages.SeaSick=>"Pirate deck",
            BlastStages.InTheGutter=>"Changing currents",
            BlastStages.LostAtSea=>"Glass & beacon surges",
            _=>"Reward pit"
        };
        switch(Layout.Id)
        {
            case BlastStages.InTheGutter: DrawGutter(area); break;
            case BlastStages.BlizzardBattle: DrawBlizzard(area); break;
            case BlastStages.RockGarden: DrawGarden(area); break;
            case BlastStages.UpAndDown: DrawUpAndDown(area); break;
            case BlastStages.GreedyTrap: DrawGreedyTrap(area); break;
            case BlastStages.FieldOfGrass: DrawField(area); break;
            case BlastStages.SeaSick: DrawSeaSick(area); break;
            case BlastStages.LostAtSea: DrawObservationDeck(area); break;
            default: DrawTerraces(area); break;
        }
        string name=Layout.Name;
        var at=new Vector2(20,Size.Y-14);
        DrawStringOutline(ArcadeTheme.Display,at,name,HorizontalAlignment.Left,-1,18,6,StudioTheme.Paper);DrawString(ArcadeTheme.Display,at,name,HorizontalAlignment.Left,-1,18,ink);
        float width=ArcadeTheme.Display.GetStringSize(name,HorizontalAlignment.Left,-1,18).X;
        DrawString(ArcadeTheme.Body,at+new Vector2(width+12,0),detail,HorizontalAlignment.Left,-1,15,new Color(ink,.75f));
    }
    private void DrawTerraces(Rect2 area)
    {
        bool castle=Layout.Id==BlastStages.TopRules;
        float span=Layout.Width+Layout.Height;
        float scale=Math.Min(area.Size.X/span,area.Size.Y/(span*.41f+5));
        float h=.41f*scale;
        for(int z=0;z<Layout.Height;z++)for(int x=0;x<Layout.Width;x++)
        {
            var cell=Layout.At(x,z);
            if(cell.IsElimination)continue;
            float y=Layout.SurfaceAt(x+.5f,z+.5f);
            var center=area.GetCenter()+new Vector2((x-z-(Layout.Width-Layout.Height)*.5f)*scale,
                (x+z+1-span*.5f)*h+(2-y)*scale);
            string color=castle ? cell.Kind==CellKind.Pillar?"68747e":cell.Below!=null?"dfb467":y>0?"e6e4cd":"942c3c" :
                cell.Kind==CellKind.Ramp?"fff0b6":y==0?"907659":(x+z)%2==0?"f9df9d":"eaca81";
            DrawColoredPolygon([center+new Vector2(0,-h),center+new Vector2(scale,0),
                center+new Vector2(0,h),center+new Vector2(-scale,0)],new Color(color));
        }
    }

    private void DrawGutter(Rect2 area)
    {
        var layout=Layout;
        float scale=Math.Min(area.Size.X/22,area.Size.Y/15);
        var origin=area.GetCenter()-new Vector2(layout.Width*scale/2,layout.Height*scale*.3f);
        for(int z=0;z<layout.Height;z++)for(int x=0;x<layout.Width;x++)
        {
            var cell=layout.At(x,z);
            var point=origin+new Vector2(x*scale,z*scale*.6f-cell.Tier*scale*.5f);
            var color=cell.Kind==CellKind.Pillar?new Color("69554a"):cell.Tier>0?new Color("d7c49d"):new Color("428e91");
            DrawRect(new Rect2(point,new(scale-.5f,scale*.6f-.5f)),color);
        }
    }
    private void DrawField(Rect2 area)
    {
        var layout=Layout;
        float scale=Math.Min(area.Size.X/(layout.Width+1),area.Size.Y/(layout.Height*.6f+3));
        var origin=area.GetCenter()-new Vector2(layout.Width*scale/2,layout.Height*scale*.3f);
        for(int z=0;z<layout.Height;z++)for(int x=0;x<layout.Width;x++)
        {
            var cell=layout.At(x,z);float y=layout.SurfaceAt(x+.5f,z+.5f);
            var point=origin+new Vector2(x*scale,z*scale*.6f-y*scale*.5f);
            var color=cell.Kind==CellKind.Pillar?new Color("a89c6a"):y>0?new Color("b78c59"):new Color((x+z)%3==0?"8db85a":"70a248");
            DrawRect(new Rect2(point,new(scale,scale*.6f)),color);
        }
    }
    private void DrawSeaSick(Rect2 area)
    {
        var layout=Layout;
        float scale=Math.Min(area.Size.X/(layout.Width+2),area.Size.Y/(layout.Height*.6f+4));
        Vector2 Point(float x,float z,float y=0)=>area.GetCenter()+new Vector2((x-layout.Width*.5f)*scale,(z-layout.Height*.5f)*scale*.6f-y*scale*.5f);
        for(int z=0;z<layout.Height;z++)for(int x=0;x<layout.Width;x++)
        {
            var cell=layout.At(x,z);bool edge=x==0||x==layout.Width-1||z==0||z==layout.Height-1;
            DrawRect(new Rect2(Point(x,z,cell.Tier),new(scale-.3f,scale*.6f-.3f)),edge?new Color("397367"):cell.Kind==CellKind.Ramp?new Color("d4ae73"):new Color((x+z)%3==0?"c99961":"b98450"));
            if(!edge&&cell.Kind==CellKind.Pillar)
                DrawLine(Point(x+.5f,z+.5f),Point(x+.5f,z+.5f,x==9?5:1.7f),new Color("795235"),scale*.6f);
        }
    }

    private void DrawObservationDeck(Rect2 area)
    {
        var layout=Layout;
        float scale=Math.Min(area.Size.X/22,area.Size.Y/16);
        var origin=area.GetCenter()-new Vector2(layout.Width*scale/2,layout.Height*scale*.3f);
        for(int z=0;z<layout.Height;z++)for(int x=0;x<layout.Width;x++)
        {
            var cell=layout.At(x,z);bool rim=x<3||z<3||x>=18||z>=18;
            var point=origin+new Vector2(x*scale,z*scale*.6f);
            DrawRect(new Rect2(point,new(scale,scale*.6f)),rim?new Color("d8e2dc"):LostAtSeaRules.OnTread(x+.5f,z+.5f)?new Color("283b4c"):new Color((x+z)%4==0?"71659c":"5a4a86"));
            if(cell.Kind==CellKind.Pillar&&!rim)DrawRect(new Rect2(point-new Vector2(0,scale*2),new(scale,scale*2.6f)),new Color("d48764"));
        }
    }
    private void DrawGreedyTrap(Rect2 area)
    {
        var layout=Layout;
        float scale=Math.Min(area.Size.X/(layout.Width+1),area.Size.Y/(layout.Height*.6f+3));
        var origin=area.GetCenter()-new Vector2(layout.Width*scale/2,layout.Height*scale*.3f);
        for(int z=0;z<layout.Height;z++)for(int x=0;x<layout.Width;x++)
        {
            var cell=layout.At(x,z);float tier=cell.Tier;
            var point=origin+new Vector2(x*scale,z*scale*.6f-tier*scale*.5f);
            var color=cell.Kind==CellKind.Pillar?new Color("712c39"):cell.Kind==CellKind.Ramp?new Color("687772"):tier==2?new Color("b5a082"):tier==1?new Color("d4cdb3"):new Color("38868a");
            DrawRect(new Rect2(point,new(scale-.5f,scale*.6f-.5f)),color);
        }
    }
    private void DrawUpAndDown(Rect2 area)
    {
        var layout=Layout;
        int crownStart=TempleStageView.UpAndDownCrownStart(layout);
        var tiles=new List<(int X,int Z,CellDef Cell)>();
        for(int z=0;z<layout.Height;z++)for(int x=0;x<layout.Width;x++)
        {
            var cell=layout.At(x,z);
            if(cell.Below is {IsPassable:true} lower)tiles.Add((x,z,lower));
            if(cell.IsPassable)tiles.Add((x,z,cell));
        }
        Vector2 Project(float x,float z,float y)=>new(x-z,(x+z)*.45f-y*.8f);
        var points=tiles.SelectMany(t=>new[]{Project(t.X,t.Z,t.Cell.Tier),Project(t.X+1,t.Z+1,t.Cell.Kind==CellKind.Ramp?t.Cell.RampToTier:t.Cell.Tier)}).ToArray();
        var min=points.Aggregate(new Vector2(float.MaxValue,float.MaxValue),(a,b)=>a.Min(b));
        var max=points.Aggregate(new Vector2(float.MinValue,float.MinValue),(a,b)=>a.Max(b));
        float scale=Math.Min(area.Size.X/(max.X-min.X+2),area.Size.Y/(max.Y-min.Y+2));
        var offset=area.GetCenter()-(min+max)*(.5f*scale);
        foreach(var tile in tiles.OrderBy(t=>t.X+t.Z).ThenBy(t=>t.Cell.Tier))
        {
            var cell=tile.Cell;float y=cell.Kind==CellKind.Ramp?(cell.RampFromTier+cell.RampToTier)/2:cell.Tier;
            var diamond=new[]{Project(tile.X,tile.Z,y),Project(tile.X+1,tile.Z,y),Project(tile.X+1,tile.Z+1,y),Project(tile.X,tile.Z+1,y)}.Select(p=>offset+p*scale).ToArray();
            bool perimeter=TempleStageView.IsUpAndDownPerimeter(tile.X,tile.Z);
            bool crown=cell.Tier==4 && tile.X is >=10 and <=13 && tile.Z>=crownStart && tile.Z<crownStart+4;
            var color=cell.Kind==CellKind.Ramp||cell.Below!=null&&perimeter?new Color("79639c"):
                crown?new Color("a7b74f"):new Color("d3ded7");
            DrawColoredPolygon(diamond,color);
            DrawPolyline([diamond[0],diamond[1],diamond[2],diamond[3],diamond[0]],new Color("637a85"),.6f,true);
        }
    }

    private void DrawBlizzard(Rect2 area)
    {
        int size=Layout.Width;
        float scale=Math.Min(area.Size.X/(size+1),area.Size.Y/(size*.6f+2));
        Vector2 Point(float x,float z)=>area.GetCenter()+new Vector2((x-size*.5f)*scale,(z-size*.5f)*scale*.6f);
        DrawRect(new Rect2(Point(0,0),new(size*scale,size*scale*.6f)),new Color("b9e6ed"));
        DrawRect(new Rect2(Point(1,1),new((size-2)*scale,(size-2)*scale*.6f)),new Color("68b7cd"));
        for(int x=1;x<size-1;x++)for(int z=1;z<size-1;z++)
        {
            if(Layout.ClearCells.Contains((x,z)))continue;
            var p=Point(x+.5f,z+.5f);DrawColoredPolygon([p+new Vector2(-scale*.4f,0),p+new Vector2(scale*.4f,0),p+new Vector2(0,-scale)],new Color("777bce"));
        }
    }

    private void DrawGarden(Rect2 area)
    {
        var stage=Layout;
        float scale=Math.Min(area.Size.X/(stage.Width+1),area.Size.Y/(stage.Height*.6f+3));
        Vector2 Project(float x,float z,float y=0)=>area.GetCenter()+new Vector2((x-stage.Width*.5f)*scale,(z-stage.Height*.5f)*scale*.6f-y*scale);
        for(int z=0;z<stage.Height;z++)for(int x=0;x<stage.Width;x++)
        {
            bool wall=x==0||z==0||x==stage.Width-1||z==stage.Height-1;
            bool paved=Math.Abs(x-stage.Width/2)+Math.Abs(z-stage.Height/2)<=3;
            var p=Project(x,z,wall?.7f:0);
            DrawRect(new Rect2(p,new(scale,scale*.6f)),wall?new Color("b8bca4"):paved?new Color("d0d0bb"):new Color("6a993c"));
            if(wall)DrawLine(p,p+new Vector2(scale,0),new Color("e4e3ce"),1);
            else if(stage.At(x,z).Kind==CellKind.Pillar)
            {
                var foot=Project(x+.5f,z+.5f);
                float height=(stage.At(x,z).Tier+(stage.At(x,z).ObstacleHeight??.9f))*scale;
                DrawLine(foot,foot-new Vector2(0,height),new Color("8a927e"),scale*.8f);
                DrawCircle(foot-new Vector2(0,height),scale*.42f,new Color("dbdcc4"));
            }
        }
    }
}
