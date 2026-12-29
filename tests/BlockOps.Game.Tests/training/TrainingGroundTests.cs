using System.Linq;
using System.Threading.Tasks;
using BlockOps.Core.Feel;
using BlockOps.Core.Level;
using GdUnit4;
using Godot;
using static GdUnit4.Assertions;

namespace BlockOps.Game.Tests;

[TestSuite]
[RequireGodotRuntime]
public class TrainingGroundTests
{
    [TestCase]
    public async Task Load_StartScene_PlayerStandsOnTheGround()
    {
        using var runner = ISceneRunner.Load(Boot.StartScenePath, autoFree: true);
        var player = runner.Scene().GetNode<Player>("%Player");

        await PhysicsFrames.Wait(30);

        AssertBool(player.IsOnFloor()).IsTrue();
    }

    [TestCase]
    public async Task Load_StartScene_TheCameraFollowsThePlayer()
    {
        using var runner = ISceneRunner.Load(Boot.StartScenePath, autoFree: true);
        var scene = runner.Scene();
        var player = scene.GetNode<Player>("%Player");
        var camera = scene.GetNode<LevelCamera>("%LevelCamera");
        await PhysicsFrames.Wait(2);

        // Past the scroll line, clear of the scenery.
        player.GlobalPosition = player.GlobalPosition with { X = 250 };
        await PhysicsFrames.Wait(60);

        var line = scene.GetViewport().GetVisibleRect().Size.X * CameraTuning.ScrollLine;
        AssertFloat(camera.GlobalPosition.X).IsEqualApprox(player.GlobalPosition.X - line, 0.01);
    }

    [TestCase]
    public void Load_StartScene_TheHudShowsThePlayer()
    {
        using var runner = ISceneRunner.Load(Boot.StartScenePath, autoFree: true);
        var scene = runner.Scene();

        AssertObject(scene.GetNode<Hud>("%Hud").Player).IsSame(scene.GetNode<Player>("%Player"));
    }

    [TestCase]
    public void Load_StartScene_ThePlayerCanPauseAndContinue()
    {
        using var runner = ISceneRunner.Load(Boot.StartScenePath, autoFree: true);
        var scene = runner.Scene();

        AssertObject(scene.GetNodeOrNull<PauseMenu>("%PauseMenu")).IsNotNull();
        AssertObject(scene.GetNode<GameOverScreen>("%GameOverScreen").Player).IsSame(scene.GetNode<Player>("%Player"));
    }

    [TestCase]
    public void Load_StartScene_TheBackdropCoversTheScreenAndScrollsSlowerTheFartherBack()
    {
        using var runner = ISceneRunner.Load(Boot.StartScenePath, autoFree: true);
        var scene = runner.Scene();
        var screen = scene.GetViewport().GetVisibleRect().Size;
        var layers = scene.GetNode("Backdrop").GetChildren().OfType<Parallax2D>().ToList();

        AssertInt(layers.Count).IsGreater(0);
        var fartherScroll = 0f;
        foreach (var layer in layers)
        {
            // Each layer is drawn over the one before, so it must be nearer: it scrolls faster, but slower than the level.
            AssertFloat(layer.ScrollScale.X).IsGreater(fartherScroll).IsLess(1);
            fartherScroll = layer.ScrollScale.X;
            AssertFloat(layer.RepeatSize.X).IsGreaterEqual(screen.X);
            foreach (var look in layer.GetChildren().OfType<Sprite2D>())
            {
                // From the layer's top-left, a picture as wide as the repeat and as high as the screen leaves no gap.
                AssertBool(look.Centered).IsFalse();
                AssertVector(look.Position).IsEqual(Vector2.Zero);
                AssertFloat(look.Texture.GetWidth()).IsGreaterEqual(layer.RepeatSize.X);
                AssertFloat(look.Texture.GetHeight()).IsGreaterEqual(screen.Y);
            }
        }
    }

    [TestCase]
    public void Load_StartScene_AShakenScreenShowsNoGap()
    {
        using var runner = ISceneRunner.Load(Boot.StartScenePath, autoFree: true);
        var scene = runner.Scene();
        var shakenBottom = scene.GetViewport().GetVisibleRect().End.Y + FeelTuning.ShakePixels;

        // The backdrop doesn't shake with the view, and the ground reaches far enough below the screen.
        foreach (var layer in scene.GetNode("Backdrop").GetChildren().OfType<Parallax2D>())
        {
            AssertFloat(layer.ScrollScale.Y).IsEqual(0);
        }

        foreach (var ground in new[] { "Ground", "GroundPastPit", "LastGround" })
        {
            AssertFloat(scene.GetNode<Control>($"{ground}/Look").GetGlobalRect().End.Y).IsGreaterEqual(shakenBottom);
        }
    }

    [TestCase]
    public async Task WidePit_TankFallsAtFarEdge_EjectsAtAVisibleCheckpoint()
    {
        using var runner = ISceneRunner.Load<Level>(Boot.StartScenePath, autoFree: true);
        var level = runner.Scene();
        level.GetNode<LockZone>("LockZone").Clear();
        var camera = level.GetNode<LevelCamera>("%LevelCamera");
        var player = level.GetNode<Player>("%Player");
        var tank = level.GetNode<MiniTank>("MiniTank");
        var flag = level.GetNode<Checkpoint>("PitCheckpoint").GlobalPosition;
        camera.JumpTo(flag.X - 128);
        tank.GlobalPosition = flag;
        player.Teleport(flag - new Vector2(16, 0));
        var boarded = await PhysicsFrames.WaitUntil(() => player.Vehicle == tank && player.LastCheckpoint == flag, 10);
        var lives = player.Life.Lives;

        // Put the hull over the last gap. The camera cannot scroll back to an earlier flag.
        tank.GlobalPosition = level.GetNode<Pit>("WidePit").GlobalPosition + new Vector2(32, 0);
        camera.JumpTo(tank.GlobalPosition.X - 128);
        var ejected = await PhysicsFrames.WaitUntil(() => player.Vehicle is null, 12);
        await PhysicsFrames.Wait(2);

        AssertBool(boarded).IsTrue();
        AssertBool(ejected).IsTrue();
        AssertInt(player.Life.Lives).IsEqual(lives);
        AssertFloat(player.GlobalPosition.X).IsEqualApprox(flag.X, 0.5f);
        AssertBool(player.GetScreenRect().HasPoint(flag)).IsTrue();
    }

    [TestCase]
    public async Task LastLock_AtTheLevelEnd_ClearsAfterTheGunnerAndAllReinforcements()
    {
        using var runner = ISceneRunner.Load<Level>(Boot.StartScenePath, autoFree: true);
        var level = runner.Scene();
        level.Reseed(42);
        level.GetNode<LockZone>("LockZone").Clear();
        var zone = level.GetNode<LockZone>("LastLock");
        var expected = 1 + zone.GetChildren().OfType<Spawner>().Sum(spawner => spawner.Count);
        level.GetNode<LevelCamera>("%LevelCamera").JumpTo(zone.Stop);
        AssertBool(await PhysicsFrames.WaitUntil(() => zone.Phase == LockPhase.Locked, 5)).IsTrue();

        // Test the real spawn points and the lock's count, without fighting the wave.
        var defeated = 0;
        for (var frame = 0; frame < 60 && zone.Phase == LockPhase.Locked; frame++)
        {
            foreach (var enemy in zone.FindChildren("*", owned: false).OfType<IEnemy>().Where(enemy => !enemy.IsDead))
            {
                enemy.Kill();
                defeated++;
            }

            await PhysicsFrames.Wait(1);
        }

        AssertInt(defeated).IsEqual(expected);
        AssertObject(zone.Phase).IsEqual(LockPhase.Cleared);
    }

    [TestCase]
    public async Task KnifeKill_InTheStartScene_FreezesTheGame()
    {
        using var runner = ISceneRunner.Load<Level>(Boot.StartScenePath, autoFree: true);
        await PhysicsFrames.Wait(2);

        runner.Scene().Events.RaiseKnifeKill();
        var frozen = await PhysicsFrames.WaitUntil(
            () => Mathf.IsEqualApprox(Engine.TimeScale, HitStopClock.StoppedSpeed), 3);

        AssertBool(frozen).IsTrue();
    }
}
