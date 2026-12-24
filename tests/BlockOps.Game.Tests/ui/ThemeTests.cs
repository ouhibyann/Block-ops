using System.Linq;
using GdUnit4;
using Godot;
using static GdUnit4.Assertions;

namespace BlockOps.Game.Tests;

/// <summary>
/// The text of the game is pixel art too: the bitmap font of <c>game/art/font/</c>, at whole multiples of its size, so
/// that it stays crisp at every scale. Labels and buttons get it from the theme of their scene, <c>game/ui/Theme.tres</c>.
/// </summary>
[TestSuite]
[RequireGodotRuntime]
public class ThemeTests
{
    private const string FontPath = "res://art/font/font.fnt";
    private const int FontSize = 8;

    [TestCase]
    public void Font_ImportedAsPixelArt()
    {
        var font = GD.Load<FontFile>(FontPath);

        AssertInt(font.FixedSize).IsEqual(FontSize);
        AssertObject(font.FixedSizeScaleMode).IsEqual(TextServer.FixedSizeScaleMode.IntegerOnly);
        AssertObject(font.Antialiasing).IsEqual(TextServer.FontAntialiasing.None);
        AssertBool(font.GenerateMipmaps).IsFalse();
    }

    /// <summary>
    /// Covers the scenes the game makes, and the scenes they instance. They are not in the tree, where a text without
    /// the theme would still find the font of the project, so the test looks for the theme as Godot does: up the
    /// controls that hold the text, to the first with a theme.
    /// </summary>
    [TestCase]
    public void Scenes_EveryLabelAndButton_ShowsTheGameFontAtAWholeMultipleOfItsSize()
    {
        var wrong =
            from scene in GameScenes.All()
            let root = AutoFree(scene.Instantiate())!
            from text in root.FindChildren("*", nameof(Control)).OfType<Control>()
            where text is Label or Button
            let fault = FaultOf(text)
            where fault is not null
            select $"{scene.ResourcePath}: {root.GetPathTo(text)} {fault}";

        AssertString(string.Join("; ", wrong)).IsEmpty();
    }

    /// <summary>What is wrong with the font of <paramref name="text"/>, or null if nothing.</summary>
    private static string? FaultOf(Control text)
    {
        if (text.HasThemeFontOverride("font") || text is Label { LabelSettings: not null })
        {
            return "sets a font of its own";
        }

        var theme = ThemeOf(text);
        if (theme is null || theme.GetFont("font", text.GetClass()).ResourcePath != FontPath)
        {
            return "has no theme with the game font";
        }

        var size = text.HasThemeFontSizeOverride("font_size")
            ? text.Get("theme_override_font_sizes/font_size").AsInt32()
            : theme.GetFontSize("font_size", text.GetClass());
        return size % FontSize == 0 ? null : $"shows the font at size {size}";
    }

    /// <summary>The theme of the closest control with one, from <paramref name="control"/> up its parent controls.</summary>
    private static Theme? ThemeOf(Control control)
    {
        for (var current = control; current is not null; current = current.GetParent() as Control)
        {
            if (current.Theme is not null)
            {
                return current.Theme;
            }
        }

        return null;
    }
}
