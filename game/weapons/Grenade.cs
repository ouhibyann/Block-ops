using System.Collections.Generic;
using BlockOps.Core.Events;
using BlockOps.Core.Weapons;
using Godot;

namespace BlockOps.Game;

/// <summary>
/// A thrown hand grenade. Each physics frame it falls and moves as <see cref="GrenadeFlight"/> rules, bouncing off solid
/// blocks and the top of one-way platforms, and its <see cref="GrenadeFuse"/> burns. It explodes when the fuse burns
/// out, or as soon as it touches an enemy's hurtbox: its <see cref="Blast"/> hits the enemy hurtboxes within reach, then
/// a flash shows the blast, and the grenade frees itself once the flash has faded.
/// </summary>
/// <remarks>The scene is top level: a grenade in flight doesn't follow the node that holds it.</remarks>
public partial class Grenade : CharacterBody2D
{
    public const string ScenePath = "res://weapons/Grenade.tscn";

    private const double FlashTime = 0.3;
    private const float FlashStartScale = 0.25f;
    private const float InnerFireShare = 0.55f;
    private const int CirclePoints = 16;
    private const uint EnemyHurtboxesLayerBit = 1u << (PhysicsLayers.EnemyHurtboxes - 1);

    private Node2D _look = null!;
    private Node2D _flash = null!;
    private PhysicsShapeQueryParameters2D _touchQuery = null!;
    private PhysicsShapeQueryParameters2D _blastQuery = null!;
    private GameEvents _events = new();
    private GrenadeFuse _fuse = new();

    /// <summary>Whether the grenade has exploded. It frees itself once the flash of its blast has faded.</summary>
    public bool HasExploded { get; private set; }

    /// <summary>Where the grenade was thrown from.</summary>
    public Vector2 Origin { get; private set; }

    public override void _Ready()
    {
        _look = GetNode<Node2D>("%Look");
        _flash = GetNode<Node2D>("%Flash");
        var radius = WeaponTuning.GrenadeBlastRadius;
        _flash.GetNode<Polygon2D>("OuterFire").Polygon = Circle(radius);
        _flash.GetNode<Polygon2D>("InnerFire").Polygon = Circle(radius * InnerFireShare);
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
    }

    public override void _PhysicsProcess(double delta)
    {
        var step = (float)delta;
        Velocity = GrenadeFlight.Fall(Velocity.ToNumerics(), step).ToGodot();
        using var collision = MoveAndCollide(Velocity * step);
        if (collision is not null)
        {
            Velocity = GrenadeFlight.Bounce(Velocity.ToNumerics(), collision.GetNormal().ToNumerics()).ToGodot();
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
    /// Hits the enemy hurtboxes within reach, ends the blast, then shows the flash. The physics query finds the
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
        ShowFlash();
    }

    /// <summary>Swaps the grenade for the flash, which grows to the radius of the blast and fades, then frees it.</summary>
    private void ShowFlash()
    {
        _look.Visible = false;
        _flash.Visible = true;
        _flash.Scale = new Vector2(FlashStartScale, FlashStartScale);
        var flash = CreateTween().SetProcessMode(Tween.TweenProcessMode.Physics);
        flash.TweenProperty(_flash, "scale", Vector2.One, FlashTime)
            .SetTrans(Tween.TransitionType.Quad)
            .SetEase(Tween.EaseType.Out);
        flash.Parallel().TweenProperty(_flash, "modulate:a", 0f, FlashTime)
            .SetTrans(Tween.TransitionType.Quad)
            .SetEase(Tween.EaseType.In);
        flash.TweenCallback(Callable.From(QueueFree));
    }

    private static PhysicsShapeQueryParameters2D NewEnemyHurtboxQuery(Shape2D shape) => new()
    {
        Shape = shape,
        CollisionMask = EnemyHurtboxesLayerBit,
        CollideWithAreas = true,
        CollideWithBodies = false,
    };

    /// <summary>Points of a polygon that draws a circle of <paramref name="radius"/> around the origin.</summary>
    private static Vector2[] Circle(float radius)
    {
        var points = new Vector2[CirclePoints];
        for (var i = 0; i < CirclePoints; i++)
        {
            points[i] = Vector2.FromAngle(Mathf.Tau * i / CirclePoints) * radius;
        }

        return points;
    }
}
