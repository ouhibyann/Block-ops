using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using BlockOps.Core.Weapons;

namespace BlockOps.Core.Debugging;

/// <summary>
/// Reads the lines typed in the debug console into <see cref="ConsoleCommand"/>s. A line is the name of a command, then
/// its arguments, apart with spaces, in any case. A number with a fraction takes a decimal point or a decimal comma. A
/// line that is no command gets an error to show instead, which says how to type the command.
/// </summary>
public sealed class CommandParser
{
    /// <summary>Most lives that <c>lives</c> sets: the HUD shows a single digit.</summary>
    public const int MaxLives = 9;

    /// <summary>Slowest speed that <c>timescale</c> sets, in times the normal speed.</summary>
    public const float MinTimeScale = 0.1f;

    /// <summary>Fastest speed that <c>timescale</c> sets, in times the normal speed.</summary>
    public const float MaxTimeScale = 4f;

    /// <summary>Error for a line with no command.</summary>
    public const string NoCommand = "type help for the commands";

    private readonly string[] _weapons;
    private readonly string[] _enemies;
    private readonly Dictionary<string, string> _usages;

    /// <summary>
    /// Parser that knows the <paramref name="weapons"/> and the <paramref name="enemies"/> of the game by name, which
    /// <c>give</c> and <c>spawn</c> take.
    /// </summary>
    public CommandParser(IEnumerable<string> weapons, IEnumerable<string> enemies)
    {
        _weapons = [.. weapons.Select(name => name.ToLowerInvariant())];
        _enemies = [.. enemies.Select(name => name.ToLowerInvariant())];
        Help =
        [
            "god",
            $"give <{string.Join('|', _weapons)}>",
            "ammo",
            $"grenades <0-{WeaponTuning.MaxGrenades}>",
            $"lives <1-{MaxLives}>",
            "warp <screen>",
            $"spawn <{string.Join('|', _enemies)}>",
            "kill_all",
            "seed [number]",
            string.Create(CultureInfo.InvariantCulture, $"timescale <{MinTimeScale}-{MaxTimeScale}>"),
            "help",
        ];
        _usages = Help.ToDictionary(usage => usage.Split(' ')[0]);
    }

    /// <summary>How to type each command, in the order that <c>help</c> lists them: its name, then its arguments.</summary>
    public IReadOnlyList<string> Help { get; }

    /// <summary>
    /// Reads <paramref name="line"/> into the <paramref name="command"/> it types, or else gives the
    /// <paramref name="error"/> to show: how to type the command, or that there is no such command.
    /// </summary>
    public bool TryParse(
        string line,
        [NotNullWhen(true)] out ConsoleCommand? command,
        [NotNullWhen(false)] out string? error)
    {
        var words = line.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
        if (words.Length == 0)
        {
            command = null;
            error = NoCommand;
            return false;
        }

        var name = words[0].ToLowerInvariant();
        command = Read(name, words[1..]);
        error = command is not null ? null
            : _usages.TryGetValue(name, out var usage) ? $"usage: {usage}"
            : $"unknown command {name}: {NoCommand}";
        return command is not null;
    }

    private ConsoleCommand? Read(string name, string[] args) => name switch
    {
        "god" when args.Length == 0 => new ConsoleCommand.God(),
        "give" when Known(args, _weapons) is { } weapon => new ConsoleCommand.Give(weapon),
        "ammo" when args.Length == 0 => new ConsoleCommand.Ammo(),
        "grenades" when Whole(args, 0, WeaponTuning.MaxGrenades) is { } count => new ConsoleCommand.Grenades(count),
        "lives" when Whole(args, 1, MaxLives) is { } count => new ConsoleCommand.Lives(count),
        "warp" when Whole(args, 1, int.MaxValue) is { } screen => new ConsoleCommand.Warp(screen),
        "spawn" when Known(args, _enemies) is { } enemy => new ConsoleCommand.Spawn(enemy),
        "kill_all" when args.Length == 0 => new ConsoleCommand.KillAll(),
        "seed" when args.Length == 0 => new ConsoleCommand.Seed(null),
        "seed" when args.Length == 1
            && ulong.TryParse(args[0], NumberStyles.None, CultureInfo.InvariantCulture, out var seed) =>
            new ConsoleCommand.Seed(seed),
        "timescale" when Scale(args) is { } scale => new ConsoleCommand.TimeScale(scale),
        "help" when args.Length == 0 => new ConsoleCommand.Help(),
        _ => null,
    };

    /// <summary>The only argument, in lower case, if it is one of <paramref name="names"/>.</summary>
    private static string? Known(string[] args, string[] names) =>
        args.Length == 1 && names.Contains(args[0].ToLowerInvariant()) ? args[0].ToLowerInvariant() : null;

    /// <summary>The only argument, if it is a whole number from <paramref name="min"/> to <paramref name="max"/>.</summary>
    private static int? Whole(string[] args, int min, int max) =>
        args.Length == 1
        && int.TryParse(args[0], NumberStyles.None, CultureInfo.InvariantCulture, out var number)
        && number >= min
        && number <= max
            ? number
            : null;

    /// <summary>The only argument, if it is a speed from <see cref="MinTimeScale"/> to <see cref="MaxTimeScale"/>.</summary>
    private static float? Scale(string[] args) =>
        args.Length == 1
        && float.TryParse(
            args[0].Replace(',', '.'), NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var scale)
        && scale is >= MinTimeScale and <= MaxTimeScale
            ? scale
            : null;
}
