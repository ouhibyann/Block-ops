using BlockOps.AssetGen.Art;

namespace BlockOps.AssetGen.Tests.Art;

public class LetteringTests
{
    [Test]
    public void Font_PrintableAsciiAndInfinity_HaveAGlyphEach()
    {
        var font = Lettering.Font();

        var missing = Enumerable.Range(' ', '~' - ' ' + 1).Append('\u221E')
            .Where(code => !font.Glyphs.ContainsKey(code))
            .Select(code => (char)code);

        Assert.That(missing, Is.Empty);
    }

    [Test]
    public void Font_SmallLetters_AreWrittenAsCapitals()
    {
        var font = Lettering.Font();

        var own = Enumerable.Range('a', 26)
            .Where(code => !ReferenceEquals(font.Glyphs[code], font.Glyphs[char.ToUpperInvariant((char)code)]))
            .Select(code => (char)code);

        Assert.That(own, Is.Empty);
    }

    [Test]
    public void Font_Figures_AllMoveThePenAlike()
    {
        var font = Lettering.Font();

        var advances = Enumerable.Range('0', 10).Select(code => font.Glyphs[code].Advance).Distinct();

        Assert.That(advances, Has.Exactly(1).Items);
    }
}
