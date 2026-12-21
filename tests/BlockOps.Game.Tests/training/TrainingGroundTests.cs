using System.Threading.Tasks;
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
}
