using BlastCircuit.Rendering;
using Godot;
using static BlastCircuit.Rendering.ArtGeometry;

namespace BlastCircuit.Arena.Stages;

public partial class TempleStageView
{
    private void BuildGutterHarbor()
    {
        var harbor = Prop(_scenery!, "CopperLockHarborLife", Vector3.Zero);
        var hullPaint = _art.Toy(new Color("3d5663"), .72f);
        var rubbingRail = _art.Color(new Color("d0b996"), .82f);
        var deck = _art.Color(new Color("987656"), .87f);
        var timber = _art.Color(new Color("73564a"), .92f);
        var iron = _art.Toy(new Color("3b4847"), .74f);
        var copper = _art.Toy(new Color("b4744e"), .70f);
        var brass = _art.Toy(new Color("c19b66"), .72f);
        var rope = _art.Color(new Color("b39b75"), .90f);

        // A blunt work lighter rides the lower, outer water. Its broad canvas
        // cargo and cable gear give it a different silhouette from a sailboat.
        var at = new Vector3(Width + 5.8f, GutterOuterWaterline, -1.8f);
        const float heading = -.31f;
        var lighter = Prop(harbor, "CopperLockWorkLighter", at, heading);
        Vector2[] outline =
        [
            new(-1.67f, -.50f), new(-1.36f, -.76f), new(1.16f, -.76f), new(1.72f, -.45f),
            new(1.72f, .45f), new(1.16f, .76f), new(-1.36f, .76f), new(-1.67f, .50f)
        ];
        MeshInstance3D Layer(float y, float thickness, float inset, Material paint)
        {
            var plate = Plate(lighter, new(0, y, 0), outline, thickness, paint);
            plate.Basis = PresentationMath.Rotation(new(Mathf.Pi / 2, 0, 0), new(inset, inset, 1));
            return plate;
        }

        Layer(-.085f, .30f, .94f, iron).Name = "CopperLockLighterDraft";
        Layer(.095f, .34f, 1, hullPaint).Name = "CopperLockLighterHull";
        Layer(.26f, .10f, 1.025f, rubbingRail).Name = "CopperLockLighterRubRail";
        Layer(.319f, .035f, .92f, deck).Name = "CopperLockLighterDeck";

        // Two strapped drums and a tarped load rather than cover-shaped crates.
        foreach (float x in new[] { -.44f, .13f })
        {
            var drum = Prop(lighter, "CopperLockCargoDrum", new(x, .336f, .30f));
            ShipLathe(drum, Vector3.Zero, [(0, .225f), (.06f, .24f), (.35f, .24f), (.41f, .225f)], copper, "gutter-cargo-drum");
            foreach (float y in new[] { .09f, .31f })
                ShipLathe(drum, new(0, y, 0), [(-.026f, .25f), (.026f, .25f)], brass, "gutter-drum-strap");
            ShipLathe(drum, new(.07f, .416f, -.04f), [(0, .067f), (.018f, .067f)], iron, "gutter-drum-plug");
        }

        var tarp = _art.Color(new Color("6c9686"), .84f);
        RoundedBox(lighter, new(.30f, .50f, -.33f), new(1.50f, .36f, .66f), tarp, .72f).Name = "CopperLockTarpedCargo";
        Box(lighter, new(.02f, .66f, -.33f), new(.10f, .045f, .59f), rope, .018f);
        Box(lighter, new(.61f, .65f, -.33f), new(.10f, .045f, .59f), rope, .018f);

        var reel = Prop(lighter, "CopperLockDeckWinch", new(1.23f, .49f, .12f));
        Box(reel, new(0, -.11f, 0), new(.52f, .09f, .59f), iron, .04f);
        ShipLathe(reel, Vector3.Zero, [(-.22f, .18f), (.22f, .18f)], rope, "gutter-cable-spool")
            .Basis = PresentationMath.Rotation(new(Mathf.Pi / 2, 0, 0));
        foreach (float z in new[] { -.22f, .22f })
            ShipLathe(reel, new(0, 0, z), [(-.034f, .225f), (.034f, .225f)], copper, "gutter-spool-flange")
                .Basis = PresentationMath.Rotation(new(Mathf.Pi / 2, 0, 0));
        Box(lighter, new(-1.42f, .39f, .02f), new(.27f, .11f, .125f), iron, .034f).Name = "CopperLockTowCleat";

        // The deck light rides the lighter, independent of the current indicators.
        Box(lighter, new(-1.02f, .71f, -.32f), new(.10f, .80f, .10f), timber, .02f);
        Box(lighter, new(-1.02f, 1.22f, -.32f), new(.24f, .33f, .24f),
            NightGlass(new("747d78"), new("ffd398"), 1.28f), .038f);
        Box(lighter, new(-1.02f, 1.41f, -.32f), new(.34f, .08f, .34f), copper, .028f);
        NightPool(lighter, "LighterDeckLight", new(-.92f, 1.18f, -.12f), .91f, 2.37f);

        // A dolphin is a freestanding cluster of piles that takes the mooring load.
        var dolphin = Prop(harbor, "CopperLockMooringDolphin", at + new Vector3(-2.52f, 0, -.34f));
        foreach (var pile in new[] { new Vector3(-.25f, 0, .1f), new Vector3(.21f, 0, .10f), new Vector3(0, -.09f, -.31f) })
        {
            ShipLathe(dolphin, pile, [(-2.3f, .155f), (.74f, .145f), (.82f, .115f)], timber, "gutter-mooring-pile");
            ShipLathe(dolphin, pile, [(.65f, .156f), (.74f, .155f)], rubbingRail, "gutter-pile-cap");
        }
        RoundedBox(dolphin, new(0, .50f, -.045f), new(.82f, .15f, .71f), iron, .36f).Name = "CopperLockPileCollar";
        Box(dolphin, new(-.25f, .33f, .27f), new(.21f, .53f, .06f), rubbingRail, .025f);
        for (int i = 0; i < 4; i++)
            Box(dolphin, new(-.25f, .16f + i * .11f, .306f), new(i % 2 == 0 ? .15f : .085f, .034f, .018f), hullPaint);
        Box(dolphin, new(.21f, .78f, .10f), new(.21f, .095f, .21f), iron, .035f);
        Box(dolphin, new(.21f, .85f, .10f), new(.13f, .085f, .13f), Glow(new Color("d4ab74"), .55f), .035f)
            .Name = "CopperLockMooringLens";

        var line = Box(harbor, Vector3.Zero, new(.048f, .048f, 1), rope);
        line.Name = "CopperLockMooringLine";
        line.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
        var eye = dolphin.Position + new Vector3(.30f, .48f, .08f);
        void RockLighter(float time)
        {
            float lift = PresentationMath.Sin(time * 1.19f);
            lighter.Position = at + Vector3.Up * (.036f * lift);
            lighter.Basis = PresentationMath.Rotation(new(.032f * lift, heading + .026f * PresentationMath.Sin(time * .71f),
                .018f * PresentationMath.Sin(time * 1.19f + .8f)));
            var cleat = lighter.Transform * new Vector3(-1.42f, .44f, .02f);
            var span = eye - cleat;
            line.Position = (cleat + eye) * .5f;
            line.Basis = Basis.LookingAt(span, Vector3.Up) * Basis.FromScale(new(1, 1, span.Length()));
        }

        RockLighter(0);
        _sceneryMotion.Add(RockLighter);

        // A duck and two ducklings paddle in the quiet outer basin.
        var cream=_art.Color(new("f8ecd1"),.8f);
        var down=_art.Color(new("e6b553"),.8f);
        var bill=_art.Color(new("dc793a"),.72f);
        for(int i=0;i<3;i++)
        {
            float lag=i*1.27f;
            float size=i==0?1.30f:.78f;
            var paint=i==0?cream:down;
            var duck=Prop(harbor,"BasinDuck",Vector3.Zero);
            Bead(duck,new(0,.12f,0),new(.66f,.49f,.95f),paint);
            Bead(duck,new(0,.46f,.30f),Vector3.One*.50f,paint);
            Bead(duck,new(0,.42f,.56f),new(.26f,.12f,.28f),bill);
            foreach(int side in new[]{-1,1})
                Bead(duck,new(side*.17f,.52f,.47f),Vector3.One*.065f,iron);
            void Paddle(float t)
            {
                float a=t*.27f-lag;
                var (sin,cos)=PresentationMath.SinCos(a);
                duck.Position=new(-9.0f+1.31f*cos,GutterOuterWaterline+.035f*PresentationMath.Sin(t*2+lag),1.6f+1.31f*sin);
                duck.Basis=PresentationMath.Rotation(new(.06f*sin,-a,0),Vector3.One*size);
            }
            Paddle(0);
            _sceneryMotion.Add(Paddle);
        }
    }
}
