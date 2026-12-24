using System.Threading.Tasks;
using BlockOps.Core.Weapons;
using GdUnit4;
using Godot;
using static GdUnit4.Assertions;

namespace BlockOps.Game.Tests;

[TestSuite]
[RequireGodotRuntime]
public class BulletTests
{
    private const float ShotHeight = 16;

    private static readonly WeaponStats Pistol = WeaponTuning.Pistol;

    [TestCase]
    public async Task Fire_AtATargetBehindABlock_StopsAtTheBlock()
    {
        using var runner = ISceneRunner.Load<TestArena>(TestArena.ScenePath, autoFree: true);
        var arena = runner.Scene();
        const float blockLeft = 150;
        arena.AddBlock(new Rect2(blockLeft, arena.FloorY - 32, 16, 32));
        var dummy = arena.AddTargetDummy(new Vector2(220, arena.FloorY));
        var bullet = arena.Spawn(NewBullet());

        bullet.Fire(new Vector2(100, arena.FloorY - ShotHeight), Vector2.Right, Pistol.ShotSpeed, Pistol.Damage);
        await PhysicsFrames.Wait(30);

        // The bullet stops where it was before the step that would cross the block.
        var step = Pistol.ShotSpeed / Engine.PhysicsTicksPerSecond;
        AssertBool(bullet.IsFlying).IsFalse();
        AssertFloat(bullet.GlobalPosition.X).IsBetween(blockLeft - step, blockLeft);
        AssertInt(dummy.Hits).IsEqual(0);
    }

    [TestCase]
    public async Task Fire_UpThroughAOneWayPlatform_HitsTheTargetOnIt()
    {
        using var runner = ISceneRunner.Load<TestArena>(TestArena.ScenePath, autoFree: true);
        var arena = runner.Scene();
        var platformTop = arena.FloorY - 48;
        arena.AddPlatform(new Rect2(150, platformTop, 96, 8));
        var dummy = arena.AddTargetDummy(new Vector2(198, platformTop));
        var bullet = arena.Spawn(NewBullet());

        bullet.Fire(new Vector2(198, arena.FloorY - 4), Vector2.Up, Pistol.ShotSpeed, Pistol.Damage);
        await PhysicsFrames.Wait(30);

        AssertInt(dummy.Hits).IsEqual(1);
        AssertBool(bullet.IsFlying).IsFalse();
    }

    [TestCase]
    public async Task Fire_OffTheScreen_StopsAndHides()
    {
        using var runner = ISceneRunner.Load<TestArena>(TestArena.ScenePath, autoFree: true);
        var arena = runner.Scene();
        var bullet = arena.Spawn(NewBullet());

        // The screen of the test viewport starts at x = 0.
        bullet.Fire(new Vector2(16, arena.FloorY - ShotHeight), Vector2.Left, Pistol.ShotSpeed, Pistol.Damage);
        await PhysicsFrames.Wait(10);

        AssertBool(bullet.GetNode<CanvasItem>("%Shot").Visible).IsFalse();
        AssertBool(bullet.Shows).IsFalse();
    }

    [TestCase]
    public async Task Fire_IntoABlock_ThrowsSparksWhereItHitsUntilTheyDieOut()
    {
        using var runner = ISceneRunner.Load<TestArena>(TestArena.ScenePath, autoFree: true);
        var arena = runner.Scene();
        const float blockRight = 100;
        arena.AddBlock(new Rect2(blockRight - 16, arena.FloorY - 32, 16, 32));
        var bullet = arena.Spawn(NewBullet());
        var sparks = bullet.GetNode<Node2D>("%Sparks");

        bullet.Fire(new Vector2(150, arena.FloorY - ShotHeight), Vector2.Left, Pistol.ShotSpeed, Pistol.Damage);
        var sparked = await PhysicsFrames.WaitUntil(() => sparks.Visible, 30);
        var hitAt = sparks.GlobalPosition;
        var angle = sparks.GlobalRotation;
        var diedOut = await PhysicsFrames.WaitUntil(() => !bullet.Shows, 30);

        AssertBool(sparked).IsTrue();
        AssertVector(hitAt).IsEqualApprox(new Vector2(blockRight, arena.FloorY - ShotHeight), new Vector2(0.1f, 0.1f));
        // Turned the way of the shot, they fly back from the block.
        AssertFloat(Mathf.Abs(angle)).IsEqualApprox(Mathf.Pi, 0.01);
        AssertBool(diedOut).IsTrue();
    }

    private static Bullet NewBullet() => GD.Load<PackedScene>(Bullet.ScenePath).Instantiate<Bullet>();
}
