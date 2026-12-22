using Godot;

namespace BlockOps.Game.Tests;

/// <summary>
/// Endless flat floor with a spawn point, for in-engine tests of bodies that move and collide. Tests add the blocks
/// and platforms they need.
/// </summary>
public partial class TestArena : Node2D
{
    public const string ScenePath = "res://arena/TestArena.tscn";

    /// <summary>Height of the floor surface; bodies resting on the floor have their bottom edge here.</summary>
    public float FloorY => GetNode<Node2D>("Floor").Position.Y;

    /// <summary>Places <paramref name="body"/> at the spawn point, above the floor, and adds it to the arena.</summary>
    public TBody Spawn<TBody>(TBody body)
        where TBody : Node2D => Spawn(body, GetNode<Marker2D>("Spawn").Position);

    /// <summary>Places <paramref name="body"/> at <paramref name="position"/> and adds it to the arena.</summary>
    public TBody Spawn<TBody>(TBody body, Vector2 position)
        where TBody : Node2D
    {
        body.Position = position;
        AddChild(body);
        return body;
    }

    /// <summary>Adds a solid block covering <paramref name="area"/>: a wall, a step or a low ceiling.</summary>
    public StaticBody2D AddBlock(Rect2 area) => AddBody(area, PhysicsLayers.World, oneWay: false);

    /// <summary>Adds a one-way platform covering <paramref name="area"/>, solid from above only.</summary>
    public StaticBody2D AddPlatform(Rect2 area) => AddBody(area, PhysicsLayers.Platforms, oneWay: true);

    /// <summary>
    /// Stands a target dummy, which counts the hits it takes, with its base at <paramref name="feet"/>. With
    /// <paramref name="maxHealth"/> hit points, hits break it for a while; with none, nothing does.
    /// </summary>
    public TargetDummy AddTargetDummy(Vector2 feet, int maxHealth = 0)
    {
        var dummy = GD.Load<PackedScene>(TargetDummy.ScenePath).Instantiate<TargetDummy>();
        dummy.MaxHealth = maxHealth;
        return Spawn(dummy, feet);
    }

    private StaticBody2D AddBody(Rect2 area, int layer, bool oneWay)
    {
        var body = new StaticBody2D { Position = area.GetCenter(), CollisionLayer = 0 };
        body.SetCollisionLayerValue(layer, true);
        body.AddChild(new CollisionShape2D
        {
            Shape = new RectangleShape2D { Size = area.Size },
            OneWayCollision = oneWay,
        });
        AddChild(body);
        return body;
    }
}
