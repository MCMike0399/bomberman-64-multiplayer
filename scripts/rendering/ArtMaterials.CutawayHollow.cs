using Godot;
namespace BlastCircuit.Rendering;

public sealed partial class ArtMaterials
{
    private static Shader? _hollowSurfaceShader,_hollowMeadowShader,_hollowGrassShader;
    public ShaderMaterial HollowSurface(int kind)
    {
        var shader=kind==4
            ?_hollowMeadowShader??=new Shader{Code=HollowSurfaceShader.Replace("render_mode diffuse_burley;","render_mode diffuse_burley, fog_disabled;",StringComparison.Ordinal)}
            :_hollowSurfaceShader??=new Shader{Code=HollowSurfaceShader};
        var material=new ShaderMaterial{Shader=shader};
        material.SetShaderParameter("surface_kind",kind);
        foreach(var(name,color)in new[]{("topsoil","60442f"),("loam","a46b43"),("clay","c49b70"),("base_soil","70503a"),
            ("valley_turf","426b36"),("plateau_turf","63834b")})material.SetShaderParameter(name,new Color(color));
        GraphicsQuality.ApplyShaderDetail(material);return material;
    }
    public ShaderMaterial HollowGrass()=>new(){Shader=_hollowGrassShader??=new Shader{Code=HollowGrassShader}};

    private const string HollowSurfaceShader="""
shader_type spatial;
render_mode diffuse_burley;
uniform int surface_kind=0;
uniform float quality_detail=1.0;
uniform float quality_premium=0.0;
uniform float ambient_clock=0.0;
uniform float arena_width=21.0;
uniform vec4 topsoil : source_color;
uniform vec4 loam : source_color;
uniform vec4 clay : source_color;
uniform vec4 base_soil : source_color;
uniform vec4 valley_turf : source_color;
uniform vec4 plateau_turf : source_color;
uniform vec4 stone_tint : source_color=vec4(1);
varying vec3 world;
varying vec3 arena;
varying vec3 world_normal;
"""+"\n"+IntegerNoiseHash+"\n"+"""
float cloud(vec2 p){
 vec2 i=floor(p),f=fract(p);f=f*f*(3.0-2.0*f);
 return mix(mix(hash(i),hash(i+vec2(1,0)),f.x),mix(hash(i+vec2(0,1)),hash(i+vec2(1)),f.x),f.y);
}
float cut_top(float x){
 x=min(x,arena_width-x);
 if(x<1.0)return 2.6+.9775*smoothstep(-1.5,1.0,x);
 if(x<1.5)return mix(3.5775,2.85,smoothstep(1.0,1.5,x));
 if(x<3.0)return 2.85;
 if(x<5.0)return (5.0-x)*1.35+.15;
 return .15;
}
void vertex(){arena=VERTEX;world=(MODEL_MATRIX*vec4(VERTEX,1)).xyz;world_normal=normalize(MODEL_NORMAL_MATRIX*NORMAL);}
void fragment(){
 float wash=cloud(arena.xz*.42);
 if(surface_kind==0){
   // Four broad deposits, with no repeated grain or thin linework.
   ALBEDO=loam.rgb*(.88+wash*.22);
   float seam=arena.y+.08*sin(arena.x*.92)+.14*(wash-.5);
   float clay_band=smoothstep(-1.34,-1.27,seam)*(1.0-smoothstep(-.83,-.76,seam));
   ALBEDO=mix(ALBEDO,clay.rgb,clay_band);
   ALBEDO=mix(ALBEDO,base_soil.rgb,1.0-smoothstep(-1.38,-1.30,arena.y));
   ALBEDO=mix(ALBEDO,topsoil.rgb,smoothstep(cut_top(arena.x)-.32,cut_top(arena.x)-.26,arena.y));
 }else if(surface_kind==1){
   float edge=min(arena.x,arena_width-arena.x);
   float freckles=cloud(arena.xz*4.0);
   if(edge<5.0){
     float terrace=.5+.5*sin(arena.y*6.1+arena.z*.45+wash*2.8);
     float chalk=smoothstep(.55,.82,freckles*.45+wash*.55)*smoothstep(.32,.78,terrace);
     ALBEDO=mix(loam.rgb,clay.rgb,.11+wash*.25+chalk*.49)*(.89+freckles*.18);
   }else ALBEDO=valley_turf.rgb*(.86+wash*.25);
 }else if(surface_kind==2){
   ALBEDO=mix(vec3(.25,.31,.30),vec3(.40,.46,.41),wash)*stone_tint.rgb;
   float cap=smoothstep(.64,1.05,arena.y)*smoothstep(-.05,.55,world_normal.y);
   vec3 moss=mix(vec3(.20,.29,.10),vec3(.37,.45,.19),wash);
   ALBEDO=mix(ALBEDO,moss,cap*.94);
 }else if(surface_kind==4){
   float gust=.55+.25*sin(arena.x*.63+arena.z*.37-ambient_clock*1.65)
      +.2*sin(arena.x*.27-arena.z*.41-ambient_clock*.73);
   float field=cloud(arena.xz*.23);
   ALBEDO=plateau_turf.rgb*(.73+field*.39+gust*.045);
   float edge=min(arena.x,arena_width-arena.x);
   float ribbon=abs(edge+2.4+.62*sin(arena.z*.55));
   float petals=smoothstep(.55,.82,cloud(arena.xz*3.0))*(1.0-smoothstep(.20,.72,ribbon));
   ALBEDO=mix(ALBEDO,vec3(.45,.37,.19),petals*.72);
   float side=smoothstep(1.78,3.70,-edge+.48*sin(arena.z*.49));
   float pump_clearing=(1.0-smoothstep(2.8,5.0,abs(arena.z-6.3)))*step(arena_width,arena.x);
   float rear=smoothstep(1.8,4.1,-arena.z)*smoothstep(4.0,8.6,abs(arena.x-arena_width*.5));
   float forest=max(side*(1.0-pump_clearing*.74),rear);
   vec3 duff=mix(vec3(.037,.071,.048),vec3(.104,.155,.096),cloud(arena.xz*1.25));
   ALBEDO=mix(ALBEDO,duff,forest*.90);
   float track=abs(arena.x+2.75-.29*sin(arena.z*.56));
   float path=(1.0-smoothstep(.16,.44,track))*smoothstep(2.0,4.0,arena.z)
             *(1.0-smoothstep(11.0,13.2,arena.z));
   ALBEDO=mix(ALBEDO,vec3(.32,.28,.17),path*.63);
 }else if(surface_kind==5)ALBEDO=valley_turf.rgb*(.93+wash*.14);
 else if(surface_kind==6){
   float shoulder=min(arena.x,arena_width-arena.x);
   float ragged=.80+cloud(vec2(arena.z*.84,6.0))*.10;
   float turf=1.0-smoothstep(ragged-.025,ragged+.025,shoulder);
   ALBEDO=mix(loam.rgb*(.94+wash*.12),valley_turf.rgb*(.95+wash*.10),turf);
 }
 else ALBEDO=plateau_turf.rgb*.94;
 ROUGHNESS=.95;SPECULAR=.18;
}
""";

    private const string HollowGrassShader="""
shader_type spatial;
render_mode diffuse_burley, cull_disabled;
uniform vec4 paint : source_color=vec4(.306,.475,.247,1);
uniform vec4 tip_paint : source_color=vec4(.77,.71,.42,1);
uniform float ambient_clock=0.0;
varying float gust;
void vertex(){
 vec3 world=(MODEL_MATRIX*vec4(VERTEX,1.0)).xyz;
 gust=.55+.25*sin(world.x*.63+world.z*.37-ambient_clock*1.65)+.2*sin(world.x*.27-world.z*.41-ambient_clock*.73);
 float flutter=sin(world.x*3.1+world.z*2.7-ambient_clock*4.2);
 vec3 bend=vec3(.13*gust+.025*flutter,0,.065*gust)*UV.y*UV.y*COLOR.a;
 VERTEX+=inverse(mat3(MODEL_MATRIX))*bend;
}
void fragment(){
 float tip=smoothstep(.32,.82,UV.y)*.68;
 ALBEDO=mix(paint.rgb,tip_paint.rgb,tip)*COLOR.rgb*mix(.70,1.04,UV.y)*(1.0+gust*.05);
 ROUGHNESS=.92;SPECULAR=.15;
}
""";
}
