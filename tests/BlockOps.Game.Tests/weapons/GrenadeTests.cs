using System;
using System.Linq;
using System.Threading.Tasks;
using BlockOps.Core.Events;
using BlockOps.Core.Weapons;
using GdUnit4;
using Godot;
using static GdUnit4.Assertions;

namespace BlockOps.Game.Tests;

[TestSuite]
[RequireGodotRuntime]
[GodotExceptionMonitor]
public class GrenadeTests
{
    private const float GrenadeRadius = 2;
    private const float DummyHalfWidth = 8;

    private static int FuseFrames => (int)(WeaponTuning.GrenadeFuseTime * Engine.PhysicsTicksPerSecond);

    [TestCase]
    public async Task Throw_OnOpenGround_ExplodesWhenTheFuseRunsOut()
    {
        using var runner = ISceneRunner.Load<TestArena>(TestArena.ScenePath, autoFree: true);
        var arena = runner.Scene();
        await PhysicsFrames.WaitUntilBetweenSteps();

        // Thrown between two steps, its fuse burns from the next one, and runs out in the step that ends the fuse time:
        // the first wait stops at the start of that step, the second at its end.
        var grenade = Throw(arena, new Vector2(200, arena.FloorY - GrenadeRadius), Vector2.Zero);
        await PhysicsFrames.Wait(FuseFrames);
        var explodedBeforeTheFuseRanOut = grenade.HasExploded;
        await PhysicsFrames.Wait(1);

        AssertBool(explodedBeforeTheFuseRanOut).IsFalse();
        AssertBool(grenade.HasExploded).IsTrue();
    }

    [TestCase]
    public async Task Throw_IntoATarget_ExplodesOnContact()
    {
        using var runner = ISceneRunner.Load<TestArena>(TestArena.ScenePath, autoFree: true);
        var arena = runner.Scene();
        var dummy = arena.AddTargetDummy(new Vector2(240, arena.FloorY));

        // It reaches the hurtbox in 12 frames, before it lands.
        var grenade = Throw(arena, new Vector2(200, arena.FloorY - 30), new Vector2(150, 0));
        await PhysicsFrames.Wait(20);

        AssertBool(grenade.HasExploded).IsTrue();
        AssertInt(dummy.Hits).IsEqual(1);
        AssertObject(dummy.LastAttack).IsEqual(Attack.Grenade);
    }

    [TestCase]
    public async Task Throw_AtAWall_BouncesBack()
    {
        using var runner = ISceneRunner.Load<TestArena>(TestArena.ScenePath, autoFree: true);
        var arena = runner.Scene();
        const float wallLeft = 240;
        arena.AddBlock(new Rect2(wallLeft, arena.FloorY - 64, 16, 64));

        // It hits the wall in about 11 frames, and is still in the air 20 frames after the throw.
        var grenade = Throw(arena, new Vector2(200, arena.FloorY - 40), new Vector2(200, -100));
        await PhysicsFrames.Wait(20);

        AssertFloat(grenade.Velocity.X).IsLess(0);
        AssertFloat(grenade.GlobalPosition.X).IsLess(wallLeft - GrenadeRadius);
    }

    [TestCase]
    public async Task Throw_UpThroughAOneWayPlatform_LandsOnIt()
    {
        using var runner = ISceneRunner.Load<TestArena>(TestArena.ScenePath, autoFree: true);
        var arena = runner.Scene();
        var platformTop = arena.FloorY - 48;
        arena.AddPlatform(new Rect2(150, platformTop, 96, 8));

        // It rises about 45 pixels, then falls back onto the platform and comes to rest before the fuse runs out.
        var grenade = Throw(arena, new Vector2(198, arena.FloorY - 30), new Vector2(0, -250));
        await PhysicsFrames.Wait(FuseFrames - 2);

        AssertFloat(grenade.GlobalPosition.Y).IsEqualApprox(platformTop - GrenadeRadius, 1);
    }

    [TestCase]
    public async Task Explode_LandedBetweenThreeTargets_BreaksAllThree()
    {
        using var runner = ISceneRunner.Load<TestArena>(TestArena.ScenePath, autoFree: true);
        var arena = runner.Scene();
        // Hurtboxes 16 pixels wide and 8 apart, with as many hit points as a blast takes.
        var dummies = new[] { 168f, 192f, 216f }
            .Select(x => arena.AddTargetDummy(new Vector2(x, arena.FloorY), WeaponTuning.GrenadeDamage))
            .ToArray();

        // Dropped into the gap between the first two, it lands without touching them, and explodes with its fuse.
        Throw(arena, new Vector2(180, arena.FloorY - 48), Vector2.Zero);
        await PhysicsFrames.Wait(FuseFrames + 10);

        AssertArray(dummies.Select(dummy => dummy.IsBroken).ToArray()).ContainsExactly(true, true, true);
    }

    [TestCase]
    public async Task Explode_TargetsAroundTheRadius_HitsOnlyThoseWithin()
    {
        using var runner = ISceneRunner.Load<TestArena>(TestArena.ScenePath, autoFree: true);
        var arena = runner.Scene();
        var centre = new Vector2(200, arena.FloorY - GrenadeRadius);
        // Floating above the grenade, the nearest corners of their hurtboxes are 20 pixels across and 20 up, 28 away,
        // and 24 across and 24 up, 34 away: beyond the radius, though within it both across and up.
        var within = arena.AddTargetDummy(centre + new Vector2(20 + DummyHalfWidth, -20));
        var beyond = arena.AddTargetDummy(centre + new Vector2(-24 - DummyHalfWidth, -24));

        Throw(arena, centre, Vector2.Zero);
        await PhysicsFrames.Wait(FuseFrames + 10);

        AssertInt(within.Hits).IsEqual(1);
        AssertInt(beyond.Hits).IsEqual(0);
    }

    [TestCase]
    public async Task Drop_OntoTheFloor_KnocksOnlyWhenItHitsItHard()
    {
        using var runner = ISceneRunner.Load<TestArena>(TestArena.ScenePath, autoFree: true);
        var arena = runner.Scene();

        // From 20 pixels up, it hits the floor at about 160 pixels a second and bounces, then at about 60 and stops:
        // both hard enough to knock. At rest, it falls onto the floor again each step, far too softly.
        var grenade = Throw(arena, new Vector2(200, arena.FloorY - GrenadeRadius - 20), Vector2.Zero);
        var knocks = SoundLog.Add(arena, grenade.GetNode("%BounceSound"), () => grenade.Velocity.Y switch
        {
            > 0 => "falling",
            < 0 => "rising",
            _ => "at rest",
        });
        await PhysicsFrames.Wait(FuseFrames - 5);

        AssertArray(knocks.Plays).ContainsExactly("falling -> rising", "falling -> at rest");
    }

    [TestCase]
    public async Task Explode_OnOpenGround_BoomsAndFreesItselfOnceTheBoomHasDiedAway()
    {
        using var runner = ISceneRunner.Load<TestArena>(TestArena.ScenePath, autoFree: true);
        var arena = runner.Scene();
        var grenade = Throw(arena, new Vector2(200, arena.FloorY - GrenadeRadius), Vector2.Zero);
        var explosion = grenade.GetNode<AnimatedSprite2D>("%Explosion/Blast");
        var boom = grenade.GetNode<AudioStreamPlayer2D>("%Explosion/BlastSound");
        var booms = SoundLog.Add(arena, boom, () => grenade.HasExploded ? "exploded" : "lit");
        var boomFrames = (int)Math.Ceiling(boom.Stream.GetLength() * Engine.PhysicsTicksPerSecond);

        var exploded = await PhysicsFrames.WaitUntil(() => grenade.HasExploded, FuseFrames + 5);
        // The explosion shows for less time than the boom lasts.
        var shown = await PhysicsFrames.WaitUntil(
            () => !GodotObject.IsInstanceValid(grenade) || !explosion.IsPlaying(), boomFrames);
        var keptForTheBoom = GodotObject.IsInstanceValid(grenade) && !grenade.IsQueuedForDeletion() && boom.Playing;
        var freed = await PhysicsFrames.WaitUntil(() => !GodotObject.IsInstanceValid(grenade), boomFrames);

        AssertBool(exploded).IsTrue();
        AssertArray(booms.Plays).ContainsExactly("lit -> exploded");
        AssertBool(shown).IsTrue();
        AssertBool(keptForTheBoom).IsTrue();
        AssertBool(freed).IsTrue();
    }

    /// <summary>Throws a grenade from <paramref name="origin"/> at <paramref name="velocity"/>.</summary>
    private static Grenade Throw(TestArena arena, Vector2 origin, Vector2 velocity)
    {
        var grenade = arena.Spawn(GD.Load<PackedScene>(Grenade.ScenePath).Instantiate<Grenade>(), origin);
        grenade.Throw(origin, velocity, new GameEvents());
        return grenade;
    }
}
