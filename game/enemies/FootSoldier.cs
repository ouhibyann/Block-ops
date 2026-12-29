using System;
using System.Linq;
using BlockOps.Core.Combat;
using BlockOps.Core.Enemies;
using BlockOps.Core.Movement;
using BlockOps.Core.Weapons;
using Godot;

namespace BlockOps.Game;

/// <summary>
/// An enemy on foot, the base of each kind. Each physics frame it tells its <see cref="FootSoldierBrain"/> what it
/// perceives, then moves and attacks as ordered; its kind brings its <see cref="Tuning"/> and its <see cref="Strike"/>.
/// Its look shows what it does: walking or standing on patrol, flinching with a "!" and two blips once it spots the
/// player, then raising its weapon, attacking, and running at him. The player's attacks hit its <see cref="Hurtbox"/>,
/// and any hit kills it unless it is a <see cref="SpecialEnemy"/>. A kill scores its points. The body falls with a cry,
/// lies for <see cref="CorpseTime"/>, then breaks up into bricks and vanishes once its shots have landed. Now and then,
/// it leaves a <see cref="Pickup"/>.
/// </summary>
/// <remarks>Its scenes inherit <c>FootSoldier.tscn</c>, and add what their kind fires or strikes with.</remarks>
public abstract partial class FootSoldier : CharacterBody2D, IEnemy
{
    /// <summary>Node group of the living enemies on foot.</summary>
    public static readonly StringName Group = "foot_soldiers";

    /// <summary>How long the body lies dead before it vanishes, in seconds.</summary>
    public const float CorpseTime = 1f;

    /// <summary>How far apart they stand, at least, so that each can be seen.</summary>
    private const float ElbowRoom = 14f;

    /// <summary>How far it falls below the screen before it dies: a pit, or the end of the level.</summary>
    private const float PitDepth = 48f;

    /// <summary>How far below its feet it looks for ground ahead: any less is a step down.</summary>
    private const float StepDown = 96f;

    /// <summary>How high its shots fly, and its view of the player with them, in pixels from its feet.</summary>
    private const float ShotHeight = 17f;

    /// <summary>How long it is off the ground before it shows, so that a small bump on its way does not.</summary>
    private const float HopShowDelay = 0.05f;

    private Node2D _look = null!;
    private AnimatedSprite2D _body = null!;
    private Node2D _alertMark = null!;
    private AnimatedSprite2D _deadLook = null!;
    private BrickBurst _bricks = null!;
    private Hurtbox _hurtbox = null!;
    private AudioStreamPlayer2D _alertSound = null!;
    private AudioStreamPlayer2D _deathSound = null!;
    private EnemyLife _life = null!;
    private FootSoldierOrders _orders;
    private float _airTime;
    private float _dropTimeLeft;
    private float _corpseTimeLeft;

    public event Action? Defeated;

    /// <summary>
    /// How far it patrols to each side of where it stands when ready, in pixels, or 0 to stand guard there. Set it
    /// before it is ready.
    /// </summary>
    [Export]
    public float PatrolRange { get; set; }

    /// <summary>
    /// Whether it faces right when ready. By default, it faces left, towards the player coming from the start of the
    /// level. Set it before it is ready.
    /// </summary>
    [Export]
    public bool FacesRight { get; set; }

    public bool Assaults { get; set; }

    /// <summary>What it is doing, from when it is ready.</summary>
    public FootSoldierPhase Phase => Brain.Phase;

    /// <summary>Where it faces, from when it is ready.</summary>
    public Facing Facing => Brain.Facing;

    public bool IsDead => _life.IsDead;

    public bool IsRoadkillImmune => Tuning.IsRoadkillImmune;

    /// <summary>The point that a guided rocket tracks while the soldier is alive.</summary>
    public Vector2 AimPoint => _hurtbox.GlobalBounds.GetCenter();

    /// <summary>The values of its kind.</summary>
    protected abstract FootSoldierTuning Tuning { get; }

    /// <summary>How worn it is, from when it is ready: see <see cref="EnemyLife.Wear"/>.</summary>
    protected int Wear => _life.Wear;

    /// <summary>What it looks like while it is alive, from when it is ready.</summary>
    protected AnimatedSprite2D Body => _body;

    /// <summary>Its mind, from when it is ready.</summary>
    protected FootSoldierBrain Brain { get; private set; } = null!;

    /// <summary>1 while it faces right, -1 while it faces left.</summary>
    protected int FacingSign => Facing == Facing.Right ? 1 : -1;

    /// <summary>Fastest that it falls, in pixels per second.</summary>
    protected virtual float FallSpeed => MovementTuning.MaxFallSpeed;

    /// <summary>Whether nothing of what it fired still shows: once dead, the body can vanish.</summary>
    protected virtual bool IsSpent => true;

    public override void _Ready()
    {
        _look = GetNode<Node2D>("%Look");
        _body = GetNode<AnimatedSprite2D>("%Body");
        _alertMark = GetNode<Node2D>("%AlertMark");
        _deadLook = GetNode<AnimatedSprite2D>("%DeadLook");
        _bricks = GetNode<BrickBurst>("%Bricks");
        _hurtbox = GetNode<Hurtbox>("%Hurtbox");
        _alertSound = GetNode<AudioStreamPlayer2D>("%AlertSound");
        _deathSound = GetNode<AudioStreamPlayer2D>("%DeathSound");
        _life = new EnemyLife(Tuning.MaxHealth, Tuning.Points, Level.EventsOf(this));
        var facing = FacesRight ? Facing.Right : Facing.Left;
        Brain = new FootSoldierBrain(Tuning, GlobalPosition.X, PatrolRange, DrawStandOff(), facing);
        if (Assaults)
        {
            Brain.Attack();
        }

        _hurtbox.HitTaken += OnHit;
        AddToGroup(Group);
        ShowPhase();
    }

    public override void _PhysicsProcess(double delta)
    {
        var phaseBefore = Phase;
        _orders = Brain.Step(Senses(), (float)delta);
        var fallSpeed = Mathf.Min(Velocity.Y + (MovementTuning.Gravity * (float)delta), FallSpeed);
        Velocity = new Vector2(_orders.VelocityX, _orders.Hops ? -Tuning.HopSpeed : fallSpeed);
        _dropTimeLeft = _orders.Drops ? MovementTuning.DropThroughTime : Mathf.Max(_dropTimeLeft - (float)delta, 0);
        SetCollisionMaskValue(PhysicsLayers.Platforms, _dropTimeLeft == 0);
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

        if (Phase == FootSoldierPhase.Aim && phaseBefore != FootSoldierPhase.Aim)
        {
            TakeAim();
        }

        if (_orders.Attacks)
        {
            Strike();
        }
    }

    /// <summary>
    /// Kills it outright, unless it is dead, with a shot that no health withstands: it dies as any killing hit kills
    /// it, and scores its points.
    /// </summary>
    public void Kill() => OnHit(new Hit(Attack.Shot, int.MaxValue));

    /// <summary>It attacks straight ahead, on the frame that its brain orders it.</summary>
    protected abstract void Strike();

    /// <summary>It starts to aim: the tell that its attack is coming.</summary>
    protected virtual void TakeAim()
    {
    }

    /// <summary>Whether it stops <paramref name="hit"/>, which then does nothing to it.</summary>
    protected virtual bool Blocks(Hit hit) => false;

    /// <summary>A hit has just hurt or killed it.</summary>
    protected virtual void OnWounded()
    {
    }

    /// <summary>
    /// What it perceives: where it and the player stand, whether the screen shows it, whether it stands on the ground,
    /// what stops it ahead, a wall or a pit, whether the player is behind cover, and whether there is room to stand here.
    /// </summary>
    private FootSoldierSenses Senses()
    {
        var player = GetTree().GetFirstNodeInGroup(Player.Group) is Player { Life.IsDead: false } alive ? alive : null;
        return new FootSoldierSenses
        {
            Feet = GlobalPosition.ToNumerics(),
            Player = player?.GlobalPosition.ToNumerics(),
            PlayerOnFloor = player?.IsOnFloor() ?? false,
            OnScreen = this.GetScreenRect().HasPoint(GlobalPosition),
            OnFloor = IsOnFloor(),
            Blocked = IsOnWall() && GetWallNormal().X * FacingSign < 0,
            PitAhead = IsOnFloor() && !HasGroundAhead(),
            Covered = player is not null && HasCover(player.GlobalPosition.X),
            Crowded = GetTree().GetNodesInGroup(Group).OfType<FootSoldier>().Any(IsCrowdedBy),
        };
    }

    /// <summary>
    /// Whether <paramref name="other"/> stands level with it or at its heels. Of two in the same place, only one feels
    /// crowded, and moves on.
    /// </summary>
    private bool IsCrowdedBy(FootSoldier other)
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

    /// <summary>Whether a wall would stop its shots before they reach <paramref name="x"/>.</summary>
    private bool HasCover(float x)
    {
        var from = GlobalPosition + new Vector2(0, -ShotHeight);
        var ray = PhysicsRayQueryParameters2D.Create(from, new Vector2(x, from.Y), 1u << (PhysicsLayers.World - 1));
        return GetWorld2D().DirectSpaceState.IntersectRay(ray).Count > 0;
    }

    private int DrawStandOff() => Level.Of(this) is { } level
        ? level.Random.Next(Tuning.MinFirstStandOff, Tuning.MaxFirstStandOff + 1)
        : Tuning.MaxFirstStandOff;

    private void OnHit(Hit hit)
    {
        if (IsDead || Blocks(hit))
        {
            return;
        }

        var outcome = _life.TakeHit(hit);
        OnWounded();
        if (outcome != HitOutcome.Killed)
        {
            return;
        }

        Brain.Die();
        RemoveFromGroup(Group);
        // Remove the whole hurtbox from attack queries at once, including any shield.
        _hurtbox.CollisionLayer = 0;
        _corpseTimeLeft = CorpseTime;
        _deadLook.ShowAnimation(FootSoldierAnimations.Die, restart: true);
        _deathSound.Play();
        ShowPhase();
        Defeated?.Invoke();
        LeaveDrop();
    }

    /// <summary>
    /// Leaves behind what the level deals it, if anything, or always something for a special enemy, unless nobody sees it
    /// die: one lost in a pit leaves nothing.
    /// </summary>
    private void LeaveDrop()
    {
        if (Level.Of(this) is not { } level || !this.GetScreenRect().HasPoint(GlobalPosition))
        {
            return;
        }

        var kind = Tuning.IsSpecial ? level.Drops.DealForSure(level.Random) : level.Drops.Deal(level.Random);
        if (kind is { } dealt)
        {
            Pickup.Drop(dealt, GetParent(), GlobalPosition);
        }
    }

    /// <summary>
    /// Counts the corpse time down, then breaks the corpse up, and frees the body once its shots have landed too.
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

        if (_corpseTimeLeft == 0 && IsSpent)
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
        var phase = Phase;
        var scale = new Vector2(FacingSign, 1);
        _look.Visible = phase != FootSoldierPhase.Dead;
        _look.Scale = scale;
        _deadLook.Visible = phase == FootSoldierPhase.Dead && _corpseTimeLeft > 0;
        _deadLook.Scale = scale;
        _alertMark.Visible = phase == FootSoldierPhase.Alert;
        if (phase != FootSoldierPhase.Dead)
        {
            _body.ShowAnimation(
                FootSoldierAnimations.Body(phase, moving: _orders.VelocityX != 0, airborne: _airTime > HopShowDelay));
        }
    }
}
