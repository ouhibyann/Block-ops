using System.Linq;
using BlockOps.Core.Level;
using Godot;

namespace BlockOps.Game;

/// <summary>
/// Stretch of the level where the <see cref="LevelCamera"/> stops until every enemy of the zone is defeated, as
/// <see cref="ScreenLock"/> says. Its x is where the left edge of the screen stops. Its enemies are the
/// <see cref="IEnemy"/> nodes under it, at any depth, when it is ready, and all those that its <see cref="Spawner"/>
/// nodes bring in.
/// </summary>
public partial class LockZone : Node2D
{
    /// <summary>Group of the lock zones, where the camera finds them.</summary>
    public const string Group = "lock_zones";

    private ScreenLock _lock = null!;

    /// <summary>Where the left edge of the screen stops, in global coordinates.</summary>
    public float Stop => GlobalPosition.X;

    public LockPhase Phase => _lock.Phase;

    public override void _Ready()
    {
        AddToGroup(Group);
        var nodes = FindChildren("*", owned: false);
        var enemies = nodes.OfType<IEnemy>().ToList();
        var spawners = nodes.OfType<Spawner>().ToList();
        _lock = new ScreenLock(enemies.Count + spawners.Sum(spawner => spawner.Count));
        foreach (var spawner in spawners)
        {
            spawner.EnemyGone += _lock.EnemyDefeated;
        }

        foreach (var enemy in enemies)
        {
            enemy.Defeated += _lock.EnemyDefeated;
        }
    }

    /// <summary>The camera reaches the zone: it locks the screen, unless no enemy of the zone is left.</summary>
    public void Lock() => _lock.Lock();

    /// <summary>
    /// Clears the zone at once, whatever enemies of it are left, as the debug console does to warp past it.
    /// </summary>
    public void Clear() => _lock.Clear();
}
