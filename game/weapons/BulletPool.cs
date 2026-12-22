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
    /// Tint of the bullets, which tells whose they are: none for the player's, a red one for the enemies'. Set it before
    /// <see cref="Fill"/>.
    /// </summary>
    [Export]
    public Color ShotTint { get; set; } = Colors.White;

    /// <summary>Number of bullets in flight.</summary>
    public int Flying => _bullets.Count(bullet => bullet.IsFlying);

    /// <summary>Makes bullets until the pool holds <paramref name="count"/>.</summary>
    public void Fill(int count)
    {
        var scene = GD.Load<PackedScene>(Bullet.ScenePath);
        while (_bullets.Count < count)
        {
            var bullet = scene.Instantiate<Bullet>();
            bullet.TargetLayers = TargetLayers;
            // The bullets are top level: they don't take the pool's modulate.
            bullet.Modulate = ShotTint;
            _bullets.Add(bullet);
            AddChild(bullet);
        }
    }

    /// <summary>
    /// Fires the first bullet not in flight, if any, at the speed and damage of <paramref name="weapon"/>.
    /// </summary>
    public void Fire(Vector2 origin, Vector2 direction, WeaponStats weapon) =>
        _bullets.FirstOrDefault(bullet => !bullet.IsFlying)?.Fire(origin, direction, weapon.ShotSpeed, weapon.Damage);
}
