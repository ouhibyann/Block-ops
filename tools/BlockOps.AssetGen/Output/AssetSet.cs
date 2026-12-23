using BlockOps.AssetGen.Audio;
using BlockOps.AssetGen.Godot;
using BlockOps.AssetGen.Imaging;

namespace BlockOps.AssetGen.Output;

/// <summary>Every file the generator writes, and the previews it can draw of them.</summary>
internal sealed class AssetSet
{
    private readonly List<GeneratedFile> _files = [];
    private readonly List<(string Name, IReadOnlyList<Canvas> Frames)> _previews = [];

    public IReadOnlyList<GeneratedFile> Files => _files;

    /// <summary>
    /// Images to look at the art with, each a row of frames: every animation, and whatever else shows the art better,
    /// such as bodies put together from their parts.
    /// </summary>
    public IReadOnlyList<(string Name, IReadOnlyList<Canvas> Frames)> Previews => _previews;

    public void Add(GeneratedFile file)
    {
        if (!AssetFolders.Owns(file.Path))
        {
            throw new ArgumentException(
                $"{file.Path} is outside the folders the generator owns: {string.Join(", ", AssetFolders.Folders)}.",
                nameof(file));
        }

        if (_files.Any(other => other.Path == file.Path))
        {
            throw new InvalidOperationException($"{file.Path} is generated twice.");
        }

        _files.Add(file);
    }

    /// <summary>Adds an image at <paramref name="path"/>, a PNG file.</summary>
    public GeneratedImage AddImage(string path, Canvas image)
    {
        var file = new GeneratedImage(path, image);
        Add(file);
        AddPreview(Name(path), image);
        return file;
    }

    /// <summary>
    /// Adds the SpriteFrames resource <paramref name="path"/>.tres, its animations cut from the sheet
    /// <paramref name="path"/>.png.
    /// </summary>
    public void AddSpriteFrames(string path, IReadOnlyList<Animation> animations)
    {
        var duplicate = animations.GroupBy(animation => animation.Name).FirstOrDefault(group => group.Count() > 1);
        if (duplicate is not null)
        {
            throw new InvalidOperationException($"{path} has two animations named {duplicate.Key}.");
        }

        var sheet = SpriteSheet.Pack(animations);
        var image = new GeneratedImage(path + ".png", sheet.Image);
        Add(image);
        Add(new GeneratedText(path + ".tres", SpriteFramesFile.Write(image.ResourcePath, sheet, animations)));
        foreach (var animation in animations)
        {
            AddPreview($"{Name(path)}-{animation.Name}", [.. animation.Frames.Select(frame => frame.Image)]);
        }
    }

    /// <summary>Adds the sound at <paramref name="path"/>, a WAV file.</summary>
    public void AddSound(string path, Sound sound) => Add(new GeneratedSound(path, Synth.Render(sound)));

    /// <summary>
    /// Adds the bitmap font <paramref name="path"/>.fnt, its glyphs on the page <paramref name="path"/>.png, with a
    /// preview of <paramref name="sample"/> written in it.
    /// </summary>
    public void AddBitmapFont(string path, BitmapFont font, string sample)
    {
        var (page, text) = BitmapFontFile.Write(Path.GetFileName(path) + ".png", font);
        Add(new GeneratedImage(path + ".png", page));
        Add(new GeneratedText(path + ".fnt", text));
        AddPreview(Name(path), page);
        AddPreview(Name(path) + "-sample", font.Render(sample));
    }

    public void AddPreview(string name, params IReadOnlyList<Canvas> frames) => _previews.Add((name, frames));

    private static string Name(string path) =>
        Path.ChangeExtension(path, null).Replace('/', '-');
}
