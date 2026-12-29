using System.Linq;
using System.Threading.Tasks;
using BlockOps.Core.Combat;
using BlockOps.Core.Pickups;
using BlockOps.Core.Weapons;
using GdUnit4;
using Godot;
using static GdUnit4.Assertions;

namespace BlockOps.Game.Tests;

[TestSuite]
[RequireGodotRuntime]
public class PickupTests
{
    private const float StartX = 100;

    [TestCase]
    public async Task HoldShoot_AfterWalkingIntoACrate_FiresItsRoundsThenHoldsThePistol()
    {
        using var runner = ISceneRunner.Load<TestArena>(TestArena.ScenePath, autoFree: true);
        var arena = runner.Scene();
        var player = arena.AddPlayer(new Vector2(StartX, arena.FloorY));
        arena.AddPickup(PickupKind.HeavyMachineGun, new Vector2(StartX + 40, arena.FloorY));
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

    [TestCase(PickupKind.Flamethrower, WeaponKind.Flamethrower, "50")]
    [TestCase(PickupKind.RocketLauncher, WeaponKind.RocketLauncher, "30")]
    public async Task Touch_WeaponCrate_EquipsItAndShowsItsSupply(PickupKind crate, WeaponKind weapon, string ammo)
    {
        using var runner = ISceneRunner.Load<TestArena>(TestArena.ScenePath, autoFree: true);
        var arena = runner.Scene();
        var player = arena.AddPlayer(new Vector2(StartX, arena.FloorY));
        var hud = arena.AddHud(player);

        arena.AddPickup(crate, player.Position);
        await PhysicsFrames.Wait(5);

        AssertObject(player.Weapon.Kind).IsEqual(weapon);
        AssertString(hud.GetNode<Label>("%Ammo").Text).IsEqual(ammo);
        AssertBool(hud.GetNode<CanvasItem>($"%{weapon}").Visible).IsTrue();
    }

    [TestCase]
    public async Task Touch_AnAmmoBox_AddsRoundsToTheGunInHandAndGrenades()
    {
        using var runner = ISceneRunner.Load<TestArena>(TestArena.ScenePath, autoFree: true);
        var arena = runner.Scene();
        var player = arena.AddPlayer(new Vector2(StartX, arena.FloorY));
        player.Weapon.PickUp(WeaponKind.Shotgun);
        var grenades = player.Grenades.Count;

        arena.AddPickup(PickupKind.Ammo, new Vector2(StartX, arena.FloorY));
        await PhysicsFrames.Wait(5);

        AssertInt(player.Weapon.Rounds ?? 0).IsEqual(2 * WeaponTuning.Shotgun.CrateRounds);
        AssertInt(player.Grenades.Count).IsEqual(grenades + PickupTuning.AmmoGrenades);
    }

    [TestCase]
    public async Task Touch_Food_GivesALifeOrPointsOnceHeHasThemAll()
    {
        using var runner = ISceneRunner.Load<TestArena>(TestArena.ScenePath, autoFree: true);
        var arena = runner.Scene();
        var player = arena.AddPlayer(new Vector2(StartX, arena.FloorY));
        while (player.Life.Lives < LifeTuning.MaxLives - 1)
        {
            player.Life.GainLife();
        }

        arena.AddPickup(PickupKind.Food, new Vector2(StartX, arena.FloorY));
        await PhysicsFrames.Wait(5);
        var (lives, score) = (player.Life.Lives, arena.Score.Total);
        arena.AddPickup(PickupKind.Food, new Vector2(StartX, arena.FloorY));
        await PhysicsFrames.Wait(5);

        AssertInt(lives).IsEqual(LifeTuning.MaxLives);
        AssertInt(score).IsEqual(0);
        AssertInt(player.Life.Lives).IsEqual(LifeTuning.MaxLives);
        AssertInt(arena.Score.Total).IsEqual(PickupTuning.FoodPoints);
    }

    [TestCase]
    public async Task Touch_ADrop_TakesItOnceItHasPoppedOut()
    {
        using var runner = ISceneRunner.Load<TestArena>(TestArena.ScenePath, autoFree: true);
        var arena = runner.Scene();
        arena.AddPlayer(new Vector2(StartX, arena.FloorY));

        Pickup.Drop(PickupKind.Gold, arena, new Vector2(StartX, arena.FloorY));
        await PhysicsFrames.Wait(8);
        var early = arena.Score.Total;
        var taken = await PhysicsFrames.WaitUntil(() => arena.Score.Total == PickupTuning.GoldPoints, 60);

        AssertInt(early).IsEqual(0);
        AssertBool(taken).IsTrue();
    }

    [TestCase]
    public async Task Drop_NobodyTakes_LandsThenVanishesInTime()
    {
        using var runner = ISceneRunner.Load<TestArena>(TestArena.ScenePath, autoFree: true);
        var arena = runner.Scene();

        var drop = Pickup.Drop(PickupKind.Food, arena, new Vector2(StartX, arena.FloorY - 60));
        await PhysicsFrames.Wait(90);
        var landing = drop.GlobalPosition;
        drop._PhysicsProcess(PickupTuning.DropTime);

        AssertVector(landing).IsEqualApprox(new Vector2(StartX, arena.FloorY), new Vector2(0.1f, 0.1f));
        AssertBool(drop.IsQueuedForDeletion()).IsTrue();
    }

    [TestCase(192, true)]
    [TestCase(400, false)]
    public async Task Kill_AFewEnemies_LeavesADropOnlyOnTheScreen(float x, bool expected)
    {
        using var runner = ISceneRunner.Load<TestArena>(TestArena.ScenePath, autoFree: true);
        var arena = runner.Scene();
        var enemies = Enumerable.Range(0, PickupTuning.MaxKillsPerDrop)
            .Select(_ => arena.AddRifleman(new Vector2(x, arena.FloorY))).ToList();
        await PhysicsFrames.Wait(2);

        enemies.ForEach(enemy => enemy.Kill());

        AssertBool(arena.GetChildren().OfType<Pickup>().Any()).IsEqual(expected);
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
