using System.Threading.Tasks;
using BlockOps.Core.Combat;
using GdUnit4;
using Godot;
using static GdUnit4.Assertions;

namespace BlockOps.Game.Tests;

[TestSuite]
[RequireGodotRuntime]
public class GameOverScreenTests
{
    /// <summary>Physics steps after which the player's answer counts.</summary>
    private const int AnswerFrames = (int)(LifeTuning.AnswerDelay * 60) + 2;

    [AfterTest]
    public void ResumeTheGame()
    {
        ((SceneTree)Engine.GetMainLoop()).Paused = false;
        Engine.TimeScale = 1;
    }

    [TestCase]
    public void LastLifeLost_StopsTheGameAndOffersAContinue()
    {
        using var runner = ISceneRunner.Load<TestArena>(TestArena.ScenePath, autoFree: true);
        var player = AddPlayer(runner.Scene());
        var screen = runner.Scene().AddGameOverScreen(player, continues: 3);

        LoseTheLastLife(player);

        AssertBool(screen.IsOpen).IsTrue();
        AssertBool(screen.GetTree().Paused).IsTrue();
        AssertBool(screen.GetNode<Label>("%Seconds").IsVisibleInTree()).IsTrue();
        AssertString(screen.GetNode<Label>("%Seconds").Text).IsEqual("10");
        AssertString(screen.GetNode<Label>("%Left").Text).IsEqual("Continues left: 3");
    }

    [TestCase]
    public async Task PressJump_OnceTheAnswerCounts_PutsThePlayerBackInPlayWithoutAJump()
    {
        using var runner = ISceneRunner.Load<TestArena>(TestArena.ScenePath, autoFree: true);
        var player = AddPlayer(runner.Scene());
        var screen = runner.Scene().AddGameOverScreen(player, continues: 3);
        await PhysicsFrames.Wait(2);
        LoseTheLastLife(player);
        await PhysicsFrames.Wait(AnswerFrames);
        await PhysicsFrames.WaitUntilBetweenSteps();

        runner.SimulateActionPress(InputActions.Jump);
        await PhysicsFrames.Wait(5);

        AssertBool(screen.IsOpen).IsFalse();
        AssertBool(player.Life.IsDead).IsFalse();
        AssertInt(player.Life.Lives).IsEqual(LifeTuning.LivesAtStart);
        AssertBool(player.IsOnFloor()).IsTrue();
    }

    [TestCase]
    public async Task PressJump_AsTheGameEnds_AnswersNothing()
    {
        using var runner = ISceneRunner.Load<TestArena>(TestArena.ScenePath, autoFree: true);
        var player = AddPlayer(runner.Scene());
        var screen = runner.Scene().AddGameOverScreen(player, continues: 3);
        LoseTheLastLife(player);

        runner.SimulateActionPress(InputActions.Jump);
        await PhysicsFrames.Wait(5);

        AssertBool(screen.IsOpen).IsTrue();
        AssertBool(player.Life.IsDead).IsTrue();
    }

    [TestCase(Timeout = 4000)]
    public async Task Countdown_RunsOut_OpensTheStartScreen()
    {
        using var runner = ISceneRunner.Load<TestArena>(TestArena.ScenePath, autoFree: true);
        var player = AddPlayer(runner.Scene());
        runner.Scene().AddGameOverScreen(player, continues: 3);
        Engine.TimeScale = 20;

        var opened = await SceneChange.PathAfter(() => LoseTheLastLife(player));

        AssertString(opened).IsEqual(Boot.ScenePath);
    }

    [TestCase(Timeout = 4000)]
    public async Task PressJump_WithNoContinueLeft_OpensTheStartScreen()
    {
        using var runner = ISceneRunner.Load<TestArena>(TestArena.ScenePath, autoFree: true);
        var player = AddPlayer(runner.Scene());
        var screen = runner.Scene().AddGameOverScreen(player, continues: 0);
        LoseTheLastLife(player);
        var offersAContinue = screen.GetNode<Label>("%Seconds").IsVisibleInTree();
        await PhysicsFrames.Wait(AnswerFrames);

        var opened = await SceneChange.PathAfter(() => runner.SimulateActionPress(InputActions.Jump));

        AssertBool(offersAContinue).IsFalse();
        AssertString(opened).IsEqual(Boot.ScenePath);
    }

    private static Player AddPlayer(TestArena arena) => arena.AddPlayer(new Vector2(100, arena.FloorY));

    /// <summary>Kills <paramref name="player"/> on his last life, until the game is over.</summary>
    private static void LoseTheLastLife(Player player)
    {
        player.Life.SetLives(1);
        player.Life.TakeHit();
        player.Life.Step(LifeTuning.DeathTime);
    }
}
