using System;
using BlockOps.Core.Combat;
using BlockOps.Core.Enemies;
using BlockOps.Core.Movement;
using BlockOps.Core.Weapons;
using Godot;

namespace BlockOps.Game;

/// <summary>
/// The basic foot soldier, and the base for every standard enemy. Each physics frame it tells its
/// <see cref="RiflemanBrain"/> what it perceives, then walks and fires as ordered: one shot straight ahead, at chest
/// height, from the muzzle of its raised rifle. Its look shows what it does: a "!" over its head once it spots the
/// player, then its rifle raised while it aims. The player's attacks hit its <see cref="Hurtbox"/>, and any hit kills
/// it, which scores its points: the body lies dead for <see cref="CorpseTime"/>, then vanishes once its shots have
/// landed.
/// </summary>
public partial class Rifleman : CharacterBody2D, IEnemy
{
    public const string ScenePath = "res://enemies/Rifleman.tscn";

    /// <summary>How long the body lies dead before it vanishes, in seconds.</summary>
    public const float CorpseTime = 1f;

    private static readonly WeaponStats Rifle = RiflemanTuning.Rifle;

    private Node2D _look = null!;
    private Node2D _rifleLowered = null!;
    private Node2D _rifleRaised = null!;
    private Marker2D _muzzle = null!;
    private Node2D _alertMark = null!;
    private Node2D _deadLook = null!;
    private CollisionShape2D _hurtShape = null!;
    private BulletPool _bullets = null!;
    private EnemyLife _life = null!;
    private RiflemanBrain _brain = null!;
    private float _corpseTimeLeft;

    public event Action? Defeated;

    /// <summary>
    /// How far it patrols to each side of where it stands when ready, in pixels, or 0 to stand guard there. Set it
    /// before the Rifleman is ready.
    /// </summary>
    [Export]
    public float PatrolRange { get; set; }

    /// <summary>
    /// Whether it faces right when ready. By default, it faces left, towards the player coming from the start of the
    /// level. Set it before the Rifleman is ready.
    /// </summary>
    [Export]
    public bool FacesRight { get; set; }

    /// <summary>What it is doing, from when it is ready.</summary>
    public RiflemanPhase Phase => _brain.Phase;

    /// <summary>Where it faces, from when it is ready.</summary>
    public Facing Facing => _brain.Facing;

    public bool IsDead => _life.IsDead;

    private int FacingSign => Facing == Facing.Right ? 1 : -1;

    public override void _Ready()
    {
        _look = GetNode<Node2D>("%Look");
        _rifleLowered = GetNode<Node2D>("%RifleLowered");
        _rifleRaised = GetNode<Node2D>("%RifleRaised");
        _muzzle = GetNode<Marker2D>("%Muzzle");
        _alertMark = GetNode<Node2D>("%AlertMark");
        _deadLook = GetNode<Node2D>("%DeadLook");
        _hurtShape = GetNode<CollisionShape2D>("%HurtShape");
        _bullets = GetNode<BulletPool>("%Bullets");
        _bullets.Fill(Rifle.MaxShotsOnScreen);
        _life = new EnemyLife(RiflemanTuning.MaxHealth, RiflemanTuning.Points, Level.EventsOf(this));
        _brain = new RiflemanBrain(GlobalPosition.X, PatrolRange, FacesRight ? Facing.Right : Facing.Left);
        GetNode<Hurtbox>("%Hurtbox").HitTaken += OnHit;
        ShowPhase();
    }

    public override void _PhysicsProcess(double delta)
    {
        var orders = _brain.Step(Senses(), (float)delta);
        var fallSpeed = Mathf.Min(Velocity.Y + (MovementTuning.Gravity * (float)delta), MovementTuning.MaxFallSpeed);
        Velocity = new Vector2(orders.VelocityX, fallSpeed);
        MoveAndSlide();
        if (IsDead)
        {
            Rot((float)delta);
        }

        ShowPhase();
        if (orders.Fires)
        {
            _bullets.Fire(_muzzle.GlobalPosition, new Vector2(FacingSign, 0), Rifle);
        }
    }

    /// <summary>
    /// What it perceives: where it and the player stand, whether the screen shows it, and whether a wall stopped its
    /// last move forward.
    /// </summary>
    private RiflemanSenses Senses() => new()
    {
        X = GlobalPosition.X,
        PlayerX = GetTree().GetFirstNodeInGroup(Player.Group) is Player { Life.IsDead: false } player
            ? player.GlobalPosition.X
            : null,
        OnScreen = this.GetScreenRect().HasPoint(GlobalPosition),
        Blocked = IsOnWall() && GetWallNormal().X * FacingSign < 0,
    };

    private void OnHit(Hit hit)
    {
        if (_life.TakeHit(hit) != HitOutcome.Killed)
        {
            return;
        }

        _brain.Die();
        // Attacks find hurtboxes with physics queries, which a disabled shape leaves at once.
        _hurtShape.Disabled = true;
        _corpseTimeLeft = CorpseTime;
        ShowPhase();
        Defeated?.Invoke();
    }

    /// <summary>
    /// Counts the corpse time down, then frees the body, once its shots have landed too: the bullets are its children.
    /// </summary>
    private void Rot(float delta)
    {
        _corpseTimeLeft = Mathf.Max(_corpseTimeLeft - delta, 0);
        if (_corpseTimeLeft == 0 && _bullets.Flying == 0)
        {
            QueueFree();
        }
    }

    /// <summary>
    /// Shows it facing its way, with its rifle down or raised and the alert over its head, or lying dead.
    /// </summary>
    private void ShowPhase()
    {
        var phase = _brain.Phase;
        var scale = new Vector2(FacingSign, 1);
        _look.Visible = phase != RiflemanPhase.Dead;
        _look.Scale = scale;
        _deadLook.Visible = phase == RiflemanPhase.Dead && _corpseTimeLeft > 0;
        _deadLook.Scale = scale;
        _alertMark.Visible = phase == RiflemanPhase.Alert;
        _rifleRaised.Visible = phase == RiflemanPhase.Aim;
        _rifleLowered.Visible = phase != RiflemanPhase.Aim;
    }
}
