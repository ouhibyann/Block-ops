using Godot;

namespace BlockOps.Game;

/// <summary>
/// An effect that shows for a moment where something happens, such as the flash at the muzzle of a gun or the sparks off
/// what a shot hits: its animation plays once, then it hides until the next time.
/// </summary>
public partial class OneShotEffect : AnimatedSprite2D
{
    public override void _Ready()
    {
        Visible = false;
        AnimationFinished += Hide;
    }

    /// <summary>
    /// Shows the effect from its first frame at <paramref name="position"/>, in global coordinates, turned
    /// <paramref name="angle"/> radians clockwise. As a child of a look that faces left, it is mirrored with it.
    /// </summary>
    public void ShowAt(Vector2 position, float angle = 0)
    {
        GlobalPosition = position;
        Rotation = angle;
        Visible = true;
        Stop();
        Play();
    }
}
