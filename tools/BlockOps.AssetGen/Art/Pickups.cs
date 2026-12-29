using BlockOps.AssetGen.Godot;
using BlockOps.AssetGen.Imaging;
using BlockOps.AssetGen.Output;

namespace BlockOps.AssetGen.Art;

/// <summary>
/// What the player picks up, built of blocks and outlined: the crates of the weapons, the ammo box, the food and the
/// gold. A glint of light crosses each now and then, to catch the eye.
/// </summary>
internal static class Pickups
{
    /// <summary>
    /// The pickups: their SpriteFrames resource, without its extension, an animation for each kind. The origin is on the
    /// ground, under their middle.
    /// </summary>
    public const string Path = "art/pickups/pickups";

    private const int CrateWidth = 20;
    private const int CrateHeight = 18;
    private const int CrateDepth = 6;

    // A glint crosses the pickup, then it rests as long again.
    private const double GlintSpeed = 20;
    private const int GlintFrames = 10;
    private const int RestFrames = 12;
    private const int GlintStep = 4;

    // Seeds of the mottled sides, one for each material.
    private const int MeatSeed = 61;

    private static readonly Paint Steel = Paints.Solid(Palette.SteelRamp);
    private static readonly Paint Bone = Paints.Solid(Palette.CreamRamp, Ramp.LightTone);
    private static readonly Paint Meat = Paints.Mottled(Palette.BrownRamp, MeatSeed, 4, Ramp.LightTone);

    // Darker along its right and bottom edges, to tell one ingot from the next.
    private static readonly Paint Ingot = (face, u, v, width, height) => new(
        Palette.FireRamp, face == Face.Near && (u == width - 1 || v == height - 1) ? Ramp.MidTone : Ramp.LightTone);

    // Four rounds, brass with a red tip, across the side of an olive box.
    private static readonly Paint AmmoSide = Paints.Solid(Palette.OliveRamp).With(
        new Dictionary<char, Texel>
        {
            ['d'] = new(Palette.OliveRamp, Ramp.DarkTone),
            ['r'] = new(Palette.RedRamp, Ramp.LightTone),
            ['y'] = new(Palette.FireRamp, Ramp.LightTone),
            ['o'] = new(Palette.FireRamp),
        },
        [
            "dddddddddddddddddd",
            "",
            "  rr  rr  rr  rr  ",
            "  yy  yy  yy  yy  ",
            "  yo  yo  yo  yo  ",
            "  yo  yo  yo  yo  ",
            "  yo  yo  yo  yo  ",
            "  oo  oo  oo  oo  ",
            "",
            "dddddddddddddddddd",
        ],
        Face.Near);

    public static void AddTo(AssetSet assets) => assets.AddSpriteFrames(
        Path,
        [
            Waiting("heavy_machine_gun", frame => Crate('H', Palette.RedRamp, frame)),
            Waiting("shotgun", frame => Crate('S', Palette.TurfRamp, frame)),
            Waiting("flamethrower", frame => Crate('F', Palette.FireRamp, frame)),
            Waiting("rocket_launcher", frame => Crate('R', Palette.SkyRamp, frame)),
            Waiting("ammo", AmmoBox),
            Waiting("food", Food),
            Waiting("gold", Gold),
        ]);

    private static Animation Waiting(string name, Func<int, Canvas> draw) =>
        Animation.Of(name, GlintSpeed, true, Enumerable.Range(0, GlintFrames + RestFrames).Select(draw));

    /// <summary>
    /// A weapon crate: a box in the colour of <paramref name="side"/>, in a frame of steel, the
    /// <paramref name="letter"/> of its weapon across its near side.
    /// </summary>
    private static Canvas Crate(char letter, Ramp side, int frame)
    {
        var strokes = Lettering.Strokes(letter, Palette.White).Enlarged(2);
        Texel Side(Face face, int u, int v, int width, int height)
        {
            var (x, y) = (u - ((width - strokes.Width) / 2), v - ((height - strokes.Height) / 2));
            return face == Face.Near && strokes.Contains(x, y) && !strokes[x, y].IsClear
                ? new(Palette.CreamRamp, Ramp.LightTone)
                : new(u == 0 || v == 0 || u == width - 1 || v == height - 1 ? Palette.SteelRamp : side);
        }

        return Draw(new Model().Add(
            Place.Origin, Block(-CrateWidth / 2, -CrateHeight, CrateWidth, CrateHeight, Side, frame, CrateDepth)));
    }

    /// <summary>The ammo box: an olive box with rounds across its side, and a steel handle on its lid.</summary>
    private static Canvas AmmoBox(int frame) => Draw(new Model()
        .Add(
            Place.Origin,
            Scenery.Block(-5, -15, 10, 1, Steel, recess: 2, depth: 1),
            Scenery.Block(-5, -14, 1, 4, Steel, recess: 2, depth: 1),
            Scenery.Block(4, -14, 1, 4, Steel, recess: 2, depth: 1))
        .Add(Place.Origin, Block(-9, -10, 18, 10, AmmoSide, frame, CrateDepth)));

    /// <summary>The food: a roast on its bone.</summary>
    private static Canvas Food(int frame) => Draw(new Model()
        .Add(
            Place.Origin,
            Scenery.Block(5, -8, 4, 2, Bone, recess: 1, depth: 2),
            Scenery.Block(8, -10, 3, 3, Bone, recess: 1, depth: 2),
            Scenery.Block(8, -6, 3, 3, Bone, recess: 1, depth: 2))
        .Add(
            Place.Origin,
            Block(-10, -11, 12, 11, Meat, frame, 6),
            Scenery.Block(2, -9, 3, 7, Meat, recess: 1, depth: 4)));

    /// <summary>The gold: three ingots in a pile.</summary>
    private static Canvas Gold(int frame) => Draw(new Model()
        .Add(Place.Origin, Block(-11, -6, 11, 6, Ingot, frame, 5))
        .Add(Place.Origin, Block(0, -6, 11, 6, Ingot, frame, 5, 11))
        .Add(Place.Origin, Block(-5, -12, 11, 6, Ingot, frame, 5, 6)));

    /// <summary>
    /// A block whose near side the glint crosses at <paramref name="frame"/>, that side <paramref name="across"/> pixels
    /// from the left of the whole pickup.
    /// </summary>
    private static Box Block(
        double left, double top, double width, double height, Paint paint, int frame, double depth, int across = 0) =>
        Scenery.Block(
            left,
            top,
            width,
            height,
            (face, u, v, w, h) =>
            {
                var texel = paint(face, u, v, w, h);
                return face == Face.Near && across + u + v - (frame * GlintStep) is >= -3 and <= 0
                    ? texel with { Tone = texel.Tone + 1 }
                    : texel;
            },
            depth: depth);

    private static Canvas Draw(Model model)
    {
        var pickup = new Canvas(
            CrateWidth + CrateDepth + 2, CrateHeight + CrateDepth + 2, (CrateWidth / 2) + 1, CrateHeight + CrateDepth + 1);
        Scenery.Draw(pickup, model);
        pickup.Outline(Palette.Ink);
        return pickup;
    }
}
