using Godot;

namespace BlockOps.Game.Tests;

/// <summary>Endless flat floor with a spawn point, for in-engine tests of bodies that move and collide.</summary>
public partial class TestArena : Node2D
{
    public const string ScenePath = "res://arena/TestArena.tscn";

    /// <summary>Height of the floor surface; bodies resting on the floor have their bottom edge here.</summary>
    public float FloorY => GetNode<Node2D>("Floor").Position.Y;

    /// <summary>Places <paramref name="body"/> at the spawn point, above the floor, and adds it to the arena.</summary>
    public TBody Spawn<TBody>(TBody body)
        where TBody : Node2D
    {
        body.Position = GetNode<Marker2D>("Spawn").Position;
        AddChild(body);
        return body;
    }
}
