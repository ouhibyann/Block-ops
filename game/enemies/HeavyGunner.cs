using BlockOps.Core.Enemies;
using BlockOps.Core.Weapons;
using Godot;

namespace BlockOps.Game;

/// <summary>
/// The biggest special enemy, slow, with a minigun: its barrels spin up with a whine for a good while, then spray a burst
/// at knee height, which hits a crouching player too. He jumps over it, takes cover, or attacks from above.
/// </summary>
public partial class HeavyGunner : SpecialEnemy
{
    public const string ScenePath = "res://enemies/HeavyGunner.tscn";

    private Marker2D _muzzle = null!;
    private OneShotEffect _muzzleFlash = null!;
    private BulletPool _bullets = null!;
    private AudioStreamPlayer2D _spinSound = null!;
    private AudioStreamPlayer2D _shotSound = null!;
    private int _shotsLeft;
    private float _nextShotIn;

    protected override FootSoldierTuning Tuning => FootSoldierTuning.HeavyGunner;

    protected override bool IsSpent => _bullets.IsSpent;

    public override void _Ready()
    {
        _muzzle = GetNode<Marker2D>("%Muzzle");
        _muzzleFlash = GetNode<OneShotEffect>("%MuzzleFlash");
        _spinSound = GetNode<AudioStreamPlayer2D>("%SpinSound");
        _shotSound = GetNode<AudioStreamPlayer2D>("%ShotSound");
        _bullets = GetNode<BulletPool>("%Bullets");
        _bullets.Fill(WeaponTuning.Minigun.MaxShotsOnScreen);
        base._Ready();
    }

    public override void _PhysicsProcess(double delta)
    {
        base._PhysicsProcess(delta);
        if (IsDead)
        {
            _shotsLeft = 0;
            _spinSound.Stop();
        }

        _nextShotIn -= (float)delta;
        if (_shotsLeft > 0 && _nextShotIn <= 0)
        {
            Shoot();
        }
    }

    protected override void TakeAim() => _spinSound.Play();

    protected override void Strike()
    {
        _shotsLeft = WeaponTuning.MinigunBurst;
        _nextShotIn = 0;
    }

    private void Shoot()
    {
        _shotsLeft--;
        _nextShotIn += WeaponTuning.Minigun.FireInterval;
        var muzzle = _muzzle.GlobalPosition;
        _bullets.Fire(muzzle, new Vector2(FacingSign, 0), WeaponTuning.Minigun, Mathf.Abs(muzzle.X - GlobalPosition.X));
        _muzzleFlash.ShowAt(muzzle);
        _shotSound.Play();
    }
}
