using System.Threading.Tasks;
using BlockOps.Core.Enemies;
using GdUnit4;
using Godot;
using static GdUnit4.Assertions;

namespace BlockOps.Game.Tests;

[TestSuite]
[RequireGodotRuntime]
public class ParatrooperTests
{
    [TestCase]
    public async Task DropsInFromTheTopOfTheScreen_LandsThenShootsThePlayer()
    {
        using var runner = ISceneRunner.Load<TestArena>(TestArena.ScenePath, autoFree: true);
        var arena = runner.Scene();
        var player = arena.AddPlayer(new Vector2(192, arena.FloorY));
        var paratrooper = arena.AddAttacker<Paratrooper>(Paratrooper.ScenePath, new Vector2(288, arena.FloorY));
        var parachute = paratrooper.GetNode<Parachute>("%Parachute");

        var startY = paratrooper.GlobalPosition.Y;
        await PhysicsFrames.Wait(30);
        var fallSpeed = paratrooper.Velocity.Y;
        var shadow = paratrooper.GetNode<Sprite2D>("%Look/Shadow");
        var shadowY = shadow.IsVisibleInTree() ? shadow.GlobalPosition.Y : 0;
        var landed = await PhysicsFrames.WaitUntil(paratrooper.IsOnFloor, 300);
        var killed = await PhysicsFrames.WaitUntil(() => player.Life.IsDead, 240);

        AssertFloat(startY).IsLess(10);
        AssertFloat(fallSpeed).IsEqualApprox(FootSoldierTuning.DescentSpeed, 0.1);
        AssertFloat(shadowY).IsEqualApprox(arena.FloorY, 0.5);
        AssertBool(landed).IsTrue();
        AssertBool(killed).IsTrue();
        AssertBool(GodotObject.IsInstanceValid(parachute)).IsFalse();
    }

    [TestCase]
    public async Task ShotOnItsWayDown_FallsAndItsParachuteFliesOff()
    {
        using var runner = ISceneRunner.Load<TestArena>(TestArena.ScenePath, autoFree: true);
        var arena = runner.Scene();
        var paratrooper = arena.AddAttacker<Paratrooper>(Paratrooper.ScenePath, new Vector2(288, arena.FloorY));
        var parachute = paratrooper.GetNode<Parachute>("%Parachute");
        await PhysicsFrames.Wait(30);
        var parachuteY = parachute.GlobalPosition.Y;

        paratrooper.Kill();
        await PhysicsFrames.Wait(12);

        AssertFloat(paratrooper.Velocity.Y).IsGreater(2 * FootSoldierTuning.DescentSpeed);
        AssertObject(parachute.GetParent()).IsSame(arena);
        AssertFloat(parachute.GlobalPosition.Y).IsLess(parachuteY);
    }
}
