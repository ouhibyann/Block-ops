using BlockOps.AssetGen.Godot;
using BlockOps.AssetGen.Imaging;
using BlockOps.AssetGen.Output;

namespace BlockOps.AssetGen.Art;

/// <summary>
/// The game's lettering: a bitmap font of capitals in white strokes a pixel thick, their holes filled and the whole
/// letter outlined in ink, so that the text reads over any background and takes the colour of its label. Capitals stand
/// seven pixels high and most are five wide, a few narrower; the figures are all five wide, so that a number keeps its
/// width as it counts. Small letters are written as capitals. The pen moves on a pixel past a letter's strokes, so that
/// neighbouring letters share the line of ink between them.
/// </summary>
internal static class Lettering
{
    /// <summary>The font, without its extension: a BMFont file, and the page of glyphs next to it.</summary>
    public const string FontPath = "art/font/font";

    /// <summary>Size of the font, in pixels. Godot scales it by whole numbers only, as the project's import settings say.</summary>
    public const int Size = 8;

    /// <summary>Height of a capital, in pixels.</summary>
    public const int CapHeight = 7;

    /// <summary>Rows from the top of a line to its baseline: the capitals and the outline over them.</summary>
    private const int Baseline = CapHeight + 1;

    /// <summary>Height of a line: under the baseline, the tail of a comma and the outline under it.</summary>
    private const int LineHeight = Baseline + 2;

    private const int SpaceAdvance = 4;
    private const char Stroke = '#';
    private const string Sample = "Block Ops: 0123456789 1:15 \u221E x10 (Go!)";

    /// <summary>
    /// The strokes of the characters, a block of them at a time, side by side with a space between: a '#' is a pixel
    /// of stroke. The first row is the top of the capitals, the seventh sits on the baseline, and an eighth, if any,
    /// holds what hangs under the line.
    /// </summary>
    private static readonly (string Characters, string Block)[] Blocks =
    [
        ("ABCDEFGH", """
            .###. ####. .###. ####. ##### ##### .###. #...#
            #...# #...# #...# #...# #.... #.... #...# #...#
            #...# #...# #.... #...# #.... #.... #.... #...#
            ##### ####. #.... #...# ####. ####. #.### #####
            #...# #...# #.... #...# #.... #.... #...# #...#
            #...# #...# #...# #...# #.... #.... #...# #...#
            #...# ####. .###. ####. ##### #.... .###. #...#
            """),
        ("IJKLMNOP", """
            ### ....# #...# #.... #...# #...# .###. ####.
            .#. ....# #..#. #.... ##.## #...# #...# #...#
            .#. ....# #.#.. #.... #.#.# ##..# #...# #...#
            .#. ....# ##... #.... #.#.# #.#.# #...# ####.
            .#. ....# #.#.. #.... #...# #..## #...# #....
            .#. #...# #..#. #.... #...# #...# #...# #....
            ### .###. #...# ##### #...# #...# .###. #....
            """),
        ("QRSTUVWX", """
            .###. ####. .###. ##### #...# #...# #...# #...#
            #...# #...# #...# ..#.. #...# #...# #...# #...#
            #...# #...# #.... ..#.. #...# #...# #...# .#.#.
            #...# ####. .###. ..#.. #...# #...# #.#.# ..#..
            #.#.# #.#.. ....# ..#.. #...# #...# #.#.# .#.#.
            #..#. #..#. #...# ..#.. #...# .#.#. #.#.# #...#
            .##.# #...# .###. ..#.. .###. ..#.. .#.#. #...#
            """),
        ("YZ012345", """
            #...# ##### .###. ..#.. .###. .###. ...#. #####
            #...# ....# #...# .##.. #...# #...# ..##. #....
            .#.#. ...#. #...# ..#.. ....# ....# .#.#. ####.
            ..#.. ..#.. #...# ..#.. ...#. ..##. #..#. ....#
            ..#.. .#... #...# ..#.. ..#.. ....# ##### ....#
            ..#.. #.... #...# ..#.. .#... #...# ...#. #...#
            ..#.. ##### .###. .###. ##### .###. ...#. .###.
            """),
        ("6789?@&$", """
            .###. ##### .###. .###. .###. .###. .##.. ..#..
            #.... ....# #...# #...# #...# #...# #..#. .####
            #.... ...#. #...# #...# ....# #.### #.#.. #.#..
            ####. ..#.. .###. .#### ...#. #.#.# .#... .###.
            #...# ..#.. #...# ....# ..#.. #.### #.#.# ..#.#
            #...# ..#.. #...# ....# ..... #.... #..#. ####.
            .###. ..#.. .###. .###. ..#.. .###. .##.# ..#..
            """),
        ("#%*+/\\=-", """
            .#.#. ##..# ..... ..... ....# #.... .... ....
            .#.#. ##..# ..#.. ..#.. ....# #.... .... ....
            ##### ...#. #.#.# ..#.. ...#. .#... #### ....
            .#.#. ..#.. .###. ##### ..#.. ..#.. .... ####
            ##### .#... #.#.# ..#.. .#... ...#. #### ....
            .#.#. #..## ..#.. ..#.. #.... ....# .... ....
            .#.#. #..## ..... ..... #.... ....# .... ....
            """),
        ("<>^~\"'`!|", """
            ... ... ..#.. ..... #.# # #. # #
            ..# #.. .#.#. ..... #.# # .# # #
            .#. .#. #...# .#... ... . .. # #
            #.. ..# ..... #.#.# ... . .. # #
            .#. .#. ..... ...#. ... . .. # #
            ..# #.. ..... ..... ... . .. . #
            ... ... ..... ..... ... . .. # #
            """),
        ("()[]{}", """
            .# #. ## ## ..# #..
            #. .# #. .# .#. .#.
            #. .# #. .# .#. .#.
            #. .# #. .# #.. ..#
            #. .# #. .# .#. .#.
            #. .# #. .# .#. .#.
            .# #. ## ## ..# #..
            """),
        (".:;,_", """
            . . .. .. .....
            . . .. .. .....
            . # .# .. .....
            . . .. .. .....
            . # .# .. .....
            . . #. .. .....
            # . .. .# .....
            . . .. #. #####
            """),
        ("\u221E", """
            .......
            .......
            .##.##.
            #..#..#
            #..#..#
            .##.##.
            .......
            """),
    ];

    private static readonly Dictionary<char, string[]> Grids = Parse(Blocks);

    public static void AddTo(AssetSet assets) => assets.AddBitmapFont(FontPath, Font(), Sample);

    public static BitmapFont Font()
    {
        var glyphs = new Dictionary<int, Glyph> { [' '] = new(null, SpaceAdvance) };
        foreach (var (character, rows) in Grids)
        {
            glyphs[character] = new Glyph(Letter(rows), rows[0].Length + 1);
        }

        for (var small = 'a'; small <= 'z'; small++)
        {
            glyphs[small] = glyphs[char.ToUpperInvariant(small)];
        }

        return new BitmapFont("Block Ops", Size, LineHeight, Baseline, glyphs);
    }

    /// <summary>
    /// The strokes of <paramref name="character"/> alone, in <paramref name="colour"/>, the top-left corner of the
    /// capitals at the origin: the letters to draw a sign with.
    /// </summary>
    public static Canvas Strokes(char character, Rgba colour) => Strokes(Grids[character], colour);

    /// <summary>
    /// Fills with <paramref name="colour"/> the clear pixels that the strokes on <paramref name="canvas"/> close in, such
    /// as the hole of an O. A clear pixel is closed in unless a path of clear pixels, from one to the next above, below or
    /// to a side, leads from it to the edge of the canvas: strokes a pixel thick touch corner to corner, and the hole stays
    /// shut.
    /// </summary>
    private static void FillHoles(Canvas canvas, Rgba colour)
    {
        var outside = new HashSet<(int X, int Y)>();
        var next = new Queue<(int X, int Y)>();
        for (var row = canvas.Top; row < canvas.Top + canvas.Height; row++)
        {
            next.Enqueue((canvas.Left, row));
            next.Enqueue((canvas.Left + canvas.Width - 1, row));
        }

        for (var column = canvas.Left; column < canvas.Left + canvas.Width; column++)
        {
            next.Enqueue((column, canvas.Top));
            next.Enqueue((column, canvas.Top + canvas.Height - 1));
        }

        while (next.TryDequeue(out var pixel))
        {
            var (x, y) = pixel;
            if (canvas.Contains(x, y) && canvas[x, y].IsClear && outside.Add(pixel))
            {
                next.Enqueue((x - 1, y));
                next.Enqueue((x + 1, y));
                next.Enqueue((x, y - 1));
                next.Enqueue((x, y + 1));
            }
        }

        for (var row = canvas.Top; row < canvas.Top + canvas.Height; row++)
        {
            for (var column = canvas.Left; column < canvas.Left + canvas.Width; column++)
            {
                if (canvas[column, row].IsClear && !outside.Contains((column, row)))
                {
                    canvas[column, row] = colour;
                }
            }
        }
    }

    /// <summary>
    /// A glyph of the font: white strokes, holes filled and an outline all around, corners included, in ink; its origin
    /// is at the pen, on the baseline.
    /// </summary>
    private static Canvas Letter(string[] rows)
    {
        var letter = new Canvas(rows[0].Length + 2, rows.Length + 2, 1, CapHeight + 1);
        letter.Draw(Strokes(rows, Palette.White), 0, -CapHeight);
        FillHoles(letter, Palette.Ink);
        letter.Outline(Palette.Ink, corners: true);
        return letter.Cropped();
    }

    private static Canvas Strokes(string[] rows, Rgba colour)
    {
        var strokes = new Canvas(rows[0].Length, rows.Length);
        for (var row = 0; row < rows.Length; row++)
        {
            for (var column = 0; column < rows[row].Length; column++)
            {
                if (rows[row][column] == Stroke)
                {
                    strokes[column, row] = colour;
                }
            }
        }

        return strokes;
    }

    private static Dictionary<char, string[]> Parse(IEnumerable<(string Characters, string Block)> blocks)
    {
        var grids = new Dictionary<char, string[]>();
        foreach (var (characters, block) in blocks)
        {
            var lines = block.Split('\n', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)
                .Select(line => line.Split(' '))
                .ToList();
            for (var i = 0; i < characters.Length; i++)
            {
                var rows = lines.Select(line => line.Length == characters.Length
                        ? line[i]
                        : throw new InvalidOperationException($"A row of the block of {characters} has {line.Length} glyphs."))
                    .ToArray();
                if (rows.Any(row => row.Length != rows[0].Length))
                {
                    throw new InvalidOperationException($"The rows of {characters[i]} differ in width.");
                }

                grids.Add(characters[i], rows);
            }
        }

        return grids;
    }
}
