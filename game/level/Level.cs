using BlockOps.Core.Events;
using BlockOps.Core.Scoring;
using Godot;

namespace BlockOps.Game;

/// <summary>
/// Root of a level. It holds what the nodes of the level share: the <see cref="GameEvents"/> that they raise, the
/// player's <see cref="ScoreService"/>, which counts them, and the <see cref="Core.Scoring.RunTimer"/>, which counts the
/// physics frames, so a pause is left out. Nodes find it with <see cref="Of"/>.
/// </summary>
public partial class Level : Node2D
{
    public Level()
    {
        Score = new ScoreService(Events);
        RunTimer = new RunTimer(Events);
    }

    /// <summary>Events that the nodes of the level raise, such as <see cref="GameEvents.EnemyKilled"/>.</summary>
    public GameEvents Events { get; } = new();

    /// <summary>The player's score in the level.</summary>
    public ScoreService Score { get; }

    /// <summary>Time of play in the level, which the HUD shows.</summary>
    public RunTimer RunTimer { get; }

    public override void _PhysicsProcess(double delta) => RunTimer.Step(delta);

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
