using Godot;

namespace BlockOps.Game;

/// <summary>
/// Place where the player respawns after a fall into a <see cref="Pit"/>, once he has passed it: his feet land on the
/// checkpoint's origin. The level scene gives it a shape across the way, which the player passes standing or jumping.
/// </summary>
public partial class Checkpoint : Area2D
{
    public override void _Ready()
    {
        CollisionLayer = 0;
        CollisionMask = 1u << (PhysicsLayers.Player - 1);
        Monitorable = false;
        BodyEntered += OnBodyEntered;
    }

    private void OnBodyEntered(Node2D body)
    {
        if (body is Player player)
        {
            player.LastCheckpoint = GlobalPosition;
        }
    }
}
