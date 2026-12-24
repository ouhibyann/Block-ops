using BlockOps.Core.Feel;
using Godot;

namespace BlockOps.Game;

/// <summary>
/// Freezes the level at each <see cref="HitStop"/>: it slows the clock of the whole game down to a crawl, then sets it
/// back to the speed it had. Unlike a pause, a slow clock leaves the sounds alone, and loses nothing that the player
/// presses meanwhile.
/// </summary>
public partial class HitStopClock : Node
{
    /// <summary>
    /// Speed of the game while it is stopped: nothing is seen to move, yet each step still pushes the bodies onto the
    /// floor they stand on.
    /// </summary>
    public const double StoppedSpeed = 0.05;

    private HitStop _stop = null!;
    private double? _speedBefore;

    public override void _Ready()
    {
        // A stop runs out even as the game pauses, and starts in the step of its blow, once everything has moved.
        ProcessMode = ProcessModeEnum.Always;
        ProcessPhysicsPriority = 1;
        _stop = new HitStop(Level.EventsOf(this));
    }

    public override void _PhysicsProcess(double delta)
    {
        if (!_stop.IsActive)
        {
            GoOn();
        }
        else if (_speedBefore is null)
        {
            _speedBefore = Engine.TimeScale;
            Engine.TimeScale = StoppedSpeed;
        }

        // In real time: the steps keep their pace on a slow clock, only the time they count is shorter.
        _stop.Step(1f / Engine.PhysicsTicksPerSecond);
    }

    /// <summary>Leaves the clock as it was when the level closes during a stop: it is the whole game's.</summary>
    public override void _ExitTree() => GoOn();

    /// <summary>
    /// Sets the clock back to the speed it had before the stop, if any, unless the debug console has changed it since.
    /// </summary>
    private void GoOn()
    {
        if (_speedBefore is { } speed && Mathf.IsEqualApprox(Engine.TimeScale, StoppedSpeed))
        {
            Engine.TimeScale = speed;
        }

        _speedBefore = null;
    }
}
