using BlockOps.Core.Enemies;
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
    private Blow _slash = null!;

    protected override FootSoldierTuning Tuning => FootSoldierTuning.KnifeRusher;

    public override void _Ready()
    {
        _drawSound = GetNode<AudioStreamPlayer2D>("%DrawSound");
        _slashSound = GetNode<AudioStreamPlayer2D>("%SlashSound");
        _slash = new Blow(this, Reach, Sweep);
        base._Ready();
    }

    public override void _PhysicsProcess(double delta)
    {
        base._PhysicsProcess(delta);
        if (!IsDead)
        {
            _slash.Step(FacingSign, (float)delta);
        }
    }

    protected override void TakeAim() => _drawSound.Play();

    protected override void Strike()
    {
        _slash.Strike(Tuning.LungeTime);
        _slashSound.Play();
    }
}
