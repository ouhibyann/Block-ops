namespace BlockOps.AssetGen.Output;

/// <summary>Finds the folders of the repository, from anywhere inside it.</summary>
internal static class Repository
{
    private const string Solution = "BlockOps.sln";

    /// <summary>The root of the repository, the first folder from <paramref name="start"/> up that holds the solution.</summary>
    public static string Root(string start)
    {
        for (var folder = new DirectoryInfo(start); folder is not null; folder = folder.Parent)
        {
            if (File.Exists(Path.Combine(folder.FullName, Solution)))
            {
                return folder.FullName;
            }
        }

        throw new DirectoryNotFoundException($"No {Solution} in {start} or above it.");
    }

    /// <summary>The Godot project folder.</summary>
    public static string GameFolder(string start) => Path.Combine(Root(start), "game");
}
