using System;
using System.Collections.Generic;
using BlockOps.Core.Events;
using BlockOps.Core.Weapons;
using Godot;

namespace BlockOps.Game;

/// <summary>
/// The explosion of a grenade or a rocket, which holds it until it bursts: fire as wide as its <see cref="Blast"/>
/// reaches, and a boom.
/// </summary>
public partial class Explosion : Node2D
{
    private AnimatedSprite2D _blast = null!;
    private AudioStreamPlayer2D _blastSound = null!;
    private PhysicsShapeQueryParameters2D _blastQuery = null!;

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
    }

    /// <summary>
    /// Bursts where it stands, for all to see and hear, raising the events of its blast through
    /// <paramref name="events"/>. The enemies within its reach take a hit if it <paramref name="hitsEnemies"/>, as the
    /// player's explosions do.
    /// </summary>
    public void Burst(GameEvents events, bool hitsEnemies)
    {
        var blast = new Blast(GlobalPosition.ToNumerics(), events);
        if (hitsEnemies)
        {
            HitEnemies(blast);
        }

        blast.End();
        _blast.Visible = true;
        _blast.Play();
        _blastSound.Play();
    }

    /// <summary>
    /// Hits the enemy hurtboxes within reach. The physics query finds the hurtboxes near the blast, in the square around
    /// its circle, and <see cref="Blast.Reaches"/> keeps those in it.
    /// </summary>
    private void HitEnemies(Blast blast)
    {
        var targets = new List<Hurtbox>();
        _blastQuery.Transform = new Transform2D(0, GlobalPosition);
        // The query lists each shape it meets: a hurtbox made of several shapes comes up several times.
        foreach (var hit in GetWorld2D().DirectSpaceState.IntersectShape(_blastQuery))
        {
            using (hit)
            {
                if (hit["collider"].AsGodotObject() is Hurtbox hurtbox
                    && !targets.Contains(hurtbox)
                    && blast.Reaches(hurtbox.GlobalBounds.ToRectangleF()))
                {
                    targets.Add(hurtbox);
                }
            }
        }

        foreach (var target in targets)
        {
            target.TakeHit(blast.Hit);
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
