using System;
using System.Threading.Tasks;
using BlockOps.Core.Weapons;
using GdUnit4;
using Godot;
using static GdUnit4.Assertions;

namespace BlockOps.Game.Tests;

[TestSuite]
[RequireGodotRuntime]
public class TargetDummyTests
{
    private const float DummyX = 200;
    private const float ShotHeight = 16;

    [TestCase]
    public async Task Hit_OnItsLastHitPoint_BreaksIntoBricksAndLetsShotsPass()
    {
        using var runner = ISceneRunner.Load<TestArena>(TestArena.ScenePath, autoFree: true);
        var arena = runner.Scene();
        var dummy = arena.AddTargetDummy(new Vector2(DummyX, arena.FloorY), maxHealth: 1);
        var behind = arena.AddTargetDummy(new Vector2(DummyX + 24, arena.FloorY));

        await FireAtDummy(arena);
        var bursting = dummy.GetNode<CpuParticles2D>("%Bricks").Emitting;
        await FireAtDummy(arena);

        AssertBool(dummy.IsBroken).IsTrue();
        AssertBool(bursting).IsTrue();
        AssertInt(dummy.Hits).IsEqual(1);
        AssertInt(behind.Hits).IsEqual(1);
    }

    [TestCase]
    public async Task Broken_AfterTheStandUpDelay_StandsUpWhole()
    {
        using var runner = ISceneRunner.Load<TestArena>(TestArena.ScenePath, autoFree: true);
        var arena = runner.Scene();
        var dummy = arena.AddTargetDummy(new Vector2(DummyX, arena.FloorY), maxHealth: 2);
        await FireAtDummy(arena);
        await FireAtDummy(arena);
        AssertBool(dummy.IsBroken).IsTrue();

        await PhysicsFrames.Wait((int)Math.Ceiling(TargetDummy.StandUpDelay * Engine.PhysicsTicksPerSecond) + 3);
        await FireAtDummy(arena);

        // The shot hits it, and with both hit points back, it takes another before it breaks again.
        AssertInt(dummy.Hits).IsEqual(3);
        AssertBool(dummy.IsBroken).IsFalse();
    }

    [TestCase]
    public async Task Hit_UntilItBreaks_KnocksOnEachHitAndClattersAsItBreaks()
    {
        using var runner = ISceneRunner.Load<TestArena>(TestArena.ScenePath, autoFree: true);
        var arena = runner.Scene();
        var dummy = arena.AddTargetDummy(new Vector2(DummyX, arena.FloorY), maxHealth: 2);
        var knocks = SoundLog.Add(arena, dummy.GetNode("%HitSound"), () => $"hits: {dummy.Hits}");
        var clatters = SoundLog.Add(
            arena, dummy.GetNode("%Bricks").GetNode("%ClatterSound"), () => dummy.IsBroken ? "broken" : "whole");

        await FireAtDummy(arena);
        await FireAtDummy(arena);
        // This one passes through the broken dummy.
        await FireAtDummy(arena);

        AssertArray(knocks.Plays).ContainsExactly("hits: 0 -> hits: 1", "hits: 1 -> hits: 2");
        AssertArray(clatters.Plays).ContainsExactly("whole -> broken");
    }

    /// <summary>Fires a pistol bullet at the dummy at <see cref="DummyX"/> from its left, and waits for it to land.</summary>
    private static async Task FireAtDummy(TestArena arena)
    {
        var bullet = arena.Spawn(GD.Load<PackedScene>(Bullet.ScenePath).Instantiate<Bullet>());
        var pistol = WeaponTuning.Pistol;
        bullet.Fire(new Vector2(DummyX - 48, arena.FloorY - ShotHeight), Vector2.Right, pistol.ShotSpeed, pistol.Damage);
        await PhysicsFrames.Wait(20);
    }
}
