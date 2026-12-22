using System;
using System.Linq;
using BlockOps.Core.Combat;
using Godot;

namespace BlockOps.Game;

/// <summary>
/// Area of a body that the player's attacks hit: shots, knife slashes and grenade blasts. It only reports the hits: the
/// owner decides what they do, from losing health to flashing. In scenes, an enemy's hurtbox sits on the
/// <see cref="PhysicsLayers.EnemyHurtboxes"/> layer, with no mask and monitoring off, as attacks find it with physics
/// queries: ray casts for shots, shape queries for the knife and the blasts.
/// </summary>
public partial class Hurtbox : Area2D
{
    /// <summary>
    /// Reports a hit. The owner, which holds the hurtbox, resolves it at once, with <see cref="HitRule.Resolve"/> for an
    /// enemy, so that a grenade's blast has counted its kills by the time it ends.
    /// </summary>
    public event Action<Hit>? HitTaken;

    /// <summary>Smallest rectangle around the collision shapes of the hurtbox, in global coordinates.</summary>
    public Rect2 GlobalBounds => GetChildren()
        .OfType<CollisionShape2D>()
        .Select(shape => shape.GlobalTransform * shape.Shape.GetRect())
        .Aggregate((bounds, rect) => bounds.Merge(rect));

    public void TakeHit(Hit hit) => HitTaken?.Invoke(hit);
}
