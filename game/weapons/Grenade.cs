using System.Collections.Generic;
using BlockOps.Core.Events;
using BlockOps.Core.Weapons;
using Godot;

namespace BlockOps.Game;

/// <summary>
/// A thrown hand grenade, spinning the way it flies. Each physics frame it falls and moves as <see cref="GrenadeFlight"/>
/// rules, bouncing off solid blocks and the top of one-way platforms, with a knock when it hits them hard enough, and its
/// <see cref="GrenadeFuse"/> burns. It explodes when the fuse burns out, or as soon as it touches an enemy's hurtbox: its
/// <see cref="Blast"/> hits the enemy hurtboxes within reach, then the explosion shows over the reach and booms, and the
/// grenade frees itself once both are over.
/// </summary>
/// <remarks>The scene is top level: a grenade in flight doesn't follow the node that holds it.</remarks>
public partial class Grenade : CharacterBody2D
{
    public const string ScenePath = "res://weapons/Grenade.tscn";

    private const uint EnemyHurtboxesLayerBit = 1u << (PhysicsLayers.EnemyHurtboxes - 1);

    private AnimatedSprite2D _look = null!;
    private AnimatedSprite2D _blast = null!;
    private AudioStreamPlayer2D _bounceSound = null!;
    private AudioStreamPlayer2D _blastSound = null!;
    private PhysicsShapeQueryParameters2D _touchQuery = null!;
    private PhysicsShapeQueryParameters2D _blastQuery = null!;
    private GameEvents _events = new();
    private GrenadeFuse _fuse = new();

    /// <summary>Whether the grenade has exploded. It frees itself once its explosion is over, seen and heard.</summary>
    public bool HasExploded { get; private set; }

    /// <summary>Where the grenade was thrown from.</summary>
    public Vector2 Origin { get; private set; }

    public override void _Ready()
    {
        _look = GetNode<AnimatedSprite2D>("%Look");
        _blast = GetNode<AnimatedSprite2D>("%Blast");
        _bounceSound = GetNode<AudioStreamPlayer2D>("%BounceSound");
        _blastSound = GetNode<AudioStreamPlayer2D>("%BlastSound");
        _blast.AnimationFinished += FreeOnceExplosionIsOver;
        _blastSound.Finished += FreeOnceExplosionIsOver;
        var radius = WeaponTuning.GrenadeBlastRadius;
        _touchQuery = NewEnemyHurtboxQuery(GetNode<CollisionShape2D>("%Shape").Shape);
        _blastQuery = NewEnemyHurtboxQuery(new RectangleShape2D { Size = new Vector2(2 * radius, 2 * radius) });
    }

    /// <summary>
    /// Throws the grenade from <paramref name="origin"/> at <paramref name="velocity"/>, its fuse lit. Its blast raises
    /// its events through <paramref name="events"/>. Call it once the grenade is in the scene tree.
    /// </summary>
    public void Throw(Vector2 origin, Vector2 velocity, GameEvents events)
    {
        Origin = origin;
        GlobalPosition = origin;
        Velocity = velocity;
        _events = events;
        _fuse = new GrenadeFuse();
        // The spin is drawn for a grenade thrown to the right.
        _look.FlipH = velocity.X < 0;
    }

    public override void _PhysicsProcess(double delta)
    {
        var step = (float)delta;
        Velocity = GrenadeFlight.Fall(Velocity.ToNumerics(), step).ToGodot();
        using var collision = MoveAndCollide(Velocity * step);
        if (collision is not null)
        {
            var normal = collision.GetNormal().ToNumerics();
            if (GrenadeFlight.Knocks(Velocity.ToNumerics(), normal))
            {
                _bounceSound.Play();
            }

            Velocity = GrenadeFlight.Bounce(Velocity.ToNumerics(), normal).ToGodot();
        }

        _fuse.Burn(step);
        if (_fuse.HasBurntOut || TouchesAnEnemy())
        {
            Explode();
        }
    }

    private bool TouchesAnEnemy()
    {
        _touchQuery.Transform = GlobalTransform;
        var touches = false;
        foreach (var hit in GetWorld2D().DirectSpaceState.IntersectShape(_touchQuery))
        {
            using (hit)
            {
                touches |= hit["collider"].AsGodotObject() is Hurtbox;
            }
        }

        return touches;
    }

    /// <summary>
    /// Hits the enemy hurtboxes within reach, ends the blast, then shows the explosion. The physics query finds the
    /// hurtboxes near the blast, in the square around its circle, and <see cref="Blast.Reaches"/> keeps those in it.
    /// </summary>
    private void Explode()
    {
        SetPhysicsProcess(false);
        HasExploded = true;
        var blast = new Blast(GlobalPosition.ToNumerics(), _events);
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

        blast.End();
        ShowExplosion();
    }

    /// <summary>
    /// Swaps the grenade for the explosion, drawn as wide as the blast reaches, and booms: the grenade frees itself once
    /// both are over.
    /// </summary>
    private void ShowExplosion()
    {
        _look.Visible = false;
        _blast.Visible = true;
        _blast.Play();
        _blastSound.Play();
    }

    /// <summary>
    /// Frees the grenade once the explosion is over: the animation has played and the boom has died away, whichever
    /// ends last.
    /// </summary>
    private void FreeOnceExplosionIsOver()
    {
        if (!_blast.IsPlaying() && !_blastSound.Playing)
        {
            QueueFree();
        }
    }

    private static PhysicsShapeQueryParameters2D NewEnemyHurtboxQuery(Shape2D shape) => new()
    {
        Shape = shape,
        CollisionMask = EnemyHurtboxesLayerBit,
        CollideWithAreas = true,
        CollideWithBodies = false,
    };
}
