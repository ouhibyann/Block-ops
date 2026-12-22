using System.Linq;
using BlockOps.Core.Weapons;
using Godot;

namespace BlockOps.Game;

/// <summary>
/// Area of a body that the player's attacks hit: shots and knife slashes. It only reports the hits: the owner decides
/// what they do, from losing health to flashing. In scenes, an enemy's hurtbox sits on the
/// <see cref="PhysicsLayers.EnemyHurtboxes"/> layer, with no mask and monitoring off, as attacks find it with physics
/// queries: ray casts for shots, a shape query for the knife.
/// </summary>
public partial class Hurtbox : Area2D
{
    [Signal]
    public delegate void HitEventHandler(int damage, Attack attack);

    /// <summary>Smallest rectangle around the collision shapes of the hurtbox, in global coordinates.</summary>
    public Rect2 GlobalBounds => GetChildren()
        .OfType<CollisionShape2D>()
        .Select(shape => shape.GlobalTransform * shape.Shape.GetRect())
        .Aggregate((bounds, rect) => bounds.Merge(rect));

    public void TakeHit(int damage, Attack attack) => EmitSignal(SignalName.Hit, damage, Variant.From(attack));
}
