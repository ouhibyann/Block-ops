using BlockOps.Core.Pickups;
using Godot;

namespace BlockOps.Game.Tests;

/// <summary>
/// Endless flat floor with a spawn point, for in-engine tests of bodies that move and collide. Tests add the blocks
/// and platforms they need. As a <see cref="Level"/>, it holds the events and the score of what they add.
/// </summary>
public partial class TestArena : Level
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

    /// <summary>Adds the player's trooper, with the feet at <paramref name="feet"/>.</summary>
    public Player AddPlayer(Vector2 feet) =>
        Spawn(GD.Load<PackedScene>(Player.ScenePath).Instantiate<Player>(), feet);

    /// <summary>
    /// Adds a Rifleman with its feet at <paramref name="feet"/>, facing left unless <paramref name="facesRight"/>. It
    /// patrols <paramref name="patrolRange"/> pixels to each side of there, or stands guard with none, or runs at the
    /// player at once if it <paramref name="assaults"/>.
    /// </summary>
    public Rifleman AddRifleman(
        Vector2 feet, bool facesRight = false, float patrolRange = 0, bool assaults = false)
    {
        var rifleman = GD.Load<PackedScene>(Rifleman.ScenePath).Instantiate<Rifleman>();
        rifleman.FacesRight = facesRight;
        rifleman.PatrolRange = patrolRange;
        rifleman.Assaults = assaults;
        return Spawn(rifleman, feet);
    }

    /// <summary>
    /// Adds an enemy of the kind whose scene is at <paramref name="scenePath"/>, with its feet at
    /// <paramref name="feet"/>. It runs at the player at once.
    /// </summary>
    public TEnemy AddAttacker<TEnemy>(string scenePath, Vector2 feet)
        where TEnemy : FootSoldier
    {
        var enemy = GD.Load<PackedScene>(scenePath).Instantiate<TEnemy>();
        enemy.Assaults = true;
        return Spawn(enemy, feet);
    }

    /// <summary>
    /// Makes a spawner that brings in <paramref name="count"/> Riflemen over the floor, from
    /// <paramref name="edges"/>, once the left edge of the screen is at x 0, where the arena starts. Add it to the
    /// arena, or to a lock zone.
    /// </summary>
    public Spawner MakeSpawner(int count, SpawnEdges edges = SpawnEdges.Right) => new()
    {
        Position = new Vector2(0, FloorY),
        Enemies = [GD.Load<PackedScene>(Rifleman.ScenePath)],
        Count = count,
        Interval = 0.1f,
        Edges = edges,
    };

    /// <summary>Adds a pit covering <paramref name="area"/>: the player who falls in dies.</summary>
    public Pit AddPit(Rect2 area) => AddArea(new Pit(), area);

    /// <summary>
    /// Adds a checkpoint with its origin at <paramref name="feet"/>, where a respawned player's feet land: a band up
    /// from there, which the player passes standing or jumping.
    /// </summary>
    public Checkpoint AddCheckpoint(Vector2 feet) =>
        Spawn(GD.Load<PackedScene>(Checkpoint.ScenePath).Instantiate<Checkpoint>(), feet);

    /// <summary>Adds the parked tank, waiting for a driver.</summary>
    public MiniTank AddTank(Vector2 feet) =>
        Spawn(GD.Load<PackedScene>(MiniTank.ScenePath).Instantiate<MiniTank>(), feet);

    /// <summary>Adds a pickup of <paramref name="kind"/>, which waits at <paramref name="feet"/>.</summary>
    public Pickup AddPickup(PickupKind kind, Vector2 feet)
    {
        var pickup = GD.Load<PackedScene>(Pickup.ScenePath).Instantiate<Pickup>();
        pickup.Kind = kind;
        return Spawn(pickup, feet);
    }

    /// <summary>
    /// Adds the level camera, which follows <paramref name="player"/> and stops with the right edge of the screen at
    /// <paramref name="levelEnd"/>. Without it, the screen stays where the arena starts.
    /// </summary>
    public LevelCamera AddCamera(Player player, int levelEnd)
    {
        var camera = GD.Load<PackedScene>(LevelCamera.ScenePath).Instantiate<LevelCamera>();
        camera.Target = player;
        camera.LimitRight = levelEnd;
        AddChild(camera);
        return camera;
    }

    /// <summary>Adds the clock that freezes the game at each hit-stop of the arena. Without it, nothing does.</summary>
    public HitStopClock AddHitStopClock()
    {
        var clock = new HitStopClock();
        AddChild(clock);
        return clock;
    }

    /// <summary>
    /// Adds the HUD, which shows the lives, ammo and grenades of <paramref name="player"/>, added before it, and the run
    /// time and score of the arena.
    /// </summary>
    public Hud AddHud(Player player)
    {
        var hud = GD.Load<PackedScene>(Hud.ScenePath).Instantiate<Hud>();
        hud.Player = player;
        AddChild(hud);
        return hud;
    }

    /// <summary>Adds the pause menu.</summary>
    public PauseMenu AddPauseMenu()
    {
        var menu = GD.Load<PackedScene>(PauseMenu.ScenePath).Instantiate<PauseMenu>();
        AddChild(menu);
        return menu;
    }

    /// <summary>
    /// Adds the game over screen of <paramref name="player"/>, added before it, who can go on
    /// <paramref name="continues"/> times.
    /// </summary>
    public GameOverScreen AddGameOverScreen(Player player, int continues)
    {
        var screen = GD.Load<PackedScene>(GameOverScreen.ScenePath).Instantiate<GameOverScreen>();
        screen.Player = player;
        screen.Continues = continues;
        AddChild(screen);
        return screen;
    }

    /// <summary>
    /// Adds a lock zone, which stops the left edge of the screen at <paramref name="stop"/> until every one of the
    /// <paramref name="enemies"/>, or of those that a spawner among them brings in, is defeated.
    /// </summary>
    public LockZone AddLockZone(float stop, params Node2D[] enemies)
    {
        var zone = new LockZone { Position = new Vector2(stop, 0) };
        foreach (var enemy in enemies)
        {
            zone.AddChild(enemy);
        }

        AddChild(zone);
        return zone;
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

    /// <summary>
    /// Adds <paramref name="zone"/> with its origin at the centre of <paramref name="area"/>, which its shape covers.
    /// </summary>
    private TArea AddArea<TArea>(TArea zone, Rect2 area)
        where TArea : Area2D
    {
        zone.Position = area.GetCenter();
        zone.AddChild(new CollisionShape2D { Shape = new RectangleShape2D { Size = area.Size } });
        AddChild(zone);
        return zone;
    }
}
