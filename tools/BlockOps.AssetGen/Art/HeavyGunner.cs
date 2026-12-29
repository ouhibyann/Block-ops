using BlockOps.AssetGen.Godot;
using BlockOps.AssetGen.Imaging;
using BlockOps.AssetGen.Output;
using static BlockOps.AssetGen.Art.FootSoldierMoves;

namespace BlockOps.AssetGen.Art;

/// <summary>
/// The Heavy Gunner: a giant in red, twice as broad as anyone, in thick armour, a minigun at his hip fed from the pack on
/// his back. Its barrels spin up before it fires, and smoke as they slow down.
/// </summary>
internal static class HeavyGunner
{
    /// <summary>The SpriteFrames resource, without its extension: see <see cref="Armour.AddWorn"/>.</summary>
    public const string Path = "art/enemies/heavy_gunner";

    private const double HipHeight = 11;
    private const double Thigh = 5.5;
    private const double Shin = 5.5;

    private static readonly (LegPose Near, LegPose Far) Planted = (new(22, 12), new(-22, 4));

    private static readonly Vector NeckJoint = new(2, 12, 0);
    private static readonly Vector ShoulderJoint = new(0, 9.5, 0);

    private static readonly Dictionary<char, Texel> Shades = new()
    {
        ['1'] = new(Palette.SteelRamp, Ramp.DeepTone),
        ['2'] = new(Palette.SteelRamp, Ramp.DarkTone),
        ['3'] = new(Palette.SteelRamp),
        ['4'] = new(Palette.SteelRamp, Ramp.LightTone),
        ['b'] = new(Palette.GoldRamp),
        ['o'] = new(Palette.GoldRamp, Ramp.DarkTone),
    };

    private static readonly Paint Plate = Paints.Solid(Palette.SteelRamp).With(
        Shades,
        ["44444444444", "33333333333", "31333333313", "33333333333", "33333333333", "31333333313", "33333333333", "22222222222"],
        Face.Near);

    private static readonly Paint Pad = Paints.Solid(Palette.SteelRamp).With(
        Shades, ["4444444", "3333333", "3133313", "3333333", "2222222"], Face.Near);

    private static readonly Paint Pack = Paints.Solid(Palette.OliveRamp);

    private static readonly Paint Belt = Paints.Solid(Palette.GoldRamp).With(Shades, ["bobobobobobo", "bobobobobobo"], Face.Near);

    private static readonly Paint Housing = Paints.Solid(Palette.GreyRamp, Ramp.DarkTone);

    public static void AddTo(AssetSet assets) => Armour.AddWorn(assets, Path, Animations);

    private static Animation[] Animations(int wear)
    {
        var standing = Body(wear, Standing);
        var spun = Body(wear, Planted, spin: 1, bob: 1);
        var spinning = Body(wear, Planted, spin: 2, bob: 1);
        var hot = Body(wear, Planted, spin: 1, bob: 1, heat: Ramp.MidTone);
        var hotter = Body(wear, Planted, spin: 2, bob: 1, heat: Ramp.LightTone);
        var recoiled = Body(wear, Planted, spin: 1, bob: 1, lean: -5, kick: 2, heat: Ramp.LightTone);
        var firing = Body(wear, Planted, spin: 2, bob: 1, lean: -3, kick: 1, heat: Ramp.MidTone);
        return
        [
            Animation.Of("idle", IdleSpeed, true, standing, Body(wear, Standing, bob: 1)),
            Animation.Of("walk", WalkSpeed, true, Walk.Select((legs, frame) => Body(wear, legs, bob: WalkBob[frame]))),
            Animation.Of("run", WalkSpeed, true, Walk.Select((legs, frame) => Body(wear, legs, bob: WalkBob[frame], lean: 6))),
            Animation.Of("hop", 1, false, Body(wear, (new(50, 70), new(5, 40)))),
            Animation.Of("alert", AlertSpeed, false, Body(wear, Standing, bob: -1, lean: -8), standing),
            // Twice as fast each time.
            new Animation(
                "aim",
                20,
                false,
                [
                    new Frame(Body(wear, Planted, bob: 1), 3), new Frame(spun, 3), new Frame(spinning, 2),
                    new Frame(hot), new Frame(hotter), new Frame(hot), new Frame(hotter), new Frame(hot), new Frame(hotter),
                    new Frame(hot), new Frame(hotter),
                ]),
            new Animation(
                "fire",
                30,
                false,
                [
                    .. Enumerable.Repeat<Frame[]>([new Frame(recoiled), new Frame(firing)], 6).SelectMany(frames => frames),
                    new Frame(hot, 2), new Frame(spinning, 3), new Frame(spun, 4),
                    new Frame(Body(wear, Planted, bob: 2, lean: 5), 6),
                    new Frame(standing),
                ]),
            Animation.Of("die", DieSpeed, false, Soldier.Fall(Jolted(wear), Dropped)),
        ];
    }

    private static Kit KitOf(int wear) => Armour.Worn(Soldier.HeavyGunner, wear);

    private static Place ChestAt(double lean, double bob) =>
        new(Turn.Swing(-lean), new Vector(-1, HipHeight - bob, 0));

    /// <summary>
    /// The whole body after some <paramref name="wear"/>, outlined at once, on <paramref name="legs"/>, the upper body
    /// <paramref name="bob"/> rows down and bent <paramref name="lean"/> degrees forward, the minigun
    /// <paramref name="kick"/> pixels back, its barrels blurred two ways by <paramref name="spin"/>, or still at 0, and
    /// their ends glowing in the tone of the <paramref name="heat"/>, if any.
    /// </summary>
    private static Canvas Body(
        int wear, (LegPose Near, LegPose Far) legs, int spin = 0, int bob = 0, double lean = 0, int kick = 0, int? heat = null)
    {
        var kit = KitOf(wear);
        var chest = ChestAt(lean, bob);
        var gun = new Vector(4 - kick, HipHeight - bob, 3);
        var frame = Soldier.Frame(new Model()
            .Add(Place.Origin, Arm(kit, chest, false, 48))
            .Add(chest, Box.Of(-10, 2, -2, 5, 9, 4, Pack), Box.Of(-10, 11, -1, 3, 1, 2, Housing))
            .Add(Place.Origin, Trunk(kit, chest, wear))
            .Add(Place.Origin, Legs(kit, legs, bob))
            .Add(Place.Origin, Minigun(gun, spin, heat: heat))
            .Add(new Place(Turn.Swing(-24), new Vector(-9, HipHeight + 3 - bob, 4)), Box.Of(0, 0, 0, 12, 2, 1, Belt))
            .Add(Place.Origin, Arm(kit, chest, true, 22))
            .Add(Place.Origin, NearPad(chest, wear)));
        frame.Outline(Palette.Ink);
        return frame;
    }

    /// <summary>The chest and its steel, the far pad, and the head tipped back <paramref name="tilt"/> degrees.</summary>
    private static Model Trunk(Kit kit, Place chest, int wear, double tilt = 0)
    {
        var model = new Model()
            .Add(chest, Box.Of(-5, 0, -2, 10, 12, 5, kit.Paint(kit.Shirt)), Box.Of(-5, 0, -2, 10, 2, 5.2, kit.Paint(kit.Webbing)));
        if (wear < 2)
        {
            model
                .Add(new Place(chest.Turn, Shoulder(chest, false)), -1, Box.Of(-3.5, -1, 0, 7, 5, 2, Pad))
                .Add(chest, Box.Of(-5, 4, -2, 11, 8, 5.4, Plate));
        }

        return model.Add(new Place(Turn.Swing(tilt), chest.Apply(NeckJoint)), Soldier.Head(kit));
    }

    private static Vector Shoulder(Place chest, bool near) => chest.Apply(ShoulderJoint) + new Vector(0, 0, near ? 3 : -4);

    private static Model NearPad(Place chest, int wear) => wear > 0
        ? new Model()
        : new Model().Add(new Place(chest.Turn, Shoulder(chest, true)), Box.Of(-3.5, -1, 0, 7, 5, 3, Pad));

    private static Model Arm(Kit kit, Place chest, bool near, double swing) => new Model().Add(
        new Place(Turn.Swing(swing), Shoulder(chest, near)),
        near ? 0 : -1,
        Box.Of(-2, -6, 0, 4, 8, 2, kit.Paint(kit.Shirt)),
        Box.Of(-2, -9, 0, 4, 3, 2, kit.Paint(Palette.SkinRamp)));

    private static Model Legs(Kit kit, (LegPose Near, LegPose Far) legs, double bob) => new Model()
        .Add(Place.Origin, Leg(kit, legs.Far, new Vector(1, HipHeight - bob, -2), -1))
        .Add(Place.Origin, Leg(kit, legs.Near, new Vector(-2, HipHeight - bob, 1), 0));

    private static Model Leg(Kit kit, LegPose pose, Vector hip, int shade)
    {
        var thigh = new Place(Turn.Swing(pose.Hip), hip);
        var knee = thigh.Then(0, -Thigh, 0, Turn.Swing(-pose.Knee));
        return new Model()
            .Add(thigh, shade, Box.Of(-2.5, -Thigh, 0, 5, Thigh + 1, 2, kit.Paint(kit.Trousers)))
            .Add(
                knee,
                shade,
                Box.Of(-2.5, -3, 0, 5, 3, 2, kit.Paint(kit.Trousers)),
                Box.Of(-2.5, -Shin, 0, 6, 2.5, 2, kit.Paint(kit.Boots)));
    }

    /// <summary>
    /// The minigun, turning about <paramref name="pivot"/>: a dark housing, a bundle of barrels whose light bands swap as
    /// they <paramref name="spin"/>, and the ring that holds their ends, which glows with the <paramref name="heat"/>. It
    /// points <paramref name="aim"/> degrees up.
    /// </summary>
    private static Model Minigun(Vector pivot, int spin, double aim = 0, int? heat = null)
    {
        var rows = spin switch
        {
            0 => (string[])["4444444444", "1111111111", "3333333333", "1111111111", "2222222222"],
            1 => ["3333333333", "4444444444", "2222222222", "3333333333", "2222222222"],
            _ => ["4444444444", "3333333333", "3333333333", "2222222222", "3333333333"],
        };
        var barrels = Paints.Solid(Palette.SteelRamp).With(Shades, rows, Face.Near);
        return new Model()
            .Add(new Place(Turn.Swing(aim), pivot), Box.Of(-5, -3, 0, 8, 6, 3, Housing), Box.Of(-3, 3, 0, 2, 2, 1, Housing))
            .Add(new Place(Turn.Swing(aim), pivot), Box.Of(3, -2.5, 0, 10, 5, 2.5, barrels))
            .Add(
                new Place(Turn.Swing(aim), pivot),
                Box.Of(11, -3, 0, 2, 6, 3, heat is { } tone ? Paints.Solid(Palette.FireRamp, tone) : Housing));
    }

    /// <summary>Jolted by the hit that kills him, as <see cref="Soldier.Jolted"/> shows the others.</summary>
    private static Model Jolted(int wear)
    {
        var kit = KitOf(wear);
        var chest = ChestAt(-10, 0);
        return new Model()
            .Add(Place.Origin, Arm(kit, chest, false, 200))
            .Add(Place.Origin, Trunk(kit, chest, wear, 20))
            .Add(Place.Origin, Legs(kit, (new(8), new(-8)), 0))
            .Add(Place.Origin, Arm(kit, chest, true, 150));
    }

    private static Model Dropped(int index) => index switch
    {
        0 => Minigun(new Vector(5, 10, 3), 0, 10),
        1 => Minigun(new Vector(5, 6, 3), 0, -10),
        _ => Minigun(new Vector(5, 3, 3), 0),
    };
}
