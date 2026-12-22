using System;
using System.Linq;
using BlockOps.Core.Combat;
using Godot;

namespace BlockOps.Game;

/// <summary>
/// Area of a body that attacks hit: shots, knife slashes and grenade blasts. It only reports the hits: the owner
/// decides what they do, from losing health to flashing. In scenes, a hurtbox has no mask and monitoring off, as attacks
/// find it with physics queries: ray casts for shots, shape queries for the knife and the blasts. An enemy's hurtbox
/// sits on the <see cref="PhysicsLayers.EnemyHurtboxes"/> layer, where the player's attacks look, and the player's on
/// the <see cref="PhysicsLayers.PlayerHurtbox"/> layer, where the enemies' look.
/// </summary>
public partial class Hurtbox : Area2D
{
    /// <summary>
    /// Reports a hit. The owner, which holds the hurtbox, resolves it at once: with <see cref="EnemyLife.TakeHit"/> for
    /// an enemy, so that a grenade's blast has counted its kills by the time it ends, and with
    /// <see cref="PlayerLife.TakeHit"/> for the player.
    /// </summary>
    public event Action<Hit>? HitTaken;

    /// <summary>
    /// Smallest rectangle around the enabled collision shapes of the hurtbox, in global coordinates. A physics query
    /// only finds a hurtbox through one of them.
    /// </summary>
    public Rect2 GlobalBounds => GetChildren()
        .OfType<CollisionShape2D>()
        .Where(shape => !shape.Disabled)
        .Select(shape => shape.GlobalTransform * shape.Shape.GetRect())
        .Aggregate((bounds, rect) => bounds.Merge(rect));

    public void TakeHit(Hit hit) => HitTaken?.Invoke(hit);
}
