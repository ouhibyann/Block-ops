using System.Globalization;
using System.Text;

namespace BlockOps.AssetGen.Godot;

/// <summary>
/// Writes a SpriteFrames resource in Godot's text format, each frame an AtlasTexture cut from one sheet. The texture is
/// referred to by path only, without a UID, as the scenes of the repository do.
/// </summary>
internal static class SpriteFramesFile
{
    private const string SheetId = "1_sheet";

    public static string Write(string sheetPath, SpriteSheet sheet, IReadOnlyList<Animation> animations)
    {
        var text = new StringBuilder();
        text.Append(CultureInfo.InvariantCulture, $"[gd_resource type=\"SpriteFrames\" load_steps={sheet.Regions.Count + 2} format=3]\n\n");
        text.Append(CultureInfo.InvariantCulture, $"[ext_resource type=\"Texture2D\" path=\"{sheetPath}\" id=\"{SheetId}\"]\n\n");
        for (var i = 0; i < sheet.Regions.Count; i++)
        {
            var region = sheet.Regions[i];
            text.Append(CultureInfo.InvariantCulture, $"[sub_resource type=\"AtlasTexture\" id=\"{AtlasId(i)}\"]\n");
            text.Append(CultureInfo.InvariantCulture, $"atlas = ExtResource(\"{SheetId}\")\n");
            text.Append(CultureInfo.InvariantCulture, $"region = Rect2({region.X}, {region.Y}, {region.Width}, {region.Height})\n\n");
        }

        text.Append("[resource]\nanimations = [");
        for (var a = 0; a < animations.Count; a++)
        {
            var animation = animations[a];
            text.Append(a == 0 ? "{\n" : ", {\n");
            text.Append("\"frames\": [");
            for (var f = 0; f < animation.Frames.Count; f++)
            {
                text.Append(f == 0 ? "{\n" : ", {\n");
                text.Append(CultureInfo.InvariantCulture, $"\"duration\": {Real(animation.Frames[f].Duration)},\n");
                text.Append(CultureInfo.InvariantCulture, $"\"texture\": SubResource(\"{AtlasId(sheet.FrameRegions[a][f])}\")\n");
                text.Append('}');
            }

            text.Append("],\n");
            text.Append(CultureInfo.InvariantCulture, $"\"loop\": {(animation.Loop ? "true" : "false")},\n");
            text.Append(CultureInfo.InvariantCulture, $"\"name\": &\"{animation.Name}\",\n");
            text.Append(CultureInfo.InvariantCulture, $"\"speed\": {Real(animation.Speed)}\n");
            text.Append('}');
        }

        text.Append("]\n");
        return text.ToString();
    }

    private static string AtlasId(int index) => $"AtlasTexture_{index}";

    /// <summary>A real number as Godot writes it: always with a decimal point.</summary>
    private static string Real(double value)
    {
        var text = value.ToString("R", CultureInfo.InvariantCulture);
        return text.Contains('.', StringComparison.Ordinal) || text.Contains('E', StringComparison.Ordinal)
            ? text
            : text + ".0";
    }
}
