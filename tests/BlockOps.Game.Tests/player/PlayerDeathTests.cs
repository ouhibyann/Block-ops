using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using BlockOps.Core.Combat;
using BlockOps.Core.Weapons;
using GdUnit4;
using Godot;
using static GdUnit4.Assertions;

namespace BlockOps.Game.Tests;

[TestSuite]
[RequireGodotRuntime]
public class PlayerDeathTests
{
    private const float StartX = 192;
    private const float PlayerHalfWidth = 6;

    /// <summary>Height of a shot at the chest of a standing player: it passes over a crouching one.</summary>
    private const float ChestHeight = 17;

    private const uint PlayerHurtboxLayerBit = 1u << (PhysicsLayers.PlayerHurtbox - 1);

    /// <summary>The death time, in physics frames.</summary>
    private static int DeathFrames => (int)Math.Ceiling(LifeTuning.DeathTime * Engine.PhysicsTicksPerSecond);

    [TestCase]
    public async Task EnemyShot_AtTheStandingPlayer_KillsHimAndTakesALife()
    {
        using var runner = ISceneRunner.Load<TestArena>(TestArena.ScenePath, autoFree: true);
        var arena = runner.Scene();
        var player = await SpawnPlayer(arena);

        var bullet = FireEnemyShot(arena, ChestHeight);
        var died = await PhysicsFrames.WaitUntil(() => player.Life.IsDead, 30);
        await PhysicsFrames.Wait(1);

        AssertBool(died).IsTrue();
        AssertInt(player.Life.Lives).IsEqual(LifeTuning.LivesAtStart - 1);
        AssertBool(bullet.IsFlying).IsFalse();
        AssertBool(player.GetNode<Node2D>("%DeadLook").Visible).IsTrue();
        AssertBool(player.GetNode<Node2D>("%Look").Visible).IsFalse();
    }

    [TestCase]
    public async Task EnemyShot_Killing_RespawnsHimOnTheSpotBlinking()
    {
        using var runner = ISceneRunner.Load<TestArena>(TestArena.ScenePath, autoFree: true);
        var arena = runner.Scene();
        var player = await SpawnPlayer(arena);
        var look = player.GetNode<Node2D>("%Look");

        await KillWithAShot(arena, player);
        var respawned = await PhysicsFrames.WaitUntil(() => !player.Life.IsDead, DeathFrames + 5);
        var shown = new List<bool>();
        for (var frame = 0; frame < 15; frame++)
        {
            await PhysicsFrames.Wait(1);
            shown.Add(look.Visible);
        }

        AssertBool(respawned).IsTrue();
        AssertBool(player.Life.IsInvulnerable).IsTrue();
        AssertVector(player.GlobalPosition).IsEqualApprox(new Vector2(StartX, arena.FloorY), new Vector2(0.01f, 0.5f));
        AssertArray(shown).Contains(true, false);
        AssertBool(player.GetNode<Node2D>("%DeadLook").Visible).IsFalse();
    }

    [TestCase]
    public async Task EnemyShot_AtTheRespawnedPlayer_PassesThrough()
    {
        using var runner = ISceneRunner.Load<TestArena>(TestArena.ScenePath, autoFree: true);
        var arena = runner.Scene();
        var player = await SpawnPlayer(arena);
        await KillWithAShot(arena, player);
        AssertBool(await PhysicsFrames.WaitUntil(() => !player.Life.IsDead, DeathFrames + 5)).IsTrue();

        var bullet = FireEnemyShot(arena, ChestHeight);
        await PhysicsFrames.WaitUntil(() => !bullet.IsFlying, 60);

        AssertBool(player.Life.IsDead).IsFalse();
        AssertInt(player.Life.Lives).IsEqual(LifeTuning.LivesAtStart - 1);
        AssertFloat(bullet.GlobalPosition.X).IsLess(StartX - PlayerHalfWidth);
    }

    [TestCase]
    public async Task EnemyShot_AtChestHeight_PassesOverTheCrouchingPlayer()
    {
        using var runner = ISceneRunner.Load<TestArena>(TestArena.ScenePath, autoFree: true);
        var arena = runner.Scene();
        var player = await SpawnPlayer(arena);
        runner.SimulateActionPress(InputActions.MoveDown);
        AssertBool(await PhysicsFrames.WaitUntil(() => player.Movement.IsCrouching, 10)).IsTrue();

        var bullet = FireEnemyShot(arena, ChestHeight);
        await PhysicsFrames.WaitUntil(() => !bullet.IsFlying, 60);

        AssertBool(player.Life.IsDead).IsFalse();
        AssertFloat(bullet.GlobalPosition.X).IsLess(StartX - PlayerHalfWidth);
    }

    [TestCase]
    public async Task HoldRight_WhileDead_StaysWhereHeDied()
    {
        using var runner = ISceneRunner.Load<TestArena>(TestArena.ScenePath, autoFree: true);
        var arena = runner.Scene();
        var player = await SpawnPlayer(arena);
        await KillWithAShot(arena, player);

        runner.SimulateActionPress(InputActions.MoveRight);
        await PhysicsFrames.Wait(20);

        AssertBool(player.Life.IsDead).IsTrue();
        AssertFloat(player.GlobalPosition.X).IsEqualApprox(StartX, 0.01);
    }

    [TestCase]
    public async Task Killed_InARunningJump_FliesOnAlongItsArc()
    {
        using var runner = ISceneRunner.Load<TestArena>(TestArena.ScenePath, autoFree: true);
        var player = await SpawnPlayer(runner.Scene());
        runner.SimulateActionPress(InputActions.MoveRight);
        runner.SimulateActionPress(InputActions.Jump);
        await PhysicsFrames.Wait(5);

        // As an enemy's shot would, in mid-air.
        player.Life.TakeHit();
        runner.SimulateActionRelease(InputActions.MoveRight);
        var killedAtX = player.GlobalPosition.X;
        var landed = await PhysicsFrames.WaitUntil(player.IsOnFloor, 60);

        AssertBool(landed).IsTrue();
        AssertFloat(player.GlobalPosition.X).IsGreater(killedAtX + 16);
    }

    [TestCase]
    public async Task EnemyShot_Killing_WailsAsHeFallsThenRisesToAnArpeggio()
    {
        using var runner = ISceneRunner.Load<TestArena>(TestArena.ScenePath, autoFree: true);
        var arena = runner.Scene();
        var player = await SpawnPlayer(arena);
        var deadLook = player.GetNode<Node2D>("%DeadLook");
        var wails = SoundLog.Add(arena, player.GetNode("%DeathSound"), () => deadLook.Visible ? "fallen" : "standing");
        var arpeggios = SoundLog.Add(arena, player.GetNode("%RespawnSound"), () => player.Life.IsDead ? "dead" : "alive");
        var thuds = SoundLog.Add(arena, player.GetNode("%LandSound"));

        await KillWithAShot(arena, player);
        var respawned = await PhysicsFrames.WaitUntil(() => !player.Life.IsDead, DeathFrames + 5);
        await PhysicsFrames.Wait(10);

        AssertBool(respawned).IsTrue();
        AssertArray(wails.Plays).ContainsExactly("standing -> fallen");
        AssertArray(arpeggios.Plays).ContainsExactly("dead -> alive");
        // Neither falling dead nor coming back on the spot is a landing.
        AssertArray(thuds.Plays).IsEmpty();
    }

    private static async Task<Player> SpawnPlayer(TestArena arena)
    {
        var player = arena.AddPlayer(new Vector2(StartX, arena.FloorY));
        await PhysicsFrames.Wait(2);
        return player;
    }

    /// <summary>
    /// Fires an enemy's bullet leftwards at the player at <see cref="StartX"/>, from 48 pixels to his right, at
    /// <paramref name="height"/> pixels above the floor.
    /// </summary>
    private static Bullet FireEnemyShot(TestArena arena, float height)
    {
        var bullet = GD.Load<PackedScene>(Bullet.ScenePath).Instantiate<Bullet>();
        bullet.TargetLayers = PlayerHurtboxLayerBit;
        arena.Spawn(bullet);
        var pistol = WeaponTuning.Pistol;
        bullet.Fire(new Vector2(StartX + 48, arena.FloorY - height), Vector2.Left, pistol.ShotSpeed, pistol.Damage);
        return bullet;
    }

    /// <summary>Kills the standing player at <see cref="StartX"/> with an enemy's shot at the chest.</summary>
    private static async Task KillWithAShot(TestArena arena, Player player)
    {
        FireEnemyShot(arena, ChestHeight);
        AssertBool(await PhysicsFrames.WaitUntil(() => player.Life.IsDead, 30)).IsTrue();
    }
}
