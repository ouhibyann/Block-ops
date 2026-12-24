using System.Threading.Tasks;
using BlockOps.Core.Level;
using GdUnit4;
using Godot;
using static GdUnit4.Assertions;

namespace BlockOps.Game.Tests;

[TestSuite]
[RequireGodotRuntime]
public class LevelCameraTests
{
    private const float PlayerHalfWidth = 6;

    /// <summary>Where these tests stop the left edge of the screen, at a lock zone or the level end.</summary>
    private const float Stop = 60;

    /// <summary>A level end too far away to stop the camera in these tests.</summary>
    private const int FarLevelEnd = 4000;

    /// <summary>Where the player starts to run into the stop, past the scroll line already, to get there sooner.</summary>
    private const float ShortOfTheStopX = 360;

    [TestCase]
    public async Task HoldRight_PastTheScrollLine_TheCameraFollows()
    {
        using var runner = ISceneRunner.Load<TestArena>(TestArena.ScenePath, autoFree: true);
        var arena = runner.Scene();
        var player = arena.AddPlayer(new Vector2(100, arena.FloorY));
        var camera = arena.AddCamera(player, FarLevelEnd);
        var line = Width(arena) * CameraTuning.ScrollLine;
        await PhysicsFrames.Wait(2);

        runner.SimulateActionPress(InputActions.MoveRight);
        var pastTheLine = await PhysicsFrames.WaitUntil(() => player.GlobalPosition.X > line + 60, 120);

        AssertBool(pastTheLine).IsTrue();
        AssertFloat(camera.GlobalPosition.X).IsEqualApprox(player.GlobalPosition.X - line, 0.01);
    }

    [TestCase]
    public async Task HoldLeft_AfterTheCameraScrolled_TheCameraStaysAndTheLeftEdgeStopsThePlayer()
    {
        using var runner = ISceneRunner.Load<TestArena>(TestArena.ScenePath, autoFree: true);
        var arena = runner.Scene();
        const float startX = 200;
        var player = arena.AddPlayer(new Vector2(startX, arena.FloorY));
        var camera = arena.AddCamera(player, FarLevelEnd);
        var scrolledTo = startX - (Width(arena) * CameraTuning.ScrollLine);
        var scrolled = await PhysicsFrames.WaitUntil(() => camera.GlobalPosition.X >= scrolledTo - 0.01f, 60);

        runner.SimulateActionPress(InputActions.MoveLeft);
        var leftEdge = scrolledTo + PlayerHalfWidth;
        var stopped = await PhysicsFrames.WaitUntil(() => player.GlobalPosition.X <= leftEdge + 0.01f, 150);
        // Long enough to run past the edge of the screen, were it not there.
        await PhysicsFrames.Wait(10);

        AssertBool(scrolled).IsTrue();
        AssertBool(stopped).IsTrue();
        AssertFloat(camera.GlobalPosition.X).IsEqualApprox(scrolledTo, 0.01);
        AssertFloat(player.GlobalPosition.X).IsEqualApprox(leftEdge, 0.01);
    }

    [TestCase]
    public async Task HoldRight_IntoALockZone_TheCameraStopsThereAndTheRightEdgeStopsThePlayer()
    {
        using var runner = ISceneRunner.Load<TestArena>(TestArena.ScenePath, autoFree: true);
        var arena = runner.Scene();
        var zone = arena.AddLockZone(Stop, new TestEnemy());

        var (player, camera) = await RunToTheStop(runner, FarLevelEnd);

        AssertObject(zone.Phase).IsEqual(LockPhase.Locked);
        AssertFloat(camera.GlobalPosition.X).IsEqualApprox(Stop, 0.01);
        AssertFloat(player.GlobalPosition.X).IsEqualApprox(Stop + Width(arena) - PlayerHalfWidth, 0.01);
    }

    [TestCase]
    public async Task DefeatEnemies_OfALockedZone_ReleasesTheCameraOnlyAfterTheLast()
    {
        using var runner = ISceneRunner.Load<TestArena>(TestArena.ScenePath, autoFree: true);
        var arena = runner.Scene();
        var first = new TestEnemy();
        var last = new TestEnemy();
        var zone = arena.AddLockZone(Stop, first, last);
        var (_, camera) = await RunToTheStop(runner, FarLevelEnd);

        first.Defeat();
        await PhysicsFrames.Wait(10);
        var phaseAfterTheFirst = zone.Phase;
        var leftAfterTheFirst = camera.GlobalPosition.X;
        last.Defeat();
        var released = await PhysicsFrames.WaitUntil(() => camera.GlobalPosition.X > Stop + 10, 30);

        AssertObject(phaseAfterTheFirst).IsEqual(LockPhase.Locked);
        AssertFloat(leftAfterTheFirst).IsEqualApprox(Stop, 0.01);
        AssertBool(released).IsTrue();
    }

    [TestCase]
    public async Task DefeatTheLastEnemy_OfALockedZone_BlinksGoUntilTheCameraHasMovedOn()
    {
        using var runner = ISceneRunner.Load<TestArena>(TestArena.ScenePath, autoFree: true);
        var arena = runner.Scene();
        var enemy = new TestEnemy();
        arena.AddLockZone(Stop, enemy);
        var (_, camera) = await RunToTheStop(runner, FarLevelEnd);
        var go = camera.GetNode<Node2D>("%Go");
        var shownWhileLocked = go.Visible;

        enemy.Defeat();
        var shown = await PhysicsFrames.WaitUntil(() => camera.ShowsGo && go.Visible, 10);
        var blinked = await PhysicsFrames.WaitUntil(() => camera.ShowsGo && !go.Visible, 30);
        var gone = await PhysicsFrames.WaitUntil(() => !camera.ShowsGo, 90);

        AssertBool(shownWhileLocked).IsFalse();
        AssertBool(shown).IsTrue();
        AssertBool(blinked).IsTrue();
        AssertBool(gone).IsTrue();
        AssertBool(go.Visible).IsFalse();
        AssertFloat(camera.GlobalPosition.X).IsGreaterEqual(Stop + (Width(arena) * CameraTuning.GoScrollFraction));
    }

    [TestCase]
    public async Task DefeatTheLastEnemy_OfALockedZone_BeepsOnceAsGoComesUp()
    {
        using var runner = ISceneRunner.Load<TestArena>(TestArena.ScenePath, autoFree: true);
        var arena = runner.Scene();
        var enemy = new TestEnemy();
        arena.AddLockZone(Stop, enemy);
        var (_, camera) = await RunToTheStop(runner, FarLevelEnd);
        var beeps = SoundLog.Add(arena, camera.GetNode("%GoSound"), () => camera.ShowsGo ? "GO up" : "no GO");
        await PhysicsFrames.Wait(10);

        enemy.Defeat();
        var shown = await PhysicsFrames.WaitUntil(() => camera.ShowsGo, 10);
        var gone = await PhysicsFrames.WaitUntil(() => !camera.ShowsGo, 120);

        AssertBool(shown).IsTrue();
        AssertBool(gone).IsTrue();
        // Neither while the camera is locked, nor each time GO blinks on.
        AssertArray(beeps.Plays).ContainsExactly("no GO -> GO up");
    }

    [TestCase]
    public async Task HoldRight_IntoALockZoneClearedBeforehand_TheCameraScrollsOnWithoutGo()
    {
        using var runner = ISceneRunner.Load<TestArena>(TestArena.ScenePath, autoFree: true);
        var arena = runner.Scene();
        var enemy = new TestEnemy();
        var zone = arena.AddLockZone(Stop, enemy);
        enemy.Defeat();
        var player = arena.AddPlayer(new Vector2(ShortOfTheStopX, arena.FloorY));
        var camera = arena.AddCamera(player, FarLevelEnd);
        var beeps = SoundLog.Add(arena, camera.GetNode("%GoSound"));
        await PhysicsFrames.Wait(2);

        runner.SimulateActionPress(InputActions.MoveRight);
        var scrolledOn = await PhysicsFrames.WaitUntil(() => camera.GlobalPosition.X > Stop + 30, 90);

        AssertBool(scrolledOn).IsTrue();
        AssertObject(zone.Phase).IsEqual(LockPhase.Cleared);
        // The camera is past the stop by less than the distance that GO would show for.
        AssertBool(camera.ShowsGo).IsFalse();
        AssertArray(beeps.Plays).IsEmpty();
    }

    [TestCase]
    public async Task HoldRight_ToTheLevelEnd_TheCameraStopsThereAndTheRightEdgeStopsThePlayer()
    {
        using var runner = ISceneRunner.Load<TestArena>(TestArena.ScenePath, autoFree: true);
        var levelEnd = (int)(Stop + Width(runner.Scene()));

        var (player, camera) = await RunToTheStop(runner, levelEnd);

        AssertFloat(camera.GlobalPosition.X).IsEqualApprox(Stop, 0.01);
        AssertFloat(player.GlobalPosition.X).IsEqualApprox(levelEnd - PlayerHalfWidth, 0.01);
    }

    [TestCase]
    public async Task Explosion_ShakesTheViewThenLeavesItStraight()
    {
        using var runner = ISceneRunner.Load<TestArena>(TestArena.ScenePath, autoFree: true);
        var arena = runner.Scene();
        arena.AddCamera(arena.AddPlayer(new Vector2(100, arena.FloorY)), FarLevelEnd);
        await PhysicsFrames.Wait(2);

        arena.Events.RaiseExploded(0);
        var movedDown = await PhysicsFrames.WaitUntil(() => ViewY(arena) > 0, 5);
        var movedUp = await PhysicsFrames.WaitUntil(() => ViewY(arena) < 0, 5);
        await PhysicsFrames.Wait(30);

        AssertBool(movedDown).IsTrue();
        AssertBool(movedUp).IsTrue();
        AssertFloat(ViewY(arena)).IsEqual(0);
    }

    [TestCase]
    public async Task Explosion_LeavesTheEdgesOfTheScreenStill()
    {
        using var runner = ISceneRunner.Load<TestArena>(TestArena.ScenePath, autoFree: true);
        var arena = runner.Scene();
        arena.AddCamera(arena.AddPlayer(new Vector2(100, arena.FloorY)), FarLevelEnd);
        await PhysicsFrames.Wait(2);
        var edges = arena.GetScreenRect();

        arena.Events.RaiseExploded(0);
        var shaken = await PhysicsFrames.WaitUntil(() => ViewY(arena) != 0, 5);

        AssertBool(shaken).IsTrue();
        AssertObject(arena.GetScreenRect()).IsEqual(edges);
    }

    private static float Width(TestArena arena) => arena.GetViewportRect().Size.X;

    /// <summary>How far down the view is moved, in pixels.</summary>
    private static float ViewY(TestArena arena) => -arena.GetCanvasTransform().Origin.Y;

    /// <summary>
    /// Adds the player and the camera, and runs the player right, as far as the right edge of the screen lets him once
    /// the camera stops at <see cref="Stop"/>, at a lock zone or the <paramref name="levelEnd"/>. He keeps running.
    /// </summary>
    private static async Task<(Player Player, LevelCamera Camera)> RunToTheStop(
        ISceneRunner<TestArena> runner, int levelEnd)
    {
        var arena = runner.Scene();
        var player = arena.AddPlayer(new Vector2(ShortOfTheStopX, arena.FloorY));
        var camera = arena.AddCamera(player, levelEnd);
        var rightEdge = Stop + Width(arena) - PlayerHalfWidth;
        await PhysicsFrames.Wait(2);

        runner.SimulateActionPress(InputActions.MoveRight);
        await PhysicsFrames.WaitUntil(() => player.GlobalPosition.X >= rightEdge - 0.01f, 150);
        // Long enough to run past the edge of the screen, were it not there.
        await PhysicsFrames.Wait(10);
        return (player, camera);
    }
}
