using System.Threading.Tasks;
using BlockOps.Core.Feel;
using GdUnit4;
using Godot;
using static GdUnit4.Assertions;

namespace BlockOps.Game.Tests;

[TestSuite]
[RequireGodotRuntime]
public class HitStopClockTests
{
    /// <summary>A speed that the debug console could have set.</summary>
    private const double ConsoleSpeed = 0.5;

    [AfterTest]
    public void SetTheSpeedOfTheGameBack() => Engine.TimeScale = 1;

    [TestCase]
    public async Task KnifeKill_FreezesTheGameForItsStopThenSetsBackTheSpeedItHad()
    {
        using var runner = ISceneRunner.Load<TestArena>(TestArena.ScenePath, autoFree: true);
        var arena = runner.Scene();
        arena.AddHitStopClock();
        Engine.TimeScale = ConsoleSpeed;
        await PhysicsFrames.Wait(2);

        arena.Events.RaiseKnifeKill();
        var frozenSteps = 0;
        for (var step = 0; step < 20; step++)
        {
            await PhysicsFrames.Wait(1);
            frozenSteps += IsFrozen() ? 1 : 0;
        }

        AssertInt(frozenSteps).IsEqual(Mathf.CeilToInt(FeelTuning.KnifeKillStop * Engine.PhysicsTicksPerSecond));
        AssertFloat(Engine.TimeScale).IsEqual(ConsoleSpeed);
    }

    [TestCase]
    public async Task Leave_DuringAStop_SetsBackTheSpeedOfTheGame()
    {
        using var runner = ISceneRunner.Load<TestArena>(TestArena.ScenePath, autoFree: true);
        var arena = runner.Scene();
        var clock = arena.AddHitStopClock();
        await PhysicsFrames.Wait(2);
        arena.Events.RaisePlayerDied();
        var frozen = await PhysicsFrames.WaitUntil(IsFrozen, 3);

        clock.Free();

        AssertBool(frozen).IsTrue();
        AssertFloat(Engine.TimeScale).IsEqual(1);
    }

    [TestCase]
    public async Task SetTheSpeed_DuringAStop_OutlastsTheStop()
    {
        using var runner = ISceneRunner.Load<TestArena>(TestArena.ScenePath, autoFree: true);
        var arena = runner.Scene();
        arena.AddHitStopClock();
        await PhysicsFrames.Wait(2);
        arena.Events.RaiseKnifeKill();
        var frozen = await PhysicsFrames.WaitUntil(IsFrozen, 3);

        Engine.TimeScale = ConsoleSpeed;
        await PhysicsFrames.Wait(20);

        AssertBool(frozen).IsTrue();
        AssertFloat(Engine.TimeScale).IsEqual(ConsoleSpeed);
    }

    private static bool IsFrozen() => Mathf.IsEqualApprox(Engine.TimeScale, HitStopClock.StoppedSpeed);
}
