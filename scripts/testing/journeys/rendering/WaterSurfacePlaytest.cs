using Godot;
using Bomber.Client.Sessions;
using BlastCircuit.Arena;
using BlastCircuit.Arena.Stages;
using BlastCircuit.Rendering;

namespace BlastCircuit.Testing;

public partial class PlaytestDriver
{
    private async Task WaterSurface()
    {
        Check(!_headless,"water surface regression requires real rendered pixels");
        var quality=_root.Preferences.Graphics;
        var lighting=_root.Preferences.StageLighting;
        var size=GetWindow().Size;
        var defects=new List<string>();
        try
        {
            await WindowMode(Window.ModeEnum.Windowed,"water inspection uses a windowed game");
            // These pixel probes belong to this exact ordinary battle-camera composition.
            await ResizeWindow(new(1600,1000));
            _root.Navigate("Modes");await Frames(3);
            _root.StartLocal(new SessionSettings(Stage:"up-and-down",Bots:0),1,practice:true);
            await WaitState(s=>s.GetProperty("phase").GetInt32()==1,"water inspection starts Up & Down",150);
            foreach(var preset in Enum.GetValues<GraphicsPreset>())
            {
                await SelectGraphics(preset);
                var stage=AuditDescendants(LightingArena).OfType<TempleStageView>().Single();
                var water=stage.GetChildren().OfType<MeshInstance3D>().Single(m=>PrimitiveTemplates.Is(m.Mesh,"PlaneMesh"));
                var material=(ShaderMaterial)water.MaterialOverride;
                var shader=material.Shader;
                bool high=preset==GraphicsPreset.High;
                Check(shader==ArtMaterials.WaterShaderFor(preset),"probe observes the active water shader: "+preset);
                Check(shader.Code.Contains("#define SCENE_REFLECTIONS")==high,"scene reflections remain High-only: "+preset);

                // Pin the animation clock and isolate mirror contributions on an
                // immutable fixture shader so the live production shader stays intact.
                const string clockUniform="uniform float water_test_clock=4.0;";
                const string reflectionBranch="if(fresnel>.01&&reach>.25)";
                string clocked=shader.Code.Replace("TIME","water_test_clock",StringComparison.Ordinal)
                    .Replace("uniform float flood_amount=0.0;",clockUniform+"\nuniform float flood_amount=0.0;",StringComparison.Ordinal);
                if(high)
                {
                    Check(clocked.Contains(reflectionBranch,StringComparison.Ordinal),"water fixture can isolate the scene reflection branch");
                    clocked=clocked.Replace(clockUniform,clockUniform+"\nuniform bool water_test_reflections=true;",StringComparison.Ordinal)
                        .Replace(reflectionBranch,"if(water_test_reflections&&fresnel>.01&&reach>.25)",StringComparison.Ordinal);
                }
                using var fixtureShader=new Shader{Code=clocked};
                bool stageProcessing=stage.IsProcessing();
                try
                {
                    material.Shader=fixtureShader;
                    if(high)stage.SetProcess(false);
                    foreach(var time in Enum.GetValues<StageTime>())
                    {
                        await SelectLocalLighting(time);
                        foreach(float clock in high?new[]{1f,4f,9f}:new[]{4f})
                        {
                            material.SetShaderParameter("water_test_clock",clock);await Frames(3);
                            string label=$"water-up-down-{preset}-{time}-{clock:0}";
                            await Capture(label,0);
                            using var image=Image.LoadFromFile(_screenshots[^1]);
                            Check(image.GetWidth()==1600&&image.GetHeight()==1000,"water probes use the expected output composition");

                            // Keep both samples in the open channels. The wider crown link
                            // leaves a narrower east channel, so sample it along its length.
                            var samples=new[]{new Rect2I(655,410,55,45),new Rect2I(939,378,23,108)}
                                .Select(patch=>(Patch:patch,Raw:WaterSpeckles(image,patch))).ToArray();
                            bool reflectionProbe=high&&time==StageTime.Night&&clock==4;
                            bool softwareReflectionProbe=reflectionProbe&&SoftwareRenderer;
                            // The Midday phase named in the retained Metal failure always
                            // gets a control. A raw count already at or below the limit
                            // cannot exceed it after subtracting the baseline contrast.
                            bool needsControl=high&&(time==StageTime.Midday&&clock==9||
                                samples.Any(sample=>sample.Raw>5)||reflectionProbe&&!softwareReflectionProbe);
                            using var control=needsControl?await CaptureWithoutReflections(
                                reflectionProbe&&!softwareReflectionProbe?"water-reflection-control":label+"-no-reflections"):null;
                            foreach(var (patch,raw) in samples)
                            {
                                int speckles=control is null?raw:WaterSpeckles(image,patch,control);
                                Event("water-speckles",new{preset=preset.ToString(),lighting=time.ToString(),clock,
                                    left=patch.Position.X,speckles,raw,matchedControl=control is not null});
                                if(high&&speckles>5)defects.Add($"{label} patch {patch.Position.X}: {speckles} isolated reflection pixels");
                            }

                            if(softwareReflectionProbe)
                            {
                                // llvmpipe can lose the mirror with resolved MSAA depth.
                                // The MSAA-off pair is diagnostic evidence on software only.
                                var viewport=GetViewport();var msaa=viewport.Msaa3D;
                                try
                                {
                                    viewport.Msaa3D=Viewport.Msaa.Disabled;await Frames(6);
                                    await Capture("water-reflection-on-without-msaa",0);
                                    Event("water-reflection-software-msaa",new{adapter=RenderingServer.GetVideoAdapterName(),msaa=msaa.ToString()});
                                    using var on=Image.LoadFromFile(_screenshots[^1]);
                                    using var off=await CaptureWithoutReflections("water-reflection-control");
                                    CheckSceneReflections(on,off);
                                }
                                finally {viewport.Msaa3D=msaa;await Frames(3);}
                            }
                            else if(reflectionProbe)CheckSceneReflections(image,control!);
                        }
                    }
                }
                finally {material.Shader=shader;stage.SetProcess(stageProcessing);await Frames(3);}

                async Task<Image> CaptureWithoutReflections(string label)
                {
                    material.SetShaderParameter("water_test_reflections",false);
                    try
                    {
                        await Capture(label,3);
                        var image=Image.LoadFromFile(_screenshots[^1]);
                        if(image.GetWidth()==1600&&image.GetHeight()==1000)return image;
                        image.Dispose();
                        throw new InvalidOperationException("Reflection control must use the same output composition.");
                    }
                    finally {material.SetShaderParameter("water_test_reflections",true);}
                }
            }

            void CheckSceneReflections(Image on,Image off)
            {
                // The widened foreground rails occlude the old pier reflection
                // region. Use the open sea below two static exterior silhouettes.
                foreach(var (feature,patch) in new[]{
                    ("lighthouse",new Rect2I(225,370,100,56)),
                    ("east sea stack",new Rect2I(1320,407,70,49))})
                {
                    int mirrored=0;
                    for(int y=patch.Position.Y;y<patch.End.Y;y++)for(int x=patch.Position.X;x<patch.End.X;x++)
                    {
                        var delta=on.GetPixel(x,y)-off.GetPixel(x,y);
                        if(Math.Max(Math.Abs(delta.R),Math.Max(Math.Abs(delta.G),Math.Abs(delta.B)))>.04f)mirrored++;
                    }
                    Event("water-scene-reflection",new{feature,mirrored});
                    if(mirrored<250)defects.Add($"High lost its visible scene reflection below the {feature}: {mirrored} pixels");
                }
            }

            Check(defects.Count==0,"open water stays free of white reflection particles while High retains scene reflections"+
                (defects.Count>0?": "+string.Join("; ",defects):""));
        }
        finally
        {
            Input(0,default);_root.Navigate("Modes");await Frames(3);
            await SelectGraphics(quality);await SelectLocalLighting(lighting);await ResizeWindow(size);
        }
    }

    private static int WaterSpeckles(Image image,Rect2I patch,Image? control=null)
    {
        static float Luma(Image frame,int x,int y){var c=frame.GetPixel(x,y);return c.R*.2126f+c.G*.7152f+c.B*.0722f;}
        int count=0;
        var neighbors=new float[4];
        for(int y=patch.Position.Y;y<patch.End.Y;y++)for(int x=patch.Position.X;x<patch.End.X;x++)
        {
            float contrast=Contrast(image,x,y);
            if(contrast>.06f&&(control is null||contrast-Math.Max(0,Contrast(control,x,y))>.06f))count++;
        }
        return count;

        float Contrast(Image frame,int x,int y)
        {
            neighbors[0]=Luma(frame,x-1,y);neighbors[1]=Luma(frame,x+1,y);
            neighbors[2]=Luma(frame,x,y-1);neighbors[3]=Luma(frame,x,y+1);Array.Sort(neighbors);
            return Luma(frame,x,y)-(neighbors[1]+neighbors[2])*.5f;
        }
    }
}
