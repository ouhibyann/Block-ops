using System.Threading.Tasks;
using BlockOps.Core.Weapons;
using GdUnit4;
using Godot;
using static GdUnit4.Assertions;

namespace BlockOps.Game.Tests;

[TestSuite]
[RequireGodotRuntime]
public class WeaponCrateTests
{
    private const float StartX = 100;

    [TestCase]
    public async Task HoldShoot_AfterWalkingIntoACrate_FiresItsRoundsThenHoldsThePistol()
    {
        using var runner = ISceneRunner.Load<TestArena>(TestArena.ScenePath, autoFree: true);
        var arena = runner.Scene();
        var player = arena.AddPlayer(new Vector2(StartX, arena.FloorY));
        arena.AddWeaponCrate(new Vector2(StartX + 40, arena.FloorY));
        runner.SimulateActionPress(InputActions.MoveRight);
        var taken = await PhysicsFrames.WaitUntil(() => player.Weapon.Kind == WeaponKind.HeavyMachineGun, 60);
        var rounds = player.Weapon.Rounds;
        for (var shot = 0; shot < WeaponTuning.HeavyMachineGun.CrateRounds - 5; shot++)
        {
            player.Weapon.UseRound();
        }

        runner.SimulateActionPress(InputActions.Shoot);
        var emptied = await PhysicsFrames.WaitUntil(() => player.Weapon.Kind == WeaponKind.Pistol, 30);

        AssertBool(taken).IsTrue();
        AssertInt(rounds ?? 0).IsEqual(WeaponTuning.HeavyMachineGun.CrateRounds);
        AssertBool(emptied).IsTrue();
        AssertInt(player.GetNode<BulletPool>("%HeavyBullets").Flying).IsEqual(5);
    }

    [TestCase]
    public async Task Die_WithAHeavyWeapon_ComesBackWithThePistol()
    {
        using var runner = ISceneRunner.Load<TestArena>(TestArena.ScenePath, autoFree: true);
        var arena = runner.Scene();
        var player = arena.AddPlayer(new Vector2(StartX, arena.FloorY));
        player.Weapon.PickUp(WeaponKind.HeavyMachineGun);
        await PhysicsFrames.Wait(2);

        player.Life.TakeHit();
        var back = await PhysicsFrames.WaitUntil(() => !player.Life.IsDead, 180);

        AssertBool(back).IsTrue();
        AssertObject(player.Weapon.Kind).IsEqual(WeaponKind.Pistol);
    }
}
