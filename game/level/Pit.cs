using Godot;

namespace BlockOps.Game;

/// <summary>
/// Bottom of a hole in the level: the player who falls in dies, even invulnerable, and respawns at the last
/// <see cref="Checkpoint"/>. The level scene gives it a shape under the hole, out of reach of a jump across.
/// </summary>
public partial class Pit : Area2D
{
    public override void _Ready()
    {
        CollisionLayer = 0;
        CollisionMask = 1u << (PhysicsLayers.Player - 1);
        Monitorable = false;
        BodyEntered += OnBodyEntered;
    }

    private static void OnBodyEntered(Node2D body)
    {
        if (body is Player player)
        {
            player.FallIntoPit();
        }
    }
}
