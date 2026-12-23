using BlockOps.AssetGen.Imaging;
using BlockOps.Core.Weapons;

namespace BlockOps.AssetGen.Art;

/// <summary>What a soldier wears: his helmet and uniform tell his side, and goggles hide an enemy's eyes.</summary>
internal sealed record Uniform(Ramp Helmet, Ramp Shirt, Ramp Trousers, Ramp Boots, bool Goggles = false);

/// <summary>
/// What the arms do on a torso being drawn: the far arm, drawn before the body; the near one, drawn after the body is
/// outlined, with an outline of its own; and an effect such as the trail of a slash, drawn last, not outlined.
/// </summary>
internal sealed record Arms(Action<Canvas> Far, Action<Canvas> Near, Action<Canvas>? Effect = null);

/// <summary>
/// Where a leg goes, from its hip under the pelvis: the knee, then the ankle, the last row of the trousers, with the
/// boot under it. Rows count up from the feet, negative, as on a frame.
/// </summary>
internal readonly record struct Leg(int HipX, int KneeX, int KneeY, int AnkleX, int AnkleY)
{
    /// <summary>The leg <paramref name="dx"/> pixels forward of where it is.</summary>
    public Leg Shifted(int dx) => new(HipX + dx, KneeX + dx, KneeY, AnkleX + dx, AnkleY);
}

/// <summary>
/// Draws the soldiers, facing right, on frames of <see cref="Size"/> pixels square whose origin is between the feet, on
/// the ground: the trooper and the enemies share these parts, in other colours. Standing, a soldier is 30 pixels high,
/// the height of his body shape, and 12 wide: studs on top of his helmet, then a square head, a chest with a belt, and
/// the legs. Crouching, he is 14 pixels high: his head down between his shoulders, his gun at his chin, his legs folded
/// under him. The body is drawn first, then outlined all around at once, then the near arm over it, outlined on its
/// own, so that each edge gets one line.
/// </summary>
internal static class Figure
{
    /// <summary>Side of a frame, in pixels.</summary>
    public const int Size = 32;

    /// <summary>Row of the chin, standing.</summary>
    public const int Chin = -21;

    /// <summary>Row of the chin, crouching.</summary>
    public const int CrouchingChin = -3;

    /// <summary>Top row of the chest, standing; the belt ends it.</summary>
    public const int ChestTop = -20;

    /// <summary>Top row of the belt, two rows high, standing.</summary>
    public const int Belt = -12;

    /// <summary>Rows the arms move down by, crouching: the shoulders drop from the chest to the chin.</summary>
    public const int CrouchDrop = 12;

    /// <summary>Width of a frame of a soldier falling: he tips back, the length of his body behind his feet.</summary>
    public const int FallWidth = 64;

    /// <summary>Column of the origin of a frame of a soldier falling.</summary>
    public const int FallOriginX = 44;

    /// <summary>Row of the hips, just under the pelvis.</summary>
    private const int Hips = -9;

    private const int NearHip = 2;
    private const int FarHip = -2;

    /// <summary>The trooper's colours: olive drab, from his helmet to his trousers.</summary>
    public static readonly Uniform Trooper =
        new(Palette.OliveRamp, Palette.OliveRamp, Palette.OliveRamp, Palette.BrownRamp);

    /// <summary>The Rifleman's colours: a red helmet over goggles and a tan uniform.</summary>
    public static readonly Uniform Rifleman =
        new(Palette.RedRamp, Palette.TanRamp, Palette.TanRamp, Palette.GreyRamp, Goggles: true);

    /// <summary>The legs standing, feet apart.</summary>
    public static readonly (Leg Near, Leg Far) Standing =
        (new Leg(NearHip, 2, -6, 3, -3), new Leg(FarHip, -2, -6, -3, -3));

    /// <summary>The legs in the air, going up: the near knee tucked up.</summary>
    public static readonly (Leg Near, Leg Far) Jumping =
        (new Leg(NearHip, 5, -8, 4, -5), new Leg(FarHip, -3, -6, -4, -4));

    /// <summary>The legs in the air, coming down: both stretched for the landing.</summary>
    public static readonly (Leg Near, Leg Far) Falling =
        (new Leg(NearHip, 3, -6, 5, -4), new Leg(FarHip, -3, -6, -5, -3));

    /// <summary>
    /// One leg through a stride, from the hip: the foot lands in front, carries the body, pushes off behind, lifts, and
    /// swings forward again. The far leg runs half a stride apart.
    /// </summary>
    private static readonly (int KneeDx, int KneeY, int AnkleDx, int AnkleY)[] Stride =
    [
        (3, -7, 5, -3),
        (1, -6, 0, -3),
        (-1, -6, -4, -3),
        (-2, -6, -5, -4),
        (2, -8, -1, -6),
        (4, -9, 4, -6),
    ];

    /// <summary>
    /// One leg through a walking step, shorter than a stride: the heel lands in front, the foot carries the body and
    /// pushes off behind, then passes low under the body and reaches forward. A foot is always on the ground.
    /// </summary>
    private static readonly (int KneeDx, int KneeY, int AnkleDx, int AnkleY)[] Step =
    [
        (2, -6, 3, -3),
        (1, -6, 0, -3),
        (-1, -6, -3, -3),
        (-1, -6, -4, -4),
        (1, -7, -1, -5),
        (3, -7, 3, -4),
    ];

    /// <summary>How many frames a stride takes, both legs.</summary>
    public static int StrideFrames => Stride.Length;

    /// <summary>How many frames a walking step takes, both legs.</summary>
    public static int StepFrames => Step.Length;

    /// <summary>A blank frame.</summary>
    public static Canvas Frame() => new(Size, Size, Size / 2, Size);

    /// <summary>
    /// Draws onto <paramref name="canvas"/> what <paramref name="draw"/> draws, outlined on its own, so that it stands
    /// out from what it covers: an arm across the chest. It goes <paramref name="dy"/> rows down. Draw it after
    /// outlining what it covers, which would otherwise outline its outline again.
    /// </summary>
    public static void Layer(Canvas canvas, Action<Canvas> draw, int dy = 0)
    {
        var layer = new Canvas(canvas.Width, canvas.Height, canvas.OriginX, canvas.OriginY);
        draw(layer);
        layer.Outline(Palette.Ink);
        canvas.Draw(layer, 0, dy);
    }

    /// <summary>The shades of a material on the far side of the body, out of the light.</summary>
    public static Ramp Far(this Ramp ramp) => new(Palette.Ink, ramp.Dark, ramp.Mid, ramp.Light);

    /// <summary>The legs at frame <paramref name="frame"/> of a stride.</summary>
    public static (Leg Near, Leg Far) Striding(int frame) =>
        (Moving(Stride, NearHip, frame), Moving(Stride, FarHip, frame + (Stride.Length / 2)));

    /// <summary>The legs at frame <paramref name="frame"/> of a walking step.</summary>
    public static (Leg Near, Leg Far) Walking(int frame) =>
        (Moving(Step, NearHip, frame), Moving(Step, FarHip, frame + (Step.Length / 2)));

    /// <summary>
    /// Draws a head, its chin on row <paramref name="chin"/>, its middle between columns <paramref name="x"/> - 1 and
    /// <paramref name="x"/>: a square face under a helmet, the helmet's brim sticking out a pixel each way, studs on top.
    /// </summary>
    public static void Head(Canvas canvas, Uniform uniform, int x, int chin)
    {
        var top = chin - 5;
        canvas.Fill(x - 5, top, 10, 6, Palette.Skin);
        canvas.Fill(x - 5, top, 10, 1, Palette.SkinDark);
        canvas.Fill(x + 4, top, 1, 6, Palette.SkinDark);
        if (uniform.Goggles)
        {
            canvas.Fill(x - 5, top + 1, 10, 1, Palette.GreyDark);
            canvas.Fill(x, top + 1, 5, 2, Palette.Ink);
            canvas[x + 2, top + 1] = Palette.GreyLight;
        }
        else
        {
            canvas.Fill(x + 2, top + 1, 1, 2, Palette.Ink);
        }

        var brim = top - 1;
        canvas.Brick(x - 6, brim - 3, 12, 3, uniform.Helmet);
        canvas.Fill(x - 7, brim, 14, 1, uniform.Helmet.Mid);
        canvas[x - 7, brim] = uniform.Helmet.Dark;
        canvas[x + 6, brim] = uniform.Helmet.Dark;
        canvas.Fill(x - 6, brim - 4, 12, 1, uniform.Helmet.Dark);
        canvas.StudRow(x - 5, brim - 4, 12, uniform.Helmet, 4);
    }

    /// <summary>
    /// Draws a chest from row <paramref name="top"/> down to the belt, two rows from row <paramref name="belt"/>, with a
    /// strap across it from the back shoulder.
    /// </summary>
    public static void Chest(Canvas canvas, Uniform uniform, int x, int top, int belt)
    {
        canvas.Brick(x - 6, top, 12, belt - top, uniform.Shirt);
        canvas.Line(x - 5, top + 1, x + 2, belt - 1, uniform.Shirt.Dark);
        canvas.Fill(x - 6, belt, 12, 1, Palette.Brown);
        canvas.Fill(x - 6, belt + 1, 12, 1, Palette.BrownDark);
        canvas.Fill(x + 2, belt, 2, 2, Palette.GreyLight);
    }

    /// <summary>Draws the legs, standing or in the air, and the pelvis they hang from.</summary>
    public static void Legs(Canvas canvas, Uniform uniform, (Leg Near, Leg Far) legs)
    {
        DrawLeg(canvas, legs.Far, uniform.Trousers.Far(), uniform.Boots.Far());
        canvas.Brick(-5, Hips - 2, 10, 3, uniform.Trousers);
        DrawLeg(canvas, legs.Near, uniform.Trousers, uniform.Boots);
    }

    /// <summary>
    /// Draws the legs folded under a crouching body: the thighs flat, a boot showing in front and the other behind,
    /// <paramref name="shuffle"/> pixels apart from where they rest, as the legs shuffle along.
    /// </summary>
    public static void FoldedLegs(Canvas canvas, Uniform uniform, int shuffle)
    {
        Boot(canvas, -6 - shuffle, -2, uniform.Boots.Far());
        canvas.Brick(-6, -4, 11, 3, uniform.Trousers);
        Boot(canvas, 4 + shuffle, -2, uniform.Boots);
    }

    /// <summary>
    /// Draws an arm, a sleeve from the shoulder to a fist, a block of skin three pixels square centred on
    /// (<paramref name="fistX"/>, <paramref name="fistY"/>). The far arm is in the shade.
    /// </summary>
    public static void Arm(Canvas canvas, Ramp shirt, bool far, int shoulderX, int shoulderY, int fistX, int fistY)
    {
        canvas.Limb(shoulderX, shoulderY, fistX, fistY, 3, far ? shirt.Far() : shirt);
        canvas.Fill(fistX - 1, fistY - 1, 3, 3, far ? Palette.SkinDark : Palette.Skin);
        canvas.Fill(fistX - 1, fistY + 1, 3, 1, Palette.SkinDark);
    }

    /// <summary>
    /// Draws a pistol in the fist centred on (<paramref name="fistX"/>, <paramref name="fistY"/>), its barrel two pixels
    /// thick. Its muzzle is two pixels past the fist's edge plus four of barrel: the trooper's markers sit there.
    /// </summary>
    public static void Pistol(Canvas canvas, int fistX, int fistY, Aim aim)
    {
        switch (aim)
        {
            case Aim.Forward:
                canvas.Slab(fistX + 2, fistY, 4, 2, Palette.GreyRamp);
                canvas.Fill(fistX, fistY + 2, 2, 1, Palette.GreyDark);
                break;
            case Aim.Up:
                Barrel(canvas, fistX, fistY - 6, 5);
                break;
            case Aim.Down:
                Barrel(canvas, fistX, fistY + 2, 6);
                break;
        }
    }

    /// <summary>
    /// Draws a rifle along a line from its butt at (<paramref name="buttX"/>, <paramref name="buttY"/>) to its muzzle at
    /// (<paramref name="muzzleX"/>, <paramref name="muzzleY"/>): a wooden stock, the steel barrel.
    /// </summary>
    public static void Rifle(Canvas canvas, int buttX, int buttY, int muzzleX, int muzzleY)
    {
        var stockX = buttX + ((muzzleX - buttX) * 2 / 5);
        var stockY = buttY + ((muzzleY - buttY) * 2 / 5);
        canvas.Line(stockX, stockY, muzzleX, muzzleY, Palette.GreyDark, 2);
        canvas.Line(stockX, stockY - 1, muzzleX, muzzleY - 1, Palette.Grey);
        canvas.Line(buttX, buttY, stockX, stockY, Palette.Brown, 2);
        canvas.Line(buttX, buttY + 1, stockX, stockY + 1, Palette.BrownDark);
    }

    /// <summary>Draws a knife's blade from the fist, along (<paramref name="dx"/>, <paramref name="dy"/>).</summary>
    public static void Knife(Canvas canvas, int fistX, int fistY, int dx, int dy, int length = 4)
    {
        var startX = fistX + (2 * dx);
        var startY = fistY + (2 * dy);
        canvas.Line(startX, startY, startX + (dx * (length - 1)), startY + (dy * (length - 1)), Palette.Steel);
        canvas[startX, startY] = Palette.GreyLight;
    }

    /// <summary>
    /// Draws the trail of a slash: an arc around (<paramref name="cx"/>, <paramref name="cy"/>) from one angle to the
    /// other, clockwise in degrees from straight ahead, bright on its outer edge.
    /// </summary>
    public static void Swoosh(Canvas canvas, double cx, double cy, double radius, double from, double to)
    {
        for (var degrees = from; degrees <= to; degrees += 2)
        {
            var (sin, cos) = Math.SinCos(degrees * Math.PI / 180);
            canvas[(int)Math.Floor(cx + ((radius - 1) * cos)), (int)Math.Floor(cy + ((radius - 1) * sin))] = Palette.Cream;
        }

        for (var degrees = from; degrees <= to; degrees += 2)
        {
            var (sin, cos) = Math.SinCos(degrees * Math.PI / 180);
            canvas[(int)Math.Floor(cx + (radius * cos)), (int)Math.Floor(cy + (radius * sin))] = Palette.White;
        }
    }

    /// <summary>A grenade, three pixels square, its top-left corner at (<paramref name="x"/>, <paramref name="y"/>).</summary>
    public static void Grenade(Canvas canvas, int x, int y)
    {
        canvas.Fill(x, y, 3, 3, Palette.OliveDark);
        canvas[x, y] = Palette.Olive;
        canvas[x + 1, y - 1] = Palette.GreyLight;
    }

    /// <summary>
    /// The whole body of a soldier jolted by the hit that kills him, arms flung up, his gun gone; not outlined. The
    /// arms barely cross the body, and go without outlines of their own.
    /// </summary>
    public static Canvas Jolted(Uniform uniform)
    {
        var frame = Frame();
        Legs(frame, uniform, Standing);
        Arm(frame, uniform.Shirt, true, -3, -18, -8, -24);
        Chest(frame, uniform, 0, ChestTop, Belt);
        Head(frame, uniform, 0, Chin);
        Arm(frame, uniform.Shirt, false, 1, -18, 6, -27);
        return frame;
    }

    /// <summary>
    /// The frames of a soldier killed: he jolts, tips back around his back heel until he lies flat, bounces once and
    /// stays down. <paramref name="body"/> is the jolted body standing, not outlined; the frames are
    /// <see cref="FallWidth"/> wide, their origin at <see cref="FallOriginX"/>. <paramref name="drop"/> draws, on each
    /// frame by its index, what falls with him, such as his gun, before the frame is outlined.
    /// </summary>
    public static IReadOnlyList<Canvas> Fall(Canvas body, Action<Canvas, int>? drop = null)
    {
        // The back heel: the back end of the boots, on the two rows above the ground.
        var heel = body.Left;
        while (heel < 0 && body[heel, -1].IsClear && body[heel, -2].IsClear)
        {
            heel++;
        }

        (double Degrees, int Lift)[] poses = [(0, 0), (-30, 0), (-60, 0), (-90, 0), (-90, 1), (-90, 0)];
        return [.. poses.Select((pose, index) => Tipped(body, heel, pose.Degrees, pose.Lift, frame => drop?.Invoke(frame, index)))];
    }

    /// <summary>
    /// Outlines <paramref name="frame"/>, except along the row of the waist under the chest, from column
    /// <paramref name="left"/> to <paramref name="right"/>: the chest is drawn over the legs, and may bob a pixel up and
    /// down above them.
    /// </summary>
    public static void OutlineAboveWaist(Canvas frame, int waistRow, int left, int right) =>
        frame.Outline(Palette.Ink, (x, y) => y == waistRow && x >= left && x <= right);

    private static Leg Moving((int KneeDx, int KneeY, int AnkleDx, int AnkleY)[] cycle, int hip, int frame)
    {
        var (kneeDx, kneeY, ankleDx, ankleY) = cycle[frame % cycle.Length];
        return new Leg(hip, hip + kneeDx, kneeY, hip + ankleDx, ankleY);
    }

    private static void DrawLeg(Canvas canvas, Leg leg, Ramp trousers, Ramp boots)
    {
        canvas.Limb(leg.HipX, Hips, leg.KneeX, leg.KneeY, 4, trousers);
        canvas.Limb(leg.KneeX, leg.KneeY, leg.AnkleX, leg.AnkleY, 4, trousers);
        Boot(canvas, leg.AnkleX, leg.AnkleY + 1, boots);
    }

    /// <summary>Draws a boot two rows high from row <paramref name="y"/>, its toe a pixel forward of the leg.</summary>
    private static void Boot(Canvas canvas, int x, int y, Ramp boots)
    {
        canvas.Fill(x - 2, y, 5, 1, boots.Mid);
        canvas[x - 2, y] = boots.Light;
        canvas.Fill(x - 2, y + 1, 5, 1, boots.Dark);
    }

    /// <summary>A barrel two pixels across, its top-left corner at (<paramref name="x"/>, <paramref name="y"/>), upright.</summary>
    private static void Barrel(Canvas canvas, int x, int y, int length)
    {
        canvas.Fill(x, y, 1, length, Palette.GreyLight);
        canvas.Fill(x + 1, y, 1, length, Palette.Grey);
    }

    private static Canvas Tipped(Canvas body, int heel, double degrees, int lift, Action<Canvas> drop)
    {
        var frame = new Canvas(FallWidth, Size, FallOriginX, Size);
        frame.Draw(body.Turned(degrees, heel, 0, FallWidth, Size, FallOriginX, Size), 0, -lift);
        drop(frame);
        frame.Outline(Palette.Ink);
        return frame;
    }
}
