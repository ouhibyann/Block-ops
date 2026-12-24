using BlockOps.AssetGen.Godot;
using BlockOps.AssetGen.Imaging;
using BlockOps.AssetGen.Output;

namespace BlockOps.AssetGen.Art;

/// <summary>
/// The Rifleman, the basic enemy foot soldier: built as <see cref="Soldier"/> builds them, in a red helmet, goggles and
/// a tan uniform, with a rifle. One sprite shows his whole body. On patrol, he walks or stands breathing, his rifle held
/// low; once he spots the player, he flinches, then raises his rifle to aim, fires it, the rifle kicking back, and
/// lowers it. On the assault, he runs bent forward, his rifle across his chest, and hops with his knees up. Killed, he
/// tips over and drops his rifle.
/// </summary>
internal static class Rifleman
{
    /// <summary>The SpriteFrames resource, without its extension.</summary>
    public const string Path = "art/enemies/rifleman";

    // Speeds, in frames a second. The walk matches his patrol speed: a foot on the ground keeps still.
    private const double IdleSpeed = 2;
    private const double WalkSpeed = 7;
    private const double RunSpeed = 12;
    private const double AlertSpeed = 8;
    private const double AimSpeed = 10;
    private const double FireSpeed = 10;
    private const double DieSpeed = 12;

    /// <summary>How far he bends forward on the run, in degrees.</summary>
    private const double RunLean = 20;

    private static readonly Kit Kit = Soldier.Rifleman;

    /// <summary>Rows the upper body rides up by at each frame of <c>walk</c>: up as a foot passes under it.</summary>
    private static readonly int[] WalkBob = [0, -1, 0, 0, -1, 0];

    /// <summary>Rows the upper body rides up by at each frame of <c>run</c>: up as he pushes off.</summary>
    private static readonly int[] RunBob = [0, 0, -1, 0, 0, -1];

    /// <summary>
    /// One leg through a step: the foot sets down in front, carries the body back, lifts behind and swings through. The
    /// far leg walks half a step apart.
    /// </summary>
    private static readonly LegPose[] Step = [new(20, 5), new(5, 5), new(-12, 5), new(-20, 30), new(0, 45), new(15, 20)];

    private static readonly (LegPose Near, LegPose Far) Standing = (new(5), new(-5));

    /// <summary>The rifle held low across the body, pointing at the ground ahead.</summary>
    private static readonly Hold Lowered = new(40, -35);

    /// <summary>The rifle on its way up, or down.</summary>
    private static readonly Hold HalfRaised = new(65, -15);

    /// <summary>The rifle raised to the shoulder, level.</summary>
    private static readonly Hold Raised = new(90, 0);

    /// <summary>The rifle carried across the chest on the run, at each frame: it pumps with his arms.</summary>
    private static readonly Hold[] Carried =
        [new(50, 25), new(60, 20), new(70, 15), new(75, 10), new(65, 15), new(55, 20)];

    /// <summary>The rifle held high, over what he hops over.</summary>
    private static readonly Hold High = new(105, 25);

    /// <summary>The rifle snapped up across the chest, as he flinches.</summary>
    private static readonly Hold Startled = new(115, 35);

    public static void AddTo(AssetSet assets)
    {
        var lowered = Body(Standing, Lowered);
        var halfRaised = Body(Standing, HalfRaised);
        var raised = Body(Standing, Raised);
        var walk = Enumerable.Range(0, Step.Length)
            .Select(frame => Body((Step[frame], Step[(frame + (Step.Length / 2)) % Step.Length]), Lowered, WalkBob[frame]));
        assets.AddSpriteFrames(
            Path,
            [
                Animation.Of("idle", IdleSpeed, true, lowered, Body(Standing, Lowered, 1)),
                Animation.Of("walk", WalkSpeed, true, walk),
                Animation.Of(
                    "run",
                    RunSpeed,
                    true,
                    Soldier.Run.Select((legs, frame) => Body(legs, Carried[frame], RunBob[frame], lean: RunLean))),
                Animation.Of("hop", 1, false, Body(Soldier.Jumping, High, lean: RunLean / 2)),
                Animation.Of("alert", AlertSpeed, false, Body(Standing, Startled, -1), lowered),
                Animation.Of("aim", AimSpeed, false, halfRaised, raised),
                new Animation(
                    "fire",
                    FireSpeed,
                    false,
                    [
                        new Frame(Body(Standing, Raised, kick: true)),
                        new Frame(raised, 2),
                        new Frame(halfRaised),
                        new Frame(lowered),
                    ]),
                Animation.Of("die", DieSpeed, false, Soldier.Fall(Soldier.Jolted(Kit), DroppedRifle)),
            ]);
    }

    /// <summary>
    /// The whole body, outlined at once: the far arm, the chest under the head <paramref name="bob"/> rows down with the
    /// arms, the legs, the near arm holding the rifle as <paramref name="hold"/> holds it, kicked a pixel back as it
    /// fires, all bent <paramref name="lean"/> degrees forward but the legs. Shot from the shoulder, the rifle's muzzle
    /// is where the scene's marker fires the shots from.
    /// </summary>
    private static Canvas Body(
        (LegPose Near, LegPose Far) legs, Hold hold, int bob = 0, bool kick = false, double lean = 0)
    {
        var chest = Soldier.Chest(lean, hipY: Soldier.HipHeight - bob);
        var back = kick ? new Vector(-1, 0, 0) : default;
        var near = Soldier.Shoulder(chest, true) + back;
        var grip = Soldier.Hand(near, hold.Arm);
        var model = new Model()
            .Add(Place.Origin, Soldier.Arm(Kit, Soldier.Shoulder(chest, false) + back, 20 + (2 * lean), -1))
            .Add(Place.Origin, Soldier.Body(Kit, chest))
            .Add(Place.Origin, Soldier.Legs(Kit, legs.Near, legs.Far))
            .Add(Place.Origin, Soldier.Arm(Kit, near, hold.Arm))
            .Add(Place.Origin, Soldier.Rifle(grip, hold.Aim));
        var frame = Soldier.Frame(model);
        frame.Outline(Palette.Ink);
        return frame;
    }

    /// <summary>The rifle falling from his hands as he falls, to lie at his feet, bouncing with him.</summary>
    private static Model DroppedRifle(int index) => index switch
    {
        0 => Soldier.Rifle(new Vector(7, 13, 2.5), -15),
        1 => Soldier.Rifle(new Vector(8, 7, 2.5), -35),
        2 => Soldier.Rifle(new Vector(8, 2.5, 2.5), -10),
        4 => Soldier.Rifle(new Vector(8, 2.5, 2.5), 0),
        _ => Soldier.Rifle(new Vector(8, 1.5, 2.5), 0),
    };

    /// <summary>How the near arm holds the rifle: swung so many degrees forward, the rifle pointing so many up.</summary>
    private readonly record struct Hold(double Arm, double Aim);
}
