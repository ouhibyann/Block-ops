using Godot;

namespace BlockOps.Game;

/// <summary>
/// The flash at the muzzle of a gun as it fires. A child of the look that holds the gun, it turns and flips with it:
/// each shot shows it once, from the muzzle along the way the shot flies, then it hides.
/// </summary>
public partial class MuzzleFlash : AnimatedSprite2D
{
    public override void _Ready()
    {
        Visible = false;
        AnimationFinished += Hide;
    }

    /// <summary>
    /// Shows the flash from its first frame at <paramref name="muzzle"/>, pointing <paramref name="angle"/> radians
    /// clockwise from straight ahead, as the look that holds it faces.
    /// </summary>
    public void Flash(Node2D muzzle, float angle)
    {
        Position = GetParent<Node2D>().ToLocal(muzzle.GlobalPosition);
        Rotation = angle;
        Visible = true;
        Stop();
        Play();
    }
}
