using BlockOps.Core.Ports;

namespace BlockOps.Core.Tests.TestDoubles;

/// <summary>
/// <see cref="ISaveStorage"/> kept in memory, so tests touch no disk and share no files. Behaves like
/// <see cref="File"/>: moving a missing file throws <see cref="FileNotFoundException"/>, deleting one does nothing.
/// </summary>
public sealed class InMemorySaveStorage : ISaveStorage
{
    private readonly Dictionary<string, string> _files = new(StringComparer.Ordinal);

    /// <summary>Stored files by path, for assertions.</summary>
    public IReadOnlyDictionary<string, string> Files => _files;

    public bool Exists(string path) => _files.ContainsKey(path);

    public string? ReadText(string path) => _files.GetValueOrDefault(path);

    public void WriteText(string path, string content) => _files[path] = content;

    public void Move(string sourcePath, string destinationPath)
    {
        if (!_files.Remove(sourcePath, out var content))
        {
            throw new FileNotFoundException($"Cannot move '{sourcePath}': the file does not exist.", sourcePath);
        }

        _files[destinationPath] = content;
    }

    public void Delete(string path) => _files.Remove(path);
}
