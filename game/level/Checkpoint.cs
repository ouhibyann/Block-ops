using Godot;

namespace BlockOps.Game;

/// <summary>
/// Place where the player respawns after a fall into a <see cref="Pit"/>, once he has passed it: his feet land on the
/// checkpoint's origin. Its flag waves over a band up from there, as high as the screen above the ground, which the
/// player passes standing or jumping, and it chimes the first time he does.
/// </summary>
public partial class Checkpoint : Area2D
{
    public const string ScenePath = "res://level/Checkpoint.tscn";

    private AudioStreamPlayer2D _chimeSound = null!;
    private bool _passed;

    public override void _Ready()
    {
        _chimeSound = GetNode<AudioStreamPlayer2D>("%ChimeSound");
        CollisionLayer = 0;
        CollisionMask = 1u << (PhysicsLayers.Player - 1);
        Monitorable = false;
        BodyEntered += OnBodyEntered;
    }

    private void OnBodyEntered(Node2D body)
    {
        if (body is not Player player)
        {
            return;
        }

        player.LastCheckpoint = GlobalPosition;
        if (!_passed)
        {
            _passed = true;
            _chimeSound.Play();
        }
    }
}
