using System.Globalization;
using System.Text;
using BlockOps.AssetGen.Imaging;

namespace BlockOps.AssetGen.Godot;

/// <summary>
/// A character of a bitmap font: its image, drawn with its origin at the pen on the baseline, or none for a space; and
/// how many pixels it moves the pen on.
/// </summary>
internal sealed record Glyph(Canvas? Image, int Advance);

/// <summary>
/// A bitmap font of one size, in pixels: its glyphs by code point, on lines <paramref name="LineHeight"/> pixels high
/// whose baseline is <paramref name="Baseline"/> pixels down from their top.
/// </summary>
internal sealed record BitmapFont(
    string Face, int Size, int LineHeight, int Baseline, IReadOnlyDictionary<int, Glyph> Glyphs)
{
    /// <summary>
    /// <paramref name="text"/> written on one line, the pen starting at the origin, on the baseline, as Godot writes it.
    /// A character the font lacks is left out.
    /// </summary>
    public Canvas Render(string text)
    {
        var glyphs = text.EnumerateRunes()
            .Select(rune => Glyphs.GetValueOrDefault(rune.Value))
            .OfType<Glyph>()
            .ToList();
        var line = new Canvas(Math.Max(1, glyphs.Sum(glyph => glyph.Advance) + 1), LineHeight, 1, Baseline);
        var pen = 0;
        foreach (var glyph in glyphs)
        {
            if (glyph.Image is not null)
            {
                line.Draw(glyph.Image, pen);
            }

            pen += glyph.Advance;
        }

        return line;
    }
}

/// <summary>
/// Writes a bitmap font in the text format of AngelCode's BMFont, which Godot imports as a FontFile: a page holding the
/// glyphs, packed as a sprite sheet is, sixteen to a row, and a .fnt file telling where each glyph is on the page and
/// how it sits on the line. The page is in colour, so the glyphs keep their own colours, which Godot multiplies by a
/// label's font colour.
/// </summary>
internal static class BitmapFontFile
{
    private const int GlyphsPerRow = 16;

    /// <summary>
    /// The page of <paramref name="font"/>, and its .fnt file, which looks for the page at <paramref name="pageFile"/>,
    /// relative to itself.
    /// </summary>
    public static (Canvas Page, string Text) Write(string pageFile, BitmapFont font)
    {
        var codes = font.Glyphs.Keys.Order().ToList();
        var drawn = codes.Where(code => font.Glyphs[code].Image is not null).ToList();
        var page = SpriteSheet.Pack([.. drawn.Select(code => font.Glyphs[code].Image!).Chunk(GlyphsPerRow)]);

        var text = new StringBuilder();
        text.Append(CultureInfo.InvariantCulture, $"info face=\"{font.Face}\" size={font.Size} bold=0 italic=0 charset=\"\" unicode=1 stretchH=100 smooth=0 aa=1 padding=0,0,0,0 spacing=2,2 outline=0\n");
        text.Append(CultureInfo.InvariantCulture, $"common lineHeight={font.LineHeight} base={font.Baseline} scaleW={page.Image.Width} scaleH={page.Image.Height} pages=1 packed=0 alphaChnl=0 redChnl=0 greenChnl=0 blueChnl=0\n");
        text.Append(CultureInfo.InvariantCulture, $"page id=0 file=\"{pageFile}\"\n");
        text.Append(CultureInfo.InvariantCulture, $"chars count={codes.Count}\n");
        foreach (var code in codes)
        {
            var image = font.Glyphs[code].Image;
            var index = drawn.IndexOf(code);
            var (region, xOffset, yOffset) = image is null
                ? (default(Region), 0, 0)
                : (page.Regions[page.FrameRegions[index / GlyphsPerRow][index % GlyphsPerRow]],
                    image.Left,
                    image.Top + font.Baseline);
            text.Append(CultureInfo.InvariantCulture, $"char id={code} x={region.X} y={region.Y} width={region.Width} height={region.Height} xoffset={xOffset} yoffset={yOffset} xadvance={font.Glyphs[code].Advance} page=0 chnl=15\n");
        }

        return (page.Image, text.ToString());
    }
}
