using Godot;

namespace BlockOps.Game;

/// <summary>
/// Area of a body that shots hit. It only reports the hits: the owner decides what they do, from losing health to
/// flashing. In scenes, an enemy's hurtbox sits on the <see cref="PhysicsLayers.EnemyHurtboxes"/> layer, with no mask
/// and monitoring off, as shots find it with ray casts.
/// </summary>
public partial class Hurtbox : Area2D
{
    [Signal]
    public delegate void HitEventHandler(int damage);

    public void TakeHit(int damage) => EmitSignal(SignalName.Hit, damage);
}
