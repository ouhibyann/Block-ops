using BlockOps.AssetGen.Godot;
using BlockOps.AssetGen.Imaging;
using BlockOps.AssetGen.Output;

namespace BlockOps.AssetGen.Art;

/// <summary>
/// The Rifleman, the basic enemy foot soldier: the trooper's build, in a red helmet, goggles and a tan uniform, with a
/// rifle. One sprite shows his whole body. On patrol, he walks or stands breathing, his rifle held low; once he spots
/// the player, he flinches, then raises his rifle to aim, fires it, the rifle kicking back, and lowers it. Killed, he
/// tips over and drops his rifle.
/// </summary>
internal static class Rifleman
{
    /// <summary>The SpriteFrames resource, without its extension.</summary>
    public const string Path = "art/enemies/rifleman";

    // Speeds, in frames a second. The walk matches his patrol speed: a foot on the ground keeps still.
    private const double IdleSpeed = 2;
    private const double WalkSpeed = 7;
    private const double AlertSpeed = 8;
    private const double AimSpeed = 10;
    private const double FireSpeed = 10;
    private const double DieSpeed = 12;

    /// <summary>Rows the upper body rides up by at each frame of <c>walk</c>: up as a foot passes under it.</summary>
    private static readonly int[] WalkBob = [0, -1, 0, 0, -1, 0];

    private static readonly Uniform Colours = Figure.Rifleman;

    /// <summary>The rifle held low across the body, pointing at the ground ahead.</summary>
    private static readonly Arms Lowered = Holding(-3, -16, 9, -9, 5, -11);

    /// <summary>The rifle on its way up, or down.</summary>
    private static readonly Arms HalfRaised = Holding(-3, -16, 10, -12, 5, -14);

    /// <summary>The rifle snapped up across the chest, as he flinches.</summary>
    private static readonly Arms Startled = Holding(-3, -13, 8, -21, 3, -16);

    public static void AddTo(AssetSet assets)
    {
        var lowered = Body(Figure.Standing, Lowered);
        var halfRaised = Body(Figure.Standing, HalfRaised);
        var raised = Body(Figure.Standing, Raised(0));
        var walk = Enumerable.Range(0, Figure.StepFrames)
            .Select(frame => Body(Figure.Walking(frame), Lowered, WalkBob[frame]));
        assets.AddSpriteFrames(
            Path,
            [
                Animation.Of("idle", IdleSpeed, true, lowered, Body(Figure.Standing, Lowered, 1)),
                Animation.Of("walk", WalkSpeed, true, walk),
                Animation.Of("alert", AlertSpeed, false, Body(Figure.Standing, Startled, -1), lowered),
                Animation.Of("aim", AimSpeed, false, halfRaised, raised),
                new Animation(
                    "fire",
                    FireSpeed,
                    false,
                    [
                        new Frame(Body(Figure.Standing, Raised(1))),
                        new Frame(raised, 2),
                        new Frame(halfRaised),
                        new Frame(lowered),
                    ]),
                Animation.Of("die", DieSpeed, false, Figure.Fall(Figure.Jolted(Colours), DropRifle)),
            ]);
    }

    /// <summary>
    /// The whole body: the legs, then the upper body <paramref name="bob"/> rows down, outlined at once, then the near
    /// arm holding the rifle over them.
    /// </summary>
    private static Canvas Body((Leg Near, Leg Far) legs, Arms arms, int bob = 0)
    {
        var frame = Figure.Frame();
        Figure.Legs(frame, Colours, legs);
        var upper = Figure.Frame();
        arms.Far(upper);
        Figure.Chest(upper, Colours, 0, Figure.ChestTop, Figure.Belt);
        Figure.Head(upper, Colours, 0, Figure.Chin);
        frame.Draw(upper, 0, bob);
        frame.Outline(Palette.Ink);
        Figure.Layer(frame, arms.Near, bob);
        return frame;
    }

    /// <summary>
    /// The rifle raised to the shoulder, level, its muzzle where the scene's marker fires the shots from: at
    /// (12, -16), past its end. It kicks <paramref name="recoil"/> pixels back as it fires.
    /// </summary>
    private static Arms Raised(int recoil) => Holding(-3 - recoil, -16, 11 - recoil, -16, 6 - recoil, -16);

    /// <summary>
    /// The arms holding the rifle from its butt to its muzzle: the near hand on the stock's fore-end, centred on
    /// (<paramref name="fistX"/>, <paramref name="fistY"/>), the far one on the grip, behind the body.
    /// </summary>
    private static Arms Holding(int buttX, int buttY, int muzzleX, int muzzleY, int fistX, int fistY) =>
        new(
            frame => Figure.Arm(frame, Colours.Shirt, true, -3, -18, buttX + 3, buttY + 2),
            frame =>
            {
                Figure.Rifle(frame, buttX, buttY, muzzleX, muzzleY);
                Figure.Arm(frame, Colours.Shirt, false, 1, -18, fistX, fistY);
            });

    /// <summary>The rifle falling from his hands as he falls, to lie at his feet, bouncing with him.</summary>
    private static void DropRifle(Canvas frame, int index)
    {
        switch (index)
        {
            case 0:
                Figure.Rifle(frame, 6, -13, 17, -10);
                break;
            case 1:
                Figure.Rifle(frame, 5, -7, 17, -4);
                break;
            case 4:
                Figure.Rifle(frame, 4, -3, 17, -3);
                break;
            default:
                Figure.Rifle(frame, 4, -2, 17, -2);
                break;
        }
    }
}
