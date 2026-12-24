using BlockOps.Core.Enemies;
using Godot;

namespace BlockOps.Game;

/// <summary>
/// The enemy who shells the player from afar: he kneels, his rocket blinking at the end of his bazooka, then fires it
/// straight ahead. See <see cref="Rocket"/>, which flies on without him.
/// </summary>
public partial class BazookaTrooper : FootSoldier
{
    public const string ScenePath = "res://enemies/BazookaTrooper.tscn";

    private PackedScene _rocketScene = null!;
    private Marker2D _muzzle = null!;
    private OneShotEffect _muzzleFlash = null!;

    protected override FootSoldierTuning Tuning => FootSoldierTuning.BazookaTrooper;

    public override void _Ready()
    {
        _rocketScene = GD.Load<PackedScene>(Rocket.ScenePath);
        _muzzle = GetNode<Marker2D>("%Muzzle");
        _muzzleFlash = GetNode<OneShotEffect>("%MuzzleFlash");
        base._Ready();
    }

    protected override void Strike()
    {
        var rocket = _rocketScene.Instantiate<Rocket>();
        (Level.Of(this) ?? GetParent()).AddChild(rocket);
        var muzzle = _muzzle.GlobalPosition;
        rocket.Launch(muzzle, FacingSign, Level.EventsOf(this), Mathf.Abs(muzzle.X - GlobalPosition.X));
        _muzzleFlash.ShowAt(muzzle);
    }
}
