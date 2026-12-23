using BlockOps.AssetGen.Imaging;

namespace BlockOps.AssetGen.Output;

/// <summary>A file the generator writes, its path relative to the Godot project folder, with forward slashes.</summary>
internal abstract record GeneratedFile(string Path)
{
    /// <summary>The path Godot gives the file.</summary>
    public string ResourcePath => "res://" + Path;
}

/// <summary>An image, written as a PNG file.</summary>
internal sealed record GeneratedImage(string Path, Canvas Image) : GeneratedFile(Path);

/// <summary>A text file, written in UTF-8 with LF line ends.</summary>
internal sealed record GeneratedText(string Path, string Text) : GeneratedFile(Path);

/// <summary>A sound, written as a WAV file.</summary>
internal sealed record GeneratedSound(string Path, short[] Samples) : GeneratedFile(Path);
