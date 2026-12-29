using BlockOps.AssetGen.Imaging;
using BlockOps.AssetGen.Output;

namespace BlockOps.AssetGen.Art;

/// <summary>
/// The pictures of the heads-up display, built of blocks and outlined in ink so that they stand out from the level
/// behind them: the trooper's head beside the lives left, the weapon in hand beside its ammunition, a grenade beside the
/// grenades left, and the sign that sends the player on.
/// </summary>
internal static class Hud
{
    /// <summary>The lives left: the trooper's head, looking right.</summary>
    public const string LifePath = "art/hud/life.png";

    /// <summary>The weapon in hand when it is the pistol, pointing right.</summary>
    public const string PistolPath = "art/hud/pistol.png";

    /// <summary>The weapon in hand when it is the heavy machine gun, pointing right.</summary>
    public const string HeavyMachineGunPath = "art/hud/heavy_machine_gun.png";

    /// <summary>The weapon in hand when it is the shotgun, pointing right.</summary>
    public const string ShotgunPath = "art/hud/shotgun.png";

    /// <summary>The grenades left: the grenade the trooper throws.</summary>
    public const string GrenadePath = "art/hud/grenade.png";

    /// <summary>The sign that sends the player on once the way ahead opens: GO, and an arrow pointing right.</summary>
    public const string GoPath = "art/hud/go.png";

    /// <summary>How many times larger than the font the sign's letters are.</summary>
    private const int SignScale = 2;

    // The sign's spacing and its arrow, in the sign's pixels.
    private const int LetterGap = 2;
    private const int ArrowGap = 3;
    private const int ShaftLength = 6;
    private const int ShaftWidth = 6;
    private const int HeadLength = 7;

    // How far back the sign's strokes reach, in blocks.
    private const int SignDepth = 2;

    // Seed of the grain of the pistol's grip.
    private const int GripSeed = 51;

    public static void AddTo(AssetSet assets)
    {
        assets.AddImage(LifePath, Life());
        assets.AddImage("art/hud/paw.png", Paw());
        assets.AddImage(PistolPath, Pistol());
        assets.AddImage(HeavyMachineGunPath, HeavyMachineGun());
        assets.AddImage(ShotgunPath, Shotgun());
        assets.AddImage("art/hud/flamethrower.png", Flamethrower());
        assets.AddImage("art/hud/rocket_launcher.png", RocketLauncher());
        assets.AddImage(GrenadePath, Weapons.Grenade().Cropped());
        assets.AddImage(GoPath, Go());
    }

    /// <summary>The trooper's head, built as the soldiers' is, looking right: the helmet, its brim jutting out, over the face.</summary>
    private static Canvas Life()
    {
        var life = new Canvas(Soldier.Size, Soldier.Size, Soldier.Size / 2, Soldier.Size / 2);
        life.Draw(new Model().Add(Place.Origin, Soldier.Head(Soldier.Trooper)), Soldier.View);
        life.Outline(Palette.Ink);
        return life.Cropped();
    }

    /// <summary>The pistol: a steel slide over a trigger guard and a wooden grip that slants back.</summary>
    private static Canvas Pistol()
    {
        var guard = Paints.Solid(Palette.GreyRamp);
        var grip = Paints.Mottled(Palette.BrownRamp, GripSeed);
        var pistol = new Canvas(Soldier.Size, Soldier.Size, Soldier.Size / 2, Soldier.Size / 2);
        Scenery.Draw(
            pistol,
            new Model()
                .Add(Place.Origin, Scenery.Block(0, 0, 11, 3, Paints.Solid(Palette.SteelRamp), depth: 1))
                .Add(Place.Origin, Scenery.Block(4, 4, 3, 1, guard, depth: 1), Scenery.Block(6, 3, 1, 1, guard, depth: 1))
                .Add(Place.Origin, Scenery.Block(1, 3, 3, 2, grip, depth: 1), Scenery.Block(0, 5, 3, 2, grip, depth: 1)));
        pistol.Outline(Palette.Ink);
        return pistol.Cropped();
    }

    /// <summary>The heavy machine gun: a dark receiver over its box of rounds, brass on top, and a long steel barrel.</summary>
    private static Canvas HeavyMachineGun()
    {
        var gun = new Canvas(Soldier.Size, Soldier.Size, Soldier.Size / 2, Soldier.Size / 2);
        Scenery.Draw(
            gun,
            new Model()
                .Add(Place.Origin, Scenery.Block(0, 0, 7, 3, Paints.Solid(Palette.GreyRamp), depth: 1))
                .Add(Place.Origin, Scenery.Block(7, 0, 6, 2, Paints.Solid(Palette.SteelRamp), depth: 1))
                .Add(Place.Origin, Scenery.Block(3, 3, 4, 1, Paints.Solid(Palette.FireRamp, Ramp.LightTone), depth: 1))
                .Add(Place.Origin, Scenery.Block(3, 4, 4, 3, Paints.Solid(Palette.OliveRamp), depth: 1))
                .Add(Place.Origin, Scenery.Block(0, 3, 2, 3, Paints.Solid(Palette.BrownRamp), depth: 1)));
        gun.Outline(Palette.Ink);
        return gun.Cropped();
    }

    /// <summary>The shotgun: a wooden stock, a dark receiver, a long steel barrel and the wooden pump under it.</summary>
    private static Canvas Shotgun()
    {
        var wood = Paints.Solid(Palette.BrownRamp, Ramp.LightTone);
        var gun = new Canvas(Soldier.Size, Soldier.Size, Soldier.Size / 2, Soldier.Size / 2);
        Scenery.Draw(
            gun,
            new Model()
                .Add(Place.Origin, Scenery.Block(4, 0, 10, 2, Paints.Solid(Palette.SteelRamp), depth: 1))
                .Add(Place.Origin, Scenery.Block(3, 0, 4, 3, Paints.Solid(Palette.GreyRamp), depth: 1))
                .Add(Place.Origin, Scenery.Block(8, 2, 4, 2, wood, depth: 1))
                .Add(Place.Origin, Scenery.Block(0, 2, 3, 3, wood, depth: 1)));
        gun.Outline(Palette.Ink);
        return gun.Cropped();
    }

    private static Canvas Paw()
    {
        var paw = new Canvas(14, 12, 7, 6);
        var fur = Paints.Solid(Palette.CreamRamp, Ramp.LightTone);
        Scenery.Draw(
            paw,
            new Model().Add(
                Place.Origin,
                Scenery.Block(-3, 1, 6, 3, fur, depth: 1),
                Scenery.Block(-5, -2, 2, 2, fur, depth: 1),
                Scenery.Block(-1, -4, 2, 3, fur, depth: 1),
                Scenery.Block(3, -2, 2, 2, fur, depth: 1)));
        paw.Outline(Palette.Ink);
        return paw.Cropped();
    }

    private static Canvas RocketLauncher()
    {
        var band = Paints.Solid(Palette.SteelRamp);
        var gun = new Canvas(24, 16, 3, 5);
        Scenery.Draw(
            gun,
            new Model()
                .Add(Place.Origin, Scenery.Block(0, 0, 14, 4, Paints.Solid(Palette.SkyRamp), depth: 1))
                .Add(Place.Origin, Scenery.Block(0, -1, 2, 6, band, depth: 1), Scenery.Block(12, -1, 2, 6, band, depth: 1))
                .Add(Place.Origin, Scenery.Block(5, 4, 2, 2, Paints.Solid(Palette.GreyRamp), depth: 1)));
        gun.Outline(Palette.Ink);
        return gun.Cropped();
    }

    private static Canvas Flamethrower()
    {
        var steel = Paints.Solid(Palette.SteelRamp);
        var gun = new Canvas(24, 16, 3, 5);
        Scenery.Draw(
            gun,
            new Model()
                .Add(Place.Origin, Scenery.Block(0, 0, 11, 2, steel, depth: 1))
                .Add(Place.Origin, Scenery.Block(1, 2, 5, 4, Paints.Solid(Palette.RedRamp), depth: 1))
                .Add(Place.Origin, Scenery.Block(10, -1, 2, 4, Paints.Solid(Palette.GreyRamp), depth: 1))
                .Add(Place.Origin, Scenery.Block(12, 0, 2, 2, Paints.Solid(Palette.FireRamp), depth: 1)));
        gun.Outline(Palette.Ink);
        return gun.Cropped();
    }

    /// <summary>
    /// The sign: GO in the letters of the font, larger, then an arrow pointing right, each stroke a block of yellow fire
    /// reaching back, white-hot on top and orange at its side, outlined in ink. Unlike the font's, the letters' holes are
    /// large enough to leave open.
    /// </summary>
    private static Canvas Go()
    {
        var g = Lettering.Strokes('G', Palette.Yellow).Enlarged(SignScale);
        var o = Lettering.Strokes('O', Palette.Yellow).Enlarged(SignScale);
        var arrowX = g.Width + LetterGap + o.Width + ArrowGap;
        var height = g.Height;
        var strokes = new Canvas(arrowX + ShaftLength + HeadLength, height);
        strokes.Draw(g);
        strokes.Draw(o, g.Width + LetterGap, 0);
        var shaft = (height - ShaftWidth) / 2;
        strokes.Fill(arrowX, shaft, ShaftLength, ShaftWidth, Palette.Yellow);
        for (var column = 0; column < HeadLength; column++)
        {
            strokes.Fill(arrowX + ShaftLength + column, column, 1, height - (2 * column), Palette.Yellow);
        }

        // A block for each run of pixels along a row of the strokes, all one part, so that no edge parts them.
        var glow = Paints.Solid(Palette.FireRamp, Ramp.LightTone);
        var blocks = new List<Box>();
        for (var y = 0; y < height; y++)
        {
            var x = 0;
            while (x < strokes.Width)
            {
                var start = x;
                while (x < strokes.Width && !strokes[x, y].IsClear)
                {
                    x++;
                }

                if (x > start)
                {
                    blocks.Add(Scenery.Block(start, y, x - start, 1, glow, depth: SignDepth));
                }

                x++;
            }
        }

        var sign = new Canvas(strokes.Width + SignDepth + 2, height + SignDepth + 2, 1, SignDepth + 1);
        Scenery.Draw(sign, new Model().Add(Place.Origin, blocks), glows: true);
        sign.Outline(Palette.Ink, corners: true);
        return sign;
    }
}
