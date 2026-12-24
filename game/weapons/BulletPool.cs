using System.Collections.Generic;
using System.Linq;
using BlockOps.Core.Weapons;
using Godot;

namespace BlockOps.Game;

/// <summary>The bullets of one shooter, made up front and reused, so that firing adds no nodes.</summary>
public partial class BulletPool : Node2D
{
    private readonly List<Bullet> _bullets = [];

    /// <summary>
    /// Physics layers of the hurtboxes that the bullets hit: see <see cref="Bullet.TargetLayers"/>. By default, the
    /// enemies', for the player's pool; an enemy's pool sets the player's. Set it before <see cref="Fill"/>.
    /// </summary>
    [Export(PropertyHint.Layers2DPhysics)]
    public uint TargetLayers { get; set; } = 1u << (PhysicsLayers.EnemyHurtboxes - 1);

    /// <summary>
    /// What the bullets look like, which tells whose they are: see <see cref="Bullet.ShotLook"/>. By default, the
    /// player's pistol shots; an enemy's pool sets its own. Set it before <see cref="Fill"/>.
    /// </summary>
    [Export]
    public StringName ShotLook { get; set; } = "pistol";

    /// <summary>Number of bullets in flight.</summary>
    public int Flying => _bullets.Count(bullet => bullet.IsFlying);

    /// <summary>
    /// Whether nothing of any bullet shows, neither in flight nor in the sparks of a hit: the shooter can be freed.
    /// </summary>
    public bool IsSpent => !_bullets.Any(bullet => bullet.Shows);

    /// <summary>Makes bullets until the pool holds <paramref name="count"/>.</summary>
    public void Fill(int count)
    {
        var scene = GD.Load<PackedScene>(Bullet.ScenePath);
        while (_bullets.Count < count)
        {
            var bullet = scene.Instantiate<Bullet>();
            bullet.TargetLayers = TargetLayers;
            bullet.ShotLook = ShotLook;
            _bullets.Add(bullet);
            AddChild(bullet);
        }
    }

    /// <summary>
    /// Fires the first bullet not in flight, if any, at the speed and damage of <paramref name="weapon"/>: see
    /// <see cref="Bullet.Fire"/>.
    /// </summary>
    public void Fire(Vector2 origin, Vector2 direction, WeaponStats weapon, float barrel = 0) => _bullets
        .FirstOrDefault(bullet => !bullet.IsFlying)?.Fire(origin, direction, weapon.ShotSpeed, weapon.Damage, barrel);
}
