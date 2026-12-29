using BlockOps.AssetGen.Godot;
using BlockOps.AssetGen.Imaging;
using BlockOps.AssetGen.Output;
using static BlockOps.AssetGen.Art.FootSoldierMoves;

namespace BlockOps.AssetGen.Art;

/// <summary>
/// The Grenadier: in armour over a brown jacket, a satchel of red grenades at his hip and one in his fist. He winds his
/// arm up behind him, the fuse sparkling, then hurls it.
/// </summary>
internal static class Grenadier
{
    /// <summary>The SpriteFrames resource, without its extension: see <see cref="Armour.AddWorn"/>.</summary>
    public const string Path = "art/enemies/grenadier";

    private static readonly (LegPose Near, LegPose Far) WoundUp = (new(35, 15), new(-25, 15));

    private static readonly (LegPose Near, LegPose Far) Thrown = (new(40, 45), new(-35, 5));

    private static readonly Paint Red = Paints.Solid(Palette.RedRamp, Ramp.LightTone);

    private static readonly Paint Satchel = Paints.Solid(Palette.OliveRamp);

    /// <summary>What he holds: nothing, a grenade, or one whose fuse sparkles, small or big.</summary>
    private enum Held
    {
        Nothing,
        Grenade,
        Spark,
        BigSpark,
    }

    public static void AddTo(AssetSet assets) => Armour.AddWorn(assets, Path, Animations);

    private static Animation[] Animations(int wear)
    {
        var standing = Body(wear, Standing, 38, Held.Grenade);
        var wound = Body(wear, WoundUp, -112, Held.Spark, 1, -14);
        var sparkling = Body(wear, WoundUp, -116, Held.BigSpark, 1, -16);
        return
        [
            Animation.Of("idle", IdleSpeed, true, standing, Body(wear, Standing, 38, Held.Grenade, 1)),
            Animation.Of(
                "walk",
                WalkSpeed,
                true,
                Walk.Select((legs, frame) => Body(wear, legs, 38 - (legs.Near.Hip / 2), Held.Grenade, WalkBob[frame]))),
            Animation.Of(
                "run",
                RunSpeed,
                true,
                Soldier.Run.Select(
                    (legs, frame) => Body(wear, legs, 45 - (legs.Near.Hip / 2), Held.Grenade, RunBob[frame], RunLean))),
            Animation.Of("hop", 1, false, Body(wear, Soldier.Jumping, 60, Held.Grenade)),
            Animation.Of("alert", AlertSpeed, false, Body(wear, Standing, 40, Held.Grenade, -1, -10), standing),
            Animation.Of(
                "aim",
                ActionSpeed,
                false,
                Body(wear, WoundUp, -60, Held.Spark, 1, -8),
                wound,
                sparkling,
                wound,
                sparkling),
            new Animation(
                "fire",
                ActionSpeed,
                false,
                [
                    new Frame(Body(wear, Thrown, 125, Held.Nothing, 1, 15)),
                    new Frame(Body(wear, Thrown, 50, Held.Nothing, 2, 28), 2),
                    new Frame(Body(wear, Standing, 20, Held.Nothing)),
                    new Frame(standing),
                ]),
            Animation.Of(
                "die", DieSpeed, false, Soldier.Fall(Soldier.Jolted(Armour.Worn(Soldier.Grenadier, wear)), Dropped)),
        ];
    }

    /// <summary>
    /// The whole body after some <paramref name="wear"/>, outlined at once, on <paramref name="legs"/>, the near arm
    /// swung <paramref name="swing"/> degrees forward, holding <paramref name="held"/>, the upper body
    /// <paramref name="bob"/> rows down and bent <paramref name="lean"/> degrees forward.
    /// </summary>
    private static Canvas Body(
        int wear, (LegPose Near, LegPose Far) legs, double swing, Held held, int bob = 0, double lean = 0)
    {
        var kit = Armour.Worn(Soldier.Grenadier, wear);
        var chest = Soldier.Chest(lean, hipY: Soldier.HipHeight - bob);
        var near = Soldier.Shoulder(chest, true);
        // The far arm points at the player as the near one winds up, and swings back as it throws.
        var far = swing < -90 ? 95 : -swing / 2;
        var model = new Model()
            .Add(Place.Origin, Soldier.Arm(kit, Soldier.Shoulder(chest, false), far, -1))
            .Add(Place.Origin, Soldier.Body(kit, chest))
            .Add(Place.Origin, Armour.On(chest, wear))
            .Add(Place.Origin, Soldier.Legs(kit, legs.Near, legs.Far, hipY: Soldier.HipHeight - bob))
            .Add(
                chest,
                Box.Of(-6, -2, 1, 5, 4, 2, Satchel),
                Box.Of(-5, 2, 1, 1, 1, 2, Red),
                Box.Of(-3, 2, 1, 1, 1, 2, Red));
        if (held != Held.Nothing)
        {
            model.Add(new Place(Turn.Swing(swing), Soldier.Hand(near, swing)), Grenade());
        }

        model.Add(Place.Origin, Soldier.Arm(kit, near, swing)).Add(Place.Origin, Armour.NearPad(chest, wear));
        var frame = Soldier.Frame(model);
        frame.Outline(Palette.Ink);
        if (held is Held.Spark or Held.BigSpark)
        {
            var (x, y) = Soldier.OnScreen(Soldier.Hand(near, swing));
            Spark(frame, (int)Math.Round(x) - 1, (int)Math.Round(y) - 4, held == Held.BigSpark);
        }

        return frame;
    }

    private static Box[] Grenade() =>
    [
        Box.Of(-2, -3, -1, 4, 4, 2, Red),
        Box.Of(-1, -4, -1, 2, 1, 2, Paints.Solid(Palette.SteelRamp)),
    ];

    /// <summary>The spark of a fuse, a cross of light, over the outlined <paramref name="frame"/>.</summary>
    private static void Spark(Canvas frame, int x, int y, bool big)
    {
        var arm = big ? 3 : 1;
        frame.Fill(x - arm, y, (2 * arm) + 1, 1, Palette.Yellow);
        frame.Fill(x, y - arm, 1, (2 * arm) + 1, Palette.Yellow);
        frame.Fill(x - 1, y - 1, big ? 3 : 1, big ? 3 : 1, Palette.Flash);
    }

    /// <summary>The grenade that he didn't throw, falling at his feet.</summary>
    private static Model Dropped(int index) => new Model().Add(
        new Place(Turn.Swing(-40 * index), new Vector(7 + index, Math.Max(12 - (5 * index), 3), 2)), Grenade());
}
