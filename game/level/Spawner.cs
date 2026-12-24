using System;
using System.Collections.Generic;
using System.Linq;
using BlockOps.Core.Level;
using Godot;

namespace BlockOps.Game;

/// <summary>
/// Brings in enemies that come at the player from the edges of the screen, at the pace of a <see cref="Wave"/>. It
/// starts once the left edge of the screen reaches its x, and goes on until its enemies are used up, or the screen has
/// moved on by <see cref="Length"/>. They come in on the ground at its y, or above it for those who drop in, never over
/// a pit or in a wall, and those that the screen leaves far behind vanish. Under a <see cref="LockZone"/>, its enemies
/// count: the zone holds the screen until the last of them is gone.
/// </summary>
public partial class Spawner : Node2D
{
    /// <summary>How far past the edge of the screen an enemy comes in, in pixels: out of sight.</summary>
    public const float Margin = 20f;

    /// <summary>How far behind the screen an enemy vanishes, in pixels.</summary>
    public const float LeftBehind = 96f;

    /// <summary>How far from the sides of the screen those who drop in land, at least, in pixels: in sight.</summary>
    private const int SideRoom = 32;

    /// <summary>How far from the player those who drop in land, at least, in pixels.</summary>
    private const float PlayerRoom = 48f;

    /// <summary>Height above the ground that an enemy needs to come in, in pixels.</summary>
    private const float Headroom = 28f;

    private const uint FloorLayerBits = (1u << (PhysicsLayers.World - 1)) | (1u << (PhysicsLayers.Platforms - 1));

    private readonly List<Node2D> _alive = [];
    private Wave _wave = null!;
    private bool _nextFromTheLeft;
    private int _broughtIn;

    /// <summary>One of its enemies is gone: defeated, or left behind.</summary>
    public event Action? EnemyGone;

    /// <summary>Scenes of its enemies, each an <see cref="IEnemy"/>, which come in turn, over and over.</summary>
    [Export]
    public PackedScene[] Enemies { get; set; } = [];

    /// <summary>How many enemies come in all.</summary>
    [Export]
    public int Count { get; set; } = 6;

    /// <summary>Seconds between two enemies, at least.</summary>
    [Export]
    public float Interval { get; set; } = 1.5f;

    /// <summary>How many of them are alive at once, at most, so that the fight stays readable.</summary>
    [Export]
    public int MaxAlive { get; set; } = 3;

    /// <summary>Where they come from: the right edge, the left one, both in turn, right first, or the top.</summary>
    [Export]
    public SpawnEdges Edges { get; set; } = SpawnEdges.Right;

    /// <summary>How far the screen moves on before no more come, in pixels: a screen by default.</summary>
    [Export]
    public float Length { get; set; } = 384f;

    public override void _Ready()
    {
        _wave = new Wave(Count, Interval, MaxAlive);
        _nextFromTheLeft = Edges == SpawnEdges.Left;
    }

    public override void _PhysicsProcess(double delta)
    {
        var screen = this.GetScreenRect();
        foreach (var body in _alive.Where(body => body.GlobalPosition.X < screen.Position.X - LeftBehind).ToList())
        {
            body.QueueFree();
            OnGone(body);
        }

        var scrolled = screen.Position.X - GlobalPosition.X;
        if (scrolled >= 0 && scrolled <= Length && FindEntry(screen) is { } x && _wave.Step(_alive.Count, (float)delta))
        {
            BringIn(x);
        }
    }

    /// <summary>
    /// Where the next enemy comes in: past the edge whose turn it is if there is ground there, or else past the other
    /// one if they may come from both, or nowhere for now.
    /// </summary>
    private float? FindEntry(Rect2 screen)
    {
        if (Edges == SpawnEdges.Top)
        {
            return FindLanding(screen);
        }

        var left = screen.Position.X - Margin;
        var right = screen.End.X + Margin;
        var next = _nextFromTheLeft ? left : right;
        if (HasGround(next))
        {
            return next;
        }

        var other = _nextFromTheLeft ? right : left;
        return Edges == SpawnEdges.Both && HasGround(other) ? other : null;
    }

    /// <summary>A place on the screen to drop in on, drawn at random, clear of the player, or none for now.</summary>
    private float? FindLanding(Rect2 screen)
    {
        var width = (int)screen.Size.X;
        var x = screen.Position.X + (Level.Of(this)?.Random.Next(SideRoom, width - SideRoom) ?? (width / 2));
        var player = GetTree().GetFirstNodeInGroup(Player.Group) as Player;
        var clear = player is null || Mathf.Abs(player.GlobalPosition.X - x) >= PlayerRoom;
        return clear && HasGround(x) ? x : null;
    }

    private bool HasGround(float x)
    {
        var from = new Vector2(x, GlobalPosition.Y - Headroom);
        var ray = PhysicsRayQueryParameters2D.Create(from, from + new Vector2(0, Headroom + 4), FloorLayerBits);
        ray.HitFromInside = true;
        var hit = GetWorld2D().DirectSpaceState.IntersectRay(ray);
        // Inside a wall, the ray hits it where it starts.
        return hit.Count > 0 && hit["position"].AsVector2().Y > from.Y;
    }

    private void BringIn(float x)
    {
        if (Edges == SpawnEdges.Both)
        {
            _nextFromTheLeft = !_nextFromTheLeft;
        }

        var body = Enemies[_broughtIn++ % Enemies.Length].Instantiate<Node2D>();
        body.Position = ToLocal(new Vector2(x, GlobalPosition.Y));
        var enemy = (IEnemy)body;
        enemy.Assaults = true;
        enemy.Defeated += () => OnGone(body);
        _alive.Add(body);
        AddChild(body);
    }

    private void OnGone(Node2D body)
    {
        _alive.Remove(body);
        EnemyGone?.Invoke();
    }
}
