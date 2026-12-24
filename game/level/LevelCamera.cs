using System;
using BlockOps.Core.Feel;
using BlockOps.Core.Level;
using Godot;

namespace BlockOps.Game;

/// <summary>
/// Camera that scrolls the level forward as the <see cref="Target"/> pushes it, never back, as <see cref="ScrollRule"/>
/// says, so that the screen shows the way ahead. It stops at the level end, which <see cref="Camera2D.LimitRight"/>
/// sets, and at each <see cref="LockZone"/> until the zone is cleared. A blinking GO prompt then shows the way on, as
/// <see cref="GoPrompt"/> says, and beeps as it comes up. Each physics frame, it moves after the player, whom the edges
/// of the screen stop. The explosions of the level make its view shake, as <see cref="ScreenShake"/> says.
/// </summary>
public partial class LevelCamera : Camera2D
{
    public const string ScenePath = "res://level/LevelCamera.tscn";

    private readonly GoPrompt _goPrompt = new();
    private Node2D _go = null!;
    private AudioStreamPlayer _goSound = null!;
    private ScreenShake _shake = null!;
    private LockZone? _lockedZone;

    /// <summary>The player, whom the camera follows. The level scene sets it.</summary>
    [Export]
    public Node2D Target { get; set; } = null!;

    /// <summary>Whether the GO prompt is up. It blinks, so it may be hidden for the moment.</summary>
    public bool ShowsGo => _goPrompt.IsUp;

    public override void _Ready()
    {
        _go = GetNode<Node2D>("%Go");
        _goSound = GetNode<AudioStreamPlayer>("%GoSound");
        _shake = new ScreenShake(Level.EventsOf(this));
    }

    public override void _PhysicsProcess(double delta)
    {
        var width = GetViewportRect().Size.X;
        var zone = NextZone();
        var stop = LimitRight - width;
        if (zone is not null)
        {
            stop = Math.Min(stop, zone.Stop);
        }

        var left = ScrollRule.Follow(GlobalPosition.X, Target.GlobalPosition.X, width, stop, (float)delta);
        GlobalPosition = GlobalPosition with { X = left };
        // In real time: a hit-stop slows the game down, but not the shake.
        _shake.Step(1f / Engine.PhysicsTicksPerSecond);
        Offset = new Vector2(0, _shake.Offset);
        // Moves the view now, rather than when Godot reports the move at the end of the physics step.
        ForceUpdateScroll();
        if (zone is not null && left >= zone.Stop)
        {
            zone.Lock();
            if (zone.Phase == LockPhase.Locked)
            {
                _lockedZone = zone;
            }
        }

        ShowGo(left, width, (float)delta);
    }

    /// <summary>
    /// Moves the left edge of the screen to <paramref name="left"/> at once, with the GO prompt down, as the debug
    /// console does to warp. The lock zones it moves past must be cleared first, or it stops at them again. A zone
    /// that held the screen and is cleared by then puts up no GO; one still locked puts it up once cleared.
    /// </summary>
    public void JumpTo(float left)
    {
        GlobalPosition = GlobalPosition with { X = left };
        ForceUpdateScroll();
        if (_lockedZone?.Phase == LockPhase.Cleared)
        {
            _lockedZone = null;
        }

        _goPrompt.Hide();
        _go.Visible = false;
    }

    /// <summary>The nearest lock zone not cleared yet, if any: the camera can't scroll past it.</summary>
    private LockZone? NextZone()
    {
        LockZone? next = null;
        foreach (var node in GetTree().GetNodesInGroup(LockZone.Group))
        {
            if (node is LockZone zone && zone.Phase != LockPhase.Cleared && (next is null || zone.Stop < next.Stop))
            {
                next = zone;
            }
        }

        return next;
    }

    /// <summary>
    /// Puts the GO prompt up, with two beeps, once the lock zone that held the camera is cleared, and blinks it.
    /// </summary>
    private void ShowGo(float left, float width, float delta)
    {
        if (_lockedZone?.Phase == LockPhase.Cleared)
        {
            _goPrompt.Show(_lockedZone.Stop, width);
            _goSound.Play();
            _lockedZone = null;
        }

        _goPrompt.Step(left, delta);
        _go.Visible = _goPrompt.IsVisible;
    }
}
