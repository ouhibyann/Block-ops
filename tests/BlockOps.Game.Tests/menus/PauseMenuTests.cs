using System.Threading.Tasks;
using BlockOps.Core.Weapons;
using GdUnit4;
using Godot;
using static GdUnit4.Assertions;

namespace BlockOps.Game.Tests;

[TestSuite]
[RequireGodotRuntime]
public class PauseMenuTests
{
    [AfterTest]
    public void ResumeTheGame() => ((SceneTree)Engine.GetMainLoop()).Paused = false;

    [TestCase]
    public async Task PressPause_StopsTheGameWhileTheMenuStillResponds()
    {
        using var runner = ISceneRunner.Load<TestArena>(TestArena.ScenePath, autoFree: true);
        var arena = runner.Scene();
        var falling = arena.AddPlayer(new Vector2(100, arena.FloorY - 100));
        var menu = arena.AddPauseMenu();
        await PhysicsFrames.Wait(5);

        runner.SimulateActionPress(InputActions.Pause);
        var height = falling.GlobalPosition.Y;
        await PhysicsFrames.Wait(10);
        Tap(menu, Key.Down);

        AssertBool(menu.IsOpen).IsTrue();
        AssertFloat(falling.GlobalPosition.Y).IsEqual(height);
        AssertBool(menu.GetNode<Button>("%Quit").HasFocus()).IsTrue();
    }

    [TestCase]
    public void PressPause_WhenSomethingElseStopsTheGame_OpensNothing()
    {
        using var runner = ISceneRunner.Load<TestArena>(TestArena.ScenePath, autoFree: true);
        var menu = runner.Scene().AddPauseMenu();
        menu.GetTree().Paused = true;

        runner.SimulateActionPress(InputActions.Pause);

        AssertBool(menu.IsOpen).IsFalse();
    }

    [TestCase]
    public async Task PressResume_ResumesTheGame()
    {
        using var runner = ISceneRunner.Load<TestArena>(TestArena.ScenePath, autoFree: true);
        var menu = runner.Scene().AddPauseMenu();
        runner.SimulateActionPress(InputActions.Pause);

        Tap(menu, Key.Space);
        await PhysicsFrames.Wait(2);

        AssertBool(menu.IsOpen).IsFalse();
        AssertBool(menu.GetTree().Paused).IsFalse();
    }

    [TestCase]
    public async Task PressTheButtonThatBothCancelsAndThrows_ResumesTheGameWithoutAThrow()
    {
        using var runner = ISceneRunner.Load<TestArena>(TestArena.ScenePath, autoFree: true);
        var arena = runner.Scene();
        var player = arena.AddPlayer(new Vector2(100, arena.FloorY));
        var menu = arena.AddPauseMenu();
        runner.SimulateActionPress(InputActions.Pause);
        await PhysicsFrames.WaitUntilBetweenSteps();

        // The right face button of a gamepad does both.
        runner.SimulateActionPress(InputActions.Grenade);
        runner.SimulateActionPress("ui_cancel");
        await PhysicsFrames.Wait(5);

        AssertBool(menu.IsOpen).IsFalse();
        AssertBool(menu.GetTree().Paused).IsFalse();
        AssertInt(player.Grenades.Count).IsEqual(WeaponTuning.GrenadesAtStart);
    }

    [TestCase(Timeout = 2000)]
    public async Task PressQuit_OpensTheStartScreen()
    {
        using var runner = ISceneRunner.Load<TestArena>(TestArena.ScenePath, autoFree: true);
        var menu = runner.Scene().AddPauseMenu();
        runner.SimulateActionPress(InputActions.Pause);
        menu.GetNode<Button>("%Quit").GrabFocus();

        var opened = await SceneChange.PathAfter(() => Tap(menu, Key.Space));

        AssertString(opened).IsEqual(Boot.ScenePath);
        AssertBool(menu.GetTree().Paused).IsFalse();
    }

    /// <summary>Presses then releases <paramref name="key"/> in the viewport of <paramref name="menu"/>.</summary>
    private static void Tap(PauseMenu menu, Key key)
    {
        var viewport = menu.GetViewport();
        viewport.PushInput(new InputEventKey { Pressed = true, Keycode = key, PhysicalKeycode = key });
        viewport.PushInput(new InputEventKey { Pressed = false, Keycode = key, PhysicalKeycode = key });
    }
}
