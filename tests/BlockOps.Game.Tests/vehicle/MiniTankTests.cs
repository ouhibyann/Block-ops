using System.Linq;
using System.Threading.Tasks;
using BlockOps.Core.Enemies;
using BlockOps.Core.Scoring;
using BlockOps.Core.Vehicles;
using BlockOps.Core.Weapons;
using GdUnit4;
using Godot;
using static GdUnit4.Assertions;

namespace BlockOps.Game.Tests;

[TestSuite]
[RequireGodotRuntime]
[GodotExceptionMonitor]
public class MiniTankTests
{
    [TestCase]
    public async Task Touch_Tank_TransfersEnemyFireToTheHullAndShowsArmour()
    {
        using var runner = ISceneRunner.Load<TestArena>(TestArena.ScenePath, autoFree: true);
        var arena = runner.Scene();
        var player = arena.AddPlayer(new Vector2(100, arena.FloorY));
        var hud = arena.AddHud(player);
        var tank = arena.AddTank(new Vector2(150, arena.FloorY));

        runner.SimulateActionPress(InputActions.MoveRight);
        var boarded = await PhysicsFrames.WaitUntil(() => player.Vehicle == tank, 45);
        runner.SimulateActionRelease(InputActions.MoveRight);

        AssertBool(boarded).IsTrue();
        AssertBool(player.Life.CanBeHit).IsFalse();
        AssertBool(player.GetNode<Hurtbox>("%Hurtbox").GetCollisionLayerValue(PhysicsLayers.PlayerHurtbox)).IsFalse();
        AssertBool(tank.GetNode<Hurtbox>("%Hull").GetCollisionLayerValue(PhysicsLayers.PlayerHurtbox)).IsTrue();
        AssertString(hud.GetNode<Label>("%Tank").Text).IsEqual("ARM 3  C 12");
        AssertBool(hud.GetNode<Label>("%Ammo").Visible).IsFalse();
    }

    [TestCase]
    public async Task Fire_AtTheHull_ThirdBulletEjectsALivingDriverWithTheSameWeapon()
    {
        using var runner = ISceneRunner.Load<TestArena>(TestArena.ScenePath, autoFree: true);
        var arena = runner.Scene();
        var player = arena.AddPlayer(new Vector2(140, arena.FloorY));
        player.Weapon.PickUp(WeaponKind.Shotgun);
        var hud = arena.AddHud(player);
        var lives = player.Life.Lives;
        var tank = arena.AddTank(player.Position);
        AssertBool(await PhysicsFrames.WaitUntil(() => player.Vehicle == tank, 10)).IsTrue();
        var bullet = arena.Spawn(GD.Load<PackedScene>(Bullet.ScenePath).Instantiate<Bullet>());
        bullet.TargetLayers = 1u << (PhysicsLayers.PlayerHurtbox - 1);

        for (var hit = 1; hit <= 3; hit++)
        {
            bullet.Fire(tank.GlobalPosition + new Vector2(44, -16), Vector2.Left, 200, 1);
            AssertBool(await PhysicsFrames.WaitUntil(() => !bullet.IsFlying, 20)).IsTrue();
            AssertInt(tank.Drive.Armour).IsEqual(3 - hit);
        }

        AssertBool(player.Vehicle is null).IsTrue();
        AssertInt(player.Life.Lives).IsEqual(lives);
        AssertBool(player.Life.IsInvulnerable).IsTrue();
        AssertBool(player.Life.IsDead).IsFalse();
        AssertBool(hud.GetNode<CanvasItem>("%Shotgun").Visible).IsTrue();
        AssertBool(hud.GetNode<Label>("%Tank").Visible).IsFalse();
    }

    [TestCase]
    public async Task Drive_JumpAndFire_BothGunsFireAndThePlayerFollowsTheTank()
    {
        using var runner = ISceneRunner.Load<TestArena>(TestArena.ScenePath, autoFree: true);
        var arena = runner.Scene();
        var player = arena.AddPlayer(new Vector2(120, arena.FloorY));
        var tank = arena.AddTank(player.Position);
        var grenades = player.Grenades.Count;
        await PhysicsFrames.Wait(5);
        await PhysicsFrames.WaitUntilBetweenSteps();

        runner.SimulateActionPress(InputActions.MoveRight);
        runner.SimulateActionPress(InputActions.MoveUp);
        runner.SimulateActionPress(InputActions.Jump);
        runner.SimulateActionPress(InputActions.Shoot);
        runner.SimulateActionPress(InputActions.Grenade);
        await PhysicsFrames.Wait(8);

        AssertFloat(tank.Position.X).IsGreater(120);
        AssertFloat(tank.Position.Y).IsLess(arena.FloorY);
        AssertVector(player.Position).IsEqualApprox(tank.Position, new Vector2(0.1f, 0.1f));
        AssertFloat(tank.GetNode<Sprite2D>("%Turret").Rotation).IsLess(0);
        AssertInt(tank.GetNode<BulletPool>("%Bullets").Flying).IsGreater(0);
        AssertInt(arena.GetChildren().OfType<Rocket>().Count()).IsEqual(1);
        AssertInt(tank.Drive.Shells).IsEqual(TankDrive.StartingShells - 1);
        AssertInt(player.Grenades.Count).IsEqual(grenades);
    }

    [TestCase(false)]
    [TestCase(true)]
    public async Task Contact_Rifleman_ScoresHisPointsAndOneRoadkill(bool launch)
    {
        using var runner = ISceneRunner.Load<TestArena>(TestArena.ScenePath, autoFree: true);
        var arena = runner.Scene();
        var player = arena.AddPlayer(new Vector2(96, arena.FloorY));
        var tank = arena.AddTank(player.Position);
        var rifleman = arena.AddRifleman(new Vector2(156, arena.FloorY));
        var kills = 0;
        arena.Events.Roadkill += () => kills++;
        await PhysicsFrames.Wait(5);
        await PhysicsFrames.WaitUntilBetweenSteps();

        runner.SimulateActionPress(launch ? InputActions.Special : InputActions.MoveRight);
        var crushed = await PhysicsFrames.WaitUntil(() => rifleman.IsDead, 45);
        await PhysicsFrames.Wait(5);

        AssertBool(crushed).IsTrue();
        AssertInt(kills).IsEqual(1);
        AssertInt(arena.Score.Total).IsEqual(FootSoldierTuning.Rifleman.Points + ScoreService.RoadkillBonus);
        AssertInt(tank.Drive.Armour).IsEqual(TankDrive.FullArmour);
    }

    [TestCase]
    public async Task Contact_ShieldTrooper_PushesBackAndCostsOnePlateNotOnePerShape()
    {
        using var runner = ISceneRunner.Load<TestArena>(TestArena.ScenePath, autoFree: true);
        var arena = runner.Scene();
        var player = arena.AddPlayer(new Vector2(88, arena.FloorY));
        var tank = arena.AddTank(player.Position);
        var shield = arena.AddAttacker<ShieldTrooper>(ShieldTrooper.ScenePath, new Vector2(164, arena.FloorY));
        await PhysicsFrames.Wait(5);

        runner.SimulateActionPress(InputActions.MoveRight);
        var bumped = await PhysicsFrames.WaitUntil(() => tank.Drive.Armour < TankDrive.FullArmour, 42);
        var x = tank.Position.X;
        await PhysicsFrames.Wait(6);

        AssertBool(bumped).IsTrue();
        AssertBool(shield.IsDead).IsFalse();
        AssertFloat(tank.Position.X).IsLess(x);
        AssertInt(tank.Drive.Armour).IsEqual(TankDrive.FullArmour - 1);
        AssertInt(arena.Score.Total).IsEqual(0);
    }

    [TestCase]
    public async Task Special_Driving_LaunchesTheEmptyTankAndBlastsTheTargetAhead()
    {
        using var runner = ISceneRunner.Load<TestArena>(TestArena.ScenePath, autoFree: true);
        var arena = runner.Scene();
        var player = arena.AddPlayer(new Vector2(100, arena.FloorY));
        var tank = arena.AddTank(player.Position);
        var target = arena.AddTargetDummy(new Vector2(278, arena.FloorY));
        await PhysicsFrames.Wait(5);
        await PhysicsFrames.WaitUntilBetweenSteps();

        runner.SimulateActionPress(InputActions.Special);
        await PhysicsFrames.Wait(8);
        var rolling = tank.Drive.Phase;
        var hit = await PhysicsFrames.WaitUntil(() => target.Hits > 0, 70);

        AssertObject(rolling).IsEqual(TankPhase.Launched);
        AssertBool(player.Vehicle is null).IsTrue();
        AssertBool(player.Life.IsDead).IsFalse();
        AssertBool(hit).IsTrue();
        AssertInt(target.Hits).IsEqual(1);
    }
}
