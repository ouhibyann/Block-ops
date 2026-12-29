using System;
using System.Collections.Generic;
using System.Linq;
using BlockOps.Core.Combat;
using BlockOps.Core.Events;
using BlockOps.Core.Weapons;
using Godot;

namespace BlockOps.Game;

/// <summary>
/// The explosion of a grenade or a rocket, which holds it until it bursts: fire as wide as its <see cref="Blast"/>
/// reaches, and a boom. An enemy blast kills the player within <see cref="WeaponTuning.EnemyBlastRadius"/>.
/// </summary>
public partial class Explosion : Node2D
{
    private AnimatedSprite2D _blast = null!;
    private AudioStreamPlayer2D _blastSound = null!;
    private PhysicsShapeQueryParameters2D _blastQuery = null!;
    private PhysicsShapeQueryParameters2D _killQuery = null!;

    /// <summary>The explosion is over: the fire has gone out and the boom has died away, whichever ends last.</summary>
    public event Action? Finished;

    public override void _Ready()
    {
        _blast = GetNode<AnimatedSprite2D>("%Blast");
        _blastSound = GetNode<AudioStreamPlayer2D>("%BlastSound");
        _blast.AnimationFinished += OnBurntOut;
        _blastSound.Finished += FinishOnceOver;
        var radius = WeaponTuning.GrenadeBlastRadius;
        _blastQuery = new PhysicsShapeQueryParameters2D
        {
            Shape = new RectangleShape2D { Size = new Vector2(2 * radius, 2 * radius) },
            CollisionMask = 1u << (PhysicsLayers.EnemyHurtboxes - 1),
            CollideWithAreas = true,
            CollideWithBodies = false,
        };
        _killQuery = new PhysicsShapeQueryParameters2D
        {
            Shape = new CircleShape2D { Radius = WeaponTuning.EnemyBlastRadius },
            CollisionMask = 1u << (PhysicsLayers.PlayerHurtbox - 1),
            CollideWithAreas = true,
            CollideWithBodies = false,
        };
    }

    /// <summary>
    /// Bursts where it stands, for all to see and hear, raising the events of its blast through
    /// <paramref name="events"/>. The enemies within its reach take a hit if it <paramref name="hitsEnemies"/>, as the
    /// player's explosions do; otherwise, the player does.
    /// </summary>
    public void Burst(GameEvents events, bool hitsEnemies, Attack source = Attack.Grenade)
    {
        var blast = new Blast(GlobalPosition.ToNumerics(), events, source);
        if (hitsEnemies)
        {
            HitEnemies(blast);
        }

        blast.End();
        Ignite();
        if (!hitsEnemies)
        {
            HitPlayer();
        }
    }

    /// <summary>A destroyed hull bursts without dealing a second hit to anything touching it.</summary>
    public void Wreck(GameEvents events)
    {
        events.RaiseExploded(0);
        Ignite();
    }

    private void Ignite()
    {
        _blast.Visible = true;
        _blast.Play();
        _blastSound.Play();
    }

    /// <summary>
    /// Hits the enemy hurtboxes within reach. The physics query finds the hurtboxes near the blast, in the square around
    /// its circle, and <see cref="Blast.HitAt"/> gives the damage at each one.
    /// </summary>
    private void HitEnemies(Blast blast)
    {
        var targets = new List<Hurtbox>();
        _blastQuery.Transform = new Transform2D(0, GlobalPosition);
        Hurtbox.Find(GetWorld2D().DirectSpaceState, _blastQuery, targets);
        // Take the distances before a chain reaction can disable any of the shapes.
        var hits = targets.Select(target => (target, blast.HitAt(target.GlobalBounds.ToRectangleF()))).ToList();
        foreach (var (target, hit) in hits)
        {
            if (hit is { } damage)
            {
                target.TakeHit(damage);
            }
        }
    }

    private void HitPlayer()
    {
        _killQuery.Transform = new Transform2D(0, GlobalPosition);
        foreach (var hit in GetWorld2D().DirectSpaceState.IntersectShape(_killQuery))
        {
            using (hit)
            {
                (hit["collider"].AsGodotObject() as Hurtbox)?.TakeHit(new Hit(Attack.Shot, 1));
            }
        }
    }

    private void OnBurntOut()
    {
        _blast.Visible = false;
        FinishOnceOver();
    }

    private void FinishOnceOver()
    {
        if (!_blast.IsPlaying() && !_blastSound.Playing)
        {
            Finished?.Invoke();
        }
    }
}
