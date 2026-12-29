using BlockOps.AssetGen.Godot;
using BlockOps.AssetGen.Imaging;
using BlockOps.AssetGen.Output;

namespace BlockOps.AssetGen.Art;

/// <summary>The mini-tank, facing right. Only the little gun on the roof turns.</summary>
internal static class Tank
{
    public const string Path = "art/vehicle/tank";
    public const string TurretPath = "art/vehicle/turret.png";

    private static readonly Paint Olive = Paints.Solid(Palette.OliveRamp);
    private static readonly Paint Steel = Paints.Solid(Palette.SteelRamp);
    private static readonly Paint Iron = Paints.Solid(Palette.GreyRamp);
    private static readonly Paint Brass = Paints.Solid(Palette.FireRamp, Ramp.LightTone);
    private static readonly Paint Bore = Paints.Solid(Ramp.Flat(Palette.Ink));
    private static readonly Ramp LampGlass = Ramp.Flat(Palette.Yellow);
    private static readonly Ramp LampGlint = Ramp.Flat(Palette.Flash);

    private static readonly Dictionary<char, Texel> Key = new()
    {
        ['#'] = new(Ramp.Flat(Palette.Ink)),
        ['d'] = new(Palette.GreyRamp, Ramp.DarkTone),
        ['s'] = new(Palette.SteelRamp, Ramp.DarkTone),
        ['S'] = new(Palette.SteelRamp, Ramp.LightTone),
        ['o'] = new(Palette.OliveRamp, Ramp.DarkTone),
        ['O'] = new(Palette.OliveRamp, Ramp.LightTone),
        ['r'] = new(Palette.RedRamp),
        ['R'] = new(Palette.RedRamp, Ramp.LightTone),
        ['w'] = new(Palette.CreamRamp, Ramp.LightTone),
        ['y'] = new(Palette.FireRamp, Ramp.LightTone),
    };

    // Louvres at the back, a pair of cream chevrons on a red field towards the nose.
    private static readonly Paint Armour = Olive.With(Key,
        [
            "OOOOOOOOORRRRRRRRRROOO",
            " S      orwwrrwwrrr S ",
            "   #### orrwwrrwwrr   ",
            "   oooo orrwwrrwwrr   ",
            " S #### orwwrrwwrrr S ",
            "ooooooooorrrrrrrrrrooo",
        ], Face.Near);

    private static readonly Paint Skirt = Olive.With(Key,
        [
            "OOOOOOOOOOOoOOOOOOOOOOOoOOOOOOOOOOOO",
            "RR S     S o S       S o S      yyyo",
            "rroooooooooooooooooooooooooooooyyyoo",
        ], Face.Near);

    private static readonly Paint Wheel = Iron.With(Key,
        ["##SSSs##", "#Ssddds#", "#SdOOds#", "#sdoods#", "#sdddds#", "##ssss##"], Face.Near);

    public static void AddTo(AssetSet assets)
    {
        assets.AddSpriteFrames(Path,
        [
            Waiting("parked", occupied: false),
            Waiting("idle", occupied: true),
            Rolling("roll", occupied: true),
            Rolling("launch", occupied: false),
        ]);
        assets.AddImage(TurretPath, MachineGun());
    }

    // At rest a glint runs down the armour to the lamps. The driver rises a pixel to look out.
    private static Animation Waiting(string name, bool occupied) => Animation.Of(name, 10, true,
        Enumerable.Range(0, 20).Select(i => Body(occupied, 0, glint: (i * 4) - 4, lift: i is >= 5 and < 13 ? 1 : 0)));

    private static Animation Rolling(string name, bool occupied) => Animation.Of(name, 16, true,
        Enumerable.Range(0, 4).Select(i => Body(occupied, i, lift: i == 2 ? 1 : 0)));

    private static Canvas Body(bool occupied, int phase, int glint = -4, int lift = 0)
    {
        var frame = new Canvas(80, 48, 40, 44);
        var model = new Model()
            .Add(Place.Origin, -1, Track(phase, 4))
            .Add(Place.Origin, Track(phase, 0))
            .Add(Place.Origin,
                Scenery.Block(-22, -13, 36, 3, Skirt, depth: 6),
                Scenery.Block(14, -12, 2, 3, Lamp, depth: 2),
                Scenery.Block(14, -12, 2, 3, Lamp, recess: 4, depth: 2))
            .Add(Place.Origin,
                Scenery.Block(-22, -17, 3, 4, Iron, recess: 1, depth: 2),
                Scenery.Block(-23, -18, 5, 1, Steel.On(Bore, Face.Top), recess: 1, depth: 2))
            .Add(Place.Origin, Scenery.Block(-16, -19, 22, 6, Plate, recess: 1, depth: 5))
            .Add(Place.Origin, Cannon())
            .Add(Place.Origin, Hatch());
        if (occupied)
        {
            model.Add(Place.Origin, Scenery.Block(-14, -22 - lift, 9, 2 + lift, Olive, recess: 2, depth: 3))
                .Add(new Place(Turn.None, new Vector(-8, 22 + lift, -2)), Soldier.Head(Soldier.Trooper));
        }

        Scenery.Draw(frame, model);
        frame.Outline(Palette.Ink);
        return frame;

        Texel Plate(Face face, int u, int v, int width, int height)
        {
            var paint = Armour(face, u, v, width, height);
            return face == Face.Near && u + v - glint is >= 0 and < 3
                ? paint with { Tone = paint.Tone + 1 }
                : paint;
        }

        Texel Lamp(Face face, int u, int v, int width, int height) => face == Face.Top || v == height - 1
            ? Palette.GreyRamp
            : glint == 28 || u + v == 0 ? LampGlint : LampGlass;
    }

    // The shoes travel clockwise: forwards over the wheels, down the nose and backwards along the ground.
    private static IEnumerable<Box> Track(int phase, int recess)
    {
        yield return Scenery.Block(-20, -10, 32, 2, (_, u, v, _, _) => Shoe(u - phase, v), recess, 2);
        yield return Scenery.Block(-22, -8, 36, 6, Side, recess, 2);
        yield return Scenery.Block(-20, -2, 32, 2, (_, u, v, _, _) => Shoe(u + phase, v), recess, 2);

        static Texel Shoe(int along, int across) => new(Palette.GreyRamp, ((along + 4) % 4) switch
        {
            0 => Ramp.DeepTone,
            1 => Ramp.ShineTone - across,
            _ => Ramp.MidTone - across,
        });

        Texel Side(Face face, int u, int v, int width, int height)
        {
            if (face != Face.Near || u >= width - 2)
            {
                return Shoe(v - phase, u % 2);
            }

            if (u < 2)
            {
                return Shoe(v + phase, u);
            }

            var column = (u - 2) % 8;
            var bolt = phase switch { 0 => (2, 1), 1 => (5, 1), 2 => (5, 4), _ => (2, 4) };
            return (column, v) == bolt ? new(Palette.SteelRamp, Ramp.LightTone) : Wheel(face, column, v, 8, height);
        }
    }

    // The centre of the four-by-four muzzle face projects to (32, -16).
    private static IEnumerable<Box> Cannon() =>
    [
        Scenery.Block(6, -17, 5, 4, Olive, recess: 1, depth: 3),
        Scenery.Block(11, -16, 3, 3, Iron, recess: 1, depth: 3),
        Scenery.Block(14, -15, 10, 2, Steel, recess: 1, depth: 2),
        Scenery.Block(24, -15, 2, 2, Brass, recess: 1, depth: 2),
        Scenery.Block(26, -16, 4, 4, Iron.With(Key, ["SSSS", " s s", " d d", "dddd"], Face.Near)
            .With(Key, ["ssss", "s##s", "s##s", "ssss"], Face.Front), depth: 4),
    ];

    // An open hatch with its lid standing up behind it, and the gun post centred under (4, -25).
    private static IEnumerable<Box> Hatch() =>
    [
        Scenery.Block(-16, -24, 2, 5, Olive, recess: 1, depth: 5),
        Scenery.Block(-16, -25, 2, 1, Brass, recess: 1, depth: 5),
        Scenery.Block(-14, -20, 11, 1, Steel.With(Key, ["", " #########", " #########", " #########"], Face.Top), 1, 5),
        Scenery.Block(-1, -21, 6, 2, Olive, recess: 1, depth: 4),
        Scenery.Block(0, -24, 4, 3, Iron, recess: 1, depth: 2),
    ];

    /// <summary>A brass-fed gun with a vented jacket, turning about the pin, its muzzle 20 pixels ahead.</summary>
    private static Canvas MachineGun()
    {
        var gun = new Canvas(30, 16, 6, 8);
        var receiver = Iron.With(Key, ["SSSSSSSSS", "   yy  dd", "   yo    ", "ddddddddd"], Face.Near);
        var jacket = Steel.With(Key, ["SsSsSsSs", "d#d#d#d#"], Face.Near);
        Scenery.Draw(gun, new Model()
            .Add(Place.Origin,
                Scenery.Block(-4, -2, 9, 4, receiver, depth: 2),
                Scenery.Block(-2, -3, 4, 1, Steel, depth: 2),
                Scenery.Block(5, -1, 8, 2, jacket, depth: 1),
                Scenery.Block(13, 0, 3, 1, Iron, depth: 1),
                Scenery.Block(16, 0, 3, 2, Steel.On(Bore, Face.Front), depth: 2))
            .Add(Place.Origin,
                Scenery.Block(2, 2, 4, 1, Brass, depth: 1),
                Scenery.Block(2, 3, 4, 2, Olive, depth: 1)));
        gun.Outline(Palette.Ink);
        return gun;
    }
}
