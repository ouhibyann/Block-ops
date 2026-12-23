using System.Threading.Tasks;
using BlockOps.Core.Level;
using GdUnit4;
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
}
