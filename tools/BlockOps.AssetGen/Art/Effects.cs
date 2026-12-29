using BlockOps.AssetGen.Godot;
using BlockOps.AssetGen.Imaging;
using BlockOps.AssetGen.Output;

namespace BlockOps.AssetGen.Art;

/// <summary>
/// The effects around the fighting, built of blocks: the chunks a broken body bursts into, the mark over an enemy who
/// spots the player, the dust at the feet of the trooper, the sparks where a shot hits, and the soldiers' shadow.
/// </summary>
internal static class Effects
{
    /// <summary>Pieces of a Rifleman: his helmet, his uniform, his face, his rifle.</summary>
    public const string RiflemanDebrisPath = "art/effects/debris_rifleman.png";

    /// <summary>Pieces of a Knife-rusher: his headband, his vest, his arms, his face, his machete.</summary>
    public const string KnifeRusherDebrisPath = "art/effects/debris_knife_rusher.png";

    /// <summary>Pieces of a Bazooka trooper: his helmet, his uniform, his face, his bazooka.</summary>
    public const string BazookaTrooperDebrisPath = "art/effects/debris_bazooka_trooper.png";

    /// <summary>Pieces of a Paratrooper: his helmet, his jacket, his trousers, his face, his rifle.</summary>
    public const string ParatrooperDebrisPath = "art/effects/debris_paratrooper.png";

    /// <summary>Pieces of a Shield Trooper: his hair, his jacket, his trousers, his face, a corner of his shield.</summary>
    public const string ShieldTrooperDebrisPath = "art/effects/debris_shield_trooper.png";

    /// <summary>Pieces of a Grenadier: his hair, his jacket, his trousers, his face, his satchel.</summary>
    public const string GrenadierDebrisPath = "art/effects/debris_grenadier.png";

    /// <summary>Pieces of a Heavy Gunner: his hair, his shirt, his trousers, his face, his minigun.</summary>
    public const string HeavyGunnerDebrisPath = "art/effects/debris_heavy_gunner.png";

    /// <summary>What a special enemy loses as he wears down: steel plates, and chunks of a yellow helmet.</summary>
    public const string ArmourDebrisPath = "art/effects/debris_armour.png";

    /// <summary>A puff of the smoke behind a rocket.</summary>
    public const string SmokePath = "art/effects/smoke.png";

    /// <summary>Pieces of a target dummy: its wooden post, its board and the rings on it.</summary>
    public const string DummyDebrisPath = "art/effects/debris_dummy.png";

    /// <summary>Pieces of the heavy machine gun's crate: its red sides and its steel frame.</summary>
    public const string HeavyCrateDebrisPath = "art/effects/debris_crate_h.png";

    /// <summary>Pieces of the shotgun's crate: its green sides and its steel frame.</summary>
    public const string ShotgunCrateDebrisPath = "art/effects/debris_crate_s.png";

    /// <summary>The glitter off what the player picks up, laid out as a debris sheet.</summary>
    public const string GlitterPath = "art/effects/glitter.png";

    /// <summary>The "!" over an enemy who spots the player.</summary>
    public const string AlertPath = "art/effects/alert.png";

    /// <summary>
    /// The dust at the feet of the trooper: its SpriteFrames resource, without its extension. The origin is between his
    /// feet.
    /// </summary>
    public const string DustPath = "art/effects/dust";

    /// <summary>
    /// The sparks where a shot hits: their SpriteFrames resource, without its extension. The origin is the point hit, for
    /// a shot flying right; the game turns them.
    /// </summary>
    public const string SparksPath = "art/effects/sparks";

    /// <summary>
    /// The shadow of a soldier on the ground, <see cref="ShadowFrames"/> cells side by side: the higher he is, the
    /// smaller. The bottom row is the edge that he walks along, his feet in the middle.
    /// </summary>
    public const string ShadowPath = "art/effects/shadow.png";

    /// <summary>Sizes of a shadow, in its sheet.</summary>
    public const int ShadowFrames = 4;

    /// <summary>
    /// Side of a cell of a debris sheet. Each cell holds one piece, outlined, with clear pixels around it: the sheet
    /// is cut into <see cref="DebrisFrames"/> cells side by side, and a particle shows one.
    /// </summary>
    public const int DebrisCell = 8;

    /// <summary>Pieces in a debris sheet.</summary>
    public const int DebrisFrames = 5;

    private const int DustWidth = 48;
    private const int DustHeight = 14;
    private const double DustSpeed = 20;
    private const int SparksWidth = 18;
    private const int SparksHeight = 16;
    private const double SparksSpeed = 30;
    private const int ShadowWidth = 24;
    private const int ShadowHeight = 6;

    // Seeds of the mottled chunks, one for each material.
    private const int TanSeed = 41;
    private const int BrownSeed = 42;
    private const int GreySeed = 43;

    public static void AddTo(AssetSet assets)
    {
        var red = Paints.Solid(Palette.RedRamp);
        var tan = Paints.Mottled(Palette.TanRamp, TanSeed);
        var brown = Paints.Mottled(Palette.BrownRamp, BrownSeed);
        var cream = Paints.Solid(Palette.CreamRamp);
        assets.AddImage(
            RiflemanDebrisPath,
            Debris(
                [Scenery.Block(-2, 0, 4, 1, red, depth: 2), Scenery.Block(-2, -2, 3, 2, red, depth: 2)],
                [Scenery.Block(-2, -1, 4, 3, tan, depth: 2)],
                [Scenery.Block(-1, -1, 3, 2, tan, depth: 2)],
                [Scenery.Block(-1, -1, 3, 3, Goggles, depth: 2)],
                [
                    Scenery.Block(-3, 0, 3, 1, Paints.Solid(Palette.SteelRamp), depth: 1),
                    Scenery.Block(0, 0, 2, 2, brown, depth: 1),
                ]));
        var grey = Paints.Mottled(Palette.GreyRamp, GreySeed);
        var skin = Paints.Solid(Palette.SkinRamp);
        Box[] helmet = [Scenery.Block(-2, 0, 4, 1, red, depth: 2), Scenery.Block(-2, -2, 3, 2, red, depth: 2)];
        Box[] face = [Scenery.Block(-1, -1, 3, 3, Goggles, depth: 2)];
        Box[] rifle =
        [
            Scenery.Block(-3, 0, 3, 1, Paints.Solid(Palette.SteelRamp), depth: 1),
            Scenery.Block(0, 0, 2, 2, brown, depth: 1),
        ];
        assets.AddImage(
            ParatrooperDebrisPath,
            Debris(
                helmet,
                [Scenery.Block(-2, -1, 4, 3, brown, depth: 2)],
                [Scenery.Block(-1, -1, 3, 2, tan, depth: 2)],
                face,
                rifle));
        assets.AddImage(
            BazookaTrooperDebrisPath,
            Debris(
                helmet,
                [Scenery.Block(-2, -1, 4, 3, grey, depth: 2)],
                [Scenery.Block(-1, -1, 3, 2, grey, depth: 2)],
                face,
                [Scenery.Block(-3, -1, 5, 3, Paints.Solid(Palette.OliveRamp), depth: 1)]));
        assets.AddImage(
            KnifeRusherDebrisPath,
            Debris(
                [Scenery.Block(-2, 0, 5, 1, red, depth: 1)],
                [Scenery.Block(-2, -1, 4, 3, grey, depth: 2)],
                [Scenery.Block(-1, -1, 3, 2, skin, depth: 2)],
                [Scenery.Block(-1, -1, 3, 3, skin, depth: 2)],
                [Scenery.Block(-3, -1, 5, 2, Paints.Solid(Palette.SteelRamp, Ramp.LightTone), depth: 1)]));
        assets.AddImage(ShieldTrooperDebrisPath, SpecialDebris(grey, Scenery.Block(-2, -2, 3, 4, Paints.Solid(Palette.SteelRamp), depth: 1)));
        assets.AddImage(GrenadierDebrisPath, SpecialDebris(brown, Scenery.Block(-2, -1, 4, 3, Paints.Solid(Palette.OliveRamp), depth: 1)));
        assets.AddImage(HeavyGunnerDebrisPath, SpecialDebris(red, Scenery.Block(-3, -1, 5, 3, Paints.Solid(Palette.SteelRamp, Ramp.DarkTone), depth: 1)));
        var steel = Paints.Solid(Palette.SteelRamp);
        var helmetGold = Paints.Solid(Palette.GoldRamp);
        assets.AddImage(
            "art/effects/debris_cage.png",
            Debris(
                [Scenery.Block(-1, -2, 1, 5, steel, depth: 1)],
                [Scenery.Block(-2, -1, 5, 1, steel, depth: 1)],
                [Scenery.Block(-2, -1, 4, 3, helmetGold, depth: 1)],
                [Scenery.Block(-1, -2, 1, 4, steel, depth: 1), Scenery.Block(-1, 1, 3, 1, steel, depth: 1)],
                [Scenery.Block(-2, -1, 4, 2, steel, depth: 1)]));
        assets.AddImage(
            ArmourDebrisPath,
            Debris(
                [Scenery.Block(-2, -2, 4, 4, steel, depth: 1)],
                [Scenery.Block(-2, -1, 4, 3, helmetGold, depth: 2)],
                [Scenery.Block(-2, -1, 5, 2, steel, depth: 1)],
                [Scenery.Block(-1, -1, 3, 2, helmetGold, depth: 2)],
                [Scenery.Block(-1, -1, 3, 3, steel, depth: 1)]));
        assets.AddImage(SmokePath, Smoke());
        assets.AddImage(
            DummyDebrisPath,
            Debris(
                [Scenery.Block(-2, -1, 4, 2, brown, depth: 2)],
                [Scenery.Block(-1, -1, 3, 3, brown, depth: 2)],
                [Scenery.Block(-2, -1, 4, 3, Ring, depth: 2)],
                [Scenery.Block(-1, -1, 3, 2, red, depth: 1)],
                [Scenery.Block(-1, -2, 2, 4, cream, depth: 2)]));
        assets.AddImage(HeavyCrateDebrisPath, CrateDebris(red));
        assets.AddImage(ShotgunCrateDebrisPath, CrateDebris(Paints.Solid(Palette.TurfRamp)));
        assets.AddImage("art/effects/debris_crate_f.png", CrateDebris(Paints.Solid(Palette.FireRamp)));
        assets.AddImage("art/effects/debris_crate_r.png", CrateDebris(Paints.Solid(Palette.SkyRamp)));
        var olive = Paints.Solid(Palette.OliveRamp);
        assets.AddImage(
            "art/effects/debris_tank.png",
            Debris(
                [Scenery.Block(-2, -2, 4, 4, olive, depth: 1)],
                [Scenery.Block(-2, -1, 4, 3, olive, depth: 2), Scenery.Block(-1, -2, 2, 1, red, depth: 1)],
                [Scenery.Block(-2, -2, 4, 4, grey, depth: 1), Scenery.Block(-1, -1, 2, 2, steel, recess: -1, depth: 1)],
                [Scenery.Block(-2, -1, 5, 2, steel, depth: 1)],
                [Scenery.Block(-1, -1, 3, 2, olive, depth: 1)]));
        var gold = Paints.Solid(Palette.FireRamp, Ramp.LightTone);
        var white = Paints.Solid(Palette.FireRamp, Ramp.ShineTone);
        assets.AddImage(
            GlitterPath,
            Debris(
                [Scenery.Block(-1, -1, 3, 3, gold, depth: 1)],
                [Scenery.Block(-1, -1, 2, 2, white, depth: 1)],
                [Scenery.Block(-1, -1, 2, 2, gold, depth: 1)],
                [Scenery.Block(-1, -1, 3, 3, white, depth: 1)],
                [Scenery.Block(-1, -1, 2, 2, white, depth: 1)]));
        assets.AddImage(AlertPath, Alert());
        assets.AddSpriteFrames(
            DustPath, [Animation.Of("jump", DustSpeed, false, JumpDust()), Animation.Of("land", DustSpeed, false, LandDust())]);
        assets.AddSpriteFrames(SparksPath, [Animation.Of("hit", SparksSpeed, false, Sparks())]);
        assets.AddImage(ShadowPath, Shadow());
    }

    /// <summary>
    /// The pieces of a special enemy, who has lost his armour by then: in a <paramref name="shirt"/>, with his
    /// <paramref name="weapon"/>.
    /// </summary>
    private static Canvas SpecialDebris(Paint shirt, Box weapon) => Debris(
        [Scenery.Block(-2, -1, 4, 2, Paints.Mottled(Palette.BrownRamp, BrownSeed), depth: 2)],
        [Scenery.Block(-2, -1, 4, 3, shirt, depth: 2)],
        [Scenery.Block(-1, -1, 3, 2, Paints.Mottled(Palette.GreyRamp, GreySeed), depth: 2)],
        [Scenery.Block(-1, -1, 3, 3, Paints.Solid(Palette.SkinRamp), depth: 2)],
        [weapon]);

    /// <summary>The pieces of a weapon crate, its sides in <paramref name="side"/>.</summary>
    private static Canvas CrateDebris(Paint side)
    {
        var steel = Paints.Solid(Palette.SteelRamp);
        return Debris(
            [Scenery.Block(-2, -2, 4, 4, side, depth: 1)],
            [Scenery.Block(-2, -1, 5, 2, side, depth: 1)],
            [Scenery.Block(-2, -1, 3, 3, side, depth: 1), Scenery.Block(1, -1, 1, 3, steel, depth: 1)],
            [Scenery.Block(-2, 0, 5, 1, steel, depth: 1)],
            [Scenery.Block(-1, -2, 2, 4, Paints.Solid(Palette.CreamRamp), depth: 1)]);
    }

    /// <summary>A puff of smoke: a pale block, not outlined, which the game scatters and fades.</summary>
    private static Canvas Smoke()
    {
        var smoke = new Canvas(6, 6, 2, 3);
        Scenery.Draw(
            smoke,
            new Model().Add(
                Place.Origin, Scenery.Block(-2, -2, 5, 5, Paints.Solid(Palette.StoneRamp, Ramp.ShineTone), depth: 1)),
            glows: true);
        return smoke;
    }

    /// <summary>The dust he kicks up as he jumps: it springs up between his feet, then drifts up and out.</summary>
    private static IEnumerable<Canvas> JumpDust() =>
    [
        Dust((2, 0, 4), (6, 0, 3)),
        Dust((4, 2, 4), (9, 0, 4)),
        Dust((5, 5, 3), (12, 1, 3)),
        Dust((6, 8, 2), (15, 2, 2)),
        Dust((16, 3, 1)),
    ];

    /// <summary>The dust he squeezes out as he lands: it shoots out low along the ground, both ways.</summary>
    private static IEnumerable<Canvas> LandDust() =>
    [
        Dust((5, 0, 4), (9, 0, 3)),
        Dust((9, 0, 5), (14, 0, 3)),
        Dust((12, 2, 4), (17, 0, 3)),
        Dust((15, 4, 2), (20, 1, 2)),
        Dust((21, 3, 1)),
    ];

    /// <summary>
    /// A frame of dust: cubes of it on both sides of the feet, each <c>Out</c> pixels out, <c>Up</c> pixels off the
    /// ground and <c>Side</c> pixels wide.
    /// </summary>
    private static Canvas Dust(params (int Out, int Up, int Side)[] puffs)
    {
        var dust = new Canvas(DustWidth, DustHeight, DustWidth / 2, DustHeight);
        var paint = Paints.Solid(Palette.CreamRamp);
        var model = new Model();
        foreach (var (x, up, side) in puffs)
        {
            model.Add(Place.Origin, Scenery.Block(-x - side + 2, -up - side, side, side, paint, depth: 1));
            model.Add(Place.Origin, Scenery.Block(x, -up - side, side, side, paint, depth: 1));
        }

        Scenery.Draw(dust, model, glows: true);
        return dust;
    }

    /// <summary>The sparks: a white-hot flash at the point hit, then embers flying back the way the shot came.</summary>
    private static IEnumerable<Canvas> Sparks() =>
    [
        SparksFrame((-3, -2, 3, Ramp.ShineTone), (-6, -1, 2, Ramp.LightTone)),
        SparksFrame((-5, -5, 2, Ramp.LightTone), (-8, -1, 2, Ramp.LightTone), (-5, 2, 2, Ramp.LightTone), (-2, -1, 1, Ramp.ShineTone)),
        SparksFrame((-9, -7, 2, Ramp.MidTone), (-13, -1, 2, Ramp.MidTone), (-9, 4, 2, Ramp.MidTone)),
        SparksFrame((-12, -7, 1, Ramp.DarkTone), (-16, 0, 1, Ramp.DarkTone), (-12, 6, 1, Ramp.DarkTone)),
    ];

    private static Canvas SparksFrame(params (int X, int Y, int Side, int Tone)[] sparks)
    {
        var frame = new Canvas(SparksWidth, SparksHeight, SparksWidth - 2, SparksHeight / 2);
        var blocks = sparks.Select(spark => Scenery.Block(
            spark.X, spark.Y, spark.Side, spark.Side, Paints.Solid(Palette.FireRamp, spark.Tone), depth: 1));
        Scenery.Draw(frame, new Model().Add(Place.Origin, blocks), glows: true);
        return frame;
    }

    /// <summary>
    /// The shadow: a patch with its corners cut, flat on the ground, so each row back lies a pixel further right, as the
    /// ground is seen. The game shows it see-through.
    /// </summary>
    private static Canvas Shadow()
    {
        var sheet = new Canvas(ShadowWidth * ShadowFrames, ShadowHeight);
        for (var frame = 0; frame < ShadowFrames; frame++)
        {
            var (width, rows) = (16 - (4 * frame), ShadowHeight - frame - 1);
            for (var row = 0; row < rows; row++)
            {
                var inset = row == 0 || row == rows - 1 ? 2 : 0;
                var left = (frame * ShadowWidth) + ((ShadowWidth - width) / 2) + row - (rows / 2) + 2 + inset;
                sheet.Fill(left, ShadowHeight - 1 - row, width - (2 * inset), 1, Palette.Ink);
            }
        }

        return sheet;
    }

    /// <summary>
    /// A sheet of debris: each of the <paramref name="pieces"/>, built of <see cref="Scenery.Block"/>s, outlined and
    /// centred in its cell.
    /// </summary>
    private static Canvas Debris(params Box[][] pieces)
    {
        if (pieces.Length != DebrisFrames)
        {
            throw new ArgumentException($"A debris sheet holds {DebrisFrames} pieces.", nameof(pieces));
        }

        var sheet = new Canvas(DebrisCell * DebrisFrames, DebrisCell);
        for (var i = 0; i < pieces.Length; i++)
        {
            var piece = new Canvas(DebrisCell * 2, DebrisCell * 2, DebrisCell, DebrisCell);
            Scenery.Draw(piece, new Model().Add(Place.Origin, pieces[i]));
            piece.Outline(Palette.Ink, corners: true);
            var cropped = piece.Cropped();
            if (cropped.Width > DebrisCell || cropped.Height > DebrisCell)
            {
                throw new InvalidOperationException($"Debris piece {i} is larger than its cell.");
            }

            sheet.Draw(
                cropped,
                (i * DebrisCell) + ((DebrisCell - cropped.Width) / 2) - cropped.Left,
                ((DebrisCell - cropped.Height) / 2) - cropped.Top);
        }

        return sheet;
    }

    /// <summary>A piece of a Rifleman's head: skin, the frame and the glass of his goggles across it.</summary>
    private static Texel Goggles(Face face, int u, int v, int width, int height) =>
        face is Face.Top or Face.Bottom || v != 1 ? new Texel(Palette.SkinRamp)
        : face == Face.Near && u > 0 ? new Texel(Palette.SteelRamp, Ramp.ShineTone)
        : new Texel(Palette.SteelRamp, Ramp.DeepTone);

    /// <summary>A piece of a dummy's board: cream, a red ring across it.</summary>
    private static Texel Ring(Face face, int u, int v, int width, int height) =>
        new(face is Face.Near or Face.Front && v == 1 ? Palette.RedRamp : Palette.CreamRamp);

    /// <summary>A "!" of glowing blocks, outlined, 5 pixels wide and 13 high: a yellow bar and dot, white-hot on top.</summary>
    private static Canvas Alert()
    {
        var mark = new Canvas(5, 13, 1, 2);
        var glow = Paints.Solid(Palette.FireRamp, Ramp.LightTone);
        Scenery.Draw(
            mark,
            new Model().Add(
                Place.Origin, Scenery.Block(0, 0, 2, 6, glow, depth: 1), Scenery.Block(0, 8, 2, 2, glow, depth: 1)),
            glows: true);
        mark.Outline(Palette.Ink, corners: true);
        return mark;
    }
}
