using System.Linq;
using System.Threading.Tasks;
using BlockOps.Core.Combat;
using BlockOps.Core.Events;
using BlockOps.Core.Weapons;
using GdUnit4;
using Godot;
using static GdUnit4.Assertions;

namespace BlockOps.Game.Tests;

[TestSuite]
[RequireGodotRuntime]
public class RocketTests
{
    private const float PlayerX = 150;

    /// <summary>Height above the floor of a rocket out of the tube of a Bazooka trooper.</summary>
    private const float Height = 16;

    [TestCase(false)]
    [TestCase(true)]
    public async Task Flight_PlayerAhead_KillsHimUnlessHeCrouches(bool crouches)
    {
        using var runner = ISceneRunner.Load<TestArena>(TestArena.ScenePath, autoFree: true);
        var arena = runner.Scene();
        var player = arena.AddPlayer(new Vector2(PlayerX, arena.FloorY));
        await PhysicsFrames.WaitUntilBetweenSteps();
        if (crouches)
        {
            runner.SimulateActionPress(InputActions.MoveDown);
        }

        await PhysicsFrames.Wait(5);
        var rocket = Launch(arena, new Vector2(PlayerX + 80, arena.FloorY - Height));
        var pastHim = await PhysicsFrames.WaitUntil(
            () => rocket.HasExploded || rocket.GlobalPosition.X < PlayerX - 40, 180);
        runner.SimulateActionRelease(InputActions.MoveDown);

        AssertBool(pastHim).IsTrue();
        AssertBool(rocket.HasExploded).IsEqual(!crouches);
        AssertBool(player.Life.IsDead).IsEqual(!crouches);
    }

    [TestCase]
    public async Task ShotDown_BetweenThePlayerAndAnEnemy_KillsOnlyTheEnemy()
    {
        using var runner = ISceneRunner.Load<TestArena>(TestArena.ScenePath, autoFree: true);
        var arena = runner.Scene();
        var player = arena.AddPlayer(new Vector2(PlayerX, arena.FloorY));
        var rifleman = arena.AddRifleman(new Vector2(PlayerX + 36, arena.FloorY));
        await PhysicsFrames.Wait(2);

        var rocket = Launch(arena, new Vector2(PlayerX + 18, arena.FloorY - Height));
        await PhysicsFrames.Wait(1);
        rocket.GetNode<Hurtbox>("%Hurtbox").TakeHit(new Hit(Attack.Shot, 1));
        await PhysicsFrames.Wait(2);

        AssertBool(rocket.HasExploded).IsTrue();
        AssertBool(rifleman.IsDead).IsTrue();
        AssertBool(player.Life.IsDead).IsFalse();
    }

    [TestCase]
    public async Task Fire_HighTargetAhead_SteersUpToHitIt()
    {
        using var runner = ISceneRunner.Load<TestArena>(TestArena.ScenePath, autoFree: true);
        var arena = runner.Scene();
        var top = arena.FloorY - 48;
        arena.AddPlatform(new Rect2(180, top, 80, 8));
        var high = arena.AddRifleman(new Vector2(220, top));
        var behind = arena.AddRifleman(new Vector2(72, arena.FloorY));
        await PhysicsFrames.Wait(2);

        Rocket.Fire(arena, new Vector2(100, arena.FloorY - Height), Vector2.Right, barrel: 0);
        var killed = await PhysicsFrames.WaitUntil(() => high.IsDead, 90);

        AssertBool(killed).IsTrue();
        AssertBool(behind.IsDead).IsFalse();
    }

    [TestCase]
    public async Task Fire_IntoACrowd_HitsEveryTargetInTheBlastOnce()
    {
        using var runner = ISceneRunner.Load<TestArena>(TestArena.ScenePath, autoFree: true);
        var arena = runner.Scene();
        var player = arena.AddPlayer(new Vector2(80, arena.FloorY));
        player.Weapon.PickUp(WeaponKind.RocketLauncher);
        var direct = arena.AddTargetDummy(new Vector2(160, arena.FloorY));
        var crowd = Enumerable.Range(0, 34).Select(_ => arena.AddTargetDummy(new Vector2(184, arena.FloorY))).ToList();
        var beyond = arena.AddTargetDummy(new Vector2(204, arena.FloorY));
        await PhysicsFrames.Wait(2);

        runner.SimulateActionPress(InputActions.Shoot);
        var hit = await PhysicsFrames.WaitUntil(() => direct.Hits > 0, 35);

        AssertBool(hit).IsTrue();
        AssertObject(direct.LastAttack).IsEqual(Attack.Rocket);
        AssertBool(crowd.All(dummy => dummy.Hits == 1)).IsTrue();
        AssertInt(beyond.Hits).IsEqual(0);
        AssertInt(player.Weapon.Rounds ?? 0).IsEqual(29);
        AssertBool(player.Life.IsDead).IsFalse();
    }

    /// <summary>Launches a rocket to the left from <paramref name="origin"/>.</summary>
    private static Rocket Launch(TestArena arena, Vector2 origin)
    {
        var rocket = arena.Spawn(GD.Load<PackedScene>(Rocket.ScenePath).Instantiate<Rocket>());
        rocket.Launch(origin, direction: -1, new GameEvents());
        return rocket;
    }
}
