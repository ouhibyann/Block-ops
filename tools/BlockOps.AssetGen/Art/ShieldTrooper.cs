using BlockOps.AssetGen.Godot;
using BlockOps.AssetGen.Imaging;
using BlockOps.AssetGen.Output;
using static BlockOps.AssetGen.Art.FootSoldierMoves;

namespace BlockOps.AssetGen.Art;

/// <summary>
/// The Shield Trooper: in armour, behind a steel shield nearly as tall as he is, striped yellow and black. He pulls it
/// back before he bashes with it, then lets it drop in front of him, out of breath.
/// </summary>
internal static class ShieldTrooper
{
    /// <summary>The SpriteFrames resource, without its extension: see <see cref="Armour.AddWorn"/>.</summary>
    public const string Path = "art/enemies/shield_trooper";

    private const double ShieldHeight = 25;

    private static readonly (LegPose Near, LegPose Far) Braced = (new(30, 25), new(-30, 5));

    private static readonly (LegPose Near, LegPose Far) Lunging = (new(55, 45), new(-45, 5));

    // Seen edge on: its rim, then its face, a hazard stripe across it and a slit to look through.
    private static readonly Paint Shield = (face, u, v, _, _) => face switch
    {
        Face.Near => new(Palette.SteelRamp, v % 8 == 3 ? Ramp.DarkTone : Ramp.LightTone),
        Face.Front when v is >= 10 and < 16 => (u + v) % 6 < 3 ? new(Palette.GoldRamp, Ramp.LightTone) : new(Palette.GreyRamp, Ramp.DeepTone),
        Face.Front when v is 4 or 5 && u is > 0 and < 6 => new(Palette.GreyRamp, Ramp.DeepTone),
        Face.Front => new(Palette.SteelRamp, v is 0 or 24 || u is 0 ? Ramp.ShineTone : Ramp.LightTone),
        _ => new(Palette.SteelRamp),
    };

    public static void AddTo(AssetSet assets) => Armour.AddWorn(assets, Path, Animations);

    private static Animation[] Animations(int wear)
    {
        var standing = Body(wear, Standing);
        var open = Body(wear, Braced, 2, 16, x: -12, y: 0, tilt: 14, z: -7, arms: 10);
        var panting = Body(wear, Braced, 1, 9, x: -12, y: 0, tilt: 14, z: -7, arms: 5);
        var swinging = Body(wear, Braced, 1, 12, x: -2, y: 1, tilt: -4, z: -7, arms: 40);
        return
        [
            Animation.Of("idle", IdleSpeed, true, standing, Body(wear, Standing, 1)),
            Animation.Of("walk", WalkSpeed, true, Walk.Select((legs, frame) => Body(wear, legs, WalkBob[frame]))),
            Animation.Of("run", WalkSpeed, true, Walk.Select((legs, frame) => Body(wear, legs, WalkBob[frame], 6))),
            Animation.Of("hop", 1, false, Body(wear, Soldier.Jumping, y: 5)),
            Animation.Of("alert", AlertSpeed, false, Body(wear, Standing, -1, -8, y: 3), standing),
            Animation.Of(
                "aim",
                ActionSpeed,
                false,
                Body(wear, Braced, 1, -8, x: 7, y: 2, tilt: 2),
                Body(wear, Braced, 2, -16, x: 6, y: 3, tilt: 4),
                Body(wear, Braced, 2, -22, x: 5, y: 4, tilt: 5)),
            new Animation(
                "fire",
                ActionSpeed,
                false,
                [
                    new Frame(Body(wear, Lunging, 2, 26, x: 13, y: 2, tilt: -8, arms: 85), 2.5),
                    new Frame(swinging),
                    new Frame(open, 2),
                    new Frame(panting, 2),
                    new Frame(open, 2),
                    new Frame(swinging),
                    new Frame(standing),
                ]),
            Animation.Of("die", DieSpeed, false, Soldier.Fall(Soldier.Jolted(Armour.Worn(Kit, wear)), index => Dropped(wear, index))),
        ];
    }

    private static Kit Kit => Soldier.ShieldTrooper;

    /// <summary>
    /// The whole body after some <paramref name="wear"/>, outlined at once, on <paramref name="legs"/>, the upper body
    /// <paramref name="bob"/> rows down and bent <paramref name="lean"/> degrees forward, both <paramref name="arms"/>
    /// swung to the shield, whose foot is at (<paramref name="x"/>, <paramref name="y"/>), tipped back
    /// <paramref name="tilt"/> degrees, <paramref name="z"/> blocks nearer.
    /// </summary>
    private static Canvas Body(
        int wear,
        (LegPose Near, LegPose Far) legs,
        int bob = 0,
        double lean = 0,
        double x = 8,
        double y = 1,
        double tilt = 0,
        double z = 0,
        double arms = 72)
    {
        var kit = Armour.Worn(Kit, wear);
        var chest = Soldier.Chest(lean, hipY: Soldier.HipHeight - bob);
        var frame = Soldier.Frame(new Model()
            .Add(Place.Origin, Soldier.Arm(kit, Soldier.Shoulder(chest, false), arms + 6, -1))
            .Add(Place.Origin, Soldier.Body(kit, chest))
            .Add(Place.Origin, Armour.On(chest, wear))
            .Add(Place.Origin, Soldier.Legs(kit, legs.Near, legs.Far, hipY: Soldier.HipHeight - bob))
            .Add(Place.Origin, Plank(wear, x, y, tilt, z))
            .Add(Place.Origin, Soldier.Arm(kit, Soldier.Shoulder(chest, true), arms))
            .Add(Place.Origin, Armour.NearPad(chest, wear)));
        frame.Outline(Palette.Ink);
        return frame;
    }

    /// <summary>
    /// The shield, its foot at (<paramref name="x"/>, <paramref name="y"/>), <paramref name="z"/> blocks nearer than he
    /// is, and tipped back <paramref name="tilt"/> degrees: the more <paramref name="wear"/>, the more of its corners are
    /// gone.
    /// </summary>
    private static Model Plank(int wear, double x, double y, double tilt, double z = 0)
    {
        var place = new Place(Turn.Swing(tilt), new Vector(x, y, z));
        // The far top corner goes first, then the near bottom one.
        var top = wear > 0 ? 5 : 0;
        return new Model().Add(
            place,
            Box.Of(0, wear > 1 ? 4 : 0, -4, 2, ShieldHeight - top - (wear > 1 ? 4 : 0), 7, Cut(top)),
            Box.Of(0, ShieldHeight - top, -1, 2, top, 4, Shield),
            Box.Of(0, 0, -4, 2, wear > 1 ? 4 : 0, 4, Shield));
    }

    /// <summary>The paint of the shield, from <paramref name="rows"/> rows down.</summary>
    private static Paint Cut(int rows) => (face, u, v, width, height) => Shield(face, u, v + rows, width, height);

    /// <summary>The shield falling forward, flat on the ground, as he falls.</summary>
    private static Model Dropped(int wear, int index) => index switch
    {
        0 => Plank(wear, 8, 1, -15),
        1 => Plank(wear, 9, 0, -45),
        4 => Plank(wear, 9, 1, -84),
        _ => Plank(wear, 9, 0, -88),
    };
}
