using BlockOps.AssetGen.Godot;
using BlockOps.AssetGen.Imaging;
using BlockOps.AssetGen.Output;
using static BlockOps.AssetGen.Art.FootSoldierMoves;

namespace BlockOps.AssetGen.Art;

/// <summary>
/// The Bazooka trooper: a grey uniform, a red helmet, and a tube as long as he is tall on his shoulder. He kneels to aim,
/// the warhead of his rocket blinking, fires, which rocks him back, and stands up again with the next rocket loaded.
/// </summary>
internal static class BazookaTrooper
{
    /// <summary>The SpriteFrames resource, without its extension.</summary>
    public const string Path = "art/enemies/bazooka_trooper";

    /// <summary>How low he kneels: the height of his hips.</summary>
    private const double KneelHeight = 7;

    private static readonly Kit Kit = Soldier.BazookaTrooper;

    private static readonly Paint Warhead = Paints.Solid(Palette.RedRamp);

    private static readonly Paint Lit = Paints.Solid(Palette.FireRamp, Ramp.ShineTone);

    private static readonly (LegPose Near, LegPose Far) Kneeling = (new(75, 75), new(-15, 75));

    private static readonly (LegPose Near, LegPose Far) HalfWay = (new(45, 45), new(-10, 40));

    public static void AddTo(AssetSet assets)
    {
        var standing = Body(Standing, 12, Warhead);
        var kneeling = Kneel(Warhead);
        var blinking = Kneel(Lit);
        assets.AddSpriteFrames(
            Path,
            [
                Animation.Of("idle", IdleSpeed, true, standing, Body(Standing, 12, Warhead, 1)),
                Animation.Of(
                    "walk", WalkSpeed, true, Walk.Select((legs, frame) => Body(legs, 12, Warhead, WalkBob[frame]))),
                Animation.Of(
                    "run",
                    ActionSpeed,
                    true,
                    Soldier.Run.Select((legs, frame) => Body(legs, 8, Warhead, RunBob[frame], RunLean / 2))),
                Animation.Of("hop", 1, false, Body(Soldier.Jumping, 15, Warhead)),
                Animation.Of("alert", AlertSpeed, false, Body(Standing, 25, Warhead, -1, -8), standing),
                Animation.Of(
                    "aim",
                    ActionSpeed,
                    false,
                    Body(HalfWay, 5, Warhead, hipY: 8.5),
                    kneeling,
                    blinking,
                    kneeling,
                    blinking,
                    kneeling,
                    blinking),
                new Animation(
                    "fire",
                    ActionSpeed,
                    false,
                    [
                        new Frame(Kneel(null, 2)),
                        new Frame(Kneel(null, 1)),
                        new Frame(Kneel(null), 2),
                        new Frame(Body(HalfWay, 5, null, hipY: 8.5)),
                        new Frame(standing),
                    ]),
                Animation.Of("die", DieSpeed, false, Soldier.Fall(Soldier.Jolted(Kit), Dropped)),
            ]);
    }

    /// <summary>
    /// He kneels, the tube level, loaded with a <paramref name="warhead"/> or not, rocked <paramref name="kick"/> pixels
    /// back.
    /// </summary>
    private static Canvas Kneel(Paint? warhead, int kick = 0) =>
        Body(Kneeling, 0, warhead, lean: -kick * 3, hipY: KneelHeight, kick: kick);

    /// <summary>
    /// The whole body, outlined at once, on <paramref name="legs"/>: the tube on the shoulder pointing
    /// <paramref name="aim"/> degrees up, loaded with a <paramref name="warhead"/> or not, <paramref name="kick"/> pixels
    /// back, both hands on it, the upper body <paramref name="bob"/> rows down on hips at <paramref name="hipY"/> and
    /// bent <paramref name="lean"/> degrees forward.
    /// </summary>
    private static Canvas Body(
        (LegPose Near, LegPose Far) legs,
        double aim,
        Paint? warhead,
        int bob = 0,
        double lean = 0,
        double hipY = Soldier.HipHeight,
        int kick = 0)
    {
        var chest = Soldier.Chest(lean, hipY: hipY - bob);
        var near = Soldier.Shoulder(chest, true);
        var frame = Soldier.Frame(new Model()
            .Add(Place.Origin, Soldier.Arm(Kit, Soldier.Shoulder(chest, false), 100 + aim, -1))
            .Add(Place.Origin, Soldier.Body(Kit, chest))
            .Add(Place.Origin, Soldier.Legs(Kit, legs.Near, legs.Far, hipY: hipY))
            .Add(Place.Origin, Soldier.Bazooka(near + new Vector(1 - kick, 2.5, -0.5), aim, warhead))
            .Add(Place.Origin, Soldier.Arm(Kit, near + new Vector(0, 0, 1), 70 + aim)));
        frame.Outline(Palette.Ink);
        return frame;
    }

    /// <summary>The bazooka falling from his shoulder as he falls, to lie at his feet, bouncing with him.</summary>
    private static Model Dropped(int index) => index switch
    {
        0 => Soldier.Bazooka(new Vector(5, 17, 2.5), 25, Warhead),
        1 => Soldier.Bazooka(new Vector(5, 10, 2.5), 10, Warhead),
        2 => Soldier.Bazooka(new Vector(4, 4, 2.5), 5, Warhead),
        4 => Soldier.Bazooka(new Vector(4, 3, 2.5), 0, Warhead),
        _ => Soldier.Bazooka(new Vector(4, 2, 2.5), 0, Warhead),
    };
}
