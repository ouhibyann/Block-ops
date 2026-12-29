using System.Linq;
using System.Threading.Tasks;
using BlockOps.Core.Combat;
using BlockOps.Core.Enemies;
using BlockOps.Core.Weapons;
using GdUnit4;
using Godot;
using static GdUnit4.Assertions;

namespace BlockOps.Game.Tests;

[TestSuite]
[RequireGodotRuntime]
[GodotExceptionMonitor]
public class SpecialEnemyTests
{
    [TestCase(ShieldTrooper.ScenePath, 5, 500)]
    [TestCase(Grenadier.ScenePath, 3, 300)]
    [TestCase(HeavyGunner.ScenePath, 8, 800)]
    public async Task Pistol_FromBehind_OnlyTheLastHitKillsAndLeavesAnItem(string scene, int hits, int points)
    {
        using var runner = ISceneRunner.Load<TestArena>(TestArena.ScenePath, autoFree: true);
        var arena = runner.Scene();
        var enemy = arena.AddAttacker<SpecialEnemy>(scene, new Vector2(192, arena.FloorY));
        var bullet = arena.Spawn(GD.Load<PackedScene>(Bullet.ScenePath).Instantiate<Bullet>());

        for (var shot = 1; shot <= hits; shot++)
        {
            await FireAt(bullet, enemy, Vector2.Left);
            AssertBool(enemy.IsDead).IsEqual(shot == hits);
        }

        AssertInt(arena.Score.Total).IsEqual(points);
        AssertInt(arena.GetChildren().OfType<Pickup>().Count()).IsEqual(1);
    }

    [TestCase]
    public void TakeHit_Grenadier_FlashesAndLosesArmourInStages()
    {
        using var runner = ISceneRunner.Load<TestArena>(TestArena.ScenePath, autoFree: true);
        var arena = runner.Scene();
        var enemy = arena.AddAttacker<Grenadier>(Grenadier.ScenePath, new Vector2(192, arena.FloorY));
        var body = enemy.GetNode<AnimatedSprite2D>("%Body");
        var hurtbox = enemy.GetNode<Hurtbox>("%Hurtbox");
        var hit = new Hit(Attack.Knife, WeaponTuning.KnifeDamage);

        hurtbox.TakeHit(hit);
        var flash = body.Modulate;
        var first = body.SpriteFrames;
        hurtbox.TakeHit(hit);

        AssertFloat(flash.R).IsGreater(1);
        AssertObject(first).IsSame(enemy.Worn[0]);
        AssertObject(body.SpriteFrames).IsSame(enemy.Worn[1]);
        AssertBool(enemy.IsDead).IsFalse();
    }

    [TestCase]
    public async Task Shield_Raised_StopsAFrontalBulletButNotAGrenade()
    {
        using var runner = ISceneRunner.Load<TestArena>(TestArena.ScenePath, autoFree: true);
        var arena = runner.Scene();
        var trooper = arena.AddAttacker<ShieldTrooper>(ShieldTrooper.ScenePath, new Vector2(192, arena.FloorY));
        var clang = SoundLog.Add(arena, trooper.GetNode("%ClangSound"));
        var bullet = arena.Spawn(GD.Load<PackedScene>(Bullet.ScenePath).Instantiate<Bullet>());

        await FireAt(bullet, trooper, Vector2.Right);
        var grenade = arena.Spawn(GD.Load<PackedScene>(Grenade.ScenePath).Instantiate<Grenade>());
        grenade.Throw(trooper.GlobalPosition - new Vector2(32, 20), new Vector2(150, 0), arena.Events);
        var exploded = await PhysicsFrames.WaitUntil(() => grenade.HasExploded, 20);

        AssertInt(clang.Plays.Count).IsEqual(1);
        AssertBool(exploded).IsTrue();
        // Only the blast should count: 3 damage out of 5. One more hit would put him in the last stage.
        AssertObject(trooper.GetNode<AnimatedSprite2D>("%Body").SpriteFrames).IsSame(trooper.Worn[0]);
        AssertBool(trooper.IsDead).IsFalse();
    }

    [TestCase]
    public async Task Assault_ShieldTrooperInReach_HitsOnTheChargeNotWhileAiming()
    {
        using var runner = ISceneRunner.Load<TestArena>(TestArena.ScenePath, autoFree: true);
        var arena = runner.Scene();
        var player = arena.AddPlayer(new Vector2(176, arena.FloorY));
        var trooper = arena.AddAttacker<ShieldTrooper>(ShieldTrooper.ScenePath, new Vector2(192, arena.FloorY));

        var aiming = await PhysicsFrames.WaitUntil(() => trooper.Phase == FootSoldierPhase.Aim, 10);
        var killed = await PhysicsFrames.WaitUntil(() => player.Life.IsDead, 60);

        AssertBool(aiming).IsTrue();
        AssertBool(killed).IsTrue();
        AssertBool(trooper.IsOpen).IsTrue();
    }

    [TestCase]
    public async Task Assault_PlayerBehindAWall_GrenadierHitsHimOverIt()
    {
        using var runner = ISceneRunner.Load<TestArena>(TestArena.ScenePath, autoFree: true);
        var arena = runner.Scene();
        var player = arena.AddPlayer(new Vector2(112, arena.FloorY));
        arena.AddBlock(new Rect2(168, arena.FloorY - 48, 16, 48));
        arena.AddAttacker<Grenadier>(Grenadier.ScenePath, new Vector2(256, arena.FloorY));

        var killed = await PhysicsFrames.WaitUntil(() => player.Life.IsDead, 180);

        AssertBool(killed).IsTrue();
    }

    [TestCase]
    public async Task Assault_PlayerCrouching_GunnerSpinsUpThenHitsHimWithALowBurst()
    {
        using var runner = ISceneRunner.Load<TestArena>(TestArena.ScenePath, autoFree: true);
        var arena = runner.Scene();
        var player = arena.AddPlayer(new Vector2(104, arena.FloorY));
        await PhysicsFrames.Wait(2);
        runner.SimulateActionPress(InputActions.MoveDown);
        AssertBool(await PhysicsFrames.WaitUntil(() => player.Movement.IsCrouching, 10)).IsTrue();
        var gunner = arena.AddAttacker<HeavyGunner>(HeavyGunner.ScenePath, new Vector2(264, arena.FloorY));
        var spin = SoundLog.Add(arena, gunner.GetNode("%SpinSound"), () => gunner.Phase);
        var shots = SoundLog.Add(arena, gunner.GetNode("%ShotSound"), () => gunner.Phase);

        var killed = await PhysicsFrames.WaitUntil(() => player.Life.IsDead, 180);

        AssertArray(spin.Plays).ContainsExactly("Assault -> Aim");
        AssertInt(shots.Plays.Count).IsEqual(WeaponTuning.MinigunBurst);
        AssertString(shots.Plays[0]).IsEqual("Aim -> Cooldown");
        AssertBool(killed).IsTrue();
    }

    private static async Task FireAt(Bullet bullet, FootSoldier target, Vector2 direction)
    {
        var origin = target.GlobalPosition - new Vector2(0, 16) - (direction * 40);
        var pistol = WeaponTuning.Pistol;
        bullet.Fire(origin, direction, pistol.ShotSpeed, pistol.Damage);
        AssertBool(await PhysicsFrames.WaitUntil(() => !bullet.IsFlying, 12)).IsTrue();
    }
}
