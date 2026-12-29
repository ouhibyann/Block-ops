using System.Linq;
using System.Threading.Tasks;
using BlockOps.Core.Combat;
using BlockOps.Core.Debugging;
using BlockOps.Core.Enemies;
using BlockOps.Core.Level;
using BlockOps.Core.Randomness;
using GdUnit4;
using Godot;
using static GdUnit4.Assertions;

namespace BlockOps.Game.Tests;

/// <summary>
/// The console is an autoload, so the tests drive the one that the game loads: they press its keys in the root
/// viewport, where it takes them, and the runner's simulated input doesn't go, or run lines in it directly.
/// </summary>
[TestSuite]
[RequireGodotRuntime]
public class DebugConsoleTests
{
    private const float StartX = 100;

    /// <summary>The right end of a level three screens long.</summary>
    private const int LevelEnd = 1152;

    [AfterTest]
    public void CloseTheConsoleAndResumeTheGame()
    {
        var console = Autoload();
        console.Available = true;
        console.Close();
        console.GetTree().Paused = false;
        Engine.TimeScale = 1;
    }

    [TestCase]
    public void PressToggleConsole_OpensItReadyToTypeAndPausesTheGame()
    {
        var console = Autoload();

        Press(console, Key.F1);

        AssertBool(console.IsOpen).IsTrue();
        AssertBool(console.GetTree().Paused).IsTrue();
        AssertBool(Line(console).HasFocus()).IsTrue();
        AssertBool(Line(console).IsEditing()).IsTrue();
    }

    [TestCase]
    public void PressToggleConsole_WhileOpen_ClosesItAndResumesTheGame()
    {
        var console = Autoload();
        Press(console, Key.F1);

        Press(console, Key.F1);

        AssertBool(console.IsOpen).IsFalse();
        AssertBool(console.GetTree().Paused).IsFalse();
        AssertBool(Line(console).HasFocus()).IsFalse();
    }

    [TestCase]
    public void PressCancel_WhileOpen_ClosesItAndResumesTheGame()
    {
        var console = Autoload();
        Press(console, Key.F1);

        Press(console, Key.Escape);

        AssertBool(console.IsOpen).IsFalse();
        AssertBool(console.GetTree().Paused).IsFalse();
    }

    [TestCase]
    public void Close_WhenTheGameWasPausedBeforeItOpened_LeavesTheGamePaused()
    {
        var console = Autoload();
        console.GetTree().Paused = true;
        Press(console, Key.F1);

        Press(console, Key.F1);

        AssertBool(console.IsOpen).IsFalse();
        AssertBool(console.GetTree().Paused).IsTrue();
    }

    [TestCase]
    public void Close_OpenedOverAMenu_GivesTheFocusBackToIt()
    {
        var console = Autoload();
        var button = AutoFree(new Button())!;
        console.GetTree().Root.AddChild(button);
        button.GrabFocus();
        Press(console, Key.F1);

        Press(console, Key.F1);

        AssertBool(button.HasFocus()).IsTrue();
    }

    [TestCase]
    public void PressToggleConsole_InAReleaseBuild_DoesNothing()
    {
        var console = Autoload();
        console.Available = false;

        Press(console, Key.F1);

        AssertBool(console.IsOpen).IsFalse();
        AssertBool(console.GetTree().Paused).IsFalse();
    }

    [TestCase]
    public void Ready_InAReleaseBuild_FreesTheConsole()
    {
        var console = GD.Load<PackedScene>(DebugConsole.ScenePath).Instantiate<DebugConsole>();
        console.Available = false;

        Autoload().GetTree().Root.AddChild(console);
        var freesItself = console.IsQueuedForDeletion();
        console.Free();

        AssertBool(freesItself).IsTrue();
    }

    [TestCase]
    public void Panel_PutsTheLineOnThePromptsRowBelowTheLog()
    {
        var console = Autoload();

        var line = Line(console).GetGlobalRect();
        var prompt = console.GetNode<Label>("Frame/Panel/Prompt").GetGlobalRect();
        var log = console.GetNode<Label>("%Log").GetGlobalRect();

        // A LineEdit is as tall as the taller of its normal and read-only styles allow, so both are empty.
        AssertFloat(line.Position.Y).IsEqual(prompt.Position.Y);
        AssertFloat(line.Size.Y).IsEqual(prompt.Size.Y);
        AssertFloat(line.Position.Y).IsGreaterEqual(log.End.Y);
    }

    [TestCase]
    public void TypeALineAndPressEnter_LogsTheLineAndTheReplyAndClearsTheLine()
    {
        var console = Autoload();
        Press(console, Key.F1);

        Type(console, " help ");
        Press(console, Key.Enter);

        // The weapons and enemies of the game, which give and spawn take.
        var parser = new CommandParser(
            ["pistol", "hmg", "shotgun", "flamethrower", "rocket"],
            ["rifleman", "rusher", "bazooka", "para", "shield", "grenadier", "gunner"]);
        var help = string.Join(", ", parser.Help);
        AssertArray(console.Log.TakeLast(2).ToArray()).ContainsExactly("> help", help);
        AssertString(Line(console).Text).IsEmpty();
        AssertBool(Line(console).IsEditing()).IsTrue();
    }

    [TestCase]
    public void Run_ALineThatIsNoCommand_RepliesWithTheError()
    {
        var console = Autoload();

        var reply = console.Run("fly");

        AssertString(reply).IsEqual($"unknown command fly: {CommandParser.NoCommand}");
        AssertString(console.Log.Last()).IsEqual(reply!);
    }

    [TestCase]
    public void Run_ABlankLine_LogsNothing()
    {
        var console = Autoload();
        console.Run("help");
        var logged = console.Log.ToArray();

        var reply = console.Run("   ");

        AssertString(reply).IsNull();
        AssertArray(console.Log.ToArray()).ContainsExactly(logged);
    }

    [TestCase]
    public void Run_MoreLinesThanTheLogKeeps_DropsTheOldest()
    {
        var console = Autoload();
        console.Run("fly");

        for (var i = 0; i < DebugConsole.MaxLogLines / 2; i++)
        {
            console.Run("help");
        }

        AssertInt(console.Log.Count).IsEqual(DebugConsole.MaxLogLines);
        AssertString(console.Log.First()).IsEqual("> help");
    }

    [TestCase]
    public void Run_TimeScale_SetsTheSpeedOfTheGameWithNoLevelInPlay()
    {
        var reply = Autoload().Run("timescale 0.5");

        AssertString(reply).IsEqual("time scale: 0.5");
        AssertFloat(Engine.TimeScale).IsEqual(0.5);
    }

    [TestCase]
    public async Task Run_ACommandOfTheLevel_WithNoLevelInPlay_SaysSo()
    {
        // Lets the scenes of the tests before go.
        await ISceneRunner.SyncProcessFrame;

        var reply = Autoload().Run("god");

        AssertString(reply).IsEqual(DebugConsole.NoLevel);
    }

    [TestCase]
    public void Run_God_TurnsGodModeOnThenOff()
    {
        using var runner = ISceneRunner.Load<TestArena>(TestArena.ScenePath, autoFree: true);
        var player = AddPlayer(runner.Scene());

        var on = Autoload().Run("god");
        var canBeHitInGodMode = player.Life.CanBeHit;
        var off = Autoload().Run("god");

        AssertString(on).IsEqual("god mode on");
        AssertBool(canBeHitInGodMode).IsFalse();
        AssertString(off).IsEqual("god mode off");
        AssertBool(player.Life.CanBeHit).IsTrue();
    }

    [TestCase]
    public void Run_GrenadesAndLives_SetThePlayersGrenadesAndLives()
    {
        using var runner = ISceneRunner.Load<TestArena>(TestArena.ScenePath, autoFree: true);
        var player = AddPlayer(runner.Scene());

        var grenades = Autoload().Run("grenades 3");
        var lives = Autoload().Run("lives 7");

        AssertString(grenades).IsEqual("grenades: 3");
        AssertInt(player.Grenades.Count).IsEqual(3);
        AssertString(lives).IsEqual("lives: 7");
        AssertInt(player.Life.Lives).IsEqual(7);
    }

    [TestCase]
    public void Run_Lives_OnceTheGameIsOver_SaysSo()
    {
        using var runner = ISceneRunner.Load<TestArena>(TestArena.ScenePath, autoFree: true);
        var player = AddPlayer(runner.Scene());
        player.Life.SetLives(1);
        player.Life.TakeHit();
        player.Life.Step(LifeTuning.DeathTime);

        var reply = Autoload().Run("lives 3");

        AssertString(reply).IsEqual("the game is over");
        AssertInt(player.Life.Lives).IsEqual(0);
    }

    [TestCase]
    public async Task Run_Warp_MovesTheScreenAndThePlayerOnPastTheLockZonesBefore()
    {
        using var runner = ISceneRunner.Load<TestArena>(TestArena.ScenePath, autoFree: true);
        var arena = runner.Scene();
        var passed = arena.AddLockZone(200, new TestEnemy());
        var reached = arena.AddLockZone(2 * Width(arena), new TestEnemy());
        var player = AddPlayer(arena);
        var camera = arena.AddCamera(player, LevelEnd);
        await PhysicsFrames.Wait(2);

        var reply = Autoload().Run("warp 3");
        await PhysicsFrames.Wait(5);

        var landing = new Vector2((2 * Width(arena)) + DebugConsole.WarpMargin, arena.FloorY);
        AssertString(reply).IsEqual("screen 3");
        AssertObject(passed.Phase).IsEqual(LockPhase.Cleared);
        // The screen stops at the zone where it lands, until its enemy is defeated.
        AssertObject(reached.Phase).IsEqual(LockPhase.Locked);
        AssertFloat(camera.GlobalPosition.X).IsEqualApprox(2 * Width(arena), 0.01);
        AssertFloat(player.GlobalPosition.X).IsEqualApprox(landing.X, 0.01);
        AssertFloat(player.GlobalPosition.Y).IsEqualApprox(landing.Y, 0.01);
        AssertBool(player.IsOnFloor()).IsTrue();
        AssertBool(player.LastCheckpoint.IsEqualApprox(landing)).IsTrue();
    }

    [TestCase]
    public async Task Run_Warp_PastTheLevelEnd_SaysWhereItEndsAndMovesNothing()
    {
        using var runner = ISceneRunner.Load<TestArena>(TestArena.ScenePath, autoFree: true);
        var arena = runner.Scene();
        var player = AddPlayer(arena);
        var camera = arena.AddCamera(player, LevelEnd);
        await PhysicsFrames.Wait(2);

        var reply = Autoload().Run("warp 4");

        AssertString(reply).IsEqual("no screen 4: the level ends at screen 3");
        AssertFloat(camera.GlobalPosition.X).IsEqual(0);
        AssertFloat(player.GlobalPosition.X).IsEqualApprox(StartX, 0.01);
    }

    [TestCase]
    public async Task Run_Warp_ToAScreenWithNoFloor_MovesNothing()
    {
        using var runner = ISceneRunner.Load<TestArena>(TestArena.ScenePath, autoFree: true);
        var arena = runner.Scene();
        var passed = arena.AddLockZone(200, new TestEnemy());
        var player = AddPlayer(arena);
        var camera = arena.AddCamera(player, LevelEnd);
        await PhysicsFrames.Wait(2);
        // The screen looks at the sky, far above the floor.
        camera.GlobalPosition = new Vector2(0, -1000);
        camera.ForceUpdateScroll();

        var reply = Autoload().Run("warp 2");

        AssertString(reply).IsEqual("no floor on screen 2");
        AssertObject(passed.Phase).IsEqual(LockPhase.Idle);
        AssertFloat(camera.GlobalPosition.X).IsEqual(0);
        AssertFloat(player.GlobalPosition.X).IsEqualApprox(StartX, 0.01);
    }

    [TestCase("rifleman", Rifleman.ScenePath)]
    [TestCase("shield", ShieldTrooper.ScenePath)]
    [TestCase("grenadier", Grenadier.ScenePath)]
    [TestCase("gunner", HeavyGunner.ScenePath)]
    public void Run_Spawn_BringsTheEnemyInAheadOfThePlayerFacingHim(string name, string scene)
    {
        using var runner = ISceneRunner.Load<TestArena>(TestArena.ScenePath, autoFree: true);
        var arena = runner.Scene();
        AddPlayer(arena);

        var reply = Autoload().Run($"spawn {name}");

        var enemy = arena.FindChildren("*", owned: false).OfType<FootSoldier>().Single();
        AssertString(reply).IsEqual($"spawned a {name}");
        AssertString(enemy.SceneFilePath).IsEqual(scene);
        AssertFloat(enemy.GlobalPosition.X).IsEqualApprox(StartX + (Width(arena) / 3), 0.01);
        AssertFloat(enemy.GlobalPosition.Y).IsEqualApprox(arena.FloorY, 0.01);
        AssertBool(enemy.FacesRight).IsFalse();
    }

    [TestCase]
    public void Run_KillAll_KillsTheEnemiesAliveAndScoresTheirPoints()
    {
        using var runner = ISceneRunner.Load<TestArena>(TestArena.ScenePath, autoFree: true);
        var arena = runner.Scene();
        AddPlayer(arena);
        var riflemen = new[]
        {
            arena.AddRifleman(new Vector2(250, arena.FloorY)),
            arena.AddRifleman(new Vector2(300, arena.FloorY)),
        };
        var guard = new TestEnemy();
        arena.AddLockZone(500, guard);

        var first = Autoload().Run("kill_all");
        var second = Autoload().Run("kill_all");

        AssertString(first).IsEqual("enemies killed: 3");
        AssertBool(riflemen.All(rifleman => rifleman.IsDead) && guard.IsDead).IsTrue();
        AssertInt(arena.Score.Total).IsEqual(2 * FootSoldierTuning.Rifleman.Points);
        AssertString(second).IsEqual("enemies killed: 0");
    }

    [TestCase]
    public void Run_Seed_StartsTheRandomnessOfTheLevelOverFromIt()
    {
        using var runner = ISceneRunner.Load<TestArena>(TestArena.ScenePath, autoFree: true);
        var arena = runner.Scene();
        AddPlayer(arena);
        var expected = new SeededRandom(42);

        var reseeded = Autoload().Run("seed 42");
        var shown = Autoload().Run("seed");

        AssertString(reseeded).IsEqual("seed: 42");
        AssertString(shown).IsEqual("seed: 42");
        AssertInt(arena.Random.Next(0, 1000)).IsEqual(expected.Next(0, 1000));
        AssertInt(arena.Random.Next(0, 1000)).IsEqual(expected.Next(0, 1000));
    }

    private static DebugConsole Autoload() =>
        ((SceneTree)Engine.GetMainLoop()).Root.GetNode<DebugConsole>(DebugConsole.AutoloadPath);

    private static LineEdit Line(DebugConsole console) => console.GetNode<LineEdit>("%Line");

    private static float Width(TestArena arena) => arena.GetViewportRect().Size.X;

    private static Player AddPlayer(TestArena arena) => arena.AddPlayer(new Vector2(StartX, arena.FloorY));

    /// <summary>Presses <paramref name="key"/> in the root viewport, where the console takes its keys.</summary>
    private static void Press(DebugConsole console, Key key) =>
        console.GetViewport().PushInput(new InputEventKey { Pressed = true, Keycode = key, PhysicalKeycode = key });

    /// <summary>Types <paramref name="text"/> in the root viewport, a key for each character.</summary>
    private static void Type(DebugConsole console, string text)
    {
        foreach (var character in text)
        {
            console.GetViewport().PushInput(new InputEventKey { Pressed = true, Unicode = character });
        }
    }
}
