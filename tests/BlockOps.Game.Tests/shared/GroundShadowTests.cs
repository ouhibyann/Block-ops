using System.Threading.Tasks;
using GdUnit4;
using Godot;
using static GdUnit4.Assertions;

namespace BlockOps.Game.Tests;

/// <summary>The shadow under a soldier, checked under the player, whom a jump lifts off the ground.</summary>
[TestSuite]
[RequireGodotRuntime]
public class GroundShadowTests
{
    private const float StartX = 192;

    [TestCase]
    public async Task Jump_OffTheFloor_LeavesTheShadowOnTheFloorAndShrinksIt()
    {
        using var runner = ISceneRunner.Load<TestArena>(TestArena.ScenePath, autoFree: true);
        var arena = runner.Scene();
        var player = arena.AddPlayer(new Vector2(StartX, arena.FloorY));
        var shadow = player.GetNode<Sprite2D>("%Shadow");
        await PhysicsFrames.Wait(2);
        var sizeOnTheFloor = shadow.Frame;

        runner.SimulateActionPress(InputActions.Jump);
        var risen = await PhysicsFrames.WaitUntil(() => player.GlobalPosition.Y < arena.FloorY - 24, 30);

        AssertBool(risen).IsTrue();
        AssertFloat(shadow.GlobalPosition.Y).IsEqualApprox(arena.FloorY, 0.5);
        AssertInt(sizeOnTheFloor).IsEqual(0);
        AssertInt(shadow.Frame).IsGreater(0);
    }

    [TestCase]
    public async Task Fall_AboveAPlatform_CastsTheShadowOnThePlatform()
    {
        using var runner = ISceneRunner.Load<TestArena>(TestArena.ScenePath, autoFree: true);
        var arena = runner.Scene();
        var platformTop = arena.FloorY - 48;
        arena.AddPlatform(new Rect2(StartX - 48, platformTop, 96, 8));

        var player = arena.AddPlayer(new Vector2(StartX, platformTop - 40));
        await PhysicsFrames.Wait(3);

        AssertBool(player.IsOnFloor()).IsFalse();
        AssertFloat(player.GetNode<Sprite2D>("%Shadow").GlobalPosition.Y).IsEqualApprox(platformTop, 0.5);
    }

    [TestCase]
    public async Task Fall_FarAboveTheGround_CastsNoShadowUntilTheGroundIsNear()
    {
        using var runner = ISceneRunner.Load<TestArena>(TestArena.ScenePath, autoFree: true);
        var arena = runner.Scene();

        var player = arena.AddPlayer(new Vector2(StartX, arena.FloorY - 180));
        var shadow = player.GetNode<Sprite2D>("%Shadow");
        await PhysicsFrames.Wait(3);
        var castFarAbove = shadow.Visible;
        var castNear = await PhysicsFrames.WaitUntil(() => shadow.Visible, 60);

        AssertBool(castFarAbove).IsFalse();
        AssertBool(castNear).IsTrue();
        AssertBool(player.IsOnFloor()).IsFalse();
    }
}
