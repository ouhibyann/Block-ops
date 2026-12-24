namespace BlockOps.Core.Debugging;

/// <summary>
/// Command of the debug console, which <see cref="CommandParser"/> reads from a line typed in it, for the game to carry
/// out. The commands are the records nested here, and only they derive from it.
/// </summary>
public abstract record ConsoleCommand
{
    private ConsoleCommand()
    {
    }

    /// <summary>Lists the commands.</summary>
    public sealed record Help : ConsoleCommand;

    /// <summary>Turns god mode on or off: enemy attacks no longer kill the player, though a pit still does.</summary>
    public sealed record God : ConsoleCommand;

    /// <summary>Puts the weapon named in the player's hands: one of the weapons the parser knows.</summary>
    public sealed record Give(string Weapon) : ConsoleCommand;

    /// <summary>Fills up the ammo of the weapon in the player's hands.</summary>
    public sealed record Ammo : ConsoleCommand;

    /// <summary>Sets the number of the player's grenades.</summary>
    public sealed record Grenades(int Count) : ConsoleCommand;

    /// <summary>Sets the number of the player's lives, counting the one being played.</summary>
    public sealed record Lives(int Count) : ConsoleCommand;

    /// <summary>Moves the screen to a screen of the level, counted from 1, and the player onto it.</summary>
    public sealed record Warp(int Screen) : ConsoleCommand;

    /// <summary>Brings in an enemy of the kind named, ahead of the player: one of the enemies the parser knows.</summary>
    public sealed record Spawn(string Enemy) : ConsoleCommand;

    /// <summary>Kills every enemy of the level.</summary>
    public sealed record KillAll : ConsoleCommand;

    /// <summary>Shows the seed of the level's randomness, or with a value, starts the randomness over from it.</summary>
    public sealed record Seed(ulong? Value) : ConsoleCommand;

    /// <summary>Sets the speed of the game, in times the normal speed.</summary>
    public sealed record TimeScale(float Scale) : ConsoleCommand;
}
