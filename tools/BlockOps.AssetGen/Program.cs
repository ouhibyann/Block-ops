using BlockOps.AssetGen.Art;
using BlockOps.AssetGen.Imaging;
using BlockOps.AssetGen.Output;

namespace BlockOps.AssetGen;

/// <summary>
/// Draws the art of the game into its art folder. Without arguments, brings the folder up to date. With
/// <c>--check</c>, only lists the files that differ, and fails if any does. With <c>--preview FOLDER</c>, writes
/// enlarged pictures of every animation into FOLDER, to look at the art.
/// </summary>
internal static class Program
{
    private const int PreviewScale = 6;
    private const int PreviewGap = 2;

    /// <summary>The sky of the levels.</summary>
    private static readonly Rgba Sky = new(102, 143, 173);

    private static readonly Rgba Gap = new(80, 112, 136);

    public static int Main(string[] args)
    {
        try
        {
            return args switch
            {
                [] => Update(),
                ["--check"] => Check(),
                ["--preview", var folder] => Preview(folder),
                _ => Usage(),
            };
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            Console.Error.WriteLine(exception.Message);
            return 1;
        }
    }

    private static int Update()
    {
        var assets = GameArt.Build();
        var gameFolder = Repository.GameFolder(AppContext.BaseDirectory);
        var drifts = ArtFolder.Compare(assets, gameFolder);
        if (drifts.Count == 0)
        {
            Console.WriteLine("The art is up to date.");
            return 0;
        }

        ArtFolder.Apply(assets, gameFolder, drifts);
        foreach (var drift in drifts)
        {
            Console.WriteLine($"{(drift.Kind == DriftKind.Stale ? "deleted" : "wrote")} {drift.Path}");
        }

        Console.WriteLine("Now import the art into Godot: godot --headless --path game --import");
        return 0;
    }

    private static int Check()
    {
        var drifts = ArtFolder.Compare(GameArt.Build(), Repository.GameFolder(AppContext.BaseDirectory));
        foreach (var drift in drifts)
        {
            Console.WriteLine($"{drift.Kind.ToString().ToLowerInvariant()}: {drift.Path}");
        }

        if (drifts.Count > 0)
        {
            Console.WriteLine("The art folder is out of date: run dotnet run --project tools/BlockOps.AssetGen");
            return 1;
        }

        Console.WriteLine("The art is up to date.");
        return 0;
    }

    private static int Preview(string folder)
    {
        Directory.CreateDirectory(folder);
        foreach (var (name, frames) in GameArt.Build().Previews)
        {
            var width = frames.Sum(frame => frame.Width + PreviewGap) + PreviewGap;
            var height = frames.Max(frame => frame.Height) + (2 * PreviewGap);
            var strip = new Canvas(width, height);
            strip.Fill(0, 0, width, height, Gap);
            var left = PreviewGap;
            foreach (var frame in frames)
            {
                strip.Fill(left, PreviewGap, frame.Width, frame.Height, Sky);
                strip.Draw(frame, left + frame.OriginX, PreviewGap + frame.OriginY);
                left += frame.Width + PreviewGap;
            }

            File.WriteAllBytes(Path.Combine(folder, name + ".png"), Png.Encode(strip.Enlarged(PreviewScale)));
        }

        Console.WriteLine($"Previews written to {Path.GetFullPath(folder)}");
        return 0;
    }

    private static int Usage()
    {
        Console.Error.WriteLine("Usage: BlockOps.AssetGen [--check | --preview FOLDER]");
        return 2;
    }
}
