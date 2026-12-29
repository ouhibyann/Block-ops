using BlockOps.AssetGen.Godot;
using BlockOps.AssetGen.Imaging;
using BlockOps.AssetGen.Output;

namespace BlockOps.AssetGen.Art;

/// <summary>The captives and the cage in front of them, both drawn from the same point on the ground.</summary>
internal static class Animals
{
    public const string Path = "art/animals/animals";
    public const string CagePath = "art/animals/cage";

    private static readonly Paint Cream = Paints.Solid(Palette.CreamRamp, Ramp.LightTone);
    private static readonly Paint Charcoal = Paints.Solid(Palette.GreyRamp, Ramp.DarkTone);
    private static readonly Paint Silver = Paints.Solid(Palette.SteelRamp);
    private static readonly Paint Russet = Paints.Solid(Palette.FireRamp, Ramp.DarkTone);
    private static readonly Paint Ginger = Paints.Solid(Palette.FireRamp);
    private static readonly Paint Blue = Paints.Solid(new Ramp(
        Palette.GreyDark, Palette.SkyDeep, Palette.SkyDark, Palette.Sky, Palette.SkyLight));
    private static readonly Paint Ink = Paints.Solid(Ramp.Flat(Palette.Ink));

    private static readonly Dictionary<char, Texel> Markings = new()
    {
        ['c'] = new(Palette.CreamRamp, Ramp.LightTone),
        ['p'] = new(Palette.RedRamp, Ramp.ShineTone),
        ['d'] = new(Palette.GreyRamp),
        ['b'] = new(Palette.SkyRamp, Ramp.DeepTone),
    };

    // Lift raises the whole animal. The head nods independently; the ears, tail or wing flick in reply.
    private readonly record struct Pose(int Lift, int Nod = 0, int Flick = 0, int Reach = 0, bool Blink = false);

    public static void AddTo(AssetSet assets)
    {
        var animations = new List<Animation>();
        Pair("rabbit", Rabbit);
        Pair("raccoon", Raccoon);
        Pair("bluebird", Bluebird, flies: true);
        Pair("squirrel", Squirrel);
        assets.AddSpriteFrames(Path, animations);
        assets.AddSpriteFrames(CagePath,
        [
            Animation.Of("bars", 1, false, Cage(worn: false)),
            Animation.Of("worn", 1, false, Cage(worn: true)),
        ]);

        void Pair(string name, Func<Pose, Model> animal, bool flies = false)
        {
            Canvas Draw(Pose pose) => Portrait(animal(pose), pose);

            // Feet on the sill. A look up, a twitch, then a quick blink.
            animations.Add(new Animation(name, 10, true,
            [
                new(Draw(new(3)), 6),
                new(Draw(new(3, 1)), 3),
                new(Draw(new(3, 1, 1)), 2),
                new(Draw(new(3, 1)), 4),
                new(Draw(new(3, Blink: true))),
                new(Draw(new(3, Flick: -1)), 2),
            ]));
            Pose[] escape = flies
                ? [new(4, 0, 1), new(5), new(6, 1, -1), new(6, 1), new(5, 0, 1)]
                : [new(0, -1), new(2, 1, -1, 1), new(5, 1, -1, 2), new(6, 0, 0, 2), new(4, 0, 1, 1), new(1, 0, 1)];
            animations.Add(Animation.Of(name + "_free", 12, true, escape.Select(Draw)));
        }
    }

    private static Canvas Draw(Model model)
    {
        var frame = new Canvas(40, 40, 20, 36);
        Scenery.Draw(frame, model);
        frame.Outline(Palette.Ink);
        return frame;
    }

    private static Canvas Portrait(Model animal, Pose pose)
    {
        var frame = Draw(new Model().Add(Place.At(0, pose.Lift, 0), animal));
        // Keep the catchlight out of the shadow of the ears.
        var y = -9 - pose.Nod - pose.Lift;
        if (pose.Blink)
        {
            frame.Fill(2, y + 1, 3, 1, Palette.Ink);
        }
        else
        {
            frame.Fill(2, y, 2, 3, Palette.Ink);
            frame[3, y] = Palette.White;
        }

        return frame;
    }

    private static Model Mammal(Pose pose, Paint fur, Paint face, Paint ear, int height, Paint nose)
    {
        var head = Place.At(0, pose.Nod, 0);
        return new Model()
            .Add(
                Place.Origin,
                Scenery.Block(-5, -7, 7, 5, fur, recess: 1, depth: 3),
                Scenery.Block(2, -6, 2, 4, Cream, recess: 1, depth: 2))
            .Add(Place.Origin, Scenery.Block(-5, -5, 4, 4, fur, depth: 2))
            .Add(
                Place.Origin,
                Scenery.Block(-5 - pose.Reach, -2, 4, 2, fur, depth: 2),
                Scenery.Block(1 + pose.Reach, -3, 3, 3, fur, depth: 1))
            .Add(
                head,
                Scenery.Block(-2, -11, 7, 7, face, depth: 3),
                Scenery.Block(4, -6, 2, 2, Cream, depth: 2),
                Scenery.Block(6, -7, 1, 1, nose, depth: 1))
            .Add(
                head,
                Scenery.Block(-3 + pose.Flick, -11 - height, 3, height, ear, depth: 1),
                Scenery.Block(0, -10 - height, 3, height - 1, ear, recess: 2, depth: 1));
    }

    private static Model Rabbit(Pose pose)
    {
        var face = Cream.With(Markings, ["", "", "", "", "  pp"], Face.Near);
        var ear = Cream.With(Markings, ["", " p", " p", " p"], Face.Near);
        return Mammal(pose, Cream, face, ear, 5, Paints.Solid(Palette.RedRamp, Ramp.LightTone))
            .Add(Place.Origin, Scenery.Block(-8, -6 - pose.Flick, 3, 3, Cream, depth: 2));
    }

    private static Model Raccoon(Pose pose)
    {
        var mask = Silver.With(Markings,
            ["", "   cccc", "  ddddd", " dddddd", " dddddd", "  ccccc", "    ccc"], Face.Near);
        var ear = Charcoal.With(Markings, ["", " c"], Face.Near);
        var tail = Charcoal.With(Markings, ["", "", "ccc", "ccc", "", "", "ccc"], Face.Near, Face.Front);
        return Mammal(pose, Silver, mask, ear, 3, Ink)
            .Add(
                Place.Origin,
                Scenery.Block(-9, -10 - pose.Flick, 3, 7, tail, depth: 2),
                Scenery.Block(-9, -5, 5, 3, Charcoal, depth: 2));
    }

    private static Model Squirrel(Pose pose)
    {
        var face = Russet.With(Markings, ["", "", "", "", "  cc", " cccccc", "  ccccc"], Face.Near);
        var ear = Russet.With(Markings, ["", " p"], Face.Near);
        // A great brush curled over the back, tipped with cream.
        return Mammal(pose, Russet, face, ear, 3, Ink)
            .Add(
                Place.Origin,
                Scenery.Block(-9, -6, 5, 4, Russet, depth: 2),
                Scenery.Block(-10, -12 - pose.Flick, 4, 7 + pose.Flick, Ginger, depth: 2),
                Scenery.Block(-9, -14 - pose.Flick, 5, 4, Ginger, depth: 2),
                Scenery.Block(-5, -13 - pose.Flick, 2, 3, Cream, depth: 1));
    }

    private static Model Bluebird(Pose pose)
    {
        var bib = Blue.With(Markings, ["", "", "", "", "   cccc", "  ccccc", " cccccc"], Face.Near);
        var wing = Blue.With(Markings, ["", "", "bb b", "bbbb"], Face.Near);
        var bill = Paints.Solid(Palette.FireRamp, Ramp.LightTone);
        return new Model()
            .Add(
                Place.Origin,
                Scenery.Block(-5, -7, 6, 5, Blue, recess: 1, depth: 3),
                Scenery.Block(1, -6, 3, 4, Cream, recess: 1, depth: 2),
                Scenery.Block(-10, -7 + pose.Flick, 6, 2, Blue, recess: 1, depth: 2),
                Scenery.Block(-2, -2, 2, 2, Ginger, depth: 1),
                Scenery.Block(2, -2, 2, 2, Ginger, depth: 1))
            .Add(
                Place.At(0, pose.Nod, 0),
                Scenery.Block(-2, -11, 7, 7, bib, depth: 3),
                Scenery.Block(-3, -13, 3, 2, Blue, recess: 1, depth: 1),
                Scenery.Block(0, -12, 2, 1, Blue, recess: 1, depth: 1),
                Scenery.Block(5, -7, 3, 2, bill, depth: 1))
            .Add(
                Place.Origin,
                Scenery.Block(-5, -7 - pose.Flick, 5, 4, wing, depth: 1),
                Scenery.Block(-7, -7 - (3 * pose.Flick), 3, 4, wing, depth: 1),
                Scenery.Block(-8, -6 - (4 * pose.Flick), 2, 2, Blue, depth: 1));
    }

    private static Canvas Cage(bool worn)
    {
        var frame = Draw(new Model()
            .Add(
                Place.Origin,
                Scenery.Block(-12, -24, 22, 2, Silver, depth: 2),
                Scenery.Block(-12, -2, 23, 2, Silver, depth: 1))
            .Add(
                Place.Origin,
                Scenery.Block(-12, -22, 1, 20, Silver, depth: 1),
                Scenery.Block(9, -22, 1, 20, Silver, depth: 2)));

        // A single lit edge and its shadow leave the face visible between the bars.
        for (var y = -22; y < -2; y++)
        {
            if (!worn || y < -17 || y >= -8)
            {
                var bend = worn ? Math.Min(y + 22, -3 - y) / 2 : 0;
                Bar(-6 - bend, y);
                Bar(-1 + bend, y);
            }
        }

        foreach (var x in new[] { -11, 8 })
        {
            frame[x, -24] = frame[x, -2] = Palette.White;
            frame[x, -23] = frame[x, -1] = Palette.GreyDark;
        }

        if (!worn)
        {
            var brass = Paints.Solid(Palette.FireRamp, Ramp.LightTone);
            var padlock = Draw(new Model().Add(
                Place.Origin,
                Scenery.Block(-3, -8, 1, 2, Silver, depth: 1),
                Scenery.Block(0, -8, 1, 2, Silver, depth: 1),
                Scenery.Block(-3, -9, 4, 1, Silver, depth: 1),
                Scenery.Block(-4, -6, 5, 4, brass, depth: 1)));
            padlock.Fill(-2, -5, 1, 2, Palette.Ink);
            frame.Draw(padlock, -1, 0);
        }

        return frame;

        void Bar(int x, int y)
        {
            frame[x, y] = y switch
            {
                -22 or -21 or -3 => Palette.Grey,
                -18 or -17 or -8 => Palette.White,
                _ => Palette.Steel,
            };
            frame[x + 1, y] = Palette.Ink;
        }
    }
}
