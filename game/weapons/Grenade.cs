using BlockOps.Core.Events;
using BlockOps.Core.Weapons;
using Godot;

namespace BlockOps.Game;

/// <summary>
/// A thrown hand grenade, spinning the way it flies. Each physics frame it falls and moves as <see cref="GrenadeFlight"/>
/// rules, bouncing off solid blocks and the top of one-way platforms, with a knock when it hits them hard enough, and its
/// <see cref="GrenadeFuse"/> burns. It explodes when the fuse burns out, or as soon as it touches an enemy's hurtbox: see
/// <see cref="Explosion"/>. It frees itself once the explosion is over.
/// </summary>
/// <remarks>The scene is top level: a grenade in flight doesn't follow the node that holds it.</remarks>
public partial class Grenade : CharacterBody2D
{
    public const string ScenePath = "res://weapons/Grenade.tscn";

    private AnimatedSprite2D _look = null!;
    private Explosion _explosion = null!;
    private AudioStreamPlayer2D _bounceSound = null!;
    private PhysicsShapeQueryParameters2D _touchQuery = null!;
    private GameEvents _events = new();
    private GrenadeFuse _fuse = new();

    /// <summary>Whether the grenade has exploded. It frees itself once its explosion is over, seen and heard.</summary>
    public bool HasExploded { get; private set; }

    /// <summary>Where the grenade was thrown from.</summary>
    public Vector2 Origin { get; private set; }

    public override void _Ready()
    {
        _look = GetNode<AnimatedSprite2D>("%Look");
        _explosion = GetNode<Explosion>("%Explosion");
        _explosion.Finished += QueueFree;
        _bounceSound = GetNode<AudioStreamPlayer2D>("%BounceSound");
        _touchQuery = new PhysicsShapeQueryParameters2D
        {
            Shape = GetNode<CollisionShape2D>("%Shape").Shape,
            CollisionMask = 1u << (PhysicsLayers.EnemyHurtboxes - 1),
            CollideWithAreas = true,
            CollideWithBodies = false,
        };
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

    /// <summary>Swaps the grenade for its explosion, whose blast hits the enemies within reach.</summary>
    private void Explode()
    {
        SetPhysicsProcess(false);
        HasExploded = true;
        _look.Visible = false;
        _explosion.Burst(_events, hitsEnemies: true);
    }
}
