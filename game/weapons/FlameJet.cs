using System.Collections.Generic;
using BlockOps.Core.Animation;
using BlockOps.Core.Combat;
using BlockOps.Core.Weapons;
using Godot;

namespace BlockOps.Game;

/// <summary>
/// A stream that follows the muzzle between damage ticks. A solid wall shortens both the fire and its reach.
/// </summary>
public partial class FlameJet : AnimatedSprite2D
{
    private readonly List<Hurtbox> _targets = [];
    private readonly RectangleShape2D _shape = new();
    private readonly PhysicsRayQueryParameters2D _wall = new()
    {
        CollisionMask = 1u << (PhysicsLayers.World - 1),
        HitFromInside = true,
    };

    private readonly PhysicsShapeQueryParameters2D _query = new()
    {
        CollisionMask = 1u << (PhysicsLayers.EnemyHurtboxes - 1),
        CollideWithAreas = true,
        CollideWithBodies = false,
    };

    private AudioStreamPlayer2D _burn = null!;

    public override void _Ready()
    {
        _burn = GetNode<AudioStreamPlayer2D>("Burn");
        _query.Shape = _shape;
    }

    /// <summary>Tracks the barrel every frame, burning everyone in the stream once per unit of fuel.</summary>
    public void Spray(Vector2 grip, Vector2 direction, bool pulse)
    {
        var space = GetWorld2D().DirectSpaceState;
        var muzzle = grip + (direction * TrooperPose.HeavyGunReach);
        _wall.From = grip;
        _wall.To = muzzle + (direction * WeaponTuning.FlameLength);
        using var wall = space.IntersectRay(_wall);
        var length = wall.Count == 0 ? WeaponTuning.FlameLength
            : (wall["position"].AsVector2() - muzzle).Dot(direction);
        if (pulse)
        {
            _burn.Play();
        }

        Visible = length > 0;
        if (!Visible)
        {
            return;
        }

        GlobalPosition = muzzle;
        Rotation = direction.Angle();
        Scale = new Vector2(length / WeaponTuning.FlameLength, 1);
        Play();
        if (!pulse)
        {
            return;
        }

        _shape.Size = new Vector2(length, WeaponTuning.FlameWidth);
        _query.Transform = new Transform2D(Rotation, muzzle + (direction * length / 2));
        Hurtbox.Find(space, _query, _targets);
        foreach (var target in _targets)
        {
            target.TakeHit(new Hit(Attack.Flame, WeaponTuning.Flamethrower.Damage));
        }
    }
}
