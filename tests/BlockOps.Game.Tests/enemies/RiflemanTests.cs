using System;
using System.Collections.Generic;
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
public class RiflemanTests
{
    private const float PlayerX = 192;
    private const float PlayerHalfWidth = 6;
    private const float BodyHalfWidth = 6;

    /// <summary>Where a Rifleman stands guard: the player at <see cref="PlayerX"/> is in its sight.</summary>
    private const float GuardX = 288;

    /// <summary>Just past the right edge of the screen, which shows x 0 to 384 without a camera.</summary>
    private const float OffScreenX = 400;

    private const float PostX = 200;

    /// <summary>Height above the floor of the pistol shots at a Rifleman: at its chest.</summary>
    private const float ShotHeight = 16;

    /// <summary>How long a Rifleman shows the alert, in physics frames.</summary>
    private static int AlertFrames => Frames(FootSoldierTuning.AlertTime);

    /// <summary>How long a Rifleman aims before it shoots, in physics frames.</summary>
    private static int AimFrames => Frames(FootSoldierTuning.Rifleman.AimTime);

    private static int CorpseFrames => Frames(FootSoldier.CorpseTime);

    [TestCase]
    public async Task PistolShot_KillsItAndScoresItsPointsOnce()
    {
        using var runner = ISceneRunner.Load<TestArena>(TestArena.ScenePath, autoFree: true);
        var arena = runner.Scene();
        var rifleman = arena.AddRifleman(new Vector2(GuardX, arena.FloorY));
        var behind = arena.AddTargetDummy(new Vector2(GuardX + 40, arena.FloorY));
        var defeats = 0;
        rifleman.Defeated += () => defeats++;

        await FirePistolAt(arena, GuardX);
        var killed = rifleman.IsDead;
        var hitsBehind = behind.Hits;
        await FirePistolAt(arena, GuardX);

        // The first shot stops in the Rifleman, and the next passes through its corpse.
        AssertBool(killed).IsTrue();
        AssertInt(hitsBehind).IsEqual(0);
        AssertInt(behind.Hits).IsEqual(1);
        AssertInt(defeats).IsEqual(1);
        AssertInt(arena.Score.Total).IsEqual(FootSoldierTuning.Rifleman.Points);
    }

    [TestCase]
    public async Task Killed_LiesDeadForTheCorpseTimeThenVanishesInABurstOfBricks()
    {
        using var runner = ISceneRunner.Load<TestArena>(TestArena.ScenePath, autoFree: true);
        var arena = runner.Scene();
        var rifleman = arena.AddRifleman(new Vector2(GuardX, arena.FloorY));
        await PhysicsFrames.Wait(2);

        Kill(rifleman);
        var lookShown = rifleman.GetNode<Node2D>("%Look").Visible;
        var deadLookShown = rifleman.GetNode<Node2D>("%DeadLook").Visible;
        var present = await Record(arena, () => GodotObject.IsInstanceValid(rifleman), CorpseFrames + 5);
        var bricks = arena.GetChildren().OfType<CpuParticles2D>().ToList();
        var bursting = bricks.Count == 1 && bricks[0].Emitting;
        // Then the bricks fall and fade out, and leave nothing behind.
        var cleared = await PhysicsFrames.WaitUntil(() => !bricks.Any(GodotObject.IsInstanceValid), Frames(3));

        AssertBool(lookShown).IsFalse();
        AssertBool(deadLookShown).IsTrue();
        AssertInt(present.Count(isPresent => isPresent)).IsBetween(CorpseFrames - 1, CorpseFrames + 1);
        AssertBool(present[^1]).IsFalse();
        AssertBool(bursting).IsTrue();
        AssertBool(cleared).IsTrue();
    }

    [TestCase]
    public async Task Killed_CriesAsItFallsThenClattersAsItBreaksUp()
    {
        using var runner = ISceneRunner.Load<TestArena>(TestArena.ScenePath, autoFree: true);
        var arena = runner.Scene();
        var rifleman = arena.AddRifleman(new Vector2(GuardX, arena.FloorY));
        var bricks = rifleman.GetNode<CpuParticles2D>("%Bricks");
        var cries = SoundLog.Add(arena, rifleman.GetNode("%DeathSound"), () => rifleman.IsDead ? "dead" : "alive");
        var clatters = SoundLog.Add(
            arena, bricks.GetNode("%ClatterSound"), () => bricks.Emitting ? "bursting" : "still");
        await PhysicsFrames.Wait(2);

        Kill(rifleman);
        var vanished = await PhysicsFrames.WaitUntil(() => !GodotObject.IsInstanceValid(rifleman), CorpseFrames + 5);

        AssertBool(vanished).IsTrue();
        AssertArray(cries.Plays).ContainsExactly("alive -> dead");
        AssertArray(clatters.Plays).ContainsExactly("still -> bursting");
    }

    [TestCase]
    public async Task Killed_WithItsShotInFlight_VanishesOnceTheSparksOfTheShotDieOut()
    {
        using var runner = ISceneRunner.Load<TestArena>(TestArena.ScenePath, autoFree: true);
        var arena = runner.Scene();
        // At the edge of its sight, the player stands further than the shot flies during the corpse time.
        var player = arena.AddPlayer(new Vector2(GuardX - FootSoldierTuning.SightRange + 4, arena.FloorY));
        var rifleman = arena.AddRifleman(new Vector2(GuardX, arena.FloorY));
        var shot = Shots(rifleman)[0];
        AssertBool(await PhysicsFrames.WaitUntil(() => shot.IsFlying, AlertFrames + AimFrames + 5)).IsTrue();

        Kill(rifleman);
        var landed = await PhysicsFrames.WaitUntil(() => player.Life.IsDead, 2 * CorpseFrames);
        await PhysicsFrames.Wait(3);
        var sparkling = GodotObject.IsInstanceValid(shot) && shot.Shows;
        var vanished = await PhysicsFrames.WaitUntil(() => !GodotObject.IsInstanceValid(rifleman), 30);

        AssertBool(landed).IsTrue();
        AssertBool(sparkling).IsTrue();
        AssertBool(vanished).IsTrue();
    }

    [TestCase]
    public async Task PlayerInSight_ShowsTheAlertThenAimsAndShootsHim()
    {
        using var runner = ISceneRunner.Load<TestArena>(TestArena.ScenePath, autoFree: true);
        var arena = runner.Scene();
        var player = arena.AddPlayer(new Vector2(PlayerX, arena.FloorY));
        var rifleman = arena.AddRifleman(new Vector2(GuardX, arena.FloorY));
        var alertMark = rifleman.GetNode<Node2D>("%AlertMark");
        var body = rifleman.GetNode<AnimatedSprite2D>("%Body");
        var shot = Shots(rifleman)[0];

        var moments = await Record(
            arena,
            () => new Moment(rifleman.Phase, alertMark.Visible, body.Animation, shot.IsFlying),
            AlertFrames + AimFrames + 5);
        var killed = await PhysicsFrames.WaitUntil(() => player.Life.IsDead, Frames(1));

        // It spots him at once: by its first physics step.
        var watched = moments.SkipWhile(moment => moment.Phase == FootSoldierPhase.Patrol).ToList();
        AssertInt(moments.Count - watched.Count).IsLessEqual(1);
        AssertArray(Runs(watched.Select(moment => moment.Phase)))
            .ContainsExactly(FootSoldierPhase.Alert, FootSoldierPhase.Aim, FootSoldierPhase.Cooldown);
        AssertInt(watched.Count(moment => moment.Phase == FootSoldierPhase.Alert))
            .IsBetween(AlertFrames - 1, AlertFrames + 1);
        AssertInt(watched.Count(moment => moment.Phase == FootSoldierPhase.Aim)).IsBetween(AimFrames - 1, AimFrames + 1);
        // The "!" shows while it is alert, and the shot flies once it has aimed. Its body flinches, aims, then fires,
        // each from the step its phase starts.
        AssertArray(watched.Select(moment => moment.AlertShown).ToArray())
            .ContainsExactly(watched.Select(moment => moment.Phase == FootSoldierPhase.Alert).ToArray());
        AssertArray(Runs(watched.Select(moment => $"{moment.Phase}: {moment.Look}")))
            .ContainsExactly("Alert: alert", "Aim: aim", "Cooldown: fire");
        AssertArray(watched.Select(moment => moment.ShotFlying).ToArray())
            .ContainsExactly(watched.Select(moment => moment.Phase == FootSoldierPhase.Cooldown).ToArray());
        AssertBool(killed).IsTrue();
    }

    [TestCase]
    public async Task PlayerInSight_BlipsAsItSpotsHimAndCracksAsItFires()
    {
        using var runner = ISceneRunner.Load<TestArena>(TestArena.ScenePath, autoFree: true);
        var arena = runner.Scene();
        arena.AddPlayer(new Vector2(PlayerX, arena.FloorY));
        var rifleman = arena.AddRifleman(new Vector2(GuardX, arena.FloorY));
        var shot = Shots(rifleman)[0];
        var blips = SoundLog.Add(arena, rifleman.GetNode("%AlertSound"), () => rifleman.Phase);
        var cracks = SoundLog.Add(arena, rifleman.GetNode("%ShotSound"), () => shot.IsFlying ? "fired" : "unfired");

        await PhysicsFrames.Wait(AlertFrames + AimFrames + 10);

        AssertArray(blips.Plays).ContainsExactly("Patrol -> Alert");
        AssertArray(cracks.Plays).ContainsExactly("unfired -> fired");
    }

    [TestCase]
    public async Task PlayerCrouching_ItsShotPassesOverHim()
    {
        using var runner = ISceneRunner.Load<TestArena>(TestArena.ScenePath, autoFree: true);
        var arena = runner.Scene();
        var player = arena.AddPlayer(new Vector2(PlayerX, arena.FloorY));
        await PhysicsFrames.Wait(2);
        runner.SimulateActionPress(InputActions.MoveDown);
        AssertBool(await PhysicsFrames.WaitUntil(() => player.Movement.IsCrouching, 10)).IsTrue();
        var rifleman = arena.AddRifleman(new Vector2(GuardX, arena.FloorY));
        var shot = Shots(rifleman)[0];

        AssertBool(await PhysicsFrames.WaitUntil(() => shot.IsFlying, AlertFrames + AimFrames + 5)).IsTrue();
        // At 2 pixels a frame, it leaves the screen after crossing most of it.
        var stopped = await PhysicsFrames.WaitUntil(() => !shot.IsFlying, Frames(3));

        AssertBool(stopped).IsTrue();
        AssertBool(player.Life.IsDead).IsFalse();
        AssertFloat(shot.GlobalPosition.X).IsLess(PlayerX - PlayerHalfWidth);
    }

    [TestCase]
    public async Task OffTheScreen_WaitsUntilTheScreenShowsIt()
    {
        using var runner = ISceneRunner.Load<TestArena>(TestArena.ScenePath, autoFree: true);
        var arena = runner.Scene();
        var player = arena.AddPlayer(new Vector2(OffScreenX - 96, arena.FloorY));
        var rifleman = arena.AddRifleman(new Vector2(OffScreenX, arena.FloorY), patrolRange: 32);

        var phases = await Record(arena, () => rifleman.Phase, AlertFrames + AimFrames + 30);
        var x = rifleman.GlobalPosition.X;
        var camera = new Camera2D
        {
            AnchorMode = Camera2D.AnchorModeEnum.FixedTopLeft,
            Position = new Vector2(OffScreenX - (arena.GetViewportRect().Size.X / 2), 0),
        };
        arena.AddChild(camera);
        camera.MakeCurrent();
        camera.ForceUpdateScroll();
        var spotted = await PhysicsFrames.WaitUntil(() => rifleman.Phase == FootSoldierPhase.Alert, 10);

        AssertArray(phases.Distinct().ToArray()).ContainsExactly(FootSoldierPhase.Patrol);
        AssertFloat(x).IsEqualApprox(OffScreenX, 0.01);
        AssertBool(player.Life.IsDead).IsFalse();
        AssertBool(spotted).IsTrue();
    }

    [TestCase]
    public async Task Patrol_WalksToAndFroAroundItsPost()
    {
        const float range = 16;
        using var runner = ISceneRunner.Load<TestArena>(TestArena.ScenePath, autoFree: true);
        var arena = runner.Scene();
        var rifleman = arena.AddRifleman(new Vector2(PostX, arena.FloorY), patrolRange: range);

        // Long enough to walk to one end of the patrol, then to the other.
        var walkFrames = Frames(3 * range / FootSoldierTuning.PatrolSpeed);
        var xs = await Record(arena, () => rifleman.GlobalPosition.X, walkFrames + 30);

        AssertFloat(xs.Min()).IsBetween(PostX - range - 1, PostX - range + 0.5);
        AssertFloat(xs.Max()).IsBetween(PostX + range - 0.5, PostX + range + 1);
    }

    [TestCase]
    public async Task Patrol_IntoAWall_TurnsBack()
    {
        const float wallRight = PostX - 20;
        using var runner = ISceneRunner.Load<TestArena>(TestArena.ScenePath, autoFree: true);
        var arena = runner.Scene();
        arena.AddBlock(new Rect2(wallRight - 32, arena.FloorY - 32, 32, 32));
        var rifleman = arena.AddRifleman(new Vector2(PostX, arena.FloorY), patrolRange: 64);

        var xs = await Record(arena, () => rifleman.GlobalPosition.X, Frames(2));

        // It walks left until its side meets the wall, short of the end of its patrol, then walks back.
        AssertFloat(xs.Min()).IsBetween(wallRight + BodyHalfWidth - 0.5, wallRight + BodyHalfWidth + 1);
        AssertFloat(xs[^1]).IsGreater(PostX);
    }

    [TestCase]
    public async Task Assault_CrateInTheWay_HopsOverIt()
    {
        const float crateLeft = 240;
        using var runner = ISceneRunner.Load<TestArena>(TestArena.ScenePath, autoFree: true);
        var arena = runner.Scene();
        arena.AddBlock(new Rect2(crateLeft, arena.FloorY - 32, 32, 32));
        arena.AddPlayer(new Vector2(40, arena.FloorY));
        var rifleman = arena.AddRifleman(new Vector2(GuardX, arena.FloorY), assaults: true);

        var landedPastIt = await PhysicsFrames.WaitUntil(
            () => rifleman.GlobalPosition.X < crateLeft && rifleman.GlobalPosition.Y > arena.FloorY - 1, Frames(4));

        AssertBool(landedPastIt).IsTrue();
    }

    [TestCase]
    public async Task Assault_PlayerBehindACrate_ComesOverItAndShootsHim()
    {
        const float crateLeft = 140;
        using var runner = ISceneRunner.Load<TestArena>(TestArena.ScenePath, autoFree: true);
        var arena = runner.Scene();
        arena.AddBlock(new Rect2(crateLeft, arena.FloorY - 32, 32, 32));
        var player = arena.AddPlayer(new Vector2(crateLeft - 20, arena.FloorY));
        arena.AddRifleman(new Vector2(GuardX, arena.FloorY), assaults: true);

        var killed = await PhysicsFrames.WaitUntil(() => player.Life.IsDead, Frames(8));

        AssertBool(killed).IsTrue();
    }

    [TestCase]
    public async Task Assault_DropAhead_StopsAtTheEdge()
    {
        const float ledgeLeft = 260;
        using var runner = ISceneRunner.Load<TestArena>(TestArena.ScenePath, autoFree: true);
        var arena = runner.Scene();
        // Too high for it to step down.
        var ledgeY = arena.FloorY - 110;
        arena.AddBlock(new Rect2(ledgeLeft, ledgeY, 100, 110));
        arena.AddPlayer(new Vector2(40, arena.FloorY));
        var rifleman = arena.AddRifleman(new Vector2(ledgeLeft + 50, ledgeY), assaults: true);

        // Twice as long as it takes to run to the edge.
        var xs = await Record(arena, () => rifleman.GlobalPosition.X, Frames(2 * 50 / FootSoldierTuning.Rifleman.AssaultSpeed));

        AssertFloat(xs.Min()).IsBetween(ledgeLeft, ledgeLeft + 12);
        AssertBool(rifleman.IsOnFloor()).IsTrue();
        AssertFloat(rifleman.GlobalPosition.Y).IsEqualApprox(ledgeY, 0.1);
    }

    private static int Frames(float seconds) => (int)Math.Round(seconds * Engine.PhysicsTicksPerSecond);

    /// <summary>The Rifleman's bullets, in the order it fires them while none is in flight.</summary>
    private static List<Bullet> Shots(Rifleman rifleman) =>
        rifleman.GetNode("%Bullets").GetChildren().OfType<Bullet>().ToList();

    /// <summary>Hits the Rifleman as any of the player's attacks would: any hit kills it.</summary>
    private static void Kill(Rifleman rifleman) =>
        rifleman.GetNode<Hurtbox>("%Hurtbox").TakeHit(new Hit(Attack.Shot, WeaponTuning.Pistol.Damage));

    /// <summary>
    /// Fires a pistol bullet at the chest of a Rifleman standing at <paramref name="x"/>, from its left, and waits for
    /// the bullet to land.
    /// </summary>
    private static async Task FirePistolAt(TestArena arena, float x)
    {
        var bullet = arena.Spawn(GD.Load<PackedScene>(Bullet.ScenePath).Instantiate<Bullet>());
        var pistol = WeaponTuning.Pistol;
        bullet.Fire(new Vector2(x - 48, arena.FloorY - ShotHeight), Vector2.Right, pistol.ShotSpeed, pistol.Damage);
        await PhysicsFrames.Wait(20);
    }

    /// <summary>
    /// Samples <paramref name="sample"/> at the start of each of the next <paramref name="count"/> physics steps,
    /// before any node processes it. Awaits may resume a few steps late, so sampling after each would skip some.
    /// </summary>
    private static async Task<List<T>> Record<T>(Node node, Func<T> sample, int count)
    {
        var samples = new List<T>();
        var tree = node.GetTree();
        void OnPhysicsFrame()
        {
            if (samples.Count < count)
            {
                samples.Add(sample());
            }
        }

        tree.PhysicsFrame += OnPhysicsFrame;
        try
        {
            await PhysicsFrames.WaitUntil(() => samples.Count == count, count + 1);
        }
        finally
        {
            tree.PhysicsFrame -= OnPhysicsFrame;
        }

        return samples;
    }

    /// <summary>The values of <paramref name="items"/> without repeats in a row: the phases, one after the other.</summary>
    private static List<T> Runs<T>(IEnumerable<T> items)
    {
        var runs = new List<T>();
        foreach (var item in items)
        {
            if (runs.Count == 0 || !EqualityComparer<T>.Default.Equals(runs[^1], item))
            {
                runs.Add(item);
            }
        }

        return runs;
    }

    /// <summary>What a Rifleman does and shows at the start of a physics step.</summary>
    private readonly record struct Moment(FootSoldierPhase Phase, bool AlertShown, string Look, bool ShotFlying);
}
