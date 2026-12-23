using BlockOps.Core.Combat;
using BlockOps.Core.Weapons;
using Godot;

namespace BlockOps.Game;

/// <summary>
/// Training target. It counts the hits it takes, and flashes and knocks on each. With <see cref="MaxHealth"/> set, the
/// hits wear it down: once broken, its target bursts into bricks and is gone, and attacks pass it by, until it stands
/// back up, whole again, <see cref="StandUpDelay"/> seconds later. Without, nothing breaks it.
/// </summary>
public partial class TargetDummy : Node2D
{
    public const string ScenePath = "res://training/TargetDummy.tscn";

    /// <summary>Seconds a broken dummy stays down before it stands back up.</summary>
    public const double StandUpDelay = 2;

    private const double FlashTime = 0.1;

    private Node2D _look = null!;
    private Node2D _target = null!;
    private BrickBurst _bricks = null!;
    private AudioStreamPlayer2D _hitSound = null!;
    private CollisionShape2D _hurtboxShape = null!;
    private Health? _health;
    private Tween? _flash;

    /// <summary>Hit points of the dummy, or 0 for a dummy that nothing breaks. Set it before the dummy is ready.</summary>
    [Export]
    public int MaxHealth { get; set; }

    /// <summary>Number of hits taken.</summary>
    public int Hits { get; private set; }

    /// <summary>Kind of attack of the last hit taken, if any.</summary>
    public Attack? LastAttack { get; private set; }

    /// <summary>Whether the dummy is broken, waiting to stand back up.</summary>
    public bool IsBroken => _health?.IsDead ?? false;

    public override void _Ready()
    {
        _look = GetNode<Node2D>("%Look");
        _target = GetNode<Node2D>("%Target");
        _bricks = GetNode<BrickBurst>("%Bricks");
        _hitSound = GetNode<AudioStreamPlayer2D>("%HitSound");
        var hurtbox = GetNode<Hurtbox>("%Hurtbox");
        _hurtboxShape = hurtbox.GetNode<CollisionShape2D>("Shape");
        hurtbox.HitTaken += OnHit;
        if (MaxHealth > 0)
        {
            _health = new Health(MaxHealth);
        }
    }

    private void OnHit(Hit hit)
    {
        if (IsBroken)
        {
            return;
        }

        Hits++;
        LastAttack = hit.Attack;
        _flash?.Kill();
        // Colours multiplied past 1 saturate, so every part of the look turns white, then fades back.
        _look.Modulate = new Color(10, 10, 10);
        _flash = CreateTween();
        _flash.TweenProperty(_look, "modulate", Colors.White, FlashTime);
        _hitSound.Play();
        if (_health?.TakeHit(hit.Damage) == HitOutcome.Killed)
        {
            Break();
        }
    }

    private void Break()
    {
        // Attacks find hurtboxes with physics queries, which a disabled shape leaves at once.
        _target.Visible = false;
        _bricks.Burst();
        _hurtboxShape.Disabled = true;
        var standUp = CreateTween().SetProcessMode(Tween.TweenProcessMode.Physics);
        standUp.TweenInterval(StandUpDelay);
        standUp.TweenCallback(Callable.From(StandUp));
    }

    private void StandUp()
    {
        _health?.Restore();
        _target.Visible = true;
        _hurtboxShape.Disabled = false;
    }
}
