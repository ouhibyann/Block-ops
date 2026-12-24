using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using BlockOps.Core.Level;
using GdUnit4;
using Godot;
using static GdUnit4.Assertions;

namespace BlockOps.Game.Tests;

[TestSuite]
[RequireGodotRuntime]
public class SpawnerTests
{
    /// <summary>Width of the screen, which shows x 0 to there without a camera.</summary>
    private const float ScreenWidth = 384;

    [TestCase]
    public async Task BothEdges_EnemiesRunInFromEachSideOfTheScreen()
    {
        using var runner = ISceneRunner.Load<TestArena>(TestArena.ScenePath, autoFree: true);
        var arena = runner.Scene();
        arena.AddPlayer(new Vector2(ScreenWidth / 2, arena.FloorY));
        arena.AddChild(arena.MakeSpawner(count: 2, SpawnEdges.Both));

        var bothCame = await PhysicsFrames.WaitUntil(() => Riflemen(arena).Count == 2, 20);
        var xs = Riflemen(arena).Select(rifleman => rifleman.GlobalPosition.X).ToList();
        var bothOnScreen = await PhysicsFrames.WaitUntil(
            () => Riflemen(arena).All(rifleman => rifleman.GlobalPosition.X is > 0 and < ScreenWidth), 40);

        AssertBool(bothCame).IsTrue();
        AssertFloat(xs[0]).IsGreater(ScreenWidth);
        AssertFloat(xs[1]).IsLess(0);
        AssertBool(bothOnScreen).IsTrue();
    }

    [TestCase]
    public async Task BothEdges_WallBeyondOneOfThem_EnemiesComeFromTheOther()
    {
        using var runner = ISceneRunner.Load<TestArena>(TestArena.ScenePath, autoFree: true);
        var arena = runner.Scene();
        arena.AddBlock(new Rect2(ScreenWidth, arena.FloorY - 64, 64, 64));
        arena.AddChild(arena.MakeSpawner(count: 2, SpawnEdges.Both));

        var bothCame = await PhysicsFrames.WaitUntil(() => Riflemen(arena).Count == 2, 20);

        AssertBool(bothCame).IsTrue();
        AssertBool(Riflemen(arena).All(rifleman => rifleman.GlobalPosition.X < 0)).IsTrue();
    }

    [TestCase]
    public async Task SeveralKinds_ComeInTurn()
    {
        using var runner = ISceneRunner.Load<TestArena>(TestArena.ScenePath, autoFree: true);
        var arena = runner.Scene();
        var spawner = arena.MakeSpawner(count: 3);
        spawner.Enemies = [GD.Load<PackedScene>(Rifleman.ScenePath), GD.Load<PackedScene>(KnifeRusher.ScenePath)];
        arena.AddChild(spawner);

        var allCame = await PhysicsFrames.WaitUntil(() => Soldiers(arena).Count == 3, 30);

        AssertBool(allCame).IsTrue();
        AssertArray(Soldiers(arena).Select(soldier => soldier.GetType().Name).ToArray())
            .ContainsExactly(nameof(Rifleman), nameof(KnifeRusher), nameof(Rifleman));
    }

    [TestCase]
    public async Task TopEdge_ParatroopersDropInOnTheScreenClearOfThePlayer()
    {
        const int count = 8;
        using var runner = ISceneRunner.Load<TestArena>(TestArena.ScenePath, autoFree: true);
        var arena = runner.Scene();
        arena.AddPlayer(new Vector2(ScreenWidth / 2, arena.FloorY));
        var spawner = arena.MakeSpawner(count, SpawnEdges.Top);
        spawner.Enemies = [GD.Load<PackedScene>(Paratrooper.ScenePath)];
        spawner.MaxAlive = count;
        arena.AddChild(spawner);

        // They hang in the air for longer than it takes them all to come.
        var allCame = await PhysicsFrames.WaitUntil(() => Soldiers(arena).Count == count, 90);
        var xs = Soldiers(arena).Select(soldier => soldier.GlobalPosition.X).ToList();

        AssertBool(allCame).IsTrue();
        AssertBool(Soldiers(arena).All(soldier => soldier.GlobalPosition.Y < arena.FloorY / 2)).IsTrue();
        AssertBool(xs.All(x => x is > 0 and < ScreenWidth && Mathf.Abs(x - (ScreenWidth / 2)) >= 48)).IsTrue();
    }

    [TestCase]
    public async Task ScreenMovesFarPastAnEnemy_ItVanishes()
    {
        using var runner = ISceneRunner.Load<TestArena>(TestArena.ScenePath, autoFree: true);
        var arena = runner.Scene();
        var spawner = arena.MakeSpawner(count: 1);
        var gone = 0;
        spawner.EnemyGone += () => gone++;
        arena.AddChild(spawner);
        var came = await PhysicsFrames.WaitUntil(() => Riflemen(arena).Count == 1, 20);

        var camera = new Camera2D
        {
            AnchorMode = Camera2D.AnchorModeEnum.FixedTopLeft,
            Position = new Vector2(ScreenWidth + Spawner.Margin + Spawner.LeftBehind + 1, 0),
        };
        arena.AddChild(camera);
        camera.MakeCurrent();
        camera.ForceUpdateScroll();
        var vanished = await PhysicsFrames.WaitUntil(() => Riflemen(arena).Count == 0, 10);

        AssertBool(came).IsTrue();
        AssertBool(vanished).IsTrue();
        AssertInt(gone).IsEqual(1);
    }

    [TestCase]
    public async Task InALockZone_TheScreenStaysLockedUntilItsLastEnemyIsDefeated()
    {
        using var runner = ISceneRunner.Load<TestArena>(TestArena.ScenePath, autoFree: true);
        var arena = runner.Scene();
        var spawner = arena.MakeSpawner(count: 2);
        spawner.MaxAlive = 1;
        var zone = arena.AddLockZone(0, spawner);
        zone.Lock();

        var phases = new List<LockPhase>();
        for (var defeated = 0; defeated < 2; defeated++)
        {
            AssertBool(await PhysicsFrames.WaitUntil(() => Riflemen(arena).Count == 1, 20)).IsTrue();
            phases.Add(zone.Phase);
            Riflemen(arena)[0].Kill();
        }

        AssertArray(phases).ContainsExactly(LockPhase.Locked, LockPhase.Locked);
        AssertObject(zone.Phase).IsEqual(LockPhase.Cleared);
    }

    /// <summary>The living Riflemen, in the order they came in.</summary>
    private static List<Rifleman> Riflemen(TestArena arena) => Soldiers(arena).OfType<Rifleman>().ToList();

    /// <summary>The living enemies on foot, in the order they came in.</summary>
    private static List<FootSoldier> Soldiers(TestArena arena) =>
        arena.GetTree().GetNodesInGroup(FootSoldier.Group).OfType<FootSoldier>().ToList();
}
