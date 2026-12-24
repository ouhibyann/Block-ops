using System.Linq;
using System.Threading.Tasks;
using GdUnit4;
using Godot;
using static GdUnit4.Assertions;

namespace BlockOps.Game.Tests;

[TestSuite]
[RequireGodotRuntime]
public class BazookaTrooperTests
{
    [TestCase(150f)]
    [TestCase(6f)]
    public async Task Assault_PlayerInSight_KillsHimWithARocketThatOutlivesIt(float distance)
    {
        using var runner = ISceneRunner.Load<TestArena>(TestArena.ScenePath, autoFree: true);
        var arena = runner.Scene();
        var player = arena.AddPlayer(new Vector2(300 - distance, arena.FloorY));
        var trooper = arena.AddAttacker<BazookaTrooper>(
            BazookaTrooper.ScenePath, new Vector2(300, arena.FloorY));

        var launched = await PhysicsFrames.WaitUntil(() => arena.GetChildren().OfType<Rocket>().Any(), 180);
        trooper.Kill();
        var killed = await PhysicsFrames.WaitUntil(() => player.Life.IsDead, 120);

        AssertBool(launched).IsTrue();
        AssertBool(killed).IsTrue();
    }
}
