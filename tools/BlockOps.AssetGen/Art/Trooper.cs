using BlockOps.AssetGen.Godot;
using BlockOps.AssetGen.Imaging;
using BlockOps.AssetGen.Output;
using BlockOps.Core.Animation;
using BlockOps.Core.Weapons;

namespace BlockOps.AssetGen.Art;

/// <summary>
/// The trooper, the player's soldier. His legs and his torso are two sprites on frames of one size and origin, so that
/// he runs, jumps and crouches with the one while he aims, shoots, slashes and throws with the other. The torso, drawn
/// over the legs, ends at the belt; while he runs, it rides a pixel up and down above them, by
/// <see cref="TrooperPose.RunBob"/>. His actions last as long as <see cref="TrooperPose"/> shows them.
/// </summary>
internal static class Trooper
{
    /// <summary>The SpriteFrames resource, without its extension.</summary>
    public const string Path = "art/trooper/trooper";

    // Speeds, in frames a second.
    private const double RunSpeed = 12;
    private const double CrawlSpeed = 8;
    private const double DieSpeed = 12;

    // Rows of the points that the player's scene fires the pistol aimed forward from, and throws the grenades from,
    // standing and crouching: the barrel and the fist are drawn on them, the fist a row up from each point.
    private const int MuzzleY = -16;
    private const int CrouchingMuzzleY = -6;
    private const int HandY = -24;
    private const int CrouchingHandY = -10;

    private static readonly Uniform Colours = Figure.Trooper;

    public static void AddTo(AssetSet assets)
    {
        var run = Enumerable.Range(0, Figure.StrideFrames).Select(frame => Legs(Figure.Striding(frame))).ToList();
        var animations = new List<Animation>
        {
            Animation.Of("legs_idle", 1, false, Legs(Figure.Standing)),
            Animation.Of("legs_run", RunSpeed, true, run),
            Animation.Of("legs_jump", 1, false, Legs(Figure.Jumping)),
            Animation.Of("legs_fall", 1, false, Legs(Figure.Falling)),
            Animation.Of("legs_crouch", 1, false, FoldedLegs(0)),
            Animation.Of("legs_crawl", CrawlSpeed, true, FoldedLegs(1), FoldedLegs(0), FoldedLegs(-1), FoldedLegs(0)),
        };

        foreach (var aim in Enum.GetValues<Aim>())
        {
            var name = aim.ToString().ToLowerInvariant();
            animations.Add(Animation.Of($"torso_aim_{name}", 1, false, Torso(Aiming(aim, 0, 0))));
            animations.Add(TorsoAction(
                $"torso_shoot_{name}", TrooperPose.ShootShowTime, Torso(Aiming(aim, 0, 1)), Torso(Aiming(aim, 0, 0))));
        }

        // Crouched, the pistol drops from the chest to the chin.
        const int crouchedAim = CrouchingMuzzleY - MuzzleY;
        animations.Add(TorsoAction("torso_slash", TrooperPose.SlashShowTime, [.. Slashing(0).Select(Torso)]));
        animations.Add(TorsoAction("torso_throw", TrooperPose.ThrowShowTime, [.. Throwing(0, HandY).Select(Torso)]));
        animations.Add(Animation.Of("torso_crouch_aim", 1, false, Hunched(Aiming(Aim.Forward, crouchedAim, 0))));
        animations.Add(TorsoAction(
            "torso_crouch_shoot",
            TrooperPose.ShootShowTime,
            Hunched(Aiming(Aim.Forward, crouchedAim, 1)),
            Hunched(Aiming(Aim.Forward, crouchedAim, 0))));
        animations.Add(TorsoAction(
            "torso_crouch_slash", TrooperPose.SlashShowTime, [.. Slashing(Figure.CrouchDrop).Select(Hunched)]));
        animations.Add(TorsoAction(
            "torso_crouch_throw",
            TrooperPose.ThrowShowTime,
            [.. Throwing(Figure.CrouchDrop, CrouchingHandY).Select(Hunched)]));
        animations.Add(Animation.Of("die", DieSpeed, false, Figure.Fall(Figure.Jolted(Colours))));
        assets.AddSpriteFrames(Path, animations);

        var aiming = Torso(Aiming(Aim.Forward, 0, 0));
        assets.AddPreview(
            "trooper-poses",
            Together(Legs(Figure.Standing), aiming),
            Together(Legs(Figure.Standing), Torso(Aiming(Aim.Up, 0, 0))),
            Together(Legs(Figure.Jumping), Torso(Aiming(Aim.Down, 0, 0))),
            Together(Legs(Figure.Falling), aiming),
            Together(FoldedLegs(0), Hunched(Aiming(Aim.Forward, crouchedAim, 0))),
            Together(FoldedLegs(0), Hunched(Slashing(Figure.CrouchDrop)[1])),
            Together(FoldedLegs(0), Hunched(Throwing(Figure.CrouchDrop, CrouchingHandY)[0])));
        assets.AddPreview(
            "trooper-run",
            [.. run.Select((legs, frame) => Together(legs, aiming, TrooperPose.TorsoOffset(LegsPose.Run, frame)))]);
    }

    /// <summary>An action of the torso, played once, its frames lasting as long as the trooper shows the action.</summary>
    private static Animation TorsoAction(string name, float showTime, params IReadOnlyList<Canvas> frames) =>
        Animation.Of(name, (double)(frames.Count / (decimal)showTime), false, frames);

    private static Canvas Legs((Leg Near, Leg Far) legs)
    {
        var frame = Figure.Frame();
        Figure.Legs(frame, Colours, legs);
        frame.Outline(Palette.Ink);
        return frame;
    }

    private static Canvas FoldedLegs(int shuffle)
    {
        var frame = Figure.Frame();
        Figure.FoldedLegs(frame, Colours, shuffle);
        frame.Outline(Palette.Ink);
        return frame;
    }

    /// <summary>The torso standing: the chest and the head, outlined above the waist, then the near arm over them.</summary>
    private static Canvas Torso(Arms arms)
    {
        var frame = Figure.Frame();
        arms.Far(frame);
        Figure.Chest(frame, Colours, 0, Figure.ChestTop, Figure.Belt);
        Figure.Head(frame, Colours, 0, Figure.Chin);
        Figure.OutlineAboveWaist(frame, Figure.Belt + 2, -6, 5);
        Figure.Layer(frame, arms.Near);
        arms.Effect?.Invoke(frame);
        return frame;
    }

    /// <summary>The torso crouching: the back hunched behind the head, which sits low between the shoulders.</summary>
    private static Canvas Hunched(Arms arms)
    {
        var frame = Figure.Frame();
        arms.Far(frame);
        frame.Brick(-8, -8, 11, 6, Colours.Shirt);
        frame.Fill(-8, -2, 11, 1, Palette.BrownDark);
        Figure.Head(frame, Colours, 1, Figure.CrouchingChin);
        Figure.OutlineAboveWaist(frame, -1, -8, 2);
        Figure.Layer(frame, arms.Near);
        arms.Effect?.Invoke(frame);
        return frame;
    }

    /// <summary>
    /// The arms holding the pistol out with both hands, <paramref name="drop"/> rows down, the gun pulled
    /// <paramref name="recoil"/> pixels back as it fires. Aimed forward, standing, the barrel is on the shot's row.
    /// </summary>
    private static Arms Aiming(Aim aim, int drop, int recoil)
    {
        var shirt = Colours.Shirt;
        return aim switch
        {
            Aim.Forward => new Arms(
                frame => Figure.Arm(frame, shirt, true, -2, MuzzleY + drop, 5 - recoil, MuzzleY + 1 + drop),
                frame =>
                {
                    Figure.Arm(frame, shirt, false, 0, MuzzleY - 1 + drop, 6 - recoil, MuzzleY - 1 + drop);
                    Figure.Pistol(frame, 6 - recoil, MuzzleY - 1 + drop, aim);
                }),
            Aim.Up => new Arms(
                frame => Figure.Arm(frame, shirt, true, -1, -17, 4, -23 + recoil),
                frame =>
                {
                    Figure.Arm(frame, shirt, false, 1, -18, 6, -24 + recoil);
                    Figure.Pistol(frame, 6, -24 + recoil, aim);
                }),
            _ => new Arms(
                frame => Figure.Arm(frame, shirt, true, -1, -16, 4, -12 - recoil),
                frame =>
                {
                    Figure.Arm(frame, shirt, false, 1, -17, 6, -11 - recoil);
                    Figure.Pistol(frame, 6, -11 - recoil, aim);
                }),
        };
    }

    /// <summary>The far arm, hanging behind the body while the near one does something else.</summary>
    private static void Hanging(Canvas frame, int drop) =>
        Figure.Arm(frame, Colours.Shirt, true, -4, -18 + drop, -6, -13 + drop);

    /// <summary>
    /// A knife slash: the knife raised, the blow forward with its trail, the follow-through. The thin blade is an
    /// effect, not outlined.
    /// </summary>
    private static Arms[] Slashing(int drop) =>
    [
        new(
            frame => Hanging(frame, drop),
            frame => Figure.Arm(frame, Colours.Shirt, false, 1, -18 + drop, 4, -25 + drop),
            frame => Figure.Knife(frame, 4, -25 + drop, 0, -1)),
        new(
            frame => Hanging(frame, drop),
            frame => Figure.Arm(frame, Colours.Shirt, false, 1, -18 + drop, 7, -18 + drop),
            frame =>
            {
                Figure.Swoosh(frame, 1, -18 + drop, 12, -80, 10);
                Figure.Knife(frame, 7, -18 + drop, 1, 0);
            }),
        new(
            frame => Hanging(frame, drop),
            frame => Figure.Arm(frame, Colours.Shirt, false, 1, -17 + drop, 6, -13 + drop),
            frame => Figure.Knife(frame, 6, -13 + drop, 1, 1, 3)),
    ];

    /// <summary>
    /// A grenade throw: the arm up, the fist on the row up from <paramref name="handY"/>, where the grenade leaves the
    /// hand; then swinging forward and down, <paramref name="drop"/> rows down.
    /// </summary>
    private static Arms[] Throwing(int drop, int handY) =>
    [
        new(frame => Hanging(frame, drop), frame => Figure.Arm(frame, Colours.Shirt, false, 0, -18 + drop, 3, handY - 1)),
        new(frame => Hanging(frame, drop), frame => Figure.Arm(frame, Colours.Shirt, false, 1, -18 + drop, 7, -21 + drop)),
        new(frame => Hanging(frame, drop), frame => Figure.Arm(frame, Colours.Shirt, false, 1, -17 + drop, 7, -15 + drop)),
    ];

    /// <summary>The legs and the torso on one frame, the torso <paramref name="bob"/> rows down, as the game shows them.</summary>
    private static Canvas Together(Canvas legs, Canvas torso, int bob = 0)
    {
        var frame = Figure.Frame();
        frame.Draw(legs);
        frame.Draw(torso, 0, bob);
        return frame;
    }
}
