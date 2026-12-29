using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using BlockOps.Core.Combat;
using BlockOps.Core.Debugging;
using BlockOps.Core.Movement;
using BlockOps.Core.Weapons;
using Godot;

namespace BlockOps.Game;

/// <summary>
/// Console of the development builds, where the commands that <see cref="CommandParser"/> reads cheat, test and move
/// about the level in play. F1 opens it along the bottom of the screen, over the game, which it pauses unless the game
/// was paused already, and F1 or Escape closes it. Each line typed goes to the log above it, then the reply. The game
/// loads it as an autoload, so it opens over any scene, but it frees itself in a release build, where nothing opens it.
/// </summary>
public partial class DebugConsole : CanvasLayer
{
    public const string ScenePath = "res://console/DebugConsole.tscn";

    /// <summary>Path of the console in the scene tree, where the game loads it as an autoload.</summary>
    public const string AutoloadPath = "/root/DebugConsole";

    /// <summary>Most lines that the log keeps, dropping the oldest. The panel shows the last few.</summary>
    public const int MaxLogLines = 64;

    /// <summary>Reply to a command that needs a level, with none in play.</summary>
    public const string NoLevel = "no level in play";

    /// <summary>
    /// How far in from the edges of the screen <c>warp</c> looks for a floor to put the player on, in pixels: the edges
    /// stop him, and the screen scrolls on as he nears the right one.
    /// </summary>
    public const float WarpMargin = 48;

    /// <summary>Step of the search for a floor across the screen, in pixels.</summary>
    private const float FloorSearchStep = 16;

    /// <summary>What the player stands on: solid ground and platforms.</summary>
    private const uint FloorLayerBits = (1u << (PhysicsLayers.World - 1)) | (1u << (PhysicsLayers.Platforms - 1));

    private static readonly StringName Cancel = "ui_cancel";

    /// <summary>The weapons that <c>give</c> puts in the player's hands, by name.</summary>
    private static readonly Dictionary<string, WeaponKind> Weapons = new()
    {
        ["pistol"] = WeaponKind.Pistol,
        ["hmg"] = WeaponKind.HeavyMachineGun,
        ["shotgun"] = WeaponKind.Shotgun,
        ["flamethrower"] = WeaponKind.Flamethrower,
        ["rocket"] = WeaponKind.RocketLauncher,
    };

    /// <summary>The scenes of the enemies that <c>spawn</c> brings in, by name.</summary>
    private static readonly Dictionary<string, string> Enemies = new()
    {
        ["rifleman"] = Rifleman.ScenePath,
        ["rusher"] = KnifeRusher.ScenePath,
        ["bazooka"] = BazookaTrooper.ScenePath,
        ["para"] = Paratrooper.ScenePath,
        ["shield"] = ShieldTrooper.ScenePath,
        ["grenadier"] = Grenadier.ScenePath,
        ["gunner"] = HeavyGunner.ScenePath,
    };

    private readonly CommandParser _parser = new(Weapons.Keys, Enemies.Keys);
    private readonly Queue<string> _log = new();
    private bool _available = OS.IsDebugBuild();
    private bool _pausedTheGame;
    private Control? _focusedBefore;
    private Label _logLabel = null!;
    private LineEdit _line = null!;

    /// <summary>
    /// Whether the console can open: in a development build, as <see cref="OS.IsDebugBuild"/> says, and never in a
    /// release build. Tests turn it off to play a release build. Turning it off closes the console.
    /// </summary>
    public bool Available
    {
        get => _available;
        set
        {
            _available = value;
            if (!value)
            {
                Close();
            }
        }
    }

    /// <summary>Whether the console is open, over the game.</summary>
    public bool IsOpen => Visible;

    /// <summary>Lines of the log, oldest first: each line typed, then the reply.</summary>
    public IReadOnlyCollection<string> Log => _log;

    public override void _Ready()
    {
        _logLabel = GetNode<Label>("%Log");
        _line = GetNode<LineEdit>("%Line");
        _line.PlaceholderText = CommandParser.NoCommand;
        _line.TextSubmitted += OnTextSubmitted;
        if (!_available)
        {
            QueueFree();
        }
    }

    /// <summary>
    /// Opens or closes the console as F1 or Escape is pressed. It handles them before any control, so the line never
    /// gets them, and nothing else does.
    /// </summary>
    public override void _Input(InputEvent @event)
    {
        if (!_available)
        {
            return;
        }

        if (@event.IsActionPressed(InputActions.ToggleConsole))
        {
            Toggle();
        }
        else if (IsOpen && @event.IsActionPressed(Cancel))
        {
            Close();
        }
        else
        {
            return;
        }

        GetViewport().SetInputAsHandled();
    }

    /// <summary>
    /// Opens the console over the game, ready to type in, and pauses the game, unless it is paused already. Only a
    /// development build opens it.
    /// </summary>
    public void Open()
    {
        if (!_available || IsOpen)
        {
            return;
        }

        Visible = true;
        _pausedTheGame = !GetTree().Paused;
        GetTree().Paused = true;
        _focusedBefore = GetViewport().GuiGetFocusOwner();
        _line.GrabFocus();
        _line.Edit();
    }

    /// <summary>
    /// Closes the console, and lets the game go on, unless it was paused before the console opened. A menu that it
    /// opened over gets its focus back.
    /// </summary>
    public void Close()
    {
        if (!IsOpen)
        {
            return;
        }

        Visible = false;
        _line.Unedit();
        _line.ReleaseFocus();
        if (IsInstanceValid(_focusedBefore) && _focusedBefore!.IsVisibleInTree())
        {
            _focusedBefore.GrabFocus();
        }

        _focusedBefore = null;
        if (_pausedTheGame)
        {
            GetTree().Paused = false;
            _pausedTheGame = false;
        }
    }

    /// <summary>
    /// Runs the command that <paramref name="line"/> types, as the console does with a line typed in it: logs the line,
    /// then the reply, and returns the reply. A blank line runs nothing, and returns null.
    /// </summary>
    public string? Run(string line)
    {
        var typed = line.Trim();
        if (typed.Length == 0)
        {
            return null;
        }

        var reply = _parser.TryParse(typed, out var command, out var error) ? Carry(command) : error;
        Write($"> {typed}");
        Write(reply);
        return reply;
    }

    private void Toggle()
    {
        if (IsOpen)
        {
            Close();
        }
        else
        {
            Open();
        }
    }

    private void OnTextSubmitted(string text)
    {
        Run(text);
        _line.Clear();
    }

    /// <summary>
    /// Adds <paramref name="line"/> to the log, which drops its oldest lines past <see cref="MaxLogLines"/>, and shows
    /// the last lines that the panel holds, as wrapped to its width.
    /// </summary>
    private void Write(string line)
    {
        _log.Enqueue(line);
        if (_log.Count > MaxLogLines)
        {
            _log.Dequeue();
        }

        _logLabel.Text = string.Join('\n', _log);
        _logLabel.LinesSkipped = Math.Max(0, _logLabel.GetLineCount() - _logLabel.MaxLinesVisible);
    }

    /// <summary>
    /// Carries out <paramref name="command"/>, and returns the reply. Apart from <c>help</c> and <c>timescale</c>, the
    /// commands work on the player and the level he is in, so they need one in play.
    /// </summary>
    private string Carry(ConsoleCommand command)
    {
        switch (command)
        {
            case ConsoleCommand.Help:
                return string.Join(", ", _parser.Help);
            case ConsoleCommand.TimeScale timeScale:
                Engine.TimeScale = timeScale.Scale;
                return string.Create(CultureInfo.InvariantCulture, $"time scale: {timeScale.Scale}");
        }

        if (GetTree().GetFirstNodeInGroup(Player.Group) is not Player player || Level.Of(player) is not { } level)
        {
            return NoLevel;
        }

        return command switch
        {
            ConsoleCommand.God => ToggleGodMode(player.Life),
            ConsoleCommand.Give give => Give(player.Weapon, give.Weapon),
            ConsoleCommand.Ammo => FillAmmo(player.Weapon),
            ConsoleCommand.Grenades grenades => SetGrenades(player.Grenades, grenades.Count),
            ConsoleCommand.Lives lives => SetLives(player.Life, lives.Count),
            ConsoleCommand.Warp warp => Warp(player, level, warp.Screen),
            ConsoleCommand.Spawn spawn => Spawn(player, level, spawn.Enemy),
            ConsoleCommand.KillAll => KillAll(level),
            ConsoleCommand.Seed seed => Reseed(level, seed.Value),
            _ => throw new ArgumentOutOfRangeException(nameof(command), command, "No such command."),
        };
    }

    private static string ToggleGodMode(PlayerLife life)
    {
        life.GodMode = !life.GodMode;
        return life.GodMode ? "god mode on" : "god mode off";
    }

    /// <summary>Puts a crate's worth of the weapon named in the player's hands.</summary>
    private static string Give(HeldWeapon weapon, string name)
    {
        weapon.PickUp(Weapons[name]);
        return $"holding the {name}";
    }

    private static string FillAmmo(HeldWeapon weapon)
    {
        weapon.Fill();
        return weapon.Rounds is { } rounds
            ? string.Create(CultureInfo.InvariantCulture, $"rounds: {rounds}")
            : "the pistol never runs out";
    }

    private static string SetGrenades(GrenadeSupply grenades, int count)
    {
        grenades.SetCount(count);
        return string.Create(CultureInfo.InvariantCulture, $"grenades: {count}");
    }

    private static string SetLives(PlayerLife life, int lives)
    {
        if (life.IsGameOver)
        {
            return "the game is over";
        }

        life.SetLives(lives);
        return string.Create(CultureInfo.InvariantCulture, $"lives: {lives}");
    }

    /// <summary>
    /// Moves the screen to the <paramref name="screen"/>th screen of the level, counted from 1, and the player onto the
    /// first floor across it, in from its left edge. The lock zones that the screen moves past are cleared, so that it
    /// doesn't stop at them again. A screen with no floor moves nothing.
    /// </summary>
    private string Warp(Player player, Level level, int screen)
    {
        if (level.FindChildren("*", owned: false).OfType<LevelCamera>().FirstOrDefault() is not { } camera)
        {
            return "the level has no camera";
        }

        var view = camera.GetScreenRect();
        var screens = (int)MathF.Ceiling(camera.LimitRight / view.Size.X);
        if (screen > screens)
        {
            return string.Create(
                CultureInfo.InvariantCulture, $"no screen {screen}: the level ends at screen {screens}");
        }

        var left = Math.Min((screen - 1) * view.Size.X, camera.LimitRight - view.Size.X);
        if (FloorAcross(camera, view with { Position = view.Position with { X = left } }) is not { } feet)
        {
            return string.Create(CultureInfo.InvariantCulture, $"no floor on screen {screen}");
        }

        foreach (var zone in GetTree().GetNodesInGroup(LockZone.Group).OfType<LockZone>())
        {
            if (zone.Stop < left)
            {
                zone.Clear();
            }
        }

        camera.JumpTo(left);
        player.Teleport(feet);
        return string.Create(CultureInfo.InvariantCulture, $"screen {screen}");
    }

    /// <summary>
    /// The first floor down <paramref name="screen"/>, from its left, in from its edges, where the player's feet would
    /// stand: solid ground or a platform. Null if there is none.
    /// </summary>
    private static Vector2? FloorAcross(Node2D node, Rect2 screen)
    {
        var space = node.GetWorld2D().DirectSpaceState;
        for (var x = screen.Position.X + WarpMargin; x <= screen.End.X - WarpMargin; x += FloorSearchStep)
        {
            var ray = PhysicsRayQueryParameters2D.Create(
                new Vector2(x, screen.Position.Y), new Vector2(x, screen.End.Y), FloorLayerBits);
            using var hit = space.IntersectRay(ray);
            if (hit.Count > 0)
            {
                return hit["position"].AsVector2();
            }
        }

        return null;
    }

    /// <summary>
    /// Brings in an enemy of the kind named a third of the screen ahead of the player, level with his feet, facing him.
    /// </summary>
    private static string Spawn(Player player, Level level, string enemy)
    {
        var ahead = player.Movement.Facing == Facing.Right ? 1 : -1;
        var feet = player.GlobalPosition + new Vector2(ahead * player.GetViewportRect().Size.X / 3, 0);
        var body = GD.Load<PackedScene>(Enemies[enemy]).Instantiate<FootSoldier>();
        body.FacesRight = feet.X < player.GlobalPosition.X;
        body.Position = level.ToLocal(feet);
        level.AddChild(body);
        return $"spawned a {enemy}";
    }

    /// <summary>Kills every enemy of the level still alive, as the player's attacks would, scoring their points.</summary>
    private static string KillAll(Level level)
    {
        var alive = level.FindChildren("*", owned: false).OfType<IEnemy>().Where(enemy => !enemy.IsDead).ToList();
        foreach (var enemy in alive)
        {
            enemy.Kill();
        }

        return string.Create(CultureInfo.InvariantCulture, $"enemies killed: {alive.Count}");
    }

    /// <summary>
    /// Shows the seed of the level's randomness, after starting the randomness over from <paramref name="seed"/>, if
    /// any.
    /// </summary>
    private static string Reseed(Level level, ulong? seed)
    {
        if (seed is { } value)
        {
            level.Reseed(value);
        }

        return string.Create(CultureInfo.InvariantCulture, $"seed: {level.Seed}");
    }
}
