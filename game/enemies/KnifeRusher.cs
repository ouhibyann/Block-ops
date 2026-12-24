using BlockOps.Core.Combat;
using BlockOps.Core.Enemies;
using BlockOps.Core.Weapons;
using Godot;

namespace BlockOps.Game;

/// <summary>
/// The enemy who runs the player down with a machete. Within reach, he raises it, which rings, then lunges with a slash
/// that kills whom the blade touches: the moment to shoot him, or to jump over him.
/// </summary>
public partial class KnifeRusher : FootSoldier
{
    public const string ScenePath = "res://enemies/KnifeRusher.tscn";

    /// <summary>How far ahead of his feet the blade reaches, in pixels.</summary>
    private const float Reach = 26f;

    /// <summary>How high the blade sweeps, from his feet: the height of a man.</summary>
    private const float Sweep = 30f;

    private AudioStreamPlayer2D _drawSound = null!;
    private AudioStreamPlayer2D _slashSound = null!;
    private PhysicsShapeQueryParameters2D _slashQuery = null!;
    private float _slashTimeLeft;

    protected override FootSoldierTuning Tuning => FootSoldierTuning.KnifeRusher;

    public override void _Ready()
    {
        _drawSound = GetNode<AudioStreamPlayer2D>("%DrawSound");
        _slashSound = GetNode<AudioStreamPlayer2D>("%SlashSound");
        _slashQuery = new PhysicsShapeQueryParameters2D
        {
            Shape = new RectangleShape2D { Size = new Vector2(Reach, Sweep) },
            CollisionMask = 1u << (PhysicsLayers.PlayerHurtbox - 1),
            CollideWithAreas = true,
            CollideWithBodies = false,
        };
        base._Ready();
    }

    public override void _PhysicsProcess(double delta)
    {
        base._PhysicsProcess(delta);
        if (_slashTimeLeft > 0 && !IsDead)
        {
            _slashTimeLeft = SlashHits() ? 0 : _slashTimeLeft - (float)delta;
        }
    }

    protected override void TakeAim() => _drawSound.Play();

    protected override void Strike()
    {
        _slashTimeLeft = Tuning.LungeTime;
        _slashSound.Play();
    }

    /// <summary>Hits the player if the blade touches him, and returns whether it does.</summary>
    private bool SlashHits()
    {
        _slashQuery.Transform = new Transform2D(0, GlobalPosition + new Vector2(FacingSign * Reach / 2, -Sweep / 2));
        foreach (var hit in GetWorld2D().DirectSpaceState.IntersectShape(_slashQuery))
        {
            using (hit)
            {
                if (hit["collider"].AsGodotObject() is Hurtbox hurtbox)
                {
                    hurtbox.TakeHit(new Hit(Attack.Knife, 1));
                    return true;
                }
            }
        }

        return false;
    }
}
