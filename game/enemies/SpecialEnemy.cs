using BlockOps.Core.Combat;
using Godot;

namespace BlockOps.Game;

/// <summary>
/// A special enemy, in a yellow helmet: tougher than the others, it takes several hits. Each one flashes it white and
/// thuds, and as it wears down, its armour breaks off, brick by brick. It always leaves a <see cref="Pickup"/>.
/// </summary>
/// <remarks>Its scenes inherit <c>SpecialEnemy.tscn</c>, and add what their kind fires or strikes with.</remarks>
public abstract partial class SpecialEnemy : FootSoldier
{
    private const double FlashTime = 0.1;

    private BrickBurst _armour = null!;
    private AudioStreamPlayer2D _armourSound = null!;
    private Tween? _flash;
    private int _wearShown;

    /// <summary>
    /// What it looks like once worn: the frames of each stage of <see cref="EnemyLife.Wear"/>, from the first one with
    /// something missing to the last one alive.
    /// </summary>
    [Export]
    public SpriteFrames[] Worn { get; set; } = [];

    public override void _Ready()
    {
        _armour = GetNode<BrickBurst>("%Armour");
        _armourSound = GetNode<AudioStreamPlayer2D>("%ArmourSound");
        base._Ready();
    }

    protected override void OnWounded()
    {
        _armourSound.Play();
        Flash();
        var wear = Mathf.Min(Wear, Worn.Length);
        if (wear > _wearShown)
        {
            _wearShown = wear;
            WearDown(Worn[wear - 1]);
        }
    }

    /// <summary>Turns it white, whatever its colours, as those multiplied past 1 saturate, then back.</summary>
    private void Flash()
    {
        _flash?.Kill();
        Body.Modulate = new Color(10, 10, 10);
        _flash = CreateTween();
        _flash.TweenProperty(Body, "modulate", Colors.White, FlashTime);
    }

    /// <summary>
    /// Breaks a part of its armour off: it goes on with what it does, in <paramref name="frames"/>, from the same frame
    /// of the same animation.
    /// </summary>
    private void WearDown(SpriteFrames frames)
    {
        var (animation, frame, progress) = (Body.Animation, Body.Frame, Body.FrameProgress);
        Body.SpriteFrames = frames;
        Body.Play(animation);
        Body.SetFrameAndProgress(frame, progress);
        _armour.Burst();
    }
}
