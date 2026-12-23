using System.Text;
using BlockOps.AssetGen.Imaging;

namespace BlockOps.AssetGen.Output;

/// <summary>How a file of the art folder differs from what the generator makes.</summary>
internal enum DriftKind
{
    /// <summary>The generator makes the file, which isn't there.</summary>
    Missing,

    /// <summary>The file differs from the one the generator makes: other pixels, or other text.</summary>
    Changed,

    /// <summary>The generator doesn't make the file, nor is it the import settings of one it makes.</summary>
    Stale,
}

internal sealed record Drift(string Path, DriftKind Kind);

/// <summary>
/// The art folder of the Godot project, which the generator owns: it compares the folder with the files it makes, and
/// brings it up to date. Images compare by their pixels, not their bytes, so that another build of zlib doesn't count as
/// a change.
/// </summary>
internal static class ArtFolder
{
    /// <summary>The folder, relative to the Godot project folder.</summary>
    public const string Folder = "art";

    private const string ImportExtension = ".import";

    private static readonly UTF8Encoding Utf8 = new(encoderShouldEmitUTF8Identifier: false);

    public static IReadOnlyList<Drift> Compare(AssetSet assets, string gameFolder)
    {
        var drifts = new List<Drift>();
        var made = new HashSet<string>(StringComparer.Ordinal);
        foreach (var file in assets.Files)
        {
            made.Add(file.Path);
            var fullPath = FullPath(gameFolder, file.Path);
            if (!File.Exists(fullPath))
            {
                drifts.Add(new Drift(file.Path, DriftKind.Missing));
            }
            else if (!Matches(file, fullPath))
            {
                drifts.Add(new Drift(file.Path, DriftKind.Changed));
            }
        }

        var folder = Path.Combine(gameFolder, Folder);
        if (Directory.Exists(folder))
        {
            foreach (var fullPath in Directory.EnumerateFiles(folder, "*", SearchOption.AllDirectories))
            {
                var path = Path.GetRelativePath(gameFolder, fullPath).Replace('\\', '/');
                var imported = path.EndsWith(ImportExtension, StringComparison.Ordinal)
                    && made.Contains(path[..^ImportExtension.Length]);
                if (!made.Contains(path) && !imported)
                {
                    drifts.Add(new Drift(path, DriftKind.Stale));
                }
            }
        }

        return [.. drifts.OrderBy(drift => drift.Path, StringComparer.Ordinal)];
    }

    /// <summary>Writes the missing and changed files, and deletes the stale ones.</summary>
    public static void Apply(AssetSet assets, string gameFolder, IEnumerable<Drift> drifts)
    {
        foreach (var drift in drifts)
        {
            var fullPath = FullPath(gameFolder, drift.Path);
            if (drift.Kind == DriftKind.Stale)
            {
                File.Delete(fullPath);
                continue;
            }

            Directory.CreateDirectory(Path.GetDirectoryName(fullPath)!);
            switch (assets.Files.Single(file => file.Path == drift.Path))
            {
                case GeneratedImage image:
                    File.WriteAllBytes(fullPath, Png.Encode(image.Image));
                    break;
                case GeneratedText text:
                    File.WriteAllText(fullPath, text.Text, Utf8);
                    break;
            }
        }
    }

    private static bool Matches(GeneratedFile file, string fullPath)
    {
        switch (file)
        {
            case GeneratedImage image:
                try
                {
                    return Png.Decode(File.ReadAllBytes(fullPath)).SamePixels(image.Image);
                }
                catch (Exception exception) when (exception is InvalidDataException or ArgumentOutOfRangeException)
                {
                    return false;
                }

            case GeneratedText text:
                return File.ReadAllText(fullPath, Utf8).ReplaceLineEndings("\n") == text.Text;
            default:
                throw new ArgumentException($"Unknown kind of file: {file}.", nameof(file));
        }
    }

    private static string FullPath(string gameFolder, string path) =>
        Path.Combine(gameFolder, path.Replace('/', Path.DirectorySeparatorChar));
}
