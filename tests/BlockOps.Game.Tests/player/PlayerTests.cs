using System.Threading.Tasks;
using BlockOps.Core.Movement;
using GdUnit4;
using Godot;
using static GdUnit4.Assertions;

namespace BlockOps.Game.Tests;

[TestSuite]
[RequireGodotRuntime]
public class PlayerTests
{
    private const float StartX = 192;

    [TestCase]
    public async Task HoldRight_ArrowKey_RunsRight()
    {
        using var runner = ISceneRunner.Load<TestArena>(TestArena.ScenePath, autoFree: true);
        var player = await SpawnPlayer(runner.Scene(), StartX);

        runner.SimulateKeyPress(Key.Right);
        await PhysicsFrames.Wait(30);

        // Frames can run late under load, so the test checks the direction only; Core tests check the speed.
        AssertFloat(player.Position.X).IsGreater(StartX);
    }

    [TestCase]
    public async Task HoldRight_LeftStick_RunsRight()
    {
        using var runner = ISceneRunner.Load<TestArena>(TestArena.ScenePath, autoFree: true);
        var player = await SpawnPlayer(runner.Scene(), StartX);

        try
        {
            TiltLeftStick(1);
            await PhysicsFrames.Wait(30);
        }
        finally
        {
            TiltLeftStick(0);
        }

        AssertFloat(player.Position.X).IsGreater(StartX);
    }

    [TestCase]
    public async Task PressJump_OnTheFloor_LeavesTheFloorThenLands()
    {
        using var runner = ISceneRunner.Load<TestArena>(TestArena.ScenePath, autoFree: true);
        var arena = runner.Scene();
        var player = await SpawnPlayer(arena, StartX);

        runner.SimulateActionPress(InputActions.Jump);
        await PhysicsFrames.Wait(10);
        var heightAfterTakeOff = arena.FloorY - player.Position.Y;
        runner.SimulateActionRelease(InputActions.Jump);
        await PhysicsFrames.Wait(60);

        AssertFloat(heightAfterTakeOff).IsGreater(MovementTuning.MinJumpHeight);
        AssertBool(player.IsOnFloor()).IsTrue();
        AssertFloat(player.Position.Y).IsEqualApprox(arena.FloorY, 0.5);
    }

    [TestCase]
    public async Task HoldLeft_AtTheLeftScreenEdge_StopsAtTheEdge()
    {
        using var runner = ISceneRunner.Load<TestArena>(TestArena.ScenePath, autoFree: true);
        var player = await SpawnPlayer(runner.Scene(), 24);
        var halfWidth = player.GetNode<CollisionShape2D>("%StandingShape").Shape.GetRect().Size.X / 2;

        runner.SimulateKeyPress(Key.Left);
        await PhysicsFrames.Wait(30);

        // The screen of the test viewport starts at x = 0.
        AssertFloat(player.Position.X).IsEqualApprox(halfWidth, 0.01);
    }

    [TestCase]
    public async Task DownAndJump_OnAOneWayPlatform_DropsOntoThePlatformBelow()
    {
        using var runner = ISceneRunner.Load<TestArena>(TestArena.ScenePath, autoFree: true);
        var arena = runner.Scene();
        var upperTop = arena.FloorY - 96;
        var lowerTop = arena.FloorY - 48;
        arena.AddPlatform(new Rect2(StartX - 48, upperTop, 96, 8));
        arena.AddPlatform(new Rect2(StartX - 48, lowerTop, 96, 8));
        var player = await SpawnPlayer(arena, new Vector2(StartX, upperTop));
        AssertBool(player.IsOnFloor()).IsTrue();

        runner.SimulateActionPress(InputActions.MoveDown);
        runner.SimulateActionPress(InputActions.Jump);
        await PhysicsFrames.Wait(45);

        // Landing on the lower platform, not the floor, also shows that platforms collide again after the drop.
        AssertBool(player.IsOnFloor()).IsTrue();
        AssertFloat(player.Position.Y).IsEqualApprox(lowerTop, 0.5);
    }

    [TestCase]
    public async Task ReleaseDown_UnderALowCeiling_StaysCrouched()
    {
        using var runner = ISceneRunner.Load<TestArena>(TestArena.ScenePath, autoFree: true);
        var arena = runner.Scene();
        // 20 pixels of room under the ceiling: enough to crawl, too little to stand.
        arena.AddBlock(new Rect2(StartX + 18, arena.FloorY - 36, 80, 16));
        var player = await SpawnPlayer(arena, StartX);

        runner.SimulateActionPress(InputActions.MoveDown);
        runner.SimulateActionPress(InputActions.MoveRight);
        await PhysicsFrames.Wait(60);
        runner.SimulateActionRelease(InputActions.MoveDown);
        runner.SimulateActionRelease(InputActions.MoveRight);
        await PhysicsFrames.Wait(5);

        AssertFloat(player.Position.X).IsGreater(StartX + 30);
        AssertBool(player.Movement.IsCrouching).IsTrue();
    }

    private static Task<Player> SpawnPlayer(TestArena arena, float x) => SpawnPlayer(arena, new Vector2(x, arena.FloorY));

    private static async Task<Player> SpawnPlayer(TestArena arena, Vector2 feet)
    {
        var player = arena.Spawn(GD.Load<PackedScene>(Player.ScenePath).Instantiate<Player>(), feet);
        await PhysicsFrames.Wait(2);
        return player;
    }

    /// <summary>Tilts the left stick of a gamepad horizontally, as the scene runner simulates keys and mouse only.</summary>
    private static void TiltLeftStick(float x)
    {
        Input.ParseInputEvent(new InputEventJoypadMotion { Axis = JoyAxis.LeftX, AxisValue = x });
        Input.FlushBufferedEvents();
    }
}
