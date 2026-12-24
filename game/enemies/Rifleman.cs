using System;
using System.Linq;
using BlockOps.Core.Combat;
using BlockOps.Core.Enemies;
using BlockOps.Core.Movement;
using BlockOps.Core.Weapons;
using Godot;

namespace BlockOps.Game;

/// <summary>
/// The basic foot soldier, and the base for every standard enemy. Each physics frame it tells its
/// <see cref="RiflemanBrain"/> what it perceives, then walks and fires as ordered: one shot straight ahead, at chest
/// height, from the muzzle of its raised rifle, which flashes and cracks. Its look shows what it does: walking or
/// standing on patrol, flinching with a "!" and two blips once it spots the player, then raising its rifle to aim, firing,
/// and running at him. The player's attacks hit its <see cref="Hurtbox"/>, and any hit kills it, which scores its points:
/// the body falls dead with a cry and lies for <see cref="CorpseTime"/>, then breaks up into bricks, and vanishes once its
/// shots have landed.
/// </summary>
public partial class Rifleman : CharacterBody2D, IEnemy
{
    public const string ScenePath = "res://enemies/Rifleman.tscn";

    /// <summary>Node group of the living Riflemen.</summary>
    public static readonly StringName Group = "riflemen";

    /// <summary>How long the body lies dead before it vanishes, in seconds.</summary>
    public const float CorpseTime = 1f;

    /// <summary>How far apart they stand, at least, so that each can be seen.</summary>
    private const float ElbowRoom = 14f;

    /// <summary>How far it falls below the screen before it dies: a pit, or the end of the level.</summary>
    private const float PitDepth = 48f;

    /// <summary>How far below its feet it looks for ground ahead: any less is a step down.</summary>
    private const float StepDown = 96f;

    /// <summary>How long it is off the ground before it shows, so that a small bump on its way does not.</summary>
    private const float HopShowDelay = 0.05f;

    private static readonly WeaponStats Rifle = RiflemanTuning.Rifle;

    private Node2D _look = null!;
    private AnimatedSprite2D _body = null!;
    private Marker2D _muzzle = null!;
    private OneShotEffect _muzzleFlash = null!;
    private Node2D _alertMark = null!;
    private AnimatedSprite2D _deadLook = null!;
    private BrickBurst _bricks = null!;
    private CollisionShape2D _hurtShape = null!;
    private BulletPool _bullets = null!;
    private AudioStreamPlayer2D _alertSound = null!;
    private AudioStreamPlayer2D _shotSound = null!;
    private AudioStreamPlayer2D _deathSound = null!;
    private EnemyLife _life = null!;
    private RiflemanBrain _brain = null!;
    private RiflemanOrders _orders;
    private float _airTime;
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

    public bool Assaults { get; set; }

    /// <summary>What it is doing, from when it is ready.</summary>
    public RiflemanPhase Phase => _brain.Phase;

    /// <summary>Where it faces, from when it is ready.</summary>
    public Facing Facing => _brain.Facing;

    public bool IsDead => _life.IsDead;

    private int FacingSign => Facing == Facing.Right ? 1 : -1;

    public override void _Ready()
    {
        _look = GetNode<Node2D>("%Look");
        _body = GetNode<AnimatedSprite2D>("%Body");
        _muzzle = GetNode<Marker2D>("%Muzzle");
        _muzzleFlash = GetNode<OneShotEffect>("%MuzzleFlash");
        _alertMark = GetNode<Node2D>("%AlertMark");
        _deadLook = GetNode<AnimatedSprite2D>("%DeadLook");
        _bricks = GetNode<BrickBurst>("%Bricks");
        _hurtShape = GetNode<CollisionShape2D>("%HurtShape");
        _bullets = GetNode<BulletPool>("%Bullets");
        _bullets.Fill(Rifle.MaxShotsOnScreen);
        _alertSound = GetNode<AudioStreamPlayer2D>("%AlertSound");
        _shotSound = GetNode<AudioStreamPlayer2D>("%ShotSound");
        _deathSound = GetNode<AudioStreamPlayer2D>("%DeathSound");
        _life = new EnemyLife(RiflemanTuning.MaxHealth, RiflemanTuning.Points, Level.EventsOf(this));
        var facing = FacesRight ? Facing.Right : Facing.Left;
        _brain = new RiflemanBrain(GlobalPosition.X, PatrolRange, DrawStandOff(), facing);
        if (Assaults)
        {
            _brain.Attack();
        }

        GetNode<Hurtbox>("%Hurtbox").HitTaken += OnHit;
        AddToGroup(Group);
        ShowPhase();
    }

    public override void _PhysicsProcess(double delta)
    {
        _orders = _brain.Step(Senses(), (float)delta);
        var fallSpeed = Mathf.Min(Velocity.Y + (MovementTuning.Gravity * (float)delta), MovementTuning.MaxFallSpeed);
        Velocity = new Vector2(_orders.VelocityX, _orders.Hops ? -RiflemanTuning.HopSpeed : fallSpeed);
        MoveAndSlide();
        _airTime = IsOnFloor() ? 0 : _airTime + (float)delta;
        if (IsDead)
        {
            Rot((float)delta);
        }
        else if (GlobalPosition.Y > this.GetScreenRect().End.Y + PitDepth)
        {
            Kill();
        }

        ShowPhase();
        if (_orders.Spots)
        {
            _alertSound.Play();
        }

        if (_orders.Fires)
        {
            _bullets.Fire(_muzzle.GlobalPosition, new Vector2(FacingSign, 0), Rifle);
            // The flash turns with the look, which faces the Rifleman's way.
            _muzzleFlash.ShowAt(_muzzle.GlobalPosition);
            _shotSound.Play();
        }
    }

    /// <summary>
    /// Kills it outright, unless it is dead, with a shot that no health withstands: it dies as any killing hit kills
    /// it, and scores its points.
    /// </summary>
    public void Kill() => OnHit(new Hit(Attack.Shot, int.MaxValue));

    /// <summary>
    /// What it perceives: where it and the player stand, whether the screen shows it, whether it stands on the ground,
    /// what stops it ahead, a wall or a pit, and whether there is room to stand here.
    /// </summary>
    private RiflemanSenses Senses() => new()
    {
        X = GlobalPosition.X,
        PlayerX = GetTree().GetFirstNodeInGroup(Player.Group) is Player { Life.IsDead: false } player
            ? player.GlobalPosition.X
            : null,
        OnScreen = this.GetScreenRect().HasPoint(GlobalPosition),
        OnFloor = IsOnFloor(),
        Blocked = IsOnWall() && GetWallNormal().X * FacingSign < 0,
        PitAhead = IsOnFloor() && !HasGroundAhead(),
        Crowded = GetTree().GetNodesInGroup(Group).OfType<Rifleman>().Any(IsCrowdedBy),
    };

    /// <summary>
    /// Whether <paramref name="other"/> stands level with it or at its heels. Of two in the same place, only one feels
    /// crowded, and moves on.
    /// </summary>
    private bool IsCrowdedBy(Rifleman other)
    {
        var ahead = (GlobalPosition.X - other.GlobalPosition.X) * FacingSign;
        return other.Velocity.X == 0 && ahead < ElbowRoom
            && (ahead > 0 || (ahead == 0 && other.GetInstanceId() < GetInstanceId()));
    }

    /// <summary>Whether there is ground to land on just ahead of its body.</summary>
    private bool HasGroundAhead()
    {
        var from = GlobalPosition + new Vector2(FacingSign * 10, -1);
        var ray = PhysicsRayQueryParameters2D.Create(from, from + new Vector2(0, StepDown), CollisionMask);
        return GetWorld2D().DirectSpaceState.IntersectRay(ray).Count > 0;
    }

    private int DrawStandOff() => Level.Of(this) is { } level
        ? level.Random.Next(RiflemanTuning.MinFirstStandOff, RiflemanTuning.MaxFirstStandOff + 1)
        : RiflemanTuning.MaxFirstStandOff;

    private void OnHit(Hit hit)
    {
        if (_life.TakeHit(hit) != HitOutcome.Killed)
        {
            return;
        }

        _brain.Die();
        RemoveFromGroup(Group);
        // Attacks find hurtboxes with physics queries, which a disabled shape leaves at once.
        _hurtShape.Disabled = true;
        _corpseTimeLeft = CorpseTime;
        _deadLook.ShowAnimation(RiflemanAnimations.Die, restart: true);
        _deathSound.Play();
        ShowPhase();
        Defeated?.Invoke();
    }

    /// <summary>
    /// Counts the corpse time down, then breaks the corpse up, and frees the body once its shots have landed too: the
    /// bullets are its children.
    /// </summary>
    private void Rot(float delta)
    {
        if (_corpseTimeLeft > 0)
        {
            _corpseTimeLeft = Mathf.Max(_corpseTimeLeft - delta, 0);
            if (_corpseTimeLeft == 0)
            {
                BreakUp();
            }
        }

        if (_corpseTimeLeft == 0 && _bullets.IsSpent)
        {
            QueueFree();
        }
    }

    /// <summary>
    /// Scatters the bricks of the corpse, which the body hides at once. They burst in the level, where they outlive
    /// the body with their clatter, and free themselves once they have all faded out.
    /// </summary>
    private void BreakUp()
    {
        _bricks.Reparent(GetParent());
        _bricks.Finished += _bricks.QueueFree;
        _bricks.Burst();
    }

    /// <summary>
    /// Shows it facing its way, doing what its phase says, with the alert over its head as it spots the player, or
    /// fallen dead.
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
        if (phase != RiflemanPhase.Dead)
        {
            _body.ShowAnimation(
                RiflemanAnimations.Body(phase, moving: _orders.VelocityX != 0, airborne: _airTime > HopShowDelay));
        }
    }
}
