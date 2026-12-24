using System.Globalization;
using BlockOps.Core.Events;
using BlockOps.Core.Scoring;
using BlockOps.Core.Weapons;
using Godot;

namespace BlockOps.Game;

/// <summary>
/// Head-up display over a level: the player's lives, weapon, ammo and grenades, the run time and the score. Once ready,
/// it shows their values, then follows the Core events that report each change: it never polls them.
/// </summary>
public partial class Hud : CanvasLayer
{
    public const string ScenePath = "res://hud/Hud.tscn";

    /// <summary>What the ammo shows for a weapon that never runs out, such as the pistol.</summary>
    public const string Unlimited = "∞";

    private GameEvents _events = null!;
    private Label _lives = null!;
    private CanvasItem _pistol = null!;
    private CanvasItem _heavyMachineGun = null!;
    private CanvasItem _shotgun = null!;
    private Label _ammo = null!;
    private Label _grenades = null!;
    private Label _runTime = null!;
    private Label _score = null!;

    /// <summary>The player whose lives, ammo and grenades the HUD shows. The level scene sets it.</summary>
    [Export]
    public Player Player { get; set; } = null!;

    public override void _EnterTree()
    {
        // Before subscribing, so that an event raised before _Ready finds the labels.
        _lives = GetNode<Label>("%Lives");
        _pistol = GetNode<CanvasItem>("%Pistol");
        _heavyMachineGun = GetNode<CanvasItem>("%HeavyMachineGun");
        _shotgun = GetNode<CanvasItem>("%Shotgun");
        _ammo = GetNode<Label>("%Ammo");
        _grenades = GetNode<Label>("%Grenades");
        _runTime = GetNode<Label>("%RunTime");
        _score = GetNode<Label>("%Score");

        _events = Level.EventsOf(this);
        _events.LivesChanged += ShowLives;
        _events.WeaponChanged += ShowWeapon;
        _events.AmmoChanged += ShowAmmo;
        _events.GrenadesChanged += ShowGrenades;
        _events.RunTimeChanged += ShowRunTime;
        _events.ScoreChanged += ShowScore;

        // Back in the tree, it shows what changed while it was out. The first time, the player isn't ready yet.
        if (IsNodeReady())
        {
            ShowAll();
        }
    }

    // The player, which comes before the HUD in the level, is ready by now.
    public override void _Ready() => ShowAll();

    public override void _ExitTree()
    {
        _events.LivesChanged -= ShowLives;
        _events.WeaponChanged -= ShowWeapon;
        _events.AmmoChanged -= ShowAmmo;
        _events.GrenadesChanged -= ShowGrenades;
        _events.RunTimeChanged -= ShowRunTime;
        _events.ScoreChanged -= ShowScore;
    }

    private void ShowAll()
    {
        var level = Level.Of(this);
        ShowLives(Player.Life.Lives);
        ShowWeapon(Player.Weapon.Kind);
        ShowAmmo(Player.Weapon.Rounds);
        ShowGrenades(Player.Grenades.Count);
        ShowRunTime(level?.RunTimer.Seconds ?? 0);
        ShowScore(level?.Score.Total ?? 0);
    }

    private void ShowLives(int lives) => _lives.Text = lives.ToString(CultureInfo.InvariantCulture);

    private void ShowWeapon(WeaponKind kind)
    {
        _pistol.Visible = kind == WeaponKind.Pistol;
        _heavyMachineGun.Visible = kind == WeaponKind.HeavyMachineGun;
        _shotgun.Visible = kind == WeaponKind.Shotgun;
    }

    private void ShowAmmo(int? rounds) => _ammo.Text = rounds?.ToString(CultureInfo.InvariantCulture) ?? Unlimited;

    private void ShowGrenades(int count) => _grenades.Text = count.ToString(CultureInfo.InvariantCulture);

    private void ShowRunTime(int seconds) => _runTime.Text = RunTimer.Format(seconds);

    private void ShowScore(int score) => _score.Text = score.ToString("D7", CultureInfo.InvariantCulture);
}
