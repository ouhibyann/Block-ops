using BlockOps.AssetGen.Imaging;
using BlockOps.Core.Animation;

namespace BlockOps.AssetGen.Art;

/// <summary>
/// Where a leg goes: the thigh swung <paramref name="Hip"/> degrees forward from hanging straight down, the shin bent
/// <paramref name="Knee"/> degrees back from the thigh.
/// </summary>
internal readonly record struct LegPose(double Hip, double Knee = 0);

/// <summary>What a soldier has on his head: a helmet, the back half of a broken one, a headband, or nothing.</summary>
internal enum Headgear
{
    Helmet,
    BrokenHelmet,
    Headband,
    None,
}

/// <summary>
/// What a soldier wears: the materials of his helmet, his shirt, his trousers, his boots, his belt and straps, and his
/// hair, whether he has goggles on, what he has on his head, and bare arms. Every soldier's parts carry the same
/// pictures, in letters that <see cref="Key"/> turns into this kit's shades.
/// </summary>
internal sealed record Kit(
    Ramp Helmet,
    Ramp Shirt,
    Ramp Trousers,
    Ramp Boots,
    Ramp Webbing,
    Ramp Hair,
    bool Goggles = false,
    Headgear Headgear = Headgear.Helmet,
    bool BareArms = false)
{
    /// <summary>What covers his arms, down to the fist.</summary>
    public Ramp Sleeves => BareArms ? Palette.SkinRamp : Shirt;

    /// <summary>
    /// The letters of the pictures, a letter to each material in its mid shade, the capital a tone lighter, another
    /// letter a tone darker: h H j the helmet, c C x the shirt, a A d the sleeves, t T y the trousers, b B n the boots,
    /// w W v the webbing, r R the hair, dark and darker, s S z the skin; e is the black of an eye, g G the glass and the
    /// frame of goggles.
    /// </summary>
    public IReadOnlyDictionary<char, Texel> Key => new Dictionary<char, Texel>
    {
        ['h'] = new(Helmet),
        ['H'] = new(Helmet, Ramp.LightTone),
        ['j'] = new(Helmet, Ramp.DarkTone),
        ['c'] = new(Shirt),
        ['C'] = new(Shirt, Ramp.LightTone),
        ['x'] = new(Shirt, Ramp.DarkTone),
        ['a'] = new(Sleeves),
        ['A'] = new(Sleeves, Ramp.LightTone),
        ['d'] = new(Sleeves, Ramp.DarkTone),
        ['t'] = new(Trousers),
        ['T'] = new(Trousers, Ramp.LightTone),
        ['y'] = new(Trousers, Ramp.DarkTone),
        ['b'] = new(Boots),
        ['B'] = new(Boots, Ramp.LightTone),
        ['n'] = new(Boots, Ramp.DarkTone),
        ['w'] = new(Webbing),
        ['W'] = new(Webbing, Ramp.LightTone),
        ['v'] = new(Webbing, Ramp.DarkTone),
        ['r'] = new(Hair, Ramp.DarkTone),
        ['R'] = new(Hair, Ramp.DeepTone),
        ['s'] = new(Palette.SkinRamp),
        ['S'] = new(Palette.SkinRamp, Ramp.LightTone),
        ['z'] = new(Palette.SkinRamp, Ramp.DarkTone),
        ['e'] = new(Ramp.Flat(Palette.Ink)),
        ['g'] = new(Palette.SteelRamp, Ramp.ShineTone),
        ['G'] = new(Palette.SteelRamp, Ramp.DeepTone),
    };

    /// <summary>A part in <paramref name="ramp"/>, carrying <paramref name="pictures"/> on its faces.</summary>
    public Paint Paint(Ramp ramp, params (Face Face, string[] Rows)[] pictures) =>
        pictures.Aggregate(Paints.Solid(ramp), (paint, picture) => paint.With(Key, picture.Rows, picture.Face));
}

/// <summary>
/// The soldiers, built of blocks, facing right: a big square head under a helmet, a chest, arms that swing whole from
/// the shoulder, legs that bend at the knee. The soles of the feet stand on the ground at y 0, the hips above x 0. Seen
/// from the near side, a block deep to a pixel up and right, they are layered from the far arm, a block back, to the
/// near arm, a block forward: the far arm, the far leg, the chest under the head, the near leg, the near arm. The
/// trooper and the enemies share the build, in other kits.
/// </summary>
internal static class Soldier
{
    /// <summary>How the camera sees the soldiers, and everything else: each block back a pixel up and right.</summary>
    public static readonly View View = View.Oblique(1, 1);

    /// <summary>Height of the hips, standing.</summary>
    public const double HipHeight = 10;

    public const double ThighLength = 5;

    /// <summary>From the knee to the sole.</summary>
    public const double ShinLength = 5;

    /// <summary>From the shoulder to the middle of the fist, where the hand holds things.</summary>
    public const double Reach = 5.5;


    /// <summary>Side of a soldier's frame, in pixels: room for the longest gun, whichever way it points.</summary>
    public const int Size = 48;

    /// <summary>Row of the origin of a soldier's frame, under his feet: a gun pointing down reaches below them.</summary>
    public const int OriginY = 40;

    /// <summary>Where the model's origin goes on a frame: the near sole on the row above the frame's origin.</summary>
    public const double FrameX = 0;

    public const double FrameY = -2;

    /// <summary>Width of a frame of a soldier falling: he tips back, the length of his body behind his feet.</summary>
    public const int FallWidth = 64;

    /// <summary>Column of the origin of a frame of a soldier falling.</summary>
    public const int FallOriginX = 44;

    // How far forward and back of the chest the arms hang.
    private const double ArmDepth = 2;

    /// <summary>The trooper's kit: olive drab, brown webbing and boots.</summary>
    public static readonly Kit Trooper = new(
        Palette.OliveRamp, Palette.OliveRamp, Palette.OliveRamp, Palette.BrownRamp, Palette.BrownRamp, Palette.BrownRamp);

    /// <summary>The Rifleman's kit: a red helmet over goggles, a tan uniform, grey boots.</summary>
    public static readonly Kit Rifleman = new(
        Palette.RedRamp,
        Palette.TanRamp,
        Palette.TanRamp,
        Palette.GreyRamp,
        Palette.BrownRamp,
        Palette.BrownRamp,
        Goggles: true);

    /// <summary>The Paratrooper's kit: the Rifleman's, under a brown jacket.</summary>
    public static readonly Kit Paratrooper = Rifleman with { Shirt = Palette.BrownRamp, Webbing = Palette.GreyRamp };

    /// <summary>The Knife-rusher's kit: a red headband, a dark vest over bare arms, tan trousers.</summary>
    public static readonly Kit KnifeRusher = new(
        Palette.RedRamp,
        Palette.GreyRamp,
        Palette.TanRamp,
        Palette.BrownRamp,
        Palette.BrownRamp,
        Palette.BrownRamp,
        Headgear: Headgear.Headband,
        BareArms: true);

    /// <summary>The Bazooka trooper's kit: a red helmet over goggles, a grey uniform.</summary>
    public static readonly Kit BazookaTrooper = Rifleman with
    {
        Shirt = Palette.GreyRamp,
        Trousers = Palette.GreyRamp,
        Boots = Palette.BrownRamp,
    };

    /// <summary>The Shield Trooper's kit: the yellow helmet of the special enemies, a grey uniform.</summary>
    public static readonly Kit ShieldTrooper = BazookaTrooper with { Helmet = Palette.GoldRamp };

    /// <summary>The Grenadier's kit: a yellow helmet, a brown jacket.</summary>
    public static readonly Kit Grenadier = ShieldTrooper with
    {
        Shirt = Palette.BrownRamp,
        Boots = Palette.GreyRamp,
        Webbing = Palette.OliveRamp,
    };

    /// <summary>The Heavy Gunner's kit: a yellow helmet, a red uniform.</summary>
    public static readonly Kit HeavyGunner = ShieldTrooper with { Shirt = Palette.RedRamp, Trousers = Palette.GreyRamp };

    /// <summary>The legs in the air, going up: the near knee tucked up.</summary>
    public static readonly (LegPose Near, LegPose Far) Jumping = (new(70, 100), new(10, 60));

    /// <summary>
    /// One leg through a stride: the foot lands in front, carries the body, pushes off behind, lifts, swings under the
    /// body and reaches forward.
    /// </summary>
    private static readonly LegPose[] Stride =
        [new(35, 10), new(10, 15), new(-25, 10), new(-40, 60), new(5, 90), new(50, 70)];

    // The joints of the chest, from the hips, upright.
    private static readonly Vector ShoulderJoint = new(0.5, 6.5, 0);
    private static readonly Vector NeckJoint = new(1, 8, 0);

    private static readonly Paint Slide =
        Toned(Palette.SteelRamp, Ramp.DarkTone, (Face.Near, ["222222221", "111111110"]));

    private static readonly Paint Metal = Paints.Solid(Palette.SteelRamp, Ramp.DeepTone);

    private static readonly Paint Wood = Toned(Palette.BrownRamp, Ramp.MidTone, (Face.Near, ["33333", "22222", "11111"]));

    private static readonly Paint Blade = Paints.Solid(Palette.SteelRamp, Ramp.LightTone);

    private static readonly Paint Edge =
        Toned(Palette.SteelRamp, Ramp.LightTone, (Face.Near, ["22222222", "44444444"]));

    // The tube, with the bands that hold it together.
    private static readonly Paint Tube = Toned(
        Palette.OliveRamp,
        Ramp.MidTone,
        (Face.Near, ["333133333333331333", "222022222222220222", "111011111111110111"]));

    private static readonly Paint Receiver =
        Toned(Palette.GreyRamp, Ramp.MidTone, (Face.Near, ["3333333333", "2222222222", "2222222222", "1111111111"]));

    private static readonly Paint Jacket =
        Toned(Palette.SteelRamp, Ramp.MidTone, (Face.Near, ["333333333", "202020202", "111111111"]));

    private static readonly Paint Muzzle = Toned(Palette.GreyRamp, Ramp.DarkTone, (Face.Near, ["222", "111", "111", "000"]));

    private static readonly Paint Barrel =
        Toned(Palette.GreyRamp, Ramp.DarkTone, (Face.Near, ["2222222222222", "0000000000000"]));

    private static readonly Paint Pump = Toned(Palette.BrownRamp, Ramp.LightTone, (Face.Near, ["43434", "32323", "21212"]));

    // The rounds: a band of brass going up into the gun, over the box that it comes from.
    private static readonly Paint RoundsBox = Toned(Palette.OliveRamp, Ramp.MidTone, (Face.Near, ["33333", "22222", "22222", "11111"]))
        .With(
            new Dictionary<char, Texel> { ['b'] = new(Palette.FireRamp, Ramp.LightTone), ['o'] = new(Palette.FireRamp) },
            ["bobob"],
            Face.Near);

    /// <summary>The legs at each frame of a run, the far one half a stride apart from the near one.</summary>
    public static IReadOnlyList<(LegPose Near, LegPose Far)> Run { get; } =
        [.. Stride.Select((near, frame) => (near, Stride[(frame + (Stride.Length / 2)) % Stride.Length]))];

    /// <summary>The legs, from the hips at (<paramref name="hipX"/>, <paramref name="hipY"/>): the far one, then the near.</summary>
    public static Model Legs(Kit kit, LegPose near, LegPose far, double hipX = 0, double hipY = HipHeight) =>
        new Model()
            .Add(Place.Origin, Leg(kit, far, new Vector(hipX, hipY, -1), -1))
            .Add(Place.Origin, Leg(kit, near, new Vector(hipX, hipY, 1), 0));

    /// <summary>
    /// Where the chest is: on the hips at (<paramref name="hipX"/>, <paramref name="hipY"/>), leaning
    /// <paramref name="lean"/> degrees forward.
    /// </summary>
    public static Place Chest(double lean = 0, double hipX = 0, double hipY = HipHeight) =>
        new(Turn.Swing(-lean), new Vector(hipX, hipY, 0));

    /// <summary>The chest at <paramref name="chest"/>, the head on it tipped back <paramref name="tilt"/> degrees, to look up.</summary>
    public static Model Body(Kit kit, Place chest, double tilt = 0)
    {
        var neck = new Place(Turn.Swing(tilt), chest.Apply(NeckJoint));
        return new Model().Add(chest, Box.Of(-3, 0, -1, 6, 8, 3, Torso(kit))).Add(neck, Head(kit));
    }

    /// <summary>
    /// The blocks of the head, from the neck: the helmet, its brim jutting out each way, or the headband or nothing under
    /// a shock of hair, over the face.
    /// </summary>
    public static Box[] Head(Kit kit)
    {
        var hair = Paints.Solid(kit.Hair, Ramp.DarkTone);
        Box[] top = kit.Headgear switch
        {
            Headgear.Helmet => [Box.Of(-5, 4, -1, 9, 2, 3, Brim(kit)), Box.Of(-4, 6, -1, 7, 2, 3, Crown(kit))],
            Headgear.BrokenHelmet =>
            [
                Box.Of(-5, 4, -1, 5, 2, 3, Brim(kit)),
                Box.Of(-4, 6, -1, 3, 2, 3, Crown(kit)),
                Box.Of(-1, 6, -1, 2, 1, 3, kit.Paint(kit.Helmet)),
                Box.Of(0, 5, -1, 3, 1, 3, hair),
            ],
            Headgear.Headband =>
            [
                Box.Of(-4, 4, -1, 7, 2, 3, kit.Paint(kit.Helmet)),
                Box.Of(-4, 6, -1, 6, 1, 3, hair),
                Box.Of(-3, 7, -1, 3, 1, 3, hair),
            ],
            _ => [Box.Of(-4, 5, -1, 7, 1, 3, hair), Box.Of(-3, 6, -1, 5, 1, 3, hair)],
        };
        return [.. top, Box.Of(-4, 0, -1, 7, 5, 3, Features(kit))];
    }

    /// <summary>
    /// The two tails of the headband of a soldier, his chest at <paramref name="chest"/>, streaming behind his head,
    /// <paramref name="lift"/> degrees up from level.
    /// </summary>
    public static Model Tails(Kit kit, Place chest, double lift)
    {
        var knot = chest.Apply(NeckJoint) + new Vector(-4, 5, 1);
        var cloth = kit.Paint(kit.Helmet);
        return new Model()
            .Add(new Place(Turn.Swing(-lift), knot), Box.Of(-7, -0.5, 0, 7, 1, 1, cloth))
            .Add(new Place(Turn.Swing(25 - lift), knot), Box.Of(-5, -0.5, 0, 5, 1, 1, cloth));
    }

    /// <summary>The shoulder of the near arm, or of the far one, of the chest at <paramref name="chest"/>.</summary>
    public static Vector Shoulder(Place chest, bool near) =>
        chest.Apply(ShoulderJoint) + new Vector(0, 0, near ? ArmDepth : -ArmDepth);

    /// <summary>
    /// An arm from <paramref name="shoulder"/>, swung <paramref name="swing"/> degrees forward from hanging straight
    /// down, <paramref name="shade"/> tones lighter: the shirt's sleeve down to the cuff, and the fist.
    /// </summary>
    public static Model Arm(Kit kit, Vector shoulder, double swing, int shade = 0) =>
        new Model().Add(
            new Place(Turn.Swing(swing), shoulder),
            shade,
            Box.Of(-1.5, -4.5, 0, 3, 6, 1, kit.Paint(kit.Sleeves, (Face.Near, ["AAA", "aaa", "aaa", "aaa", "aaa", "ddd"]))),
            Box.Of(-1.5, -6.5, 0, 3, 2, 1, kit.Paint(Palette.SkinRamp, (Face.Near, ["sSs", "zsz"]))));

    /// <summary>Where the fist of an arm from <paramref name="shoulder"/>, swung <paramref name="swing"/> degrees, holds things.</summary>
    public static Vector Hand(Vector shoulder, double swing) =>
        new Place(Turn.Swing(swing), shoulder).Apply(new Vector(0, -Reach, 0.5));

    /// <summary>A pistol in the fist at <paramref name="grip"/>, pointing <paramref name="aim"/> degrees up from forward.</summary>
    public static Model Pistol(Vector grip, double aim) =>
        new Model().Add(Held(grip, aim), Box.Of(-1, 0.5, 0, 9, 2, 1, Slide), Box.Of(-1, -1.5, 0, 2, 2, 1, Metal));

    /// <summary>The muzzle of a pistol held as <see cref="Pistol"/> holds it.</summary>
    public static Vector PistolMuzzle(Vector grip, double aim) => Held(grip, aim).Apply(new Vector(8, 1.5, 0.5));

    /// <summary>
    /// A rifle held by its fore-end in the fist at <paramref name="grip"/>, pointing <paramref name="aim"/> degrees up
    /// from forward, its butt well behind the fist: at the shoulder, with the arm out level.
    /// </summary>
    public static Model Rifle(Vector grip, double aim) =>
        new Model().Add(
            Held(grip, aim),
            Box.Of(2, 0.5, 0, 7, 1, 1, Metal),
            Box.Of(-2, -0.5, 0, 4, 2, 1, Wood),
            Box.Of(-5, -0.5, 0, 3, 2, 1, Metal),
            Box.Of(-4, -2.5, 0, 2, 2, 1, Metal),
            Box.Of(-9, -1.5, 0, 4, 3, 1, Wood));

    /// <summary>The muzzle of a rifle held as <see cref="Rifle"/> holds it.</summary>
    public static Vector RifleMuzzle(Vector grip, double aim) => Held(grip, aim).Apply(new Vector(9, 1, 0.5));

    /// <summary>
    /// A heavy machine gun turning about <paramref name="pivot"/>, on its bore, and pointing <paramref name="aim"/>
    /// degrees up from forward: a dark receiver with a brass-fed box of rounds under it, a vented jacket round the barrel
    /// and a fat muzzle, <see cref="TrooperPose.HeavyGunReach"/> blocks from the pivot.
    /// </summary>
    public static Model HeavyMachineGun(Vector pivot, double aim)
    {
        var place = new Place(Turn.Swing(aim), pivot);
        return new Model()
            .Add(place, Box.Of(-1, -6, 0, 5, 4, 2, RoundsBox))
            .Add(place, Box.Of(-5, -5, 0, 2, 3, 1, Wood))
            .Add(place, Box.Of(3, -1.5, 0, 9, 3, 2, Jacket), Box.Of(12, -2, 0, 3, 4, 2, Muzzle))
            .Add(place, Box.Of(-7, -2, 0, 10, 4, 2, Receiver), Box.Of(-3, 2, 0, 4, 1, 1, Metal));
    }

    /// <summary>
    /// A shotgun turning about <paramref name="pivot"/>, on its bore, and pointing <paramref name="aim"/> degrees up from
    /// forward: a wooden stock, a dark receiver, a long barrel over its tube of shells, and a fat wooden pump on them,
    /// slid <paramref name="pump"/> blocks back. Its muzzle is <see cref="TrooperPose.HeavyGunReach"/> blocks from the
    /// pivot.
    /// </summary>
    public static Model Shotgun(Vector pivot, double aim, double pump = 0)
    {
        var place = new Place(Turn.Swing(aim), pivot);
        return new Model()
            .Add(place, Box.Of(-10, -3.5, 0, 6, 3, 1, Wood))
            .Add(place, Box.Of(-5, -2, 0, 7, 4, 2, Receiver))
            .Add(place, Box.Of(2, -1.5, 0, 9, 1.5, 2, Metal), Box.Of(2, 0, 0, 13, 2, 2, Barrel))
            .Add(place, Box.Of(6 - pump, -3, 0, 5, 3, 3, Pump));
    }

    /// <summary>A flamethrower with twin fuel bottles, a shrouded nozzle and a pilot light.</summary>
    public static Model Flamethrower(Vector pivot, double aim)
    {
        var place = new Place(Turn.Swing(aim), pivot);
        var fuel = Paints.Solid(Palette.RedRamp);
        return new Model()
            .Add(place, Box.Of(-6, -6, 0, 3, 6, 2, fuel), Box.Of(-2, -6, 0, 3, 6, 2, fuel))
            .Add(place, Box.Of(-6, -5, 2, 7, 1, 1, Metal))
            .Add(place, Box.Of(-7, -1, 0, 11, 3, 2, Receiver), Box.Of(4, -1, 0, 7, 2, 2, Metal))
            .Add(place, Box.Of(10, -2, 0, 4, 4, 2, Jacket), Box.Of(14, -1, 0, 1, 2, 2, Muzzle))
            .Add(place, Box.Of(14, -2, 1, 2, 1, 1, Paints.Solid(Palette.FireRamp, Ramp.LightTone)));
    }

    /// <summary>A blue launch tube with steel hoops, a raised sight and a handgrip.</summary>
    public static Model RocketLauncher(Vector pivot, double aim)
    {
        var place = new Place(Turn.Swing(aim), pivot);
        var tube = Paints.Solid(Palette.SkyRamp);
        return new Model()
            .Add(place, Box.Of(-7, -2, 0, 21, 4, 3, tube))
            .Add(place, Box.Of(-8, -3, 0, 3, 6, 3, Muzzle), Box.Of(12, -3, 0, 3, 6, 3, Muzzle))
            .Add(place, Box.Of(5, -2, 3, 2, 4, 1, Metal), Box.Of(1, 2, 1, 3, 2, 2, Metal))
            .Add(place, Box.Of(-1, -5, 0, 3, 3, 2, Receiver));
    }

    /// <summary>A knife in the fist at <paramref name="grip"/>, its blade pointing <paramref name="aim"/> degrees up from forward.</summary>
    public static Model Knife(Vector grip, double aim) =>
        new Model().Add(Held(grip, aim), Box.Of(1, -0.5, 0, 5, 1, 1, Blade));

    /// <summary>
    /// A machete in the fist at <paramref name="grip"/>, its blade pointing <paramref name="aim"/> degrees up from
    /// forward: as long as an arm, two blocks broad, its back dark.
    /// </summary>
    public static Model Machete(Vector grip, double aim) =>
        new Model().Add(
            Held(grip, aim),
            Box.Of(-2, -0.5, 0, 3, 1, 1, Wood),
            Box.Of(1, -1, 0, 1, 2, 1, Metal),
            Box.Of(2, -1, 0, 8, 2, 1, Edge),
            Box.Of(10, 0, 0, 1, 1, 1, Blade));

    /// <summary>
    /// A bazooka turning about <paramref name="pivot"/>, on its bore, and pointing <paramref name="aim"/> degrees up from
    /// forward: a long tube, flared at both ends, a sight on it and a grip under it. Loaded, the red
    /// <paramref name="warhead"/> of its rocket juts out of it.
    /// </summary>
    public static Model Bazooka(Vector pivot, double aim, Paint? warhead)
    {
        var place = new Place(Turn.Swing(aim), pivot);
        var bazooka = new Model();
        if (warhead is not null)
        {
            bazooka.Add(place, Box.Of(10, -1.5, 0, 3, 3, 2, warhead), Box.Of(13, -0.5, 0, 1, 1, 1, warhead));
        }

        return bazooka
            .Add(place, Box.Of(2, -4, 0, 2, 3, 1, Wood))
            .Add(place, Box.Of(-12, -2, 0, 2, 4, 2, Metal), Box.Of(-10, -1.5, 0, 18, 3, 2, Tube), Box.Of(8, -2, 0, 2, 4, 2, Metal))
            .Add(place, Box.Of(3, 1.5, 0, 2, 2, 1, Metal));
    }


    /// <summary>
    /// The streak of a slash on <paramref name="frame"/>, <paramref name="radius"/> pixels from the
    /// <paramref name="shoulder"/> and <paramref name="width"/> wide, sweeping down in front of the face. It is light:
    /// draw it once the frame is outlined.
    /// </summary>
    public static void Trail(Canvas frame, Vector shoulder, int radius, int width = 2)
    {
        var (x, y) = OnScreen(shoulder);
        for (var degrees = -40; degrees <= 10; degrees++)
        {
            var (sin, cos) = Turn.SinCos(degrees);
            for (var ring = 0; ring < width; ring++)
            {
                var reach = radius + ring;
                frame[(int)Math.Floor(x + (reach * cos)), (int)Math.Floor(y + (reach * sin))] =
                    ring == width - 1 ? Palette.White : Palette.Cream;
            }
        }
    }

    /// <summary>
    /// A soldier jolted by the hit that kills him, standing, his arms flung up, his head thrown back, his weapon gone.
    /// </summary>
    public static Model Jolted(Kit kit)
    {
        var chest = Chest(-10);
        return new Model()
            .Add(Place.Origin, Arm(kit, Shoulder(chest, false), 200, -1))
            .Add(Place.Origin, Body(kit, chest, 20))
            .Add(Place.Origin, Legs(kit, new(8), new(-8)))
            .Add(Place.Origin, Arm(kit, Shoulder(chest, true), 150));
    }

    /// <summary>Where a point of a soldier shows on his frames.</summary>
    public static (double X, double Y) OnScreen(Vector point) =>
        (View.Right.Dot(point) + FrameX, View.Down.Dot(point) + FrameY);

    /// <summary>An empty frame of a soldier, <see cref="Size"/> pixels square, its origin in the middle of row <see cref="OriginY"/>.</summary>
    public static Canvas Frame() => new(Size, Size, Size / 2, OriginY);

    /// <summary>A frame of a soldier, as <see cref="Frame()"/> gives it, with <paramref name="model"/> on it, not outlined.</summary>
    public static Canvas Frame(Model model)
    {
        var frame = Frame();
        frame.Draw(model, View, FrameX, FrameY);
        return frame;
    }

    /// <summary>
    /// The frames of a soldier killed, <see cref="FallWidth"/> wide, their origin at <see cref="FallOriginX"/>: he
    /// tips back from <paramref name="body"/>, standing, about the back of his heels, until he lies flat, bounces
    /// once and stays down. <paramref name="drop"/> gives, at each frame by its index, what falls with him, such as his
    /// gun.
    /// </summary>
    public static IReadOnlyList<Canvas> Fall(Model body, Func<int, Model>? drop = null)
    {
        var heel = new Vector(body.Boxes.Min(placed => Corners(placed).Min(corner => corner.X)), 0, 0);
        (double Degrees, double Lift)[] poses = [(0, 0), (30, 0), (60, 0), (90, 0), (90, 1), (90, 0)];
        return [.. poses.Select((pose, index) =>
        {
            var turn = Turn.Swing(pose.Degrees);
            var tipped = new Model().Add(new Place(turn, heel + new Vector(0, pose.Lift, 0) - turn.Apply(heel)), body);
            if (drop is not null)
            {
                tipped.Add(Place.Origin, drop(index));
            }

            var frame = new Canvas(FallWidth, Size, FallOriginX, OriginY);
            frame.Draw(tipped, View, FrameX, FrameY);
            frame.Outline(Palette.Ink);
            return frame;
        })];
    }

    /// <summary>A part in <paramref name="ramp"/>'s <paramref name="tone"/>, carrying <paramref name="pictures"/> in digits, 0 its deepest tone to 4 its brightest.</summary>
    private static Paint Toned(Ramp ramp, int tone, params (Face Face, string[] Rows)[] pictures)
    {
        var key = Enumerable.Range(0, 5).ToDictionary(shade => (char)('0' + shade), shade => new Texel(ramp, shade));
        return pictures.Aggregate(Paints.Solid(ramp, tone), (paint, picture) => paint.With(key, picture.Rows, picture.Face));
    }

    // Where a held thing goes: turned to its aim about the fist, in the fist's layer.
    private static Place Held(Vector grip, double aim) => new(Turn.Swing(aim), grip - new Vector(0, 0, 0.5));

    private static IEnumerable<Vector> Corners(Placed placed)
    {
        var (min, max) = (placed.Box.Min, placed.Box.Max);
        foreach (var x in (double[])[min.X, max.X])
        {
            foreach (var y in (double[])[min.Y, max.Y])
            {
                foreach (var z in (double[])[min.Z, max.Z])
                {
                    yield return placed.Place.Apply(new Vector(x, y, z));
                }
            }
        }
    }

    private static Model Leg(Kit kit, LegPose pose, Vector hip, int shade)
    {
        var hipPlace = new Place(Turn.Swing(pose.Hip), hip);
        var knee = hipPlace.Then(0, -ThighLength, 0, Turn.Swing(-pose.Knee));
        var thigh = kit.Paint(kit.Trousers, (Face.Near, ["yyy", "ttt", "ttt", "ttt", "ttt", "ttT"]));
        var shin = kit.Paint(kit.Trousers, (Face.Near, ["ttT", "ttt", "yyy"]));
        var boot = kit.Paint(kit.Boots, (Face.Near, ["bbbB", "nnnn"]));
        return new Model()
            .Add(hipPlace, shade, Box.Of(-1.5, -ThighLength, 0, 3, ThighLength + 1, 1, thigh))
            .Add(knee, shade, Box.Of(-1.5, -3, 0, 3, 3, 1, shin), Box.Of(-1.5, -ShinLength, 0, 4, 2, 1, boot));
    }

    // The chest: the shirt, a pocket on the flank, the belt and its buckle.
    private static Paint Torso(Kit kit) => kit.Paint(
        kit.Shirt,
        (Face.Near, ["cccccc", "cccccc", "ccxxcc", "ccxxcc", "cccccc", "cccccc", "wwwwWw", "vvvvvv"]),
        (Face.Front, ["ccc", "ccc", "ccc", "ccc", "ccc", "ccc", "wWw", "vvv"]));

    // The face, under the brim, from the back of the head to the nose: the hair, the ear, an eye, a mouth; goggles over
    // the eyes. The top row is under the helmet.
    private static Paint Features(Kit kit) => kit.Paint(
        Palette.SkinRamp,
        (Face.Near,
            kit.Goggles
                ? ["rrsssss", "rrGGGgG", "rzsssss", "rsssszs", "Rssssss"]
                : ["rrsssss", "rrzsses", "rrsssss", "rsssszs", "Rssssss"]),
        (Face.Front, kit.Goggles ? ["sss", "gGg", "sss", "zzz", "sss"] : ["sss", "sss", "sss", "zzz", "sss"]));

    // The helmet: a brim, dark at its rim, under a narrower crown.
    private static Paint Brim(Kit kit) => kit.Paint(
        kit.Helmet, (Face.Near, ["hhhhhhhhh", "jjjjjjjjj"]), (Face.Front, ["hhh", "jjj"]));

    private static Paint Crown(Kit kit) => kit.Paint(kit.Helmet, (Face.Near, ["HHHHHHH", "hhhhhhh"]), (Face.Front, ["HHH", "hhh"]));
}
