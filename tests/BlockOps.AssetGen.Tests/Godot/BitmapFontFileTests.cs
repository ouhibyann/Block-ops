using BlockOps.AssetGen.Godot;
using BlockOps.AssetGen.Imaging;

namespace BlockOps.AssetGen.Tests.Godot;

public class BitmapFontFileTests
{
    [Test]
    public void Write_SpaceAndTwoCharactersSharingAGlyph_WritesBmFontText()
    {
        // A bar standing on the baseline, a pixel right of the pen.
        var bar = new Canvas(2, 3, -1, 3);
        bar.Fill(1, -3, 2, 3, Palette.White);
        var font = new BitmapFont("Test", 4, 5, 4, new Dictionary<int, Glyph>
        {
            ['i'] = new(bar, 4),
            [' '] = new(null, 2),
            ['I'] = new(bar, 4),
        });

        var (page, text) = BitmapFontFile.Write("test.png", font);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(text, Is.EqualTo("""
                info face="Test" size=4 bold=0 italic=0 charset="" unicode=1 stretchH=100 smooth=0 aa=1 padding=0,0,0,0 spacing=2,2 outline=0
                common lineHeight=5 base=4 scaleW=4 scaleH=5 pages=1 packed=0 alphaChnl=0 redChnl=0 greenChnl=0 blueChnl=0
                page id=0 file="test.png"
                chars count=3
                char id=32 x=0 y=0 width=0 height=0 xoffset=0 yoffset=0 xadvance=2 page=0 chnl=15
                char id=73 x=1 y=1 width=2 height=3 xoffset=1 yoffset=1 xadvance=4 page=0 chnl=15
                char id=105 x=1 y=1 width=2 height=3 xoffset=1 yoffset=1 xadvance=4 page=0 chnl=15

                """));
            Assert.That(page.PixelAt(1, 1), Is.EqualTo(Palette.White));
        }
    }
}
