using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using BlockOps.Core.Events;
using BlockOps.Core.Scoring;
using BlockOps.Core.Vehicles;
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
    private Dictionary<WeaponKind, CanvasItem> _weapons = null!;
    private Label _ammo = null!;
    private Label _grenades = null!;
    private CanvasItem _grenadeIcon = null!;
    private Label _tank = null!;
    private Label _rescues = null!;
    private Label _runTime = null!;
    private Label _score = null!;

    /// <summary>The player whose lives, ammo and grenades the HUD shows. The level scene sets it.</summary>
    [Export]
    public Player Player { get; set; } = null!;

    public override void _EnterTree()
    {
        // Before subscribing, so that an event raised before _Ready finds the labels.
        _lives = GetNode<Label>("%Lives");
        _weapons = Enum.GetValues<WeaponKind>().ToDictionary(kind => kind, kind => GetNode<CanvasItem>($"%{kind}"));
        _ammo = GetNode<Label>("%Ammo");
        _grenades = GetNode<Label>("%Grenades");
        _grenadeIcon = GetNode<CanvasItem>("%GrenadeIcon");
        _tank = GetNode<Label>("%Tank");
        _rescues = GetNode<Label>("%Rescues");
        _runTime = GetNode<Label>("%RunTime");
        _score = GetNode<Label>("%Score");

        _events = Level.EventsOf(this);
        _events.LivesChanged += ShowLives;
        _events.WeaponChanged += ShowWeapon;
        _events.AmmoChanged += ShowAmmo;
        _events.GrenadesChanged += ShowGrenades;
        _events.RescuesChanged += ShowRescues;
        _events.TankChanged += ShowTank;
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
        _events.RescuesChanged -= ShowRescues;
        _events.TankChanged -= ShowTank;
        _events.RunTimeChanged -= ShowRunTime;
        _events.ScoreChanged -= ShowScore;
    }

    private void ShowAll()
    {
        var level = Level.Of(this);
        ShowLives(Player.Life.Lives);
        ShowTank(Player.Vehicle?.Drive.Status);
        ShowAmmo(Player.Weapon.Rounds);
        ShowGrenades(Player.Grenades.Count);
        ShowRescues(level?.Rescues.Freed ?? 0, level?.Rescues.Total ?? 0);
        ShowRunTime(level?.RunTimer.Seconds ?? 0);
        ShowScore(level?.Score.Total ?? 0);
    }

    private void ShowLives(int lives) => _lives.Text = lives.ToString(CultureInfo.InvariantCulture);

    private void ShowWeapon(WeaponKind kind)
    {
        foreach (var (weapon, icon) in _weapons)
        {
            icon.Visible = !_tank.Visible && weapon == kind;
        }
    }

    private void ShowAmmo(int? rounds) => _ammo.Text = rounds?.ToString(CultureInfo.InvariantCulture) ?? Unlimited;

    private void ShowGrenades(int count) => _grenades.Text = count.ToString(CultureInfo.InvariantCulture);

    private void ShowTank(TankStatus? status)
    {
        _tank.Visible = status.HasValue;
        _ammo.Visible = _grenades.Visible = _grenadeIcon.Visible = !_tank.Visible;
        ShowWeapon(Player.Weapon.Kind);
        if (status is { } tank)
        {
            _tank.Text = string.Create(CultureInfo.InvariantCulture, $"ARM {tank.Armour}  C {tank.Shells}");
        }
    }

    private void ShowRescues(int freed, int total)
    {
        _rescues.Visible = total > 0;
        _rescues.Text = string.Create(CultureInfo.InvariantCulture, $"{freed}/{total}");
    }

    private void ShowRunTime(int seconds) => _runTime.Text = RunTimer.Format(seconds);

    private void ShowScore(int score) => _score.Text = score.ToString("D7", CultureInfo.InvariantCulture);
}
