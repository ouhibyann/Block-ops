using BlockOps.AssetGen.Godot;
using BlockOps.AssetGen.Imaging;
using BlockOps.AssetGen.Output;
using BlockOps.Core.Animation;
using BlockOps.Core.Weapons;

namespace BlockOps.AssetGen.Art;

/// <summary>
/// The trooper, the player's soldier, built as <see cref="Soldier"/> builds them, in olive drab. His legs and his torso
/// are two sprites on frames of one size and origin, so that he runs, jumps and crouches with the one while he aims,
/// shoots, slashes and throws with the other. The torso, drawn over the legs, ends at the belt; while he runs, it rides
/// a pixel up and down above them, by <see cref="TrooperPose.RunBob"/>. His actions last as long as
/// <see cref="TrooperPose"/> shows them.
/// </summary>
internal static class Trooper
{
    /// <summary>The SpriteFrames resource, without its extension.</summary>
    public const string Path = "art/trooper/trooper";

    // Speeds, in frames a second.
    private const double RunSpeed = 12;
    private const double CrawlSpeed = 8;
    private const double DieSpeed = 12;

    // Crouched, the hips sit low and back over the folded legs, the near foot flat on the ground under the knee, and
    // the chest leans far forward, the head up.
    private const double CrouchHipX = -5;
    private const double CrouchHipY = 5;
    private const double CrouchLean = 62;

    private static readonly Kit Kit = Soldier.Trooper;

    /// <summary>The legs standing, feet apart.</summary>
    private static readonly (LegPose Near, LegPose Far) Standing = (new(8), new(-8));

    /// <summary>The legs in the air, coming down: both reaching for the landing.</summary>
    private static readonly (LegPose Near, LegPose Far) Falling = (new(25, 10), new(-20, 30));

    // How the torso holds the pistol, by aim.
    private static readonly Upper AimingForward = new(90, 20);
    private static readonly Upper AimingUp = new(170, 20, -5, 15);
    private static readonly Upper AimingDown = new(30, 20, 5, -15);
    private static readonly Upper CrouchAiming = new(62, 62, CrouchLean, 0, true);
    private static readonly Upper CrouchHeavyHold = new(35, 70, CrouchLean, 0, true);

    // How far the heavy gun jumps back as it fires, in pixels, and where it turns, standing and crouched.
    private const double HeavyKick = 2;
    private static readonly Vector HeavyPivot = new(4, 16, 2);
    private static readonly Vector CrouchHeavyPivot = new(5, 7, 2);

    public static void AddTo(AssetSet assets)
    {
        var run = Soldier.Run.Select(legs => Legs(legs.Near, legs.Far)).ToList();
        var animations = new List<Animation>
        {
            Animation.Of("legs_idle", 1, false, Legs(Standing.Near, Standing.Far)),
            Animation.Of("legs_run", RunSpeed, true, run),
            Animation.Of("legs_jump", 1, false, Legs(Soldier.Jumping.Near, Soldier.Jumping.Far)),
            Animation.Of("legs_fall", 1, false, Legs(Falling.Near, Falling.Far)),
            Animation.Of("legs_crouch", 1, false, FoldedLegs(0)),
            Animation.Of("legs_crawl", CrawlSpeed, true, FoldedLegs(1), FoldedLegs(0), FoldedLegs(-1), FoldedLegs(0)),
        };

        foreach (var aim in Enum.GetValues<Aim>())
        {
            var name = aim.ToString().ToLowerInvariant();
            animations.Add(Animation.Of($"torso_aim_{name}", 1, false, Aiming(aim, false)));
            animations.Add(TorsoAction(
                $"torso_shoot_{name}", TrooperPose.ShootShowTime, Aiming(aim, true), Aiming(aim, false)));
        }

        // Back in place before the next shot, so that the gun shakes as it fires.
        var heavyShotTime = WeaponTuning.HeavyMachineGun.FireInterval;
        for (var angle = -90; angle <= 90; angle += TrooperPose.GunAngleStep)
        {
            animations.Add(Animation.Of($"torso_heavy_aim_{angle}", 1, false, HeavyAiming(angle, false)));
            animations.Add(TorsoAction(
                $"torso_heavy_shoot_{angle}", heavyShotTime, HeavyAiming(angle, true), HeavyAiming(angle, false)));
        }

        animations.Add(Animation.Of("torso_heavy_crouch_aim", 1, false, CrouchHeavyAim(false)));
        animations.Add(TorsoAction(
            "torso_heavy_crouch_shoot", heavyShotTime, CrouchHeavyAim(true), CrouchHeavyAim(false)));
        foreach (var aim in Enum.GetValues<Aim>())
        {
            var name = aim.ToString().ToLowerInvariant();
            animations.Add(Animation.Of($"torso_shotgun_aim_{name}", 1, false, ShotgunAiming(AngleOf(aim))));
            animations.Add(TorsoAction($"torso_shotgun_shoot_{name}", TrooperPose.PumpShowTime, ShotgunBlast(AngleOf(aim))));
        }

        animations.Add(Animation.Of("torso_shotgun_crouch_aim", 1, false, ShotgunAiming(0, true)));
        animations.Add(TorsoAction("torso_shotgun_crouch_shoot", TrooperPose.PumpShowTime, ShotgunBlast(0, true)));
        AddLongGun(animations, "flame", Soldier.Flamethrower, kick: 1);
        AddLongGun(animations, "rocket", Soldier.RocketLauncher, kick: 3);
        animations.Add(TorsoAction("torso_slash", TrooperPose.SlashShowTime, Slashing(false)));
        animations.Add(TorsoAction("torso_throw", TrooperPose.ThrowShowTime, Throwing(false)));
        animations.Add(Animation.Of("torso_crouch_aim", 1, false, CrouchAim(false)));
        animations.Add(TorsoAction("torso_crouch_shoot", TrooperPose.ShootShowTime, CrouchAim(true), CrouchAim(false)));
        animations.Add(TorsoAction("torso_crouch_slash", TrooperPose.SlashShowTime, Slashing(true)));
        animations.Add(TorsoAction("torso_crouch_throw", TrooperPose.ThrowShowTime, Throwing(true)));
        animations.Add(Animation.Of("die", DieSpeed, false, Soldier.Fall(Soldier.Jolted(Kit))));
        assets.AddSpriteFrames(Path, animations);

        var standing = Legs(Standing.Near, Standing.Far);
        var aiming = Aiming(Aim.Forward, false);
        assets.AddPreview(
            "trooper-poses",
            Together(standing, aiming),
            Together(standing, Aiming(Aim.Up, false)),
            Together(Legs(Soldier.Jumping.Near, Soldier.Jumping.Far), Aiming(Aim.Down, false)),
            Together(Legs(Falling.Near, Falling.Far), aiming),
            Together(FoldedLegs(0), CrouchAim(false)),
            Together(FoldedLegs(0), Slashing(true)[1]),
            Together(FoldedLegs(0), Throwing(true)[0]),
            Together(standing, Slashing(false)[1]),
            Together(standing, Throwing(false)[1]));
        assets.AddPreview(
            "trooper-heavy",
            [
                .. new[] { 90, 60, 30, 0, -30, -60, -90 }.Select(angle => Together(
                    angle < 0 ? Legs(Soldier.Jumping.Near, Soldier.Jumping.Far) : standing, HeavyAiming(angle, false))),
                Together(standing, HeavyAiming(0, true)),
                Together(FoldedLegs(0), CrouchHeavyAim(false)),
            ]);
        assets.AddPreview(
            "trooper-shotgun",
            [
                Together(standing, ShotgunAiming(0)),
                Together(standing, ShotgunAiming(90)),
                Together(Legs(Soldier.Jumping.Near, Soldier.Jumping.Far), ShotgunAiming(-90)),
                Together(FoldedLegs(0), ShotgunAiming(0, true)),
                .. ShotgunBlast(0).Select(torso => Together(standing, torso)),
            ]);
        assets.AddPreview(
            "trooper-run",
            [.. run.Select((legs, frame) => Together(legs, aiming, TrooperPose.TorsoOffset(LegsPose.Run, frame)))]);
    }

    private static void AddLongGun(List<Animation> animations, string name, Func<Vector, double, Model> gun, double kick)
    {
        foreach (var aim in Enum.GetValues<Aim>())
        {
            var angle = AngleOf(aim);
            var suffix = aim.ToString().ToLowerInvariant();
            Add(HeavyHold(angle), HeavyPivot, angle, $"aim_{suffix}", $"shoot_{suffix}");
        }

        Add(CrouchHeavyHold, CrouchHeavyPivot, 0, "crouch_aim", "crouch_shoot");

        void Add(Upper hold, Vector pivot, double angle, string ready, string shot)
        {
            var back = Kick(angle) * kick;
            var still = Torso(hold, _ => gun(pivot, angle));
            var fired = Torso(hold, _ => gun(pivot + back, angle), back * 0.5);
            animations.Add(Animation.Of($"torso_{name}_{ready}", 1, false, still));
            animations.Add(TorsoAction($"torso_{name}_{shot}", TrooperPose.ShootShowTime, fired, still));
        }
    }

    /// <summary>An action of the torso, played once, its frames lasting as long as the trooper shows the action.</summary>
    private static Animation TorsoAction(string name, float showTime, params IReadOnlyList<Canvas> frames) =>
        Animation.Of(name, (double)(frames.Count / (decimal)showTime), false, frames);

    private static Canvas Legs(LegPose near, LegPose far, double hipX = 0, double hipY = Soldier.HipHeight)
    {
        var frame = Soldier.Frame(Soldier.Legs(Kit, near, far, hipX, hipY));
        frame.Outline(Palette.Ink);
        return frame;
    }

    /// <summary>
    /// The legs crouching: the near one folded under the body, its foot flat, the far knee down behind; shuffled
    /// <paramref name="shuffle"/> pixels forward as he crawls.
    /// </summary>
    private static Canvas FoldedLegs(int shuffle) =>
        Legs(new(90, 90), new(-50, 40), CrouchHipX + shuffle, CrouchHipY);

    /// <summary>The torso aiming the pistol, kicked a pixel back from its aim as it fires.</summary>
    private static Canvas Aiming(Aim aim, bool firing)
    {
        var (upper, angle) = aim switch
        {
            Aim.Forward => (AimingForward, 0),
            Aim.Up => (AimingUp, 90),
            _ => (AimingDown, -90),
        };
        return Torso(upper, grip => Soldier.Pistol(grip, angle), firing ? Kick(angle) : default);
    }

    private static Canvas CrouchAim(bool firing) =>
        Torso(CrouchAiming, grip => Soldier.Pistol(grip, 0), firing ? Kick(0) : default);

    /// <summary>
    /// The torso holding the heavy gun at the chest, <paramref name="angle"/> degrees up from forward, the near hand on
    /// its grip and the far arm along its barrel; jolted back as it fires.
    /// </summary>
    private static Canvas HeavyAiming(double angle, bool firing) => Heavy(HeavyHold(angle), HeavyPivot, angle, firing);

    private static Canvas CrouchHeavyAim(bool firing) => Heavy(CrouchHeavyHold, CrouchHeavyPivot, 0, firing);

    /// <summary>How the torso holds a gun at the chest, <paramref name="angle"/> degrees up from forward.</summary>
    private static Upper HeavyHold(double angle)
    {
        var up = Math.Max(0, angle) / 90;
        var down = Math.Max(0, -angle) / 90;
        return new(
            15 + (45 * up) + (10 * down), 75 + (60 * up) - (40 * down), (5 * down) - (5 * up), (15 * up) - (15 * down));
    }

    private static Canvas Heavy(Upper upper, Vector pivot, double angle, bool firing)
    {
        var kick = firing ? Kick(angle) * HeavyKick : default;
        return Torso(upper, _ => Soldier.HeavyMachineGun(pivot + kick, angle), kick * 0.5);
    }

    /// <summary>
    /// The torso holding the shotgun as it holds the heavy gun, <paramref name="angle"/> degrees up from forward, thrown
    /// back <paramref name="kick"/> pixels, its muzzle <paramref name="climb"/> degrees up, or its pump slid
    /// <paramref name="pump"/> blocks back, the far arm with it.
    /// </summary>
    private static Canvas ShotgunAiming(
        double angle, bool crouched = false, double kick = 0, double climb = 0, double pump = 0)
    {
        var (upper, pivot) = crouched ? (CrouchHeavyHold, CrouchHeavyPivot) : (HeavyHold(angle), HeavyPivot);
        var back = Kick(angle) * kick;
        return Torso(
            upper with { FarArm = upper.FarArm - (8 * pump) },
            _ => Soldier.Shotgun(pivot + back, angle + climb, pump),
            back * 0.5);
    }

    /// <summary>A blast of the shotgun: it leaps back, its muzzle up, comes back down, and he pumps it.</summary>
    private static Canvas[] ShotgunBlast(double angle, bool crouched = false) =>
    [
        ShotgunAiming(angle, crouched, kick: 5, climb: 16),
        ShotgunAiming(angle, crouched, kick: 2, climb: 7),
        ShotgunAiming(angle, crouched, pump: 3),
        ShotgunAiming(angle, crouched),
    ];

    private static double AngleOf(Aim aim) => aim switch { Aim.Up => 90, Aim.Down => -90, _ => 0 };

    /// <summary>A pixel back from the way the gun points.</summary>
    private static Vector Kick(double aim)
    {
        var (sin, cos) = Turn.SinCos(aim);
        return new Vector(-cos, -sin, 0);
    }

    /// <summary>
    /// A knife slash: the knife raised, the blow forward with its trail, the follow-through; the far arm hangs. The
    /// trail is a streak of light, not outlined.
    /// </summary>
    private static Canvas[] Slashing(bool crouched)
    {
        var (lean, far) = crouched ? (CrouchLean, 60.0) : (0, -10.0);
        return
        [
            Torso(new(160, far, lean, 0, crouched), grip => Soldier.Knife(grip, 120)),
            Torso(new(90, far, lean, 0, crouched), grip => Soldier.Knife(grip, 0), effect: (frame, shoulder) => Soldier.Trail(frame, shoulder, 11)),
            Torso(new(35, far, lean, 0, crouched), grip => Soldier.Knife(grip, -50)),
        ];
    }

    /// <summary>A grenade throw: the arm drawn back over the shoulder, then swung forward, and down.</summary>
    private static Canvas[] Throwing(bool crouched)
    {
        var (lean, far) = crouched ? (CrouchLean, 60.0) : (0, -10.0);
        return
        [
            Torso(new(200, far, lean, 0, crouched)),
            Torso(new(130, far, lean, 0, crouched)),
            Torso(new(70, far, lean, 0, crouched)),
        ];
    }

    /// <summary>
    /// The torso: the far arm, the chest under the head, the near arm, and what its fist holds, the arms
    /// <paramref name="kick"/> from the shoulders, outlined but along the waist, where it meets the legs.
    /// </summary>
    private static Canvas Torso(
        Upper upper, Func<Vector, Model>? held = null, Vector kick = default, Action<Canvas, Vector>? effect = null)
    {
        var (hipX, hipY) = upper.Crouched ? (CrouchHipX, CrouchHipY) : (0, Soldier.HipHeight);
        var chest = Soldier.Chest(upper.Lean, hipX, hipY);
        var near = Soldier.Shoulder(chest, true) + kick;
        var grip = Soldier.Hand(near, upper.NearArm);
        var model = new Model()
            .Add(Place.Origin, Soldier.Arm(Kit, Soldier.Shoulder(chest, false) + kick, upper.FarArm, -1))
            .Add(Place.Origin, Soldier.Body(Kit, chest, upper.Tilt))
            .Add(Place.Origin, Soldier.Arm(Kit, near, upper.NearArm));
        if (held is not null)
        {
            model.Add(Place.Origin, held(grip));
        }

        var frame = Soldier.Frame(model);
        var (waistX, waistY) = Soldier.OnScreen(new Vector(hipX, hipY, 2));
        frame.Outline(Palette.Ink, (x, y) => y >= Math.Floor(waistY) && x >= waistX - 6 && x <= waistX + 2);
        effect?.Invoke(frame, near);
        return frame;
    }

    /// <summary>The legs and the torso on one frame, the torso <paramref name="bob"/> rows down, as the game shows them.</summary>
    private static Canvas Together(Canvas legs, Canvas torso, int bob = 0)
    {
        var frame = Soldier.Frame();
        frame.Draw(legs);
        frame.Draw(torso, 0, bob);
        return frame;
    }

    /// <summary>
    /// How the torso holds itself: the near and the far arm swung so many degrees forward from hanging, the chest
    /// leaning forward, the head tipped back; crouching or standing.
    /// </summary>
    private readonly record struct Upper(
        double NearArm, double FarArm, double Lean = 0, double Tilt = 0, bool Crouched = false);
}
