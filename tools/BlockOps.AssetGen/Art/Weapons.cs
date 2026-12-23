using BlockOps.AssetGen.Godot;
using BlockOps.AssetGen.Imaging;
using BlockOps.AssetGen.Output;

namespace BlockOps.AssetGen.Art;

/// <summary>
/// What the weapons fire and throw: the shots, the flash at a muzzle, the grenade and its explosion. Shots and flashes
/// point right, the way they fly; the game turns them.
/// </summary>
internal static class Weapons
{
    /// <summary>The shots' SpriteFrames resource, without its extension: an animation for each gun.</summary>
    public const string BulletsPath = "art/weapons/bullets";

    /// <summary>The muzzle flash's SpriteFrames resource, without its extension.</summary>
    public const string MuzzleFlashPath = "art/weapons/muzzle_flash";

    /// <summary>The grenade's SpriteFrames resource, without its extension.</summary>
    public const string GrenadePath = "art/weapons/grenade";

    /// <summary>Height of a muzzle flash frame: its origin, the muzzle, is on its left edge, halfway down.</summary>
    public const int FlashHeight = 8;

    /// <summary>Side of an explosion frame, centred on the blast: twice its reach.</summary>
    public const int ExplosionSize = 64;

    private const int FlashWidth = 10;
    private const int GrenadeSize = 8;

    // Speeds, in frames a second.
    private const double RifleShotSpeed = 12;
    private const double FlashSpeed = 30;
    private const double SpinSpeed = 16;
    private const double ExplodeSpeed = 20;

    public static void AddTo(AssetSet assets)
    {
        assets.AddSpriteFrames(
            BulletsPath,
            [
                Animation.Of("pistol", 1, false, PistolShot()),
                Animation.Of("rifle", RifleShotSpeed, true, RifleShot(Palette.Orange), RifleShot(Palette.Yellow)),
            ]);
        assets.AddSpriteFrames(
            MuzzleFlashPath, [Animation.Of("flash", FlashSpeed, false, BigFlash(), SmallFlash(), FlashFrame())]);

        var grenade = Grenade();
        var spin = new[] { 0, 90, 180, 270 }
            .Select(degrees => grenade.Turned(degrees, 0, 0, GrenadeSize, GrenadeSize, GrenadeSize / 2, GrenadeSize / 2));
        assets.AddSpriteFrames(
            GrenadePath,
            [
                Animation.Of("spin", SpinSpeed, true, spin),
                Animation.Of("explode", ExplodeSpeed, false, Explosion()),
            ]);
    }

    /// <summary>The trooper's pistol shot: a yellow streak, white at its head and orange at its tail.</summary>
    private static Canvas PistolShot()
    {
        var shot = new Canvas(6, 2, 3, 1);
        shot.Fill(-3, -1, 1, 2, Palette.Orange);
        shot.Fill(-2, -1, 3, 2, Palette.Yellow);
        shot.Fill(1, -1, 2, 2, Palette.White);
        return shot;
    }

    /// <summary>The Rifleman's shot: a glowing red ball, its core pulsing between two colours.</summary>
    private static Canvas RifleShot(Rgba core)
    {
        var shot = new Canvas(4, 4, 2, 2);
        shot.Fill(-2, -1, 4, 2, Palette.Ember);
        shot.Fill(-1, -2, 2, 4, Palette.Ember);
        shot.Fill(-1, -1, 2, 2, core);
        shot[-1, -1] = Palette.White;
        return shot;
    }

    private static Canvas FlashFrame() => new(FlashWidth, FlashHeight, 0, FlashHeight / 2);

    /// <summary>The flash as the shot leaves: a ball of fire with a jet ahead and sparks up and down.</summary>
    private static Canvas BigFlash()
    {
        var flash = FlashFrame();
        flash.Line(2, -1, 6, -4, Palette.Orange);
        flash.Line(2, 0, 6, 3, Palette.Orange);
        flash.Fill(0, -1, 10, 2, Palette.Orange);
        flash.Disc(2.5, 0, 3, Palette.Orange);
        flash.Fill(1, -1, 7, 2, Palette.Yellow);
        flash.Disc(2.5, 0, 2, Palette.Yellow);
        flash.Fill(1, -1, 4, 2, Palette.White);
        return flash;
    }

    /// <summary>The flash dying down.</summary>
    private static Canvas SmallFlash()
    {
        var flash = FlashFrame();
        flash.Disc(2, 0, 2, Palette.Orange);
        flash.Fill(0, -1, 6, 2, Palette.Orange);
        flash.Fill(1, -1, 3, 2, Palette.Yellow);
        return flash;
    }

    /// <summary>The grenade, upright, centred on its origin: an olive body with a steel cap and lever.</summary>
    private static Canvas Grenade()
    {
        var grenade = new Canvas(GrenadeSize, GrenadeSize, GrenadeSize / 2, GrenadeSize / 2);
        grenade.Brick(-2, -2, 4, 4, Palette.OliveRamp);
        grenade.Fill(-1, -3, 2, 1, Palette.GreyLight);
        grenade[1, -3] = Palette.Grey;
        grenade[2, -2] = Palette.Grey;
        grenade.Outline(Palette.Ink);
        return grenade;
    }

    /// <summary>
    /// The explosion, as wide as the blast reaches: a flash, a fireball swelling to the edge with bricks flying out, then
    /// smoke drifting apart.
    /// </summary>
    private static IEnumerable<Canvas> Explosion()
    {
        yield return Blast(frame =>
        {
            frame.Disc(0, 0, 9, Palette.Yellow);
            frame.Disc(0, 0, 6, Palette.White);
        });
        yield return Blast(frame =>
        {
            Cloud(frame, 17, Palette.Orange, 6, 0);
            Cloud(frame, 12, Palette.Yellow, 5, 30);
            frame.Disc(0, 0, 7, Palette.White);
        });
        yield return Blast(frame =>
        {
            Cloud(frame, 25, Palette.Ember, 8, 10);
            Cloud(frame, 21, Palette.Orange, 7, 40);
            Cloud(frame, 14, Palette.Yellow, 6, 0);
            frame.Disc(0, 0, 6, Palette.White);
            Bricks(frame, 18);
        });
        yield return Blast(frame =>
        {
            Cloud(frame, 29, Palette.Ember, 8, 25);
            Cloud(frame, 24, Palette.Orange, 7, 5);
            Cloud(frame, 13, Palette.Yellow, 6, 45);
            Bricks(frame, 24);
        });
        yield return Blast(frame =>
        {
            Cloud(frame, 30, Palette.Grey, 9, 15);
            Cloud(frame, 26, Palette.GreyLight, 8, 35);
            Cloud(frame, 16, Palette.Ember, 6, 0);
            Cloud(frame, 9, Palette.Orange, 5, 20);
            Bricks(frame, 28);
        });
        yield return Blast(frame =>
        {
            Smoke(frame, 16, 9, 8, 10, Palette.GreyRamp);
            frame.Disc(0, 0, 3, Palette.Ember);
        });
        yield return Blast(frame => Smoke(frame, 22, 6, 7, 30, Palette.SteelRamp));
    }

    private static Canvas Blast(Action<Canvas> draw)
    {
        var frame = new Canvas(ExplosionSize, ExplosionSize, ExplosionSize / 2, ExplosionSize / 2);
        draw(frame);
        return frame;
    }

    /// <summary>
    /// A lumpy cloud of <paramref name="colour"/> reaching <paramref name="radius"/> from the centre: a disc ringed with
    /// <paramref name="lumps"/> smaller ones, the first <paramref name="turn"/> degrees clockwise from straight ahead.
    /// </summary>
    private static void Cloud(Canvas canvas, double radius, Rgba colour, int lumps, double turn)
    {
        canvas.Disc(0, 0, radius * 0.75, colour);
        Puffs(canvas, radius * 0.62, radius * 0.38, lumps, turn, colour);
    }

    /// <summary>
    /// Discs of <paramref name="size"/> radius, <paramref name="count"/> of them evenly around a ring of
    /// <paramref name="ring"/> radius, the first <paramref name="turn"/> degrees clockwise from straight ahead, each
    /// moved <paramref name="shift"/> pixels right and down.
    /// </summary>
    private static void Puffs(
        Canvas canvas, double ring, double size, int count, double turn, Rgba colour, double shift = 0)
    {
        for (var i = 0; i < count; i++)
        {
            var (sin, cos) = Math.SinCos((turn + (360.0 * i / count)) * Math.PI / 180);
            canvas.Disc((ring * cos) + shift, (ring * sin) + shift, size, colour);
        }
    }

    /// <summary>
    /// Puffs of smoke around a ring, as <see cref="Puffs"/> draws them, run together into one cloud lit from the top
    /// left like the bricks: shaded along its bottom and right edges, with a shine on each puff. Smoke thinning out
    /// takes lighter <paramref name="shades"/>.
    /// </summary>
    private static void Smoke(Canvas canvas, double ring, double size, int count, double turn, Ramp shades)
    {
        Puffs(canvas, ring, size, count, turn, shades.Dark, 1);
        Puffs(canvas, ring, size - 1, count, turn, shades.Mid);
        Puffs(canvas, ring, size * 0.45, count, turn, shades.Light, -size * 0.3);
    }

    /// <summary>
    /// Bricks blown out of the ground, <paramref name="distance"/> pixels from the centre, outlined: most fly up, two
    /// skid out to the sides.
    /// </summary>
    private static void Bricks(Canvas canvas, double distance)
    {
        double[] angles = [-160, -115, -70, -25, 20, 160];
        var bricks = new Canvas(canvas.Width, canvas.Height, canvas.OriginX, canvas.OriginY);
        foreach (var degrees in angles)
        {
            var (sin, cos) = Math.SinCos(degrees * Math.PI / 180);
            var x = (int)Math.Round(distance * cos);
            var y = (int)Math.Round(distance * sin);
            bricks.Brick(x - 2, y - 1, 4, 3, Palette.StoneRamp);
        }

        bricks.Outline(Palette.Ink);
        canvas.Draw(bricks);
    }
}
