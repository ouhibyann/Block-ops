using BlockOps.Core.Combat;
using BlockOps.Core.Enemies;
using Godot;

namespace BlockOps.Game;

/// <summary>
/// The special enemy behind a tall shield, which stops the shots that come at it with a clang: see <see cref="Shield"/>.
/// He walks up to the player, draws it back, then charges with it, which kills whom it touches, and is open for a while
/// after. A grenade, the knife, or a jump over him, as he turns round slowly, beat him too.
/// </summary>
public partial class ShieldTrooper : SpecialEnemy
{
    public const string ScenePath = "res://enemies/ShieldTrooper.tscn";

    /// <summary>How far ahead of his feet the shield reaches, in pixels.</summary>
    private const float Reach = 20f;

    /// <summary>How high the shield stands.</summary>
    private const float Height = 32f;

    private CollisionShape2D _shieldShape = null!;
    private AudioStreamPlayer2D _clangSound = null!;
    private AudioStreamPlayer2D _bashSound = null!;
    private Blow _bash = null!;
    private float _shieldX;

    /// <summary>Whether his shield is down: after a charge, until he gets his breath back.</summary>
    public bool IsOpen => Phase == FootSoldierPhase.Cooldown && !_bash.Lasts;

    protected override FootSoldierTuning Tuning => FootSoldierTuning.ShieldTrooper;

    public override void _Ready()
    {
        _shieldShape = GetNode<CollisionShape2D>("%ShieldShape");
        _shieldX = _shieldShape.Position.X;
        _clangSound = GetNode<AudioStreamPlayer2D>("%ClangSound");
        _bashSound = GetNode<AudioStreamPlayer2D>("%BashSound");
        _bash = new Blow(this, Reach, Height);
        base._Ready();
        HoldShield();
    }

    public override void _PhysicsProcess(double delta)
    {
        base._PhysicsProcess(delta);
        if (!IsDead)
        {
            _bash.Step(FacingSign, (float)delta);
        }

        HoldShield();
    }

    protected override void Strike()
    {
        _bash.Strike(Tuning.LungeTime);
        _bashSound.Play();
    }

    protected override bool Blocks(Hit hit)
    {
        if (IsOpen || !Shield.Stops(hit, Facing))
        {
            return false;
        }

        _clangSound.Play();
        return true;
    }

    /// <summary>Shots stop on the shield while he holds it up, on the side that he faces.</summary>
    private void HoldShield()
    {
        _shieldShape.Position = _shieldShape.Position with { X = FacingSign * _shieldX };
        _shieldShape.Disabled = IsDead || IsOpen;
    }
}
