using Godot;

namespace BlockOps.Game;

/// <summary>
/// The bricks a broken body bursts into: they fly up and apart, spinning, then fall and fade out, with a clatter. The
/// scenes that instance it give it the look of their bricks.
/// </summary>
public partial class BrickBurst : CpuParticles2D
{
    private AudioStreamPlayer2D _clatterSound = null!;

    public override void _Ready() => _clatterSound = GetNode<AudioStreamPlayer2D>("%ClatterSound");

    /// <summary>Bursts the bricks, which clatter.</summary>
    public void Burst()
    {
        Restart();
        _clatterSound.Play();
    }
}
