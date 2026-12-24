using BlockOps.Core.Enemies;
using BlockOps.Core.Weapons;
using Godot;

namespace BlockOps.Game;

/// <summary>
/// The basic enemy: it aims, then fires one shot straight ahead, at chest height, from the muzzle of its raised rifle,
/// which flashes and cracks.
/// </summary>
public partial class Rifleman : FootSoldier
{
    public const string ScenePath = "res://enemies/Rifleman.tscn";

    private Marker2D _muzzle = null!;
    private OneShotEffect _muzzleFlash = null!;
    private BulletPool _bullets = null!;
    private AudioStreamPlayer2D _shotSound = null!;

    protected override FootSoldierTuning Tuning => FootSoldierTuning.Rifleman;

    protected override bool IsSpent => _bullets.IsSpent;

    public override void _Ready()
    {
        _muzzle = GetNode<Marker2D>("%Muzzle");
        _muzzleFlash = GetNode<OneShotEffect>("%MuzzleFlash");
        _shotSound = GetNode<AudioStreamPlayer2D>("%ShotSound");
        _bullets = GetNode<BulletPool>("%Bullets");
        _bullets.Fill(WeaponTuning.Rifle.MaxShotsOnScreen);
        base._Ready();
    }

    protected override void Strike()
    {
        var muzzle = _muzzle.GlobalPosition;
        _bullets.Fire(muzzle, new Vector2(FacingSign, 0), WeaponTuning.Rifle, Mathf.Abs(muzzle.X - GlobalPosition.X));
        // The flash turns with the look, which faces the Rifleman's way.
        _muzzleFlash.ShowAt(muzzle);
        _shotSound.Play();
    }
}
