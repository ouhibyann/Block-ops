namespace BlockOps.Core.Ports;

/// <summary>
/// Minimal file storage used for saves and settings. The game implements it on top of Godot's <c>user://</c>
/// folder; tests use an in-memory implementation. Paths are relative to the storage root.
/// </summary>
public interface ISaveStorage
{
    bool Exists(string path);

    /// <summary>Returns the file content, or <c>null</c> when the file does not exist.</summary>
    string? ReadText(string path);

    void WriteText(string path, string content);

    /// <summary>Moves a file, replacing the destination if it exists.</summary>
    void Move(string sourcePath, string destinationPath);

    void Delete(string path);
}
