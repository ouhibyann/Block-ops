using System;
using System.Diagnostics.CodeAnalysis;
using BlockOps.Core.Animals;
using BlockOps.Core.Events;
using BlockOps.Core.Pickups;
using BlockOps.Core.Ports;
using BlockOps.Core.Randomness;
using BlockOps.Core.Scoring;
using Godot;

namespace BlockOps.Game;

/// <summary>
/// Root of a level. It holds what the nodes of the level share: the <see cref="GameEvents"/> that they raise, the
/// player's <see cref="ScoreService"/>, which counts them, the <see cref="Core.Scoring.RunTimer"/>, which counts the
/// physics frames, so a pause is left out, and the <see cref="Random"/> of the level. Nodes find it with
/// <see cref="Of"/>.
/// </summary>
public partial class Level : Node2D
{
    public Level()
    {
        Score = new ScoreService(Events);
        RunTimer = new RunTimer(Events);
        Reseed((ulong)System.Random.Shared.NextInt64());
    }

    /// <summary>The debug console has restarted the level's draws. Rebuild the cage layout.</summary>
    public event Action? Reseeded;

    /// <summary>Events that the nodes of the level raise, such as <see cref="GameEvents.EnemyKilled"/>.</summary>
    public GameEvents Events { get; } = new();

    /// <summary>The player's score in the level.</summary>
    public ScoreService Score { get; }

    /// <summary>Time of play in the level, which the HUD shows.</summary>
    public RunTimer RunTimer { get; }

    /// <summary>
    /// Seed of <see cref="Random"/>: a new one each time the level starts, which the debug console shows, so that a run
    /// can be played again with the same luck.
    /// </summary>
    public ulong Seed { get; private set; }

    /// <summary>
    /// What the level draws its combat luck from: whatever draws from it plays the same again
    /// from the same <see cref="Seed"/>.
    /// </summary>
    public IRandom Random { get; private set; }

    /// <summary>Deals what the enemies of the level leave behind.</summary>
    public DropDealer Drops { get; private set; }

    /// <summary>Mission-wide cage draws and rescue count, independent of combat draws.</summary>
    public RescueRun Rescues { get; private set; }

    public override void _PhysicsProcess(double delta) => RunTimer.Step(delta);

    /// <summary>
    /// Starts <see cref="Random"/> and <see cref="Drops"/> over from <paramref name="seed"/>, as the debug console does.
    /// </summary>
    [MemberNotNull(nameof(Random), nameof(Drops), nameof(Rescues))]
    public void Reseed(ulong seed)
    {
        Seed = seed;
        Random = new SeededRandom(seed);
        Drops = new DropDealer();
        Rescues = new RescueRun(new SeededRandom(seed), Events);
        Events.RaiseRescuesChanged(0, 0);
        Reseeded?.Invoke();
    }

    /// <summary>
    /// The level that holds <paramref name="node"/>, or the node itself if it is one. Null outside a level.
    /// </summary>
    public static Level? Of(Node node)
    {
        for (var current = node; current is not null; current = current.GetParent())
        {
            if (current is Level level)
            {
                return level;
            }
        }

        return null;
    }

    /// <summary>
    /// Events of the level that holds <paramref name="node"/>. Outside a level, events of its own that nothing else
    /// hears.
    /// </summary>
    public static GameEvents EventsOf(Node node) => Of(node)?.Events ?? new GameEvents();
}
