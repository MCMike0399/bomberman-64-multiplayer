using Godot;
namespace BlastCircuit.UI;

/// <summary>The menus' dusk look: warm charcoal cards, cream type, paper keys, clay actions and butter focus.</summary>
/// <remarks>
/// Menus sit over a moonlit paper diorama. Copy is plain cream without outlines on dark cards; the keys
/// have light paper faces and a darker bevel that drops when pressed. A butter outline helps a gamepad
/// player find the focused key from the sofa. Only the wordmark and victory titles use a sticker edge. The
/// battle HUD keeps <see cref="ArcadeTheme"/>, whose outlined type must read over the arena.
/// </remarks>
public static class StudioTheme
{
    public static readonly Color Paper=new("fbf7ef"), Linen=new("f1e9da"), Sand=new("e6d9c2"), Line=new("d6c5a8"),
        Ink=new("2d2723"), InkSoft=new("5c534a"),
        Cream=new("fbf3e4"), CreamSoft=new("d9cdbd"), Muted=new("bcafa3"), Night=new("1e1a1f"), Dusk=new("2b2529"), Edge=new("4a403c"),
        Clay=new("d96f4b"), ClayDeep=new("ad5232"), Butter=new("f5c95a"), ButterSoft=new("fde8b0"),
        Sage=new("78a487"), Teal=new("3d8b87"), Slate=new("5a7db6"), Plum=new("8d69a5");
    public static Font Display=>ArcadeTheme.Display;
    public static Font Body=>ArcadeTheme.Body;

    public static Theme Create()
    {
        var t=new Theme {DefaultFont=Body,DefaultFontSize=19};
        t.SetColor("font_color","Label",Cream);t.SetConstant("outline_size","Label",0);
        foreach(var type in new[]{"Button","OptionButton"})
        {
            t.SetFont("font",type,Display);t.SetFontSize("font_size",type,19);
            foreach(var state in new[]{"font_color","font_hover_color","font_pressed_color","font_focus_color","font_hover_pressed_color"})t.SetColor(state,type,Ink);
            t.SetColor("font_disabled_color",type,new Color(Muted,.8f));t.SetConstant("outline_size",type,0);
            t.SetStylebox("normal",type,Key(Paper));t.SetStylebox("hover",type,Key(ButterSoft));
            t.SetStylebox("pressed",type,Key(Butter,true));t.SetStylebox("hover_pressed",type,Key(Butter,true));
            t.SetStylebox("focus",type,FocusRing());t.SetStylebox("disabled",type,Key(Linen,flat:true));
        }
        t.SetStylebox("normal","LineEdit",FieldBox(Line,2));t.SetStylebox("focus","LineEdit",FieldFocus());t.SetStylebox("read_only","LineEdit",FieldBox(Line,2));
        t.SetColor("font_color","LineEdit",Ink);t.SetColor("font_placeholder_color","LineEdit",new Color(Muted,.85f));t.SetColor("caret_color","LineEdit",Clay);
        t.SetColor("selection_color","LineEdit",new Color(Butter,.55f));t.SetFontSize("font_size","LineEdit",19);
        t.SetFont("font","PopupMenu",Display);t.SetFontSize("font_size","PopupMenu",22);
        t.SetColor("font_color","PopupMenu",Ink);t.SetColor("font_hover_color","PopupMenu",Ink);
        var popup=Panel(Paper,Ink,2,14,8);popup.ShadowColor=new Color(Ink,.22f);popup.ShadowSize=18;popup.ShadowOffset=new(0,8);
        t.SetStylebox("panel","PopupMenu",popup);t.SetStylebox("hover","PopupMenu",Panel(Butter,Ink,0,10,8));
        // Toggles keep one raised key height in both states; the drawn switch carries on/off.
        t.SetStylebox("normal","CheckButton",Key(Paper));t.SetStylebox("hover","CheckButton",Key(ButterSoft));
        t.SetStylebox("pressed","CheckButton",Key(Paper));t.SetStylebox("hover_pressed","CheckButton",Key(ButterSoft));
        t.SetStylebox("focus","CheckButton",FocusRing());t.SetStylebox("disabled","CheckButton",Key(Linen,flat:true));
        t.SetFont("font","CheckButton",Body);t.SetFontSize("font_size","CheckButton",18);
        foreach(var state in new[]{"font_color","font_hover_color","font_focus_color","font_pressed_color","font_hover_pressed_color"})t.SetColor(state,"CheckButton",Ink);
        // Sliders: a sand groove, a clay fill and a paper knob with an ink edge.
        var groove=Panel(Edge,null,0,6,0);groove.ContentMarginTop=groove.ContentMarginBottom=4;
        var fill=Panel(Clay,null,0,6,0);fill.ContentMarginTop=fill.ContentMarginBottom=4;
        t.SetStylebox("slider","HSlider",groove);t.SetStylebox("grabber_area","HSlider",fill);t.SetStylebox("grabber_area_highlight","HSlider",Panel(Clay.Lightened(.12f),null,0,6,0));
        t.SetIcon("grabber","HSlider",Knob(26,Paper));t.SetIcon("grabber_highlight","HSlider",Knob(26,ButterSoft));
        t.SetStylebox("focus","HSlider",Panel(Colors.Transparent,Butter,2,14,0));
        // Thin rounded scrollbars that recede into the card until used.
        var track=new StyleBoxEmpty {ContentMarginLeft=3,ContentMarginRight=3,ContentMarginTop=3,ContentMarginBottom=3};
        t.SetStylebox("scroll","VScrollBar",track);t.SetStylebox("scroll_focus","VScrollBar",track);
        t.SetStylebox("grabber","VScrollBar",Panel(Edge,null,0,6,4));t.SetStylebox("grabber_highlight","VScrollBar",Panel(Muted,null,0,6,4));t.SetStylebox("grabber_pressed","VScrollBar",Panel(CreamSoft,null,0,6,4));
        t.SetColor("font_color","SpinBox",Cream);
        t.SetColor("font_color","TooltipLabel",Ink);t.SetStylebox("panel","TooltipPanel",Panel(Paper,Ink,2,10,10));
        return t;
    }

    public static StyleBoxFlat Panel(Color fill,Color? edge=null,int border=2,int radius=12,int margin=16)=>new()
    {
        BgColor=fill,BorderColor=edge??Ink,BorderWidthTop=border,BorderWidthBottom=border,BorderWidthLeft=border,BorderWidthRight=border,
        CornerRadiusTopLeft=radius,CornerRadiusTopRight=radius,CornerRadiusBottomLeft=radius,CornerRadiusBottomRight=radius,
        ContentMarginLeft=margin,ContentMarginRight=margin,ContentMarginTop=margin,ContentMarginBottom=margin,AntiAliasing=true
    };

    /// <summary>A raised paper key with a shaded lip that compresses when pressed.</summary>
    public static StyleBoxFlat Key(Color face,bool pressed=false,bool flat=false,int radius=14,int margin=18)
    {
        var style=Panel(face,flat?Line:Ink,2,radius,margin);
        style.ContentMarginTop=style.ContentMarginBottom=margin*.5f;
        if(flat)return style;
        style.BorderWidthBottom=pressed?2:5;
        style.BorderColor=face.Darkened(.21f);
        style.BorderWidthTop=style.BorderWidthLeft=style.BorderWidthRight=1;
        style.ShadowColor=Ink;style.ShadowSize=1;style.ShadowOffset=new(0,pressed?1:3);
        style.ExpandMarginTop=pressed?0:2;
        if(pressed)style.ContentMarginTop+=3;else style.ContentMarginBottom+=2;
        return style;
    }

    /// <summary>The butter outline traces the outside of the raised key.</summary>
    public static StyleBoxFlat FocusRing(int radius=18)
    {
        var style=Panel(new Color(Butter,.15f),Butter,4,radius,0);
        style.ExpandMarginLeft=style.ExpandMarginRight=4;style.ExpandMarginTop=5;style.ExpandMarginBottom=5;
        return style;
    }

    /// <summary>A warm charcoal card with a hairline edge and a long low shadow, floating over the night scene.</summary>
    public static StyleBoxFlat Card(int margin=30,float opacity=.9f)
    {
        var style=Panel(new Color(Night,opacity),new Color(Edge,.9f),2,24,margin);
        style.ShadowColor=new Color(0,0,0,.38f);style.ShadowSize=34;style.ShadowOffset=new(0,14);
        return style;
    }

    /// <summary>A slightly raised inset inside a card, for grouped rows such as lobby seats.</summary>
    public static StyleBoxFlat Well(int margin=12)=>Panel(Dusk,new Color(Edge,.9f),1,18,margin);

    private static StyleBoxFlat FieldBox(Color edge,int border)
    {
        var style=Panel(Color.FromHtml("fffdf8"),edge,border,14,16);style.ContentMarginTop=style.ContentMarginBottom=10;return style;
    }
    private static StyleBoxFlat FieldFocus()
    {
        var style=FieldBox(Clay,3);style.ShadowColor=new Color(Butter,.55f);style.ShadowSize=7;return style;
    }

    /// <summary>A round paper knob with an ink edge and lip, rasterized once for the slider.</summary>
    private static ImageTexture Knob(int size,Color face)
    {
        var image=Image.CreateEmpty(size,size+3,false,Image.Format.Rgba8);
        float c=(size-1)/2f,outer=size/2f-.5f,inner=outer-2.2f;
        for(int y=0;y<size+3;y++)for(int x=0;x<size;x++)
        {
            float lip=new Vector2(x-c,y-c-3).Length(),d=new Vector2(x-c,y-c).Length();
            float edge=Math.Max(Mathf.Clamp(outer-lip+.5f,0,1),Mathf.Clamp(outer-d+.5f,0,1));
            float inside=Mathf.Clamp(inner-d+.5f,0,1);
            image.SetPixel(x,y,inside>0?Ink.Lerp(face,inside):new Color(Ink,edge));
        }
        return ImageTexture.CreateFromImage(image);
    }

    public static Label Text(Node parent,string text,int size=19,Color? color=null,bool display=false)
    {
        var label=new Label {Text=text};
        label.AddThemeFontSizeOverride("font_size",size);label.AddThemeColorOverride("font_color",color??Cream);
        label.AddThemeConstantOverride("outline_size",0);
        if(display)label.AddThemeFontOverride("font",Display);
        parent.AddChild(label);return label;
    }

    /// <summary>Page titles are cream with a clay offset print; smaller headings stay plain cream.</summary>
    public static Label Heading(Node parent,string text,int size=30,Color? color=null)
    {
        var label=Text(parent,text,size,color??Cream,true);
        if(size>=36)
        {
            label.AddThemeColorOverride("font_shadow_color",new Color(Clay,.85f));
            label.AddThemeConstantOverride("shadow_offset_x",3);label.AddThemeConstantOverride("shadow_offset_y",Math.Max(3,size/14));
            label.AddThemeConstantOverride("shadow_outline_size",0);
        }
        return label;
    }

    /// <summary>A sticker title: clay letters with a paper edge and a hard ink drop.</summary>
    public static Label Sticker(Node parent,string text,int size,Color? fill=null)
    {
        var label=Text(parent,text,size,fill??Clay,true);
        int edge=Math.Clamp(size/7,6,16);
        label.AddThemeConstantOverride("outline_size",edge);label.AddThemeColorOverride("font_outline_color",Paper);
        label.AddThemeColorOverride("font_shadow_color",Ink);label.AddThemeConstantOverride("shadow_outline_size",edge);
        label.AddThemeConstantOverride("shadow_offset_x",0);label.AddThemeConstantOverride("shadow_offset_y",Math.Max(4,size/12));
        return label;
    }

    public static Label Hint(Node parent,string text,int size=15)
    {
        var label=Text(parent,text,size,Muted);label.AutowrapMode=TextServer.AutowrapMode.WordSmart;return label;
    }

    public static Button Button(Node parent,string text,Action action,bool primary=false)
    {
        var button=new Button {Text=text,CustomMinimumSize=new(0,52),MouseDefaultCursorShape=Control.CursorShape.PointingHand};
        if(primary)Primary(button);
        button.Pressed+=action;parent.AddChild(button);return button;
    }

    /// <summary>The page's main action: a clay key with paper lettering.</summary>
    public static Button Primary(Button button)
    {
        button.AddThemeStyleboxOverride("normal",Key(Clay));button.AddThemeStyleboxOverride("hover",Key(Clay.Lightened(.1f)));
        button.AddThemeStyleboxOverride("pressed",Key(ClayDeep,true));button.AddThemeStyleboxOverride("hover_pressed",Key(ClayDeep,true));
        button.AddThemeStyleboxOverride("disabled",Key(Linen,flat:true));
        foreach(var state in new[]{"font_color","font_hover_color","font_pressed_color","font_focus_color","font_hover_pressed_color"})button.AddThemeColorOverride(state,Paper);
        return button;
    }

    /// <summary>Text-only navigation such as Back: no key face until it is hovered or focused.</summary>
    public static Button Quiet(Button button)
    {
        foreach(var state in new[]{"normal","pressed","hover_pressed","disabled"})button.AddThemeStyleboxOverride(state,new StyleBoxEmpty {ContentMarginLeft=16,ContentMarginRight=16});
        button.AddThemeStyleboxOverride("hover",Panel(new Color(Cream,.09f),new Color(0,0,0,0),0,14,16));
        button.AddThemeStyleboxOverride("focus",FocusRing(16));
        foreach(var state in new[]{"font_color","font_pressed_color"})button.AddThemeColorOverride(state,CreamSoft);
        foreach(var state in new[]{"font_hover_color","font_focus_color","font_hover_pressed_color"})button.AddThemeColorOverride(state,Cream);
        return button;
    }

    public static LineEdit Field(Node parent,string title,string value,string placeholder="")
    {
        Text(parent,title,15,CreamSoft);var field=new LineEdit {Text=value,PlaceholderText=placeholder,CustomMinimumSize=new(0,50)};parent.AddChild(field);return field;
    }
    public static VBoxContainer Column(Node parent,int gap=12)
    {var box=new VBoxContainer();box.AddThemeConstantOverride("separation",gap);parent.AddChild(box);return box;}
    public static HBoxContainer Row(Node parent,int gap=12)
    {var box=new HBoxContainer();box.AddThemeConstantOverride("separation",gap);parent.AddChild(box);return box;}
}
