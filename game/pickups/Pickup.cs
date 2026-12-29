using BlockOps.Core.Pickups;
using BlockOps.Core.Weapons;
using Godot;

namespace BlockOps.Game;

/// <summary>
/// Something good that the player takes by touching it: the crate of a weapon, an ammo box, food or gold. What it gives
/// is his at once, to its sound, and the name of it rises, kept on the screen, then fades out. One placed in a level
/// waits for him; one that an enemy leaves behind pops out, falls to the ground and vanishes after a while, once it has
/// blinked: see <see cref="Drop"/>.
/// </summary>
public partial class Pickup : Area2D
{
    public const string ScenePath = "res://pickups/Pickup.tscn";

    private const string PiecesFolder = "res://art/effects/";

    /// <summary>How far the name rises, in pixels.</summary>
    private const float NameRise = 26;

    /// <summary>How long the name shows, in seconds, longer than the sound.</summary>
    private const float NameTime = 1.4f;

    /// <summary>How long the name takes to fade out at the end of its time, in seconds.</summary>
    private const float NameFadeTime = 0.4f;

    /// <summary>Room between the name and the edges of the screen, in pixels.</summary>
    private const float NameMargin = 4;

    /// <summary>How far above a drop the ground that it falls to is looked for, in pixels.</summary>
    private const float GroundProbeReach = 2;

    private const uint GroundLayerBits = (1u << (PhysicsLayers.World - 1)) | (1u << (PhysicsLayers.Platforms - 1));

    private CanvasItem _look = null!;
    private Label _name = null!;

    /// <summary>How long a drop has been there, in seconds, or null for a pickup that waits for ever.</summary>
    private float? _age;

    private float _speed;
    private bool _lies;

    /// <summary>What it gives. Set it before it is ready.</summary>
    [Export]
    public PickupKind Kind { get; set; } = PickupKind.HeavyMachineGun;

    /// <summary>
    /// Leaves a pickup of <paramref name="kind"/> behind an enemy killed at <paramref name="feet"/>, in
    /// <paramref name="parent"/>.
    /// </summary>
    public static Pickup Drop(PickupKind kind, Node parent, Vector2 feet)
    {
        var pickup = GD.Load<PackedScene>(ScenePath).Instantiate<Pickup>();
        pickup.Kind = kind;
        pickup._age = 0;
        pickup._speed = -PickupTuning.PopSpeed;
        parent.AddChild(pickup);
        pickup.GlobalPosition = feet;
        return pickup;
    }

    public override void _Ready()
    {
        _look = GetNode<CanvasItem>("%Look");
        _name = GetNode<Label>("%Name");
        GetNode<AnimatedSprite2D>("%Look").Play(Kind switch
        {
            PickupKind.HeavyMachineGun => "heavy_machine_gun",
            PickupKind.Shotgun => "shotgun",
            PickupKind.Flamethrower => "flamethrower",
            PickupKind.RocketLauncher => "rocket_launcher",
            PickupKind.Ammo => "ammo",
            PickupKind.Food => "food",
            _ => "gold",
        });
        CollisionLayer = 0;
        CollisionMask = 1u << (PhysicsLayers.Player - 1);
        Monitorable = false;
        SetProcess(false);
    }

    /// <summary>Keeps the name on the screen as the level scrolls under it.</summary>
    public override void _Process(double delta)
    {
        var screen = this.GetScreenRect();
        var left = Mathf.Clamp(
            GlobalPosition.X - (_name.Size.X / 2),
            screen.Position.X + NameMargin,
            screen.End.X - NameMargin - _name.Size.X);
        _name.GlobalPosition = _name.GlobalPosition with { X = Mathf.Round(left) };
    }

    /// <summary>
    /// Gives itself to a player on it. It looks at each frame, rather than as he comes in: one who died on it takes it
    /// as soon as he is back.
    /// </summary>
    public override void _PhysicsProcess(double delta)
    {
        if (_age is { } age)
        {
            Age(age + (float)delta);
            Fall((float)delta);
            if (_age < PickupTuning.PopTime)
            {
                return;
            }
        }

        if (!HasOverlappingBodies())
        {
            return;
        }

        foreach (var body in GetOverlappingBodies())
        {
            if (body is Player { Life.IsDead: false } player)
            {
                GoTo(player);
                return;
            }
        }
    }

    /// <summary>Blinks a drop at the end of its time, then frees it.</summary>
    private void Age(float age)
    {
        _age = age;
        var timeLeft = PickupTuning.DropTime - age;
        _look.Visible = timeLeft > PickupTuning.BlinkTime || (int)(timeLeft / PickupTuning.BlinkInterval) % 2 == 0;
        if (timeLeft <= 0 || GlobalPosition.Y > this.GetScreenRect().End.Y)
        {
            QueueFree();
        }
    }

    /// <summary>Moves a drop up out of the enemy, then down to the ground, where it bounces until it lies still.</summary>
    private void Fall(float delta)
    {
        if (_lies)
        {
            return;
        }

        _speed += PickupTuning.Gravity * delta;
        var next = GlobalPosition + new Vector2(0, _speed * delta);
        if (_speed > 0 && FindGround(next) is { } ground)
        {
            next = ground;
            _speed *= -PickupTuning.Restitution;
            _lies = -_speed < PickupTuning.RestSpeed;
        }

        GlobalPosition = next;
    }

    /// <summary>The ground that it meets on its way down to <paramref name="next"/>, if any.</summary>
    private Vector2? FindGround(Vector2 next)
    {
        var ray = PhysicsRayQueryParameters2D.Create(
            GlobalPosition + (Vector2.Up * GroundProbeReach), next, GroundLayerBits);
        using var hit = GetWorld2D().DirectSpaceState.IntersectRay(ray);
        return hit.Count > 0 ? hit["position"].AsVector2() : null;
    }

    private void GoTo(Player player)
    {
        SetPhysicsProcess(false);
        Monitoring = false;
        _name.Text = Give(player);
        _look.Visible = false;
        BreakUp();
        ShowName();
    }

    /// <summary>Gives the player what it holds, and returns what to call it.</summary>
    private string Give(Player player)
    {
        switch (Kind)
        {
            case PickupKind.HeavyMachineGun:
                player.Weapon.PickUp(WeaponKind.HeavyMachineGun);
                return "HEAVY MACHINE GUN!";
            case PickupKind.Shotgun:
                player.Weapon.PickUp(WeaponKind.Shotgun);
                return "SHOTGUN!";
            case PickupKind.Flamethrower:
                player.Weapon.PickUp(WeaponKind.Flamethrower);
                return "FLAMETHROWER!";
            case PickupKind.RocketLauncher:
                player.Weapon.PickUp(WeaponKind.RocketLauncher);
                return "ROCKET LAUNCHER!";
            case PickupKind.Ammo:
                player.Weapon.Reload();
                player.Grenades.Add(PickupTuning.AmmoGrenades);
                return "AMMO!";
            case PickupKind.Food when player.Life.GainLife():
                return "1 UP!";
            case PickupKind.Food:
                return Score(PickupTuning.FoodPoints);
            default:
                return Score(PickupTuning.GoldPoints);
        }
    }

    private string Score(int points)
    {
        Level.Of(this)?.Score.Add(points);
        return $"+{points}";
    }

    /// <summary>Bursts the crate of a weapon into pieces, or scatters glitter off anything else, to its sound.</summary>
    private void BreakUp()
    {
        var crate = Kind switch
        {
            PickupKind.HeavyMachineGun => "h",
            PickupKind.Shotgun => "s",
            PickupKind.Flamethrower => "f",
            PickupKind.RocketLauncher => "r",
            _ => null,
        };
        if (crate is not null)
        {
            var pieces = GetNode<BrickBurst>("%Pieces");
            pieces.Texture = GD.Load<Texture2D>($"{PiecesFolder}debris_crate_{crate}.png");
            pieces.Burst();
        }
        else
        {
            GetNode<CpuParticles2D>("%Glitter").Restart();
        }

        GetNode<AudioStreamPlayer2D>(Kind switch
        {
            PickupKind.Ammo => "%AmmoSound",
            PickupKind.Food => "%FoodSound",
            PickupKind.Gold => "%GoldSound",
            _ => "%WeaponSound",
        }).Play();
    }

    /// <summary>Lets the name rise and fade out, then frees the pickup, whose sound is over by then.</summary>
    private void ShowName()
    {
        _name.Visible = true;
        SetProcess(true);
        var tween = CreateTween();
        tween.TweenProperty(_name, "position:y", _name.Position.Y - NameRise, NameTime)
            .SetTrans(Tween.TransitionType.Cubic)
            .SetEase(Tween.EaseType.Out);
        tween.Parallel().TweenProperty(_name, "modulate:a", 0f, NameFadeTime).SetDelay(NameTime - NameFadeTime);
        tween.TweenCallback(Callable.From(QueueFree));
    }
}
