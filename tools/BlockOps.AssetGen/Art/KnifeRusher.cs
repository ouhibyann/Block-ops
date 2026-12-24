using BlockOps.AssetGen.Godot;
using BlockOps.AssetGen.Imaging;
using BlockOps.AssetGen.Output;
using static BlockOps.AssetGen.Art.FootSoldierMoves;

namespace BlockOps.AssetGen.Art;

/// <summary>
/// The Knife-rusher: bare arms, a dark vest, a red headband whose tails stream behind him, and a machete. He runs bent
/// low with the blade behind him, raises it over his head, where it glints, then brings it down in a wide slash.
/// </summary>
internal static class KnifeRusher
{
    /// <summary>The SpriteFrames resource, without its extension.</summary>
    public const string Path = "art/enemies/knife_rusher";

    /// <summary>Speed of his run, in frames a second: he is the fastest of them.</summary>
    private const double SprintSpeed = 18;

    /// <summary>How far he bends forward as he sprints, in degrees.</summary>
    private const double SprintLean = 32;

    private const double SlashSpeed = 20;

    private static readonly Kit Kit = Soldier.KnifeRusher;

    /// <summary>The machete held low, ready.</summary>
    private static readonly Hold Low = new(35, 20, -10);

    /// <summary>The machete trailing behind him on the run.</summary>
    private static readonly Hold Trailing = new(-50, 160, 50);

    /// <summary>The machete over his head, the other hand out.</summary>
    private static readonly Hold Raised = new(150, 95, 60);

    private static readonly Hold Struck = new(85, 0, -30);

    private static readonly Hold Followed = new(30, -45, -40);

    private static readonly (LegPose Near, LegPose Far) Wide = (new(30, 20), new(-25, 10));

    private static readonly (LegPose Near, LegPose Far) Lunging = (new(55, 45), new(-45, 10));

    public static void AddTo(AssetSet assets)
    {
        var ready = Body(Standing, Low, 10);
        assets.AddSpriteFrames(
            Path,
            [
                Animation.Of("idle", IdleSpeed, true, ready, Body(Standing, Low, -10, 1)),
                Animation.Of(
                    "walk", WalkSpeed, true, Walk.Select((legs, frame) => Body(legs, Low, Flutter(frame), WalkBob[frame]))),
                Animation.Of(
                    "run",
                    SprintSpeed,
                    true,
                    Soldier.Run.Select((legs, frame) => Body(
                        legs, Trailing with { Arm = Trailing.Arm + Flutter(frame) }, Flutter(frame), RunBob[frame], SprintLean))),
                Animation.Of("hop", 1, false, Body(Soldier.Jumping, Raised, 40, lean: SprintLean / 2)),
                Animation.Of("alert", AlertSpeed, false, Body(Standing, Raised with { Arm = 130 }, 35, -1), ready),
                Animation.Of(
                    "aim",
                    ActionSpeed,
                    false,
                    Body(Wide, Raised, 0, 1, -8),
                    Body(Wide, Raised, 10, 1, -8, glints: true),
                    Body(Wide, Raised, 0, 1, -8)),
                new Animation(
                    "fire",
                    SlashSpeed,
                    false,
                    [
                        new Frame(Body(Lunging, Struck, 30, 3, 25, slashes: true), 2),
                        new Frame(Body(Lunging, Followed, 10, 3, 30), 4),
                        new Frame(Body(Wide, Low, -20, 1, 10), 3),
                        new Frame(ready),
                    ]),
                Animation.Of("die", DieSpeed, false, Soldier.Fall(Soldier.Jolted(Kit), Dropped)),
            ]);
    }

    /// <summary>How far the tails of his headband lift at a frame of his stride, in degrees: they whip up and down.</summary>
    private static double Flutter(int frame) => frame % 2 == 0 ? 15 : -10;

    /// <summary>
    /// The whole body, outlined at once: the headband's tails <paramref name="flutter"/> degrees up, the upper body
    /// <paramref name="bob"/> rows down and bent <paramref name="lean"/> degrees forward, holding itself as
    /// <paramref name="hold"/> says over <paramref name="legs"/>. The machete <paramref name="glints"/> at its tip, or
    /// leaves the streak of the slash if he <paramref name="slashes"/>.
    /// </summary>
    private static Canvas Body(
        (LegPose Near, LegPose Far) legs,
        Hold hold,
        double flutter,
        int bob = 0,
        double lean = 0,
        bool glints = false,
        bool slashes = false)
    {
        var chest = Soldier.Chest(lean, hipY: Soldier.HipHeight - bob);
        var near = Soldier.Shoulder(chest, true);
        var grip = Soldier.Hand(near, hold.Arm);
        var frame = Soldier.Frame(new Model()
            .Add(Place.Origin, Soldier.Tails(Kit, chest, flutter))
            .Add(Place.Origin, Soldier.Arm(Kit, Soldier.Shoulder(chest, false), hold.FarArm, -1))
            .Add(Place.Origin, Soldier.Body(Kit, chest))
            .Add(Place.Origin, Soldier.Legs(Kit, legs.Near, legs.Far, hipY: Soldier.HipHeight - Math.Max(0, bob - 1)))
            .Add(Place.Origin, Soldier.Machete(grip, hold.Aim))
            .Add(Place.Origin, Soldier.Arm(Kit, near, hold.Arm)));
        frame.Outline(Palette.Ink);
        if (slashes)
        {
            Soldier.Trail(frame, near, 14, 3);
        }

        if (glints)
        {
            Glint(frame, grip, hold.Aim);
        }

        return frame;
    }

    /// <summary>A star of light on the blade held at <paramref name="grip"/>: the slash is coming.</summary>
    private static void Glint(Canvas frame, Vector grip, double aim)
    {
        var (left, top) = Soldier.OnScreen(new Place(Turn.Swing(aim), grip).Apply(new Vector(8, 0, 0)));
        var (x, y) = ((int)Math.Floor(left), (int)Math.Floor(top));
        for (var ray = -3; ray <= 3; ray++)
        {
            frame[x + ray, y] = Palette.White;
            frame[x, y + ray] = Palette.White;
        }
    }

    /// <summary>The machete falling from his hand as he falls, to lie at his feet, bouncing with him.</summary>
    private static Model Dropped(int index) => index switch
    {
        0 => Soldier.Machete(new Vector(8, 16, 2.5), 40),
        1 => Soldier.Machete(new Vector(9, 9, 2.5), -20),
        2 => Soldier.Machete(new Vector(8, 3, 2.5), -20),
        4 => Soldier.Machete(new Vector(7, 2.5, 2.5), 0),
        _ => Soldier.Machete(new Vector(7, 1.5, 2.5), 0),
    };

    /// <summary>How he holds himself: the near arm swung forward, the machete in it pointing up, the far arm swung, in degrees.</summary>
    private readonly record struct Hold(double Arm, double Aim, double FarArm);
}
