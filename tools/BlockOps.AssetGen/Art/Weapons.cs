using BlockOps.AssetGen.Godot;
using BlockOps.AssetGen.Imaging;
using BlockOps.AssetGen.Output;
using BlockOps.Core.Animation;
using BlockOps.Core.Weapons;

namespace BlockOps.AssetGen.Art;

/// <summary>
/// What the weapons fire and throw, built of blocks seen as the soldiers are: the shots, the flash at a muzzle, the
/// rocket, the grenade and the explosion. Shots and flashes point right, the way they fly; the game turns them. Fire glows: its faces
/// take the light, but it casts no shadow and wears no outline.
/// </summary>
internal static class Weapons
{
    /// <summary>The shots' SpriteFrames resource, without its extension: an animation for each gun.</summary>
    public const string BulletsPath = "art/weapons/bullets";

    /// <summary>The muzzle flash's SpriteFrames resource, without its extension.</summary>
    public const string MuzzleFlashPath = "art/weapons/muzzle_flash";

    /// <summary>
    /// The blast of the shotgun: its SpriteFrames resource, without its extension. The origin is the muzzle, on its left
    /// edge, halfway down.
    /// </summary>
    public const string BuckshotPath = "art/weapons/buckshot";

    /// <summary>The grenade's SpriteFrames resource, without its extension.</summary>
    public const string GrenadePath = "art/weapons/grenade";

    /// <summary>The Bazooka trooper's rocket: its SpriteFrames resource, without its extension.</summary>
    public const string RocketPath = "art/weapons/rocket";

    /// <summary>Height of a muzzle flash frame: its origin, the muzzle, is on its left edge, halfway down.</summary>
    public const int FlashHeight = 14;

    /// <summary>Height of a frame of the shotgun's blast, a little more than it is wide at its end.</summary>
    public const int BuckshotHeight = 72;

    /// <summary>Side of an explosion frame, centred on the blast: twice its reach.</summary>
    public const int ExplosionSize = 64;

    private const int FlashWidth = 16;
    private const int BuckshotWidth = 84;

    private const int RocketWidth = 36;
    private const int RocketHeight = 14;

    // Side of a frame of the grenade, centred on it: room for its cap however it turns.
    private const int GrenadeSize = 10;

    // Speeds, in frames a second.
    private const double RifleShotSpeed = 12;
    private const double RocketSpeed = 16;
    private const double FlashSpeed = 30;
    private const double BuckshotSpeed = 24;
    private const double SpinSpeed = 16;
    private const double ExplodeSpeed = 20;

    // Seeds of the scattered details, one for each kind.
    private const int GrenadeSeed = 31;
    private const int BlastSeed = 32;
    private const int SmokeSeed = 33;
    private const int StoneSeed = 34;
    private const int BuckshotSeed = 35;

    public static void AddTo(AssetSet assets)
    {
        assets.AddSpriteFrames(
            BulletsPath,
            [
                Animation.Of("pistol", 1, false, PistolShot()),
                Animation.Of("heavy", 1, false, HeavyShot()),
                Animation.Of("rifle", RifleShotSpeed, true, RifleShot(Ramp.LightTone), RifleShot(Ramp.ShineTone)),
            ]);
        assets.AddSpriteFrames(
            MuzzleFlashPath,
            [
                Animation.Of("flash", FlashSpeed, false, BigFlash(), SmallFlash(), FlashFrame()),
                Animation.Of("heavy", FlashSpeed, false, HeavyFlash(), BigFlash(), FlashFrame()),
            ]);
        assets.AddSpriteFrames(BuckshotPath, [Animation.Of("blast", BuckshotSpeed, false, Buckshot())]);
        assets.AddSpriteFrames("art/weapons/flame", [Animation.Of("burn", 20, true, Enumerable.Range(0, 6).Select(Flame))]);
        assets.AddSpriteFrames(
            RocketPath,
            [
                Animation.Of("fly", RocketSpeed, true, Rocket(4), Rocket(8)),
                Animation.Of("guided", RocketSpeed, true, Rocket(4, guided: true), Rocket(8, guided: true)),
                Animation.Of("shell", 1, false, Shell()),
            ]);
        assets.AddSpriteFrames(
            GrenadePath,
            [
                Animation.Of("spin", SpinSpeed, true, new[] { 0, 90, 180, 270 }.Select(degrees => Grenade(degrees))),
                Animation.Of("spin_red", SpinSpeed, true, new[] { 0, 90, 180, 270 }.Select(degrees => Grenade(degrees, enemy: true))),
                Animation.Of("explode", ExplodeSpeed, false, Explosion()),
            ]);
    }

    /// <summary>
    /// The rocket, flying right, centred on its origin: an olive body with steel fins, a red warhead, outlined, and
    /// behind it a jet of fire, <paramref name="jet"/> pixels long, which flickers.
    /// </summary>
    public static Canvas Rocket(int jet, bool guided = false)
    {
        var rocket = new Canvas(RocketWidth, RocketHeight, RocketWidth / 2, RocketHeight / 2);
        var body = Paints.Solid(guided ? Palette.SkyRamp : Palette.OliveRamp);
        var tip = Paints.Solid(guided ? Palette.CreamRamp : Palette.RedRamp);
        Scenery.Draw(
            rocket,
            new Model()
                .Add(Place.Origin, Scenery.Block(-7, -3, 2, 7, Paints.Solid(Palette.SteelRamp, Ramp.DarkTone), depth: 1))
                .Add(Place.Origin, Scenery.Block(-7, -1, 9, 3, body, depth: 2))
                .Add(Place.Origin, Scenery.Block(2, -1, 3, 3, tip, depth: 2), Scenery.Block(5, 0, 1, 1, tip, depth: 1)));
        rocket.Outline(Palette.Ink);
        var tail = jet / 2;
        Scenery.Draw(
            rocket,
            new Model().Add(
                Place.Origin,
                Scenery.Block(-9, -1, 2, 3, Fire(Ramp.ShineTone), depth: 1),
                Scenery.Block(-9 - tail, -1, tail, 3, Fire(Ramp.LightTone), depth: 1),
                Scenery.Block(-9 - jet, 0, jet - tail, 1, Fire(Ramp.MidTone), depth: 1)),
            glows: true);
        return rocket;
    }

    /// <summary>
    /// The grenade, turned <paramref name="degrees"/> clockwise from upright, centred on its origin and outlined: an
    /// olive body cut into segments, or a red one for an <paramref name="enemy"/>'s, a steel cap on its top and the lever
    /// down its side.
    /// </summary>
    public static Canvas Grenade(double degrees = 0, bool enemy = false)
    {
        var grenade = new Canvas(GrenadeSize, GrenadeSize, GrenadeSize / 2, GrenadeSize / 2);
        grenade.Draw(
            new Model().Add(
                new Place(Turn.Swing(-degrees), default),
                Box.Of(-2, -2, -1, 4, 4, 2, Segments(enemy ? Palette.RedRamp : Palette.OliveRamp)),
                Box.Of(-1, 2, -1, 2, 1, 2, Paints.Solid(Palette.SteelRamp)),
                Box.Of(2, -1, 0, 1, 4, 1, Paints.Solid(Palette.SteelRamp, Ramp.DarkTone))),
            Soldier.View);
        grenade.Outline(Palette.Ink);
        return grenade;
    }

    private static Canvas Shell()
    {
        var shell = new Canvas(RocketWidth, RocketHeight, RocketWidth / 2, RocketHeight / 2);
        Scenery.Draw(
            shell,
            new Model()
                .Add(Place.Origin, Scenery.Block(-6, -2, 9, 5, Paints.Solid(Palette.GoldRamp), depth: 2))
                .Add(Place.Origin, Scenery.Block(3, -1, 3, 3, Paints.Solid(Palette.SteelRamp), depth: 1)));
        shell.Outline(Palette.Ink);
        return shell;
    }

    /// <summary>A widening jet: tongues of orange roll forward round a yellow core, scattering sparks.</summary>
    private static Canvas Flame(int frame)
    {
        const int length = WeaponTuning.FlameLength;
        var canvas = new Canvas(length, 24, 0, 12);
        var fire = new Model();
        for (var x = 0; x < length; x += 4)
        {
            var wave = ((x / 4) + 6 - frame) % 6;
            var width = Math.Min(4, length - x - 1);
            var radius = Math.Min(7, 2 + (x / 6)) - Math.Max(0, (x - 48) / 3);
            var top = radius + Scenery.Pick(36, wave, 0, 3);
            var bottom = radius + Scenery.Pick(36, wave, 1, 3);
            fire.Add(Place.Origin, Scenery.Block(x, -top, width, top + bottom, Fire(Ramp.DarkTone), depth: 1));
            var heat = x < 32 ? Ramp.ShineTone : x < 52 ? Ramp.LightTone : Ramp.MidTone;
            fire.Add(Place.Origin, Scenery.Block(
                x, 1 - top, width, top + bottom - 3, Fire(Ramp.MidTone), recess: -0.25, depth: 1));
            var core = Math.Max(1, radius - 3);
            fire.Add(Place.Origin, Scenery.Block(
                x, -core + (wave % 3) - 1, width, 2 * core, Fire(heat), recess: -0.5, depth: 1));
        }

        for (var i = 0; i < 9; i++)
        {
            var x = 16 + (((i * 11) + (frame * 7)) % 42);
            var y = (i % 2 == 0 ? 1 : -1) * (5 + (x / 11));
            fire.Add(Place.Origin, Scenery.Block(x, y, 2, 1, Fire(Ramp.LightTone), depth: 1));
        }

        Scenery.Draw(canvas, fire, glows: true);
        return canvas;
    }

    /// <summary>The trooper's pistol shot: a rod of fire a block thick, orange at its tail and white-hot at its head.</summary>
    private static Canvas PistolShot()
    {
        var shot = new Canvas(6, 2, 3, 1);
        Scenery.Draw(
            shot,
            new Model().Add(
                Place.Origin,
                Scenery.Block(
                    -3,
                    0,
                    5,
                    1,
                    (face, u, _, _, _) => new(
                        Palette.FireRamp, face == Face.Front ? Ramp.ShineTone + 1 : Ramp.MidTone + Math.Min(2, (u + 1) / 2)),
                    depth: 1)),
            glows: true);
        return shot;
    }

    /// <summary>The heavy gun's shot: a long streak, two blocks thick at its white-hot head, embers at its tail.</summary>
    private static Canvas HeavyShot()
    {
        var shot = new Canvas(14, 4, 7, 2);
        Scenery.Draw(
            shot,
            new Model().Add(
                Place.Origin,
                Scenery.Block(-7, 0, 8, 1, (_, u, _, _, _) => new(Palette.FireRamp, Ramp.DarkTone + (u / 3)), depth: 1),
                Scenery.Block(1, -1, 5, 2, Fire(Ramp.ShineTone), depth: 1)),
            glows: true);
        return shot;
    }

    /// <summary>The Rifleman's shot: a cube of fire, embers round a core of the <paramref name="core"/> tone, which pulses.</summary>
    private static Canvas RifleShot(int core)
    {
        var shot = new Canvas(6, 6, 3, 3);
        Scenery.Draw(
            shot,
            new Model().Add(
                Place.Origin,
                Scenery.Block(
                    -3,
                    -1,
                    4,
                    4,
                    (face, u, v, _, _) => new(
                        Palette.FireRamp,
                        face == Face.Near && u is 1 or 2 && v is 1 or 2 ? core
                        : face == Face.Front ? Ramp.MidTone
                        : Ramp.DarkTone),
                    depth: 2)),
            glows: true);
        return shot;
    }

    private static Canvas FlashFrame() => new(FlashWidth, FlashHeight, 0, FlashHeight / 2);

    /// <summary>
    /// The flash as the shot leaves: a white-hot block at the muzzle, a jet of fire ahead of it, and sparks flying up and
    /// down.
    /// </summary>
    private static Canvas BigFlash() => Flash(
        Scenery.Block(0, -2, 3, 4, Fire(Ramp.ShineTone), depth: 1),
        Scenery.Block(3, -1, 5, 2, Fire(Ramp.LightTone), depth: 1),
        Scenery.Block(8, -1, 1, 2, Fire(Ramp.MidTone), depth: 1),
        Scenery.Block(4, -3, 1, 1, Fire(Ramp.LightTone), depth: 1),
        Scenery.Block(4, 2, 1, 1, Fire(Ramp.LightTone), depth: 1));

    /// <summary>The flash of the heavy gun: a ball of white fire, a long jet and a cross of flames around it.</summary>
    private static Canvas HeavyFlash() => Flash(
        Scenery.Block(0, -3, 5, 6, Fire(Ramp.ShineTone), depth: 1),
        Scenery.Block(5, -2, 6, 4, Fire(Ramp.LightTone), depth: 1),
        Scenery.Block(11, -1, 4, 2, Fire(Ramp.MidTone), depth: 1),
        Scenery.Block(3, -6, 3, 3, Fire(Ramp.LightTone), depth: 1),
        Scenery.Block(3, 3, 3, 3, Fire(Ramp.LightTone), depth: 1),
        Scenery.Block(8, -5, 2, 2, Fire(Ramp.MidTone), depth: 1),
        Scenery.Block(8, 3, 2, 2, Fire(Ramp.MidTone), depth: 1));

    /// <summary>The flash dying down.</summary>
    private static Canvas SmallFlash() => Flash(
        Scenery.Block(0, -1, 2, 2, Fire(Ramp.LightTone), depth: 1),
        Scenery.Block(2, -1, 3, 2, Fire(Ramp.MidTone), depth: 1));

    private static Canvas Flash(params Box[] blocks)
    {
        var flash = FlashFrame();
        Scenery.Draw(flash, new Model().Add(Place.Origin, blocks), glows: true);
        return flash;
    }

    /// <summary>
    /// The blast of the shotgun, as long and as wide as it hits: a white-hot burst at the muzzle, blown out at once to the
    /// whole of its reach, in blocks that fly apart, then burning down to embers and smoke, from the gun outward.
    /// </summary>
    private static IEnumerable<Canvas> Buckshot()
    {
        var core = Fire(Ramp.ShineTone);
        var yellow = Fire(Ramp.LightTone);
        var orange = Fire(Ramp.MidTone);
        var ember = Fire(Ramp.DarkTone);
        var smoke = Paints.Mottled(Palette.GreyRamp, SmokeSeed);
        var haze = Paints.Mottled(Palette.SteelRamp, SmokeSeed + 1);

        yield return Fan(
            new(46, 4, 6, orange), new(34, 4, 8, yellow), new(22, 3, 10, core), new(10, 2, 10, core), new(3, 1, 10, core));
        yield return Fan(
            new(74, 8, 6, ember),
            new(62, 7, 8, orange),
            new(49, 5, 10, orange),
            new(36, 4, 10, yellow),
            new(23, 3, 10, core),
            new(10, 2, 9, core));
        yield return Fan(
            new(75, 8, 6, ember), new(63, 7, 8, orange), new(50, 5, 8, yellow), new(36, 4, 8, orange), new(22, 2, 6, yellow));
        yield return Fan(new(76, 7, 5, ember), new(65, 6, 6, smoke), new(52, 4, 7, ember), new(38, 3, 6, smoke));
        yield return Fan(new(77, 5, 4, haze), new(66, 4, 5, smoke), new(54, 3, 4, haze));
    }

    /// <summary>A frame of the shotgun's blast: its blocks, each a part of its own, the ones listed last in front.</summary>
    private static Canvas Fan(params Arc[] arcs)
    {
        var frame = new Canvas(BuckshotWidth, BuckshotHeight, 0, BuckshotHeight / 2);
        var model = new Model();
        for (var arc = 0; arc < arcs.Length; arc++)
        {
            foreach (var block in arcs[arc].Blocks(BuckshotSeed + arc, 4 * (arc - arcs.Length)))
            {
                model.Add(Place.Origin, block);
            }
        }

        frame.Draw(model, Soldier.View, shadows: false);
        return frame;
    }

    /// <summary>Fire, its near faces in the <paramref name="tone"/> of the fire's shades.</summary>
    private static Paint Fire(int tone) => Paints.Solid(Palette.FireRamp, tone);

    /// <summary>The body of a grenade in <paramref name="ramp"/>, a groove round its middle cutting it into segments.</summary>
    private static Paint Segments(Ramp ramp) => (face, u, v, _, height) => new(
        ramp,
        Ramp.MidTone + Paints.Speckle(GrenadeSeed + (int)face, u, v, 4)
        - (face is not Face.Top and not Face.Bottom && v == height / 2 ? 1 : 0));

    /// <summary>
    /// The explosion, as wide as the blast reaches: a white-hot burst; a fireball of blocks swelling to the edge, its rim
    /// burning down to embers while stones blown out of the ground fly away; then smoke of grey blocks drifting apart. Each
    /// ring of blocks stands farther back than the one inside it, so that the fireball bulges toward the viewer.
    /// </summary>
    private static IEnumerable<Canvas> Explosion()
    {
        var core = Fire(Ramp.ShineTone);
        var yellow = Fire(Ramp.LightTone);
        var orange = Fire(Ramp.MidTone);
        var ember = Fire(Ramp.DarkTone);
        var smoke = Paints.Mottled(Palette.GreyRamp, SmokeSeed);
        var haze = Paints.Mottled(Palette.SteelRamp, SmokeSeed + 1);

        yield return Blast(0, new(9, 8, 6, yellow, 22, -4), new(0, 1, 10, core, 0, 0));
        yield return Blast(0, new(16, 14, 8, orange, 10, -8), new(9, 8, 8, yellow, 30, -4), new(0, 1, 10, core, 0, 0));
        yield return Blast(
            18,
            new(25, 18, 6, ember, 5, -16),
            new(20, 16, 8, orange, 20, -12),
            new(13, 11, 8, yellow, 0, -8),
            new(6, 6, 8, yellow, 30, -4),
            new(0, 1, 8, core, 0, 0));
        yield return Blast(
            24,
            new(27, 16, 6, ember, 25, -16),
            new(21, 15, 8, orange, 0, -12),
            new(14, 11, 8, orange, 40, -8),
            new(7, 6, 8, yellow, 15, -4),
            new(0, 1, 6, yellow, 0, 0));
        yield return Blast(
            28,
            new(25, 14, 8, smoke, 15, -16),
            new(17, 12, 8, haze, 35, -12),
            new(9, 7, 6, ember, 0, -8),
            new(0, 1, 6, orange, 0, 0));
        yield return Blast(0, new(18, 10, 8, smoke, 10, -8), new(9, 6, 8, smoke, 40, -4), new(0, 1, 4, ember, 0, 0));
        yield return Blast(0, new(23, 7, 6, haze, 30, -8), new(13, 5, 6, haze, 0, -4));
    }

    /// <summary>
    /// A frame of the explosion: the blocks of <paramref name="rings"/>, each a part of its own, so that a block in front
    /// casts an edge on the one behind; and, if <paramref name="stones"/> is not 0, stones that far out.
    /// </summary>
    private static Canvas Blast(double stones, params Ring[] rings)
    {
        var frame = new Canvas(ExplosionSize, ExplosionSize, ExplosionSize / 2, ExplosionSize / 2);
        var model = new Model();
        for (var ring = 0; ring < rings.Length; ring++)
        {
            foreach (var block in rings[ring].Blocks(BlastSeed + ring))
            {
                model.Add(Place.Origin, block);
            }
        }

        frame.Draw(model, Soldier.View, shadows: false);
        if (stones > 0)
        {
            Stones(frame, stones);
        }

        return frame;
    }

    /// <summary>
    /// Stones blown out of the ground, <paramref name="distance"/> pixels from the middle of <paramref name="frame"/>,
    /// outlined: most fly up, two skid out to the sides. Every other one is a big block.
    /// </summary>
    private static void Stones(Canvas frame, double distance)
    {
        double[] angles = [-160, -115, -70, -25, 20, 160];
        var model = new Model();
        for (var stone = 0; stone < angles.Length; stone++)
        {
            var (sin, cos) = Turn.SinCos(angles[stone]);
            var (side, depth) = stone % 2 == 0 ? (4, 2) : (3, 1);
            model.Add(
                Place.Origin,
                Chunk(
                    Math.Round(distance * cos),
                    Math.Round(distance * sin),
                    0,
                    side,
                    side,
                    depth,
                    Paints.Mottled(Palette.StoneRamp, StoneSeed)));
        }

        var stones = new Canvas(frame.Width, frame.Height, frame.OriginX, frame.OriginY);
        stones.Draw(model, Soldier.View, shadows: false);
        stones.Outline(Palette.Ink, corners: true);
        frame.Draw(stones);
    }

    /// <summary>
    /// A block <paramref name="width"/> by <paramref name="height"/> blocks and <paramref name="depth"/> deep, painted
    /// with <paramref name="paint"/>, its far side at <paramref name="z"/>, placed so that its middle shows at
    /// (<paramref name="x"/>, <paramref name="y"/>) from the origin.
    /// </summary>
    private static Box Chunk(double x, double y, double z, double width, double height, double depth, Paint paint) =>
        Box.Of(x - (width / 2) + z + (depth / 2), -y - (height / 2) + z + (depth / 2), z, width, height, depth, paint);

    /// <summary>
    /// <paramref name="Count"/> blocks of the explosion, each <paramref name="Side"/> pixels square and half as deep,
    /// painted with <paramref name="Paint"/>, evenly round a ring <paramref name="Radius"/> pixels out from the middle,
    /// the first <paramref name="Start"/> degrees clockwise from straight ahead; their far sides at
    /// <paramref name="Z"/>. The blocks are scattered a little, in, round and smaller.
    /// </summary>
    private sealed record Ring(double Radius, int Count, int Side, Paint Paint, double Start, double Z)
    {
        public IEnumerable<Box> Blocks(int seed) => Enumerable.Range(0, Count).Select(block =>
        {
            var scattered = Count > 1;
            var degrees = Start + (360.0 * block / Count) + (scattered ? Scenery.Pick(seed, block, 0, 13) - 6 : 0);
            var reach = Radius - (scattered ? Scenery.Pick(seed, block, 1, 4) : 0);
            var side = Math.Max(2, Side - (scattered ? 2 * Scenery.Pick(seed, block, 2, 2) : 0));
            var depth = Math.Max(2, side / 4 * 2);
            var (sin, cos) = Turn.SinCos(degrees);
            return Chunk(Math.Round(reach * cos), Math.Round(reach * sin), Z, side, side, depth, Paint);
        });
    }

    /// <summary>
    /// <paramref name="Count"/> blocks of the shotgun's blast, each <paramref name="Side"/> pixels square, painted with
    /// <paramref name="Paint"/>, spread evenly over its cone, <paramref name="Distance"/> pixels from the muzzle, and
    /// scattered a little.
    /// </summary>
    private sealed record Arc(double Distance, int Count, int Side, Paint Paint)
    {
        public IEnumerable<Box> Blocks(int seed, double z) => Enumerable.Range(0, Count).Select(block =>
        {
            // The cone opens from the middle of the gun, behind the muzzle.
            var spread = WeaponTuning.Shotgun.Spread;
            var reach = TrooperPose.HeavyGunReach + Distance - Scenery.Pick(seed, block, 1, 5);
            var degrees = (spread * 2 * (block + 0.5) / Count) - spread + Scenery.Pick(seed, block, 0, 5) - 2;
            var side = Math.Max(2, Side - Scenery.Pick(seed, block, 2, 3));
            var (sin, cos) = Turn.SinCos(degrees);
            var x = Math.Max(side / 2.0, (reach * cos) - TrooperPose.HeavyGunReach);
            return Chunk(Math.Round(x), Math.Round(reach * sin), z, side, side, 2, Paint);
        });
    }
}
