using BlockOps.Core.Weapons;
using Godot;

namespace BlockOps.Game;

/// <summary>
/// A crate with a heavy weapon in it, which the player takes by touching it: the crate bursts, the weapon is in his
/// hands to the clack of its bolt, and its name rises from the crate, kept on the screen, then fades out.
/// </summary>
public partial class WeaponCrate : Area2D
{
    public const string ScenePath = "res://pickups/WeaponCrate.tscn";

    /// <summary>How far the name rises, in pixels.</summary>
    private const float NameRise = 26;

    /// <summary>How long the name shows, in seconds, longer than the sound.</summary>
    private const float NameTime = 1.4f;

    /// <summary>How long the name takes to fade out at the end of its time, in seconds.</summary>
    private const float NameFadeTime = 0.4f;

    /// <summary>Room between the name and the edges of the screen, in pixels.</summary>
    private const float NameMargin = 4;

    private CanvasItem _look = null!;
    private Label _name = null!;
    private BrickBurst _pieces = null!;
    private AudioStreamPlayer2D _pickUpSound = null!;

    /// <summary>The weapon in the crate.</summary>
    [Export]
    public WeaponKind Weapon { get; set; } = WeaponKind.HeavyMachineGun;

    public override void _Ready()
    {
        _look = GetNode<CanvasItem>("%Look");
        _name = GetNode<Label>("%Name");
        _pieces = GetNode<BrickBurst>("%Pieces");
        _pickUpSound = GetNode<AudioStreamPlayer2D>("%PickUpSound");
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
    /// Opens for a player on it. It looks at each frame, rather than as he comes in: one who died on it takes it as soon
    /// as he is back.
    /// </summary>
    public override void _PhysicsProcess(double delta)
    {
        if (!HasOverlappingBodies())
        {
            return;
        }

        foreach (var body in GetOverlappingBodies())
        {
            if (body is Player { Life.IsDead: false } player)
            {
                Open(player);
                return;
            }
        }
    }

    private void Open(Player player)
    {
        SetPhysicsProcess(false);
        Monitoring = false;
        player.Weapon.PickUp(Weapon);
        _look.Visible = false;
        _pieces.Burst();
        _pickUpSound.Play();
        ShowName();
    }

    /// <summary>Lets the name rise from the crate and fade out, then frees the crate, whose sound is over by then.</summary>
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
