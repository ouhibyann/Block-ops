using System.Threading.Tasks;
using GdUnit4;
using Godot;
using static GdUnit4.Assertions;

namespace BlockOps.Game.Tests;

[TestSuite]
[RequireGodotRuntime]
public class TestArenaTests
{
    [TestCase]
    public async Task Spawn_RigidBox_FallsAndRestsOnTheFloor()
    {
        using var runner = ISceneRunner.Load<TestArena>(TestArena.ScenePath, autoFree: true);
        var arena = runner.Scene();
        var box = new RigidBody2D();
        box.AddChild(new CollisionShape2D { Shape = new RectangleShape2D { Size = new Vector2(16, 16) } });

        arena.Spawn(box);
        await PhysicsFrames.Wait(60);

        AssertFloat(box.Position.Y).IsEqualApprox(arena.FloorY - 80, 1);
    }
}
