using System;
using System.Threading.Tasks;
using BlockOps.Core.Combat;
using GdUnit4;
using Godot;
using static GdUnit4.Assertions;

namespace BlockOps.Game.Tests;

[TestSuite]
[RequireGodotRuntime]
public class PitTests
{
    private const float LedgeRight = 160;
    private const float PlayerHalfWidth = 6;

    /// <summary>The death time, in physics frames.</summary>
    private static int DeathFrames => (int)Math.Ceiling(LifeTuning.DeathTime * Engine.PhysicsTicksPerSecond);

    [TestCase]
    public async Task RunIntoAPit_PastACheckpoint_RespawnsAtTheCheckpoint()
    {
        using var runner = ISceneRunner.Load<TestArena>(TestArena.ScenePath, autoFree: true);
        var arena = runner.Scene();
        var ledgeTop = AddLedgeAndPit(arena);
        var checkpoint = new Vector2(128, ledgeTop);
        arena.AddCheckpoint(checkpoint);
        var player = arena.AddPlayer(new Vector2(112, ledgeTop));
        await PhysicsFrames.Wait(2);

        runner.SimulateActionPress(InputActions.MoveRight);
        var fell = await PhysicsFrames.WaitUntil(() => player.Life.IsDead, 120);
        runner.SimulateActionRelease(InputActions.MoveRight);
        var respawned = await PhysicsFrames.WaitUntil(() => !player.Life.IsDead, DeathFrames + 5);
        await PhysicsFrames.Wait(2);

        AssertBool(fell).IsTrue();
        AssertBool(respawned).IsTrue();
        AssertInt(player.Life.Lives).IsEqual(LifeTuning.LivesAtStart - 1);
        AssertVector(player.GlobalPosition).IsEqualApprox(checkpoint, new Vector2(0.01f, 0.5f));
    }

    [TestCase]
    public async Task RunIntoAPit_PastACheckpoint_ChimesOnlyAsHePassesIt()
    {
        using var runner = ISceneRunner.Load<TestArena>(TestArena.ScenePath, autoFree: true);
        var arena = runner.Scene();
        var ledgeTop = AddLedgeAndPit(arena);
        var checkpoint = new Vector2(128, ledgeTop);
        var chime = arena.AddCheckpoint(checkpoint).GetNode("%ChimeSound");
        var player = arena.AddPlayer(new Vector2(112, ledgeTop));
        var chimes = SoundLog.Add(
            arena, chime, () => player.LastCheckpoint.IsEqualApprox(checkpoint) ? "passed" : "not passed");
        await PhysicsFrames.Wait(2);

        runner.SimulateActionPress(InputActions.MoveRight);
        var fell = await PhysicsFrames.WaitUntil(() => player.Life.IsDead, 120);
        runner.SimulateActionRelease(InputActions.MoveRight);
        // He respawns on the checkpoint, so he passes it again.
        var respawned = await PhysicsFrames.WaitUntil(() => !player.Life.IsDead, DeathFrames + 5);
        await PhysicsFrames.Wait(10);

        AssertBool(fell).IsTrue();
        AssertBool(respawned).IsTrue();
        AssertArray(chimes.Plays).ContainsExactly("not passed -> passed");
    }

    [TestCase]
    public async Task ShotOffALedge_FallingIntoThePit_RespawnsWhereHeLastStood()
    {
        using var runner = ISceneRunner.Load<TestArena>(TestArena.ScenePath, autoFree: true);
        var arena = runner.Scene();
        var ledgeTop = AddLedgeAndPit(arena);
        var player = arena.AddPlayer(new Vector2(112, ledgeTop));
        await PhysicsFrames.Wait(2);

        runner.SimulateActionPress(InputActions.MoveRight);
        var airborne = await PhysicsFrames.WaitUntil(() => player.GlobalPosition.X > LedgeRight && !player.IsOnFloor(), 120);
        // As an enemy's shot would, as he falls.
        player.Life.TakeHit();
        runner.SimulateActionRelease(InputActions.MoveRight);
        var inThePit = await PhysicsFrames.WaitUntil(() => player.GlobalPosition.Y > arena.FloorY - 4, DeathFrames - 10);
        var respawned = await PhysicsFrames.WaitUntil(() => !player.Life.IsDead, DeathFrames + 5);
        // Long enough to drop well below the ledge, were he to fall off it.
        await PhysicsFrames.Wait(10);

        AssertBool(airborne).IsTrue();
        AssertBool(inThePit).IsTrue();
        AssertBool(respawned).IsTrue();
        // Dead already, he lost no other life in the pit. He respawns at the edge of the ledge, not at his start, with
        // the middle of his feet still on it, so he stands there.
        AssertInt(player.Life.Lives).IsEqual(LifeTuning.LivesAtStart - 1);
        AssertFloat(player.GlobalPosition.X).IsBetween(LedgeRight - PlayerHalfWidth, LedgeRight);
        AssertFloat(player.GlobalPosition.Y).IsEqualApprox(ledgeTop, 0.5);
    }

    /// <summary>
    /// Raises a ledge 32 pixels high from the left of the screen to <see cref="LedgeRight"/>, with a pit at the foot of
    /// the drop past it, and returns the top of the ledge.
    /// </summary>
    private static float AddLedgeAndPit(TestArena arena)
    {
        var ledgeTop = arena.FloorY - 32;
        arena.AddBlock(new Rect2(0, ledgeTop, LedgeRight, 32));
        arena.AddPit(new Rect2(LedgeRight, arena.FloorY - 8, 96, 8));
        return ledgeTop;
    }
}
