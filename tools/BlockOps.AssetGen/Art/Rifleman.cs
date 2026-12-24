using BlockOps.AssetGen.Godot;
using BlockOps.AssetGen.Imaging;
using BlockOps.AssetGen.Output;
using static BlockOps.AssetGen.Art.FootSoldierMoves;

namespace BlockOps.AssetGen.Art;

/// <summary>
/// The Rifleman, the basic enemy foot soldier: built as <see cref="Soldier"/> builds them, in a red helmet, goggles and
/// a tan uniform, with a rifle. One sprite shows his whole body. On patrol, he walks or stands breathing, his rifle held
/// low; once he spots the player, he flinches, then raises his rifle to aim, fires it, the rifle kicking back, and
/// lowers it. On the assault, he runs bent forward, his rifle across his chest, and hops with his knees up. Killed, he
/// tips over and drops his rifle. The Paratrooper is a Rifleman in a brown jacket, who also hangs under his parachute.
/// </summary>
internal static class Rifleman
{
    /// <summary>The SpriteFrames resource, without its extension.</summary>
    public const string Path = "art/enemies/rifleman";

    /// <summary>The Paratrooper's SpriteFrames resource, without its extension.</summary>
    public const string ParatrooperPath = "art/enemies/paratrooper";

    /// <summary>Speed of his legs dangling, in frames a second.</summary>
    private const double HangSpeed = 3;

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
        assets.AddSpriteFrames(Path, Animations(Soldier.Rifleman));
        assets.AddSpriteFrames(
            ParatrooperPath,
            [
                Animation.Of(
                    "hang", HangSpeed, true, Hanging(new(15, 15), new(-5, 30)), Hanging(new(5, 30), new(5, 15))),
                .. Animations(Soldier.Paratrooper),
            ]);
    }

    private static IReadOnlyList<Animation> Animations(Kit kit)
    {
        var lowered = Body(kit, Standing, Lowered);
        var halfRaised = Body(kit, Standing, HalfRaised);
        var raised = Body(kit, Standing, Raised);
        return
        [
            Animation.Of("idle", IdleSpeed, true, lowered, Body(kit, Standing, Lowered, 1)),
            Animation.Of(
                "walk", WalkSpeed, true, Walk.Select((legs, frame) => Body(kit, legs, Lowered, WalkBob[frame]))),
            Animation.Of(
                "run",
                RunSpeed,
                true,
                Soldier.Run.Select((legs, frame) => Body(kit, legs, Carried[frame], RunBob[frame], lean: RunLean))),
            Animation.Of("hop", 1, false, Body(kit, Soldier.Jumping, High, lean: RunLean / 2)),
            Animation.Of("alert", AlertSpeed, false, Body(kit, Standing, Startled, -1), lowered),
            Animation.Of("aim", ActionSpeed, false, halfRaised, raised),
            new Animation(
                "fire",
                ActionSpeed,
                false,
                [
                    new Frame(Body(kit, Standing, Raised, kick: true)),
                    new Frame(raised, 2),
                    new Frame(halfRaised),
                    new Frame(lowered),
                ]),
            Animation.Of("die", DieSpeed, false, Soldier.Fall(Soldier.Jolted(kit), DroppedRifle)),
        ];
    }

    /// <summary>
    /// The body hanging under a parachute, outlined: both arms up at its lines, the rifle slung across the chest, the
    /// legs dangling.
    /// </summary>
    private static Canvas Hanging(LegPose near, LegPose far)
    {
        var kit = Soldier.Paratrooper;
        var chest = Soldier.Chest();
        var frame = Soldier.Frame(new Model()
            .Add(Place.Origin, Soldier.Arm(kit, Soldier.Shoulder(chest, false), 160, -1))
            .Add(Place.Origin, Soldier.Body(kit, chest))
            .Add(Place.Origin, Soldier.Legs(kit, near, far))
            .Add(Place.Origin, Soldier.Rifle(new Vector(1, 12, 2.5), -50))
            .Add(Place.Origin, Soldier.Arm(kit, Soldier.Shoulder(chest, true), 195)));
        frame.Outline(Palette.Ink);
        return frame;
    }

    /// <summary>
    /// The whole body, outlined at once: the far arm, the chest under the head <paramref name="bob"/> rows down with the
    /// arms, the legs, the near arm holding the rifle as <paramref name="hold"/> holds it, kicked a pixel back as it
    /// fires, all bent <paramref name="lean"/> degrees forward but the legs. Shot from the shoulder, the rifle's muzzle
    /// is where the scene's marker fires the shots from.
    /// </summary>
    private static Canvas Body(
        Kit kit, (LegPose Near, LegPose Far) legs, Hold hold, int bob = 0, bool kick = false, double lean = 0)
    {
        var chest = Soldier.Chest(lean, hipY: Soldier.HipHeight - bob);
        var back = kick ? new Vector(-1, 0, 0) : default;
        var near = Soldier.Shoulder(chest, true) + back;
        var grip = Soldier.Hand(near, hold.Arm);
        var model = new Model()
            .Add(Place.Origin, Soldier.Arm(kit, Soldier.Shoulder(chest, false) + back, 20 + (2 * lean), -1))
            .Add(Place.Origin, Soldier.Body(kit, chest))
            .Add(Place.Origin, Soldier.Legs(kit, legs.Near, legs.Far))
            .Add(Place.Origin, Soldier.Arm(kit, near, hold.Arm))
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
