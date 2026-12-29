using BlockOps.Core.Enemies;
using BlockOps.Core.Weapons;
using Godot;

namespace BlockOps.Game;

/// <summary>
/// The special enemy who lobs grenades from afar, over any cover: he winds up, a red one sparking in his hand, then
/// throws it where the player stands. See <see cref="Grenade"/>, which bursts as it lands.
/// </summary>
public partial class Grenadier : SpecialEnemy
{
    public const string ScenePath = "res://enemies/Grenadier.tscn";

    /// <summary>How near he can throw, in pixels ahead of his feet, so that he does not blow himself up.</summary>
    private const float MinThrow = 16f;

    /// <summary>How far he can throw: half a screen.</summary>
    private const float MaxThrow = 192f;

    private PackedScene _grenadeScene = null!;
    private Marker2D _hand = null!;
    private AudioStreamPlayer2D _throwSound = null!;

    protected override FootSoldierTuning Tuning => FootSoldierTuning.Grenadier;

    public override void _Ready()
    {
        _grenadeScene = GD.Load<PackedScene>(Grenade.ScenePath);
        _hand = GetNode<Marker2D>("%Hand");
        _throwSound = GetNode<AudioStreamPlayer2D>("%ThrowSound");
        base._Ready();
    }

    protected override void Strike()
    {
        var grenade = _grenadeScene.Instantiate<Grenade>();
        (Level.Of(this) ?? GetParent()).AddChild(grenade);
        var hand = _hand.GlobalPosition;
        var velocity = GrenadeFlight.LobVelocity(hand.ToNumerics(), Target().ToNumerics(), WeaponTuning.LobTime);
        grenade.Throw(hand, velocity.ToGodot(), Level.EventsOf(this), atPlayer: true);
        _throwSound.Play();
    }

    /// <summary>The feet of the player, within his range ahead of him, or halfway there once the player is dead.</summary>
    private Vector2 Target()
    {
        var ahead = GetTree().GetFirstNodeInGroup(Player.Group) is Player { Life.IsDead: false } player
            ? player.GlobalPosition - GlobalPosition
            : new Vector2(FacingSign * MaxThrow / 2, 0);
        return GlobalPosition + new Vector2(FacingSign * Mathf.Clamp(ahead.X * FacingSign, MinThrow, MaxThrow), ahead.Y);
    }
}
