using BlastCircuit.Rendering;
using Godot;
using static BlastCircuit.Rendering.ArtGeometry;

namespace BlastCircuit.Arena.Stages;

public partial class TempleStageView
{
    /// <summary>A sky citadel in the castle's dark backdrop, informed by Bomberman 64's
    /// Black Fortress descending through the clouds: a rocky crag below the foundation,
    /// four corner turrets with braziers and pennants, heraldic wall banners,
    /// floating turret islets and the brass Orrery Keep. None of it is walkable.</summary>
    private void BuildTopRulesExterior()
    {
        var scenery=_scenery!;
        var crest = OrreryStarMesh();
        float upperRise = _castleDeckHeight - 2 * HeightScale;
        BuildTopRulesBanner(scenery, -1, crest, upperRise);
        BuildTopRulesBanner(scenery, 1, crest, upperRise);
        BuildTopRulesMoth(scenery);
        BuildOrbitalBackdrop();
        BuildPrismStation();
        BuildSkyFerry(scenery);
    }

    private void BuildSkyFerry(Node3D scenery)
    {
        var origin=new Vector3(Width+11.25f,-9.6f,10.0f);
        var ship=Prop(scenery,"ObservatoryFerry",origin);
        var brass=_art.Toy(new("c19756"),.51f);
        var silk=_art.Color(new("b85158"),.73f);
        var navy=_art.Color(new("354062"),.77f);
        var cream=_art.Color(new("f5d7a1"),.77f);
        var glass=Glow(new("ffc97c"),.45f);
        var envelope=Prop(ship,"SilkEnvelope",Vector3.Zero);
        // Scalloped gores wrap the long axis, with a brass cap at each pole.
        for(int i=0;i<10;i++)
        {
            float a=i*Mathf.Tau/10;
            var (sin,cos)=PresentationMath.SinCos(a);
            var gore=Bead(envelope,new(0,.39f*cos,.39f*sin),new(3.96f,1.12f,1.06f),i%2==0?silk:cream);
            PresentationMath.Orient(gore,new(a,0,0));
        }
        foreach(int side in new[]{-1,1})
        {
            Bead(envelope,new(side*1.83f,0,0),new(.41f,1.35f,1.35f),brass);
            foreach(int z in new[]{-1,1})
                PresentationMath.Orient(Box(ship,new(side*.68f,-.95f,z*.28f),new(.055f,.92f,.055f),brass),new(0,0,-side*.33f));
        }
        RoundedBox(ship,new(0,-1.43f,0),new(1.80f,.71f,.88f),navy,.76f);
        RoundedBox(ship,new(0,-1.20f,0),new(1.94f,.15f,.94f),brass,.44f);
        for(int i=-1;i<=1;i++)
            Bead(ship,new(i*.42f,-1.43f,.41f),new(.23f,.23f,.09f),glass);
        var screw=Prop(ship,"FerryPropeller",new(2.13f,0,0));
        Bead(screw,Vector3.Zero,new(.47f,.42f,.42f),navy);
        for(int i=0;i<3;i++)
        {
            var blade=Prop(screw,"Blade",Vector3.Zero);
            blade.Basis=PresentationMath.Rotation(new(i*Mathf.Tau/3,0,0));
            Bead(blade,new(0,.53f,0),new(.12f,.85f,.26f),brass);
        }
        _sceneryMotion.Add(t=>
        {
            var (sin,cos)=PresentationMath.SinCos(t*.23f);
            ship.Position=origin+new Vector3(.40f*cos,.42f*PresentationMath.Sin(t*.71f),1.15f*sin);
            ship.Basis=PresentationMath.Rotation(new(-.36f,.28f+.18f*cos,.055f*sin));
            screw.Basis=PresentationMath.Rotation(new(t*3.7f,0,0));
        });
    }

    private void BuildPrismStation()
    {
        var basePaint=_art.Color(new("3c3b58"),.88f);
        var enamel=_art.Color(new("766e88"),.77f);
        var trim=_art.Color(new("a2916f"),.7f);
        var windows=Glow(new("bba789"),.35f);
        var station=Prop(this,"PrismRelayStation",new(Width+5.8f,-2.4f,3.0f),-.16f);
        Bead(station,new(0,-.74f,0),new(3.3f,1.40f,2.4f),basePaint);
        Box(station,new(0,-.13f,0),new(2.24f,.29f,1.70f),enamel,.15f);
        Box(station,new(0,.46f,0),new(1.41f,1.06f,1.04f),basePaint,.14f);
        Bead(station,new(0,.98f,0),new(1.67f,1.08f,1.26f),enamel);
        Box(station,new(0,1.60f,0),new(.15f,.42f,.15f),trim,.03f);
        for(int i=-1;i<=1;i++)
            Bead(station,new(i*.41f,.50f,.534f),new(.25f,.57f,.09f),windows);
        Bead(station,new(.72f,.97f,0),new(.25f,.44f,.48f),trim).Name="PrismAperture";
        BuildPrismCourier(station.Position,basePaint,enamel,windows);

        var wake=new SurfaceTool();
        wake.Begin(Mesh.PrimitiveType.Triangles);
        Vector3 At(float t,float across)
        {
            float arc=PresentationMath.Sin(t*Mathf.Pi*.8f);
            return new(Width+6.45f+t*4.0f+arc*3.1f+across*(.20f+t*.95f),
                -1.35f+t*3.0f+across*.65f,3.0f-t*11.2f+t*t*3.9f);
        }
        void Vertex(float t,float across)
        {
            wake.SetNormal(Vector3.Up);
            wake.SetUV(new(t,(across+1)*.5f));
            wake.AddVertex(At(t,across));
        }
        const int segments=30;
        for(int i=0;i<segments;i++)
        {
            float a=i/(float)segments,b=(i+1)/(float)segments;
            Vertex(a,-1);Vertex(b,-1);Vertex(b,1);
            Vertex(a,-1);Vertex(b,1);Vertex(a,1);
        }
        wake.Index();
        _prismWake=new ShaderMaterial{Shader=StageShader(PrismWakeShader)};
        AddChild(new MeshInstance3D{Name="PrismRelaySpectralWake",Mesh=wake.Commit(),MaterialOverride=_prismWake,
            CastShadow=GeometryInstance3D.ShadowCastingSetting.Off});
        UpdateOrreryCoreQuality();
    }

    private void BuildPrismCourier(Vector3 relay,Material dark,Material enamel,Material window)
    {
        var courier=Prop(_scenery!,"PrismCourier",relay);
        Bead(courier,Vector3.Zero,new(.58f,.25f,1.12f),dark);
        Bead(courier,new(0,.13f,-.048f),new(.46f,.24f,.59f),enamel);
        Bead(courier,new(0,.14f,.28f),new(.24f,.14f,.10f),window);
        for(int side=-1;side<=1;side+=2)
            Plate(courier,new(side*.32f,.06f,-.12f),
                [new(0,-.12f),new(side*.34f,-.06f),new(side*.26f,.15f),new(0,.22f)],.073f,enamel);

        _sceneryMotion.Add(t=>
        {
            float age=t%29;
            courier.Visible=age is >=1.4f and <8.2f;
            if(!courier.Visible)return;
            float approach=Mathf.SmoothStep(1.4f,4.15f,age);
            float depart=Mathf.SmoothStep(5.05f,8.2f,age);
            courier.Position=relay+new Vector3(1.1f+4.7f*(1-approach)+depart*3.3f,
                1.17f+depart*1.85f,1.2f+6.8f*(1-approach)-depart*9.75f);
            courier.Basis=PresentationMath.Rotation(new(.12f,.56f+depart*2.15f,.38f*depart));
        });
    }

    private ShaderMaterial? _prismWake;
    private const string PrismWakeShader="""
shader_type spatial;
render_mode unshaded, cull_disabled, shadows_disabled, fog_disabled, depth_draw_never;
uniform float shimmer=0.0;
uniform float orbit_clock=0.0;
void fragment(){
    float width=abs(UV.y*2.0-1.0);
    float fade=(1.0-smoothstep(.56,1.0,width))*(1.0-smoothstep(.38,1.0,UV.x));
    vec3 spectrum=.43+.18*cos(6.28318*(UV.y+vec3(.05,.38,.68)));
    float dust=.85+.15*sin(UV.x*35.0+UV.y*9.0-orbit_clock*.52);
    ALBEDO=spectrum*mix(.77,dust,shimmer);
    ALPHA=fade*(.42+.13*shimmer);
}
""";

    private void BuildTopRulesBanner(Node3D parent, int side, Mesh crest, float upperRise)
    {
        // Shallow relief keeps the upper walk clear in front of the rear wall.
        var banner = Prop(parent, "WallBanner", new(Width / 2f + side * 4, 4.75f + upperRise, 1.012f));
        var cloth = _art.Color(new("712742"), .86f);
        var gold = _art.Color(new("b68952"), .58f);
        Box(banner,new(0,.08f,0),new(1.02f,.08f,.06f),gold,.01f);
        Plate(banner,new(0,0,.012f),[new(-.42f,0),new(.42f,0),new(.42f,-1.45f),new(0,-1.72f),new(-.42f,-1.45f)],.02f,cloth);
        Plate(banner,new(0,0,.026f),[new(-.36f,-.06f),new(.36f,-.06f),new(.36f,-1.38f),new(0,-1.6f),new(-.36f,-1.38f)],.01f,gold);
        Plate(banner,new(0,0,.034f),[new(-.31f,-.1f),new(.31f,-.1f),new(.31f,-1.34f),new(0,-1.53f),new(-.31f,-1.34f)],.01f,cloth);
        banner.AddChild(new MeshInstance3D
        {
            Mesh = crest,
            MaterialOverride = gold,
            Position = new(0, -.79f, .052f),
            Scale = new(.41f, .41f, .08f),
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off
        });
    }

    private void BuildTopRulesObservatoryWindows(float upperRise)
    {
        var shader = StageShader(ObservatoryWindowShader);
        var rose = new ShaderMaterial { Shader = shader };
        rose.SetShaderParameter("rose_window", true);
        var flank = new ShaderMaterial { Shader = shader };
        var unitPane = PrimitiveTemplates.Get("QuadMesh", ("size", Vector2.One));
        var sill = _art.Color(new("777387"), .73f);
        foreach (int bay in new[] { -1, 0, 1 })
        {
            float x = Width / 2f + bay * 6.1f;
            float width = bay == 0 ? 4.06f : 2.48f;
            float height = bay == 0 ? 2.18f : 1.85f;
            float bottom = 3.19f + upperRise;
            AddChild(new MeshInstance3D
            {
                Name = bay == 0 ? "ObservatoryRose" : $"ObservatoryArch{bay + 1}",
                Mesh = unitPane,
                MaterialOverride = bay == 0 ? rose : flank,
                Position = new(x, bottom + height / 2, 1.004f),
                Scale = new(width, height, 1),
                CastShadow = GeometryInstance3D.ShadowCastingSetting.Off
            });
            Box(this, new(x, bottom, 1.019f), new(width, .12f, .106f), sill, .035f);
        }
    }

    private const string ObservatoryWindowShader = """
shader_type spatial;
uniform bool rose_window = false;
void fragment(){
    vec2 p=vec2(UV.x*2.0-1.0,1.0-UV.y);
    float arch=length(vec2(p.x,max(0.0,p.y-.51)*2.0));
    float frame=max(arch,1.0-p.y*14.0);
    if(frame>1.0){discard;}

    vec2 chart=vec2(p.x*1.35,(p.y-.52)*1.87);
    float r=length(chart);
    float angle=atan(chart.y,chart.x+.00001);
    float spoke=abs(sin(angle*4.0))*r;
    float orbits=min(abs(r-.31),abs(r-.60));
    float rings=1.0-smoothstep(.018,.037,orbits);
    float radial=(1.0-smoothstep(.012,.032,spoke))*(1.0-smoothstep(.57,.64,r));
    float lattice=1.0-smoothstep(.018,.035,min(abs(p.x),abs(p.y-.50)));
    float leading=rose_window ? max(rings,radial*.68) : lattice;
    float panes=rose_window ? smoothstep(-.70,.65,sin(angle*3.0)) : smoothstep(-.72,.82,p.x+p.y-.5);
    vec3 glass=mix(vec3(.023,.060,.103),vec3(.094,.055,.153),panes);
    glass+=vec3(.014,.046,.050)*(1.0-min(1.0,r));
    vec2 point=abs(chart);
    float star=1.0-smoothstep(.82,1.0,sqrt(point.x/.19)+sqrt(point.y/.24));
    if(!rose_window){star*=.63;}

    vec3 paint=mix(glass,vec3(.30,.19,.105),leading*.76);
    paint=mix(paint,vec3(.66,.46,.23),star);
    paint=mix(paint,vec3(.31,.22,.13),smoothstep(.82,.86,frame));
    paint=mix(paint,vec3(.052,.059,.082),smoothstep(.93,.97,frame));
    ALBEDO=paint;
    EMISSION=paint*.30;
    ROUGHNESS=.62;
    SPECULAR=.22;
}
""";

    private void BuildTopRulesObservatory()
    {
        var at = new Vector3(-6.45f, 1.23f, -2.3f);
        var islet = Prop(this, "FloatingIslet", at);
        var rock = _art.Color(new("465667"), .92f);
        var navy = _art.Toy(new("315468"), .54f);
        var brass = _art.Toy(new("c29c64"), .50f);
        var bronze = _art.Color(new("80604b"), .69f);
        var glass = NightGlass(new("487687"), new("77d6ed"), .76f);
        Cone(islet, new(0, -1.2f, 0), 1.3f, 2.4f, rock, 7).Basis =
            new Basis(Vector3.Right * 1.25f, Vector3.Down, Vector3.Forward * 1.25f);
        var quay = Cylinder(islet, new(0, .02f, 0), 1.3f, .18f, navy);
        quay.Scale = new(1.25f, 1.3f, 1.25f);
        Box(islet, new(0, .24f, 0), new(1.56f, .36f, 1.56f), brass, .13f);
        var rotunda = Cylinder(islet, new(0, .56f, 0), 1.3f, .18f, _castleWallMaterial);
        rotunda.Scale = new(.58f, 2.45f, .58f);
        Sphere(islet, new(0, .76f, 0), new(1.51f, .95f, 1.51f), navy);
        Box(islet, new(0, .60f, .733f), new(.42f, .37f, .13f), bronze, .08f);
        var window=NightGlass(new("524860"),new("ffc588"),1.06f);
        foreach(float yaw in new[]{-.95f,-.51f,.51f,.95f})
        {
            var bay=PresentationMath.Orient(Prop(islet,"ObservatoryWindow",new(0,.61f,0)),new(0,yaw,0));
            Box(bay,new(0,0,.75f),new(.18f,.28f,.05f),window,.02f);
        }
        Box(islet, new(0, 1.18f, 0), new(.56f, .51f, .36f), brass, .09f);

        var telescope = Prop(islet, "ObservatoryTelescope", new(0, 1.50f, 0));
        FaceDisc(telescope, new(0, 0, -.57f), .16f, .35f, bronze);
        FaceDisc(telescope, new(0, 0, .05f), .30f, 1.18f, navy);
        FaceDisc(telescope, new(0, 0, -.39f), .32f, .13f, brass);
        FaceDisc(telescope, new(0, 0, .51f), .37f, .36f, bronze);
        FaceDisc(telescope, new(0, 0, .72f), .43f, .16f, brass);
        FaceDisc(telescope, new(0, 0, .81f), .34f, .045f, glass);
        telescope.Basis = PresentationMath.Rotation(new(-.78f, -1.14f, 0));
        _sceneryMotion.Add(t =>
        {
            islet.Position = at + Vector3.Up * (.20f * PresentationMath.Sin(t * .45f));
            telescope.Basis = PresentationMath.Rotation(new(-.78f, -1.14f + .17f * PresentationMath.Sin(t * .33f), 0));
        });
    }

    private void BuildTopRulesMoth(Node3D scenery)
    {
        var copper = _art.Color(new("b88c68"), .68f);
        var teal = _art.Color(new("547d89"), .78f);
        var darkTeal = _art.Color(new("4a6479"), .78f);
        var silk = NightGlass(new("bcab98"), new("9fe4df"), .80f);
        var at = new Vector3(-6.55f, .12f, 4.7f);
        var moth = Prop(scenery, "OrreryMoth", at);
        Sphere(moth, new(0, -.10f, 0), new(.16f, .52f, .15f), copper);
        Sphere(moth, new(0, .18f, .015f), Vector3.One * .19f, copper);
        var wings = new Node3D[2];
        for (int wing = 0; wing < wings.Length; wing++)
        {
            float side = wing == 0 ? -1 : 1;
            Box(moth, new(side * .107f, .316f, .015f), new(.028f, .27f, .027f), copper)
                .Basis = PresentationMath.Rotation(new(0, 0, -side * .48f));
            var hinge = Prop(moth, "Wing" + wing, new(side * .069f, 0, 0));
            wings[wing] = hinge;
            Plate(hinge, new(0, 0, -.024f),
                [new(0,.05f),new(side*.52f,.05f),new(side*.70f,-.24f),new(side*.43f,-.45f),new(side*.19f,-.38f),new(0,-.22f)],
                .034f, darkTeal);
            Plate(hinge, Vector3.Zero,
                [new(0,.16f),new(side*.97f,.61f),new(side*.94f,.29f),new(side*.68f,.05f),new(side*.22f,-.08f),new(0,-.09f)],
                .035f, teal);
            Plate(hinge, new(side*.54f,.22f,.023f),
                [new(-side*.23f,-.13f),new(side*.06f,.10f),new(side*.24f,.17f),new(side*.16f,-.02f)],
                .015f, silk);
        }
        moth.Basis = PresentationMath.Rotation(new(-.34f, -.20f, .35f));
        _sceneryMotion.Add(t =>
        {
            float hover = t * .73f;
            moth.Position = at + new Vector3(PresentationMath.Sin(hover) * .34f, PresentationMath.Sin(hover * 1.3f) * .20f, 0);
            float flap = .28f + .48f * PresentationMath.Sin(t * 1.61f);
            wings[0].Basis = PresentationMath.Rotation(new(0, flap, 0));
            wings[1].Basis = PresentationMath.Rotation(new(0, -flap, 0));
        });
    }

    private void BuildTopRulesCoreTurrets(float upperRise)
    {
        var stone=_castleWallMaterial;
        var cap=_art.Color(new("bdc4c5"),.8f);var slate=_art.Toy(new("3d4f7a"),.5f);
        var gold=_art.Color(new("c79a3d"),.4f);var iron=_art.Color(new("2c2f36"),.5f);
        // Corner turrets: tall braziers at the rear, short roofed towers at the front
        // so the near wall stays low and the lower court remains visible.
        foreach(var (x,z,rear) in new[]{(-.45f,-.45f,true),(Width+.45f,-.45f,true),(-.45f,Depth+.45f,false),(Width+.45f,Depth+.45f,false)})
        {
            float baseHeight=rear?6.9f:3.15f,radius=rear?.92f:.7f;
            float height = baseHeight + upperRise;
            var turret=Prop(this,"Turret"+(rear?"Rear":"Front")+(x<0?"West":"East"),new(x,-.94f,z));
            Cylinder(turret,new(0,height/2,0),radius,baseHeight,stone).Scale = new(1, height / baseHeight, 1);
            Cylinder(turret,new(0,height-.05f,0),radius+.12f,.14f,cap);
            Sphere(turret,new(0,height*.62f,radius*.94f),new(.5f,.66f,.10f),gold);
            Sphere(turret,new(0,height*.62f,radius+ .015f),new(.34f,.47f,.08f),Glow(new("ffc793"),1.2f));
            for(int band=1;band<=(rear?3:1);band++)Cylinder(turret,new(0,band*1.7f,0),radius+.03f,.08f,gold);
            if(rear)
            {
                for(int merlon=0;merlon<8;merlon++)
                {
                    float a=merlon*Mathf.Tau/8;
                    Box(turret,new(Mathf.Cos(a)*.86f,height+.2f,Mathf.Sin(a)*.86f),new(.34f,.36f,.26f),cap,.02f).Rotation=new(0,Mathf.Pi/2-a,0);
                }
                Taper(turret,new(0,height+.2f,0),.32f,.45f,.36f,iron,12);
                Flame(turret,new(0,height+.38f,0),1.4f,x+z);
            }
            else
            {
                Cone(turret,new(0,height+.6f,0),radius+.16f,1.2f,slate,16);
                Pennant(turret,new(0,height+1.15f,0),.9f,new("c2263a"),x*.7f+z);
            }
        }

    }

    private static readonly float[] CragLevels=[-.94f,-1.5f,-2.2f,-2.7f,-3.6f,-4.6f,-5.8f];
    private static readonly float[] CragScales=[1.12f,1.19f,1.09f,1.04f,.88f,.62f,.12f];

    private static Vector3 CragPoint(int width,int depth,int layer,float angle)
    {
        var(sin,cos)=BlastCircuit.Rendering.PresentationMath.SinCos(angle);
        float wobble=layer==0?0:.025f*BlastCircuit.Rendering.PresentationMath.Sin(angle*3+layer*.18f)+
            .014f*BlastCircuit.Rendering.PresentationMath.SinCos(angle*5-layer*.13f).Cos;
        float cc=cos*cos,ss=sin*sin;
        float eighth=cc*cc*cc*cc+ss*ss*ss*ss;
        float rounded=1/(float)Math.Sqrt(Math.Sqrt(Math.Sqrt(eighth)));
        float shape=Mathf.Lerp(rounded,1.0f,layer/(float)(CragLevels.Length-1));
        float size=CragScales[layer]*(1+wobble)*shape;
        return new(width/2f+cos*width/2f*size,CragLevels[layer],depth/2f+sin*depth/2f*size);
    }

    /// <summary>Broad rock planes with eroded shoulders and an irregular undercut.</summary>
    private static ArrayMesh CragMesh(int width,int depth)
    {
        var surface=new SurfaceTool();surface.Begin(Mesh.PrimitiveType.Triangles);
        const int segments=24;
        // Broad, rounded shoulders and two eroded shelves remain visible below
        // the near wall; only the deep keel narrows to a tabletop-rock point.
        var levels=CragLevels;
        var center=new Vector3(width/2f,0,depth/2f);
        Vector3 Point(int layer,int i)=>CragPoint(width,depth,layer,i*Mathf.Tau/segments);
        Vector3 Normal(int layer,int i)
        {
            var tangent=Point(layer,i+1)-Point(layer,i-1);
            var vertical=Point(Math.Min(levels.Length-1,layer+1),i)-Point(Math.Max(0,layer-1),i);
            var n=vertical.Cross(tangent).Normalized();var p=Point(layer,i)-center;
            if(n.Dot(new(p.X,0,p.Z))<0)n=-n;
            return n;
        }
        void Triangle(Vector3 a,Vector3 b,Vector3 c,Vector3 na,Vector3 nb,Vector3 nc)
        {
            if((b-a).Cross(c-a).Dot(na+nb+nc)>=0){(b,c)=(c,b);(nb,nc)=(nc,nb);}
            var face=(c-a).Cross(b-a).Normalized();
            foreach(var p in new[]{a,b,c})
            {surface.SetNormal(face);surface.SetUV(new(p.X+p.Z,p.Y));surface.AddVertex(p);}
        }
        for(int layer=0;layer<levels.Length-1;layer++)for(int i=0;i<segments;i++)
        {
            var a=Point(layer,i);var b=Point(layer,i+1);var c=Point(layer+1,i+1);var d=Point(layer+1,i);
            Triangle(a,b,c,Normal(layer,i),Normal(layer,i+1),Normal(layer+1,i+1));
            Triangle(a,c,d,Normal(layer,i),Normal(layer+1,i+1),Normal(layer+1,i));
        }
        for(int i=0;i<segments;i++)
        {
            Triangle(new(center.X,levels[0],center.Z),Point(0,i),Point(0,i+1),Vector3.Up,Vector3.Up,Vector3.Up);
            int bottom=levels.Length-1;
            Triangle(new(center.X,levels[bottom],center.Z),Point(bottom,i+1),Point(bottom,i),Vector3.Down,Vector3.Down,Vector3.Down);
        }
        surface.Index();return surface.Commit();
    }
}
