using System.Linq;
using System.Threading.Tasks;
using BlockOps.Core.Movement;
using BlockOps.Core.Weapons;
using GdUnit4;
using Godot;
using static GdUnit4.Assertions;

namespace BlockOps.Game.Tests;

[TestSuite]
[RequireGodotRuntime]
public class PlayerTests
{
    private const float StartX = 192;
    private const float PlayerHalfWidth = 6;
    private const float DummyHalfWidth = 8;

    [TestCase]
    public async Task HoldRight_ArrowKey_RunsRight()
    {
        using var runner = ISceneRunner.Load<TestArena>(TestArena.ScenePath, autoFree: true);
        var player = await SpawnPlayer(runner.Scene(), StartX);

        runner.SimulateKeyPress(Key.Right);
        await PhysicsFrames.Wait(30);

        // Frames can run late under load, so the test checks the direction only; Core tests check the speed.
        AssertFloat(player.Position.X).IsGreater(StartX);
    }

    [TestCase]
    public async Task HoldRight_LeftStick_RunsRight()
    {
        using var runner = ISceneRunner.Load<TestArena>(TestArena.ScenePath, autoFree: true);
        var player = await SpawnPlayer(runner.Scene(), StartX);

        try
        {
            TiltLeftStick(1);
            await PhysicsFrames.Wait(30);
        }
        finally
        {
            TiltLeftStick(0);
        }

        AssertFloat(player.Position.X).IsGreater(StartX);
    }

    [TestCase]
    public async Task PressJump_OnTheFloor_LeavesTheFloorThenLands()
    {
        using var runner = ISceneRunner.Load<TestArena>(TestArena.ScenePath, autoFree: true);
        var arena = runner.Scene();
        var player = await SpawnPlayer(arena, StartX);

        runner.SimulateActionPress(InputActions.Jump);
        await PhysicsFrames.Wait(10);
        var heightAfterTakeOff = arena.FloorY - player.Position.Y;
        runner.SimulateActionRelease(InputActions.Jump);
        await PhysicsFrames.Wait(60);

        AssertFloat(heightAfterTakeOff).IsGreater(MovementTuning.MinJumpHeight);
        AssertBool(player.IsOnFloor()).IsTrue();
        AssertFloat(player.Position.Y).IsEqualApprox(arena.FloorY, 0.5);
    }

    [TestCase]
    public async Task HoldLeft_AtTheLeftScreenEdge_StopsAtTheEdge()
    {
        using var runner = ISceneRunner.Load<TestArena>(TestArena.ScenePath, autoFree: true);
        var player = await SpawnPlayer(runner.Scene(), 24);
        var halfWidth = player.GetNode<CollisionShape2D>("%StandingShape").Shape.GetRect().Size.X / 2;

        runner.SimulateKeyPress(Key.Left);
        await PhysicsFrames.Wait(30);

        // The screen of the test viewport starts at x = 0.
        AssertFloat(player.Position.X).IsEqualApprox(halfWidth, 0.01);
    }

    [TestCase]
    public async Task DownAndJump_OnAOneWayPlatform_DropsOntoThePlatformBelow()
    {
        using var runner = ISceneRunner.Load<TestArena>(TestArena.ScenePath, autoFree: true);
        var arena = runner.Scene();
        var upperTop = arena.FloorY - 96;
        var lowerTop = arena.FloorY - 48;
        arena.AddPlatform(new Rect2(StartX - 48, upperTop, 96, 8));
        arena.AddPlatform(new Rect2(StartX - 48, lowerTop, 96, 8));
        var player = await SpawnPlayer(arena, new Vector2(StartX, upperTop));
        AssertBool(player.IsOnFloor()).IsTrue();

        runner.SimulateActionPress(InputActions.MoveDown);
        runner.SimulateActionPress(InputActions.Jump);
        await PhysicsFrames.Wait(45);

        // Landing on the lower platform, not the floor, also shows that platforms collide again after the drop.
        AssertBool(player.IsOnFloor()).IsTrue();
        AssertFloat(player.Position.Y).IsEqualApprox(lowerTop, 0.5);
    }

    [TestCase]
    public async Task ReleaseDown_UnderALowCeiling_StaysCrouched()
    {
        using var runner = ISceneRunner.Load<TestArena>(TestArena.ScenePath, autoFree: true);
        var arena = runner.Scene();
        // 20 pixels of room under the ceiling: enough to crawl, too little to stand.
        arena.AddBlock(new Rect2(StartX + 18, arena.FloorY - 36, 80, 16));
        var player = await SpawnPlayer(arena, StartX);

        runner.SimulateActionPress(InputActions.MoveDown);
        runner.SimulateActionPress(InputActions.MoveRight);
        await PhysicsFrames.Wait(60);
        runner.SimulateActionRelease(InputActions.MoveDown);
        runner.SimulateActionRelease(InputActions.MoveRight);
        await PhysicsFrames.Wait(5);

        AssertFloat(player.Position.X).IsGreater(StartX + 30);
        AssertBool(player.Movement.IsCrouching).IsTrue();
    }

    [TestCase]
    public async Task HoldShoot_FacingATarget_HitsItOnce()
    {
        using var runner = ISceneRunner.Load<TestArena>(TestArena.ScenePath, autoFree: true);
        var arena = runner.Scene();
        var dummy = arena.AddTargetDummy(new Vector2(StartX + 96, arena.FloorY));
        await SpawnPlayer(arena, StartX);

        runner.SimulateActionPress(InputActions.Shoot);
        await PhysicsFrames.Wait(30);

        AssertInt(dummy.Hits).IsEqual(1);
    }

    [TestCase]
    public async Task PressShoot_NextToATarget_SlashesItWithoutFiring()
    {
        using var runner = ISceneRunner.Load<TestArena>(TestArena.ScenePath, autoFree: true);
        var arena = runner.Scene();
        var dummy = AddTargetDummyAhead(arena, gap: 4);
        await SpawnPlayer(arena, StartX);

        runner.SimulateActionPress(InputActions.Shoot);
        await PhysicsFrames.Wait(30);

        // The gun pokes into the target, so a shot would hit it too: a second hit if the player fired as well.
        AssertInt(dummy.Hits).IsEqual(1);
        AssertObject(dummy.LastAttack).IsEqual(Attack.Knife);
    }

    [TestCase]
    public async Task PressShoot_TargetJustBeyondTheKnife_ShootsIt()
    {
        using var runner = ISceneRunner.Load<TestArena>(TestArena.ScenePath, autoFree: true);
        var arena = runner.Scene();
        var dummy = AddTargetDummyAhead(arena, gap: WeaponTuning.KnifeReach + 2);
        await SpawnPlayer(arena, StartX);

        runner.SimulateActionPress(InputActions.Shoot);
        await PhysicsFrames.Wait(30);

        AssertInt(dummy.Hits).IsEqual(1);
        AssertObject(dummy.LastAttack).IsEqual(Attack.Shot);
    }

    [TestCase]
    public async Task PressShoot_WithTheShotgun_HitsEveryoneInReachEvenBehindCover()
    {
        using var runner = ISceneRunner.Load<TestArena>(TestArena.ScenePath, autoFree: true);
        var arena = runner.Scene();
        var near = arena.AddTargetDummy(new Vector2(StartX + 40, arena.FloorY));
        arena.AddBlock(new Rect2(StartX + 50, arena.FloorY - 32, 10, 32));
        var behindCover = arena.AddTargetDummy(new Vector2(StartX + 74, arena.FloorY));
        var pastIt = arena.AddTargetDummy(new Vector2(StartX + 120, arena.FloorY));
        var player = await SpawnPlayer(arena, StartX);
        player.Weapon.PickUp(WeaponKind.Shotgun);

        runner.SimulateActionPress(InputActions.Shoot);
        await PhysicsFrames.Wait(5);

        AssertInt(near.Hits).IsEqual(1);
        AssertInt(behindCover.Hits).IsEqual(1);
        AssertInt(pastIt.Hits).IsEqual(0);
        AssertInt(player.Weapon.Rounds ?? 0).IsEqual(WeaponTuning.Shotgun.CrateRounds - 1);
    }

    [TestCase]
    public async Task HoldShoot_Flamethrower_BurnsTheGroupUntilReleaseButStopsAtAWall()
    {
        using var runner = ISceneRunner.Load<TestArena>(TestArena.ScenePath, autoFree: true);
        var arena = runner.Scene();
        var near = arena.AddTargetDummy(new Vector2(StartX + 32, arena.FloorY));
        var far = arena.AddTargetDummy(new Vector2(StartX + 54, arena.FloorY));
        arena.AddBlock(new Rect2(StartX + 64, arena.FloorY - 32, 4, 32));
        var covered = arena.AddTargetDummy(new Vector2(StartX + 78, arena.FloorY));
        var player = await SpawnPlayer(arena, StartX);
        player.Weapon.PickUp(WeaponKind.Flamethrower);

        runner.SimulateActionPress(InputActions.Shoot);
        var burning = await PhysicsFrames.WaitUntil(() => near.Hits >= 3, 30);
        runner.SimulateActionRelease(InputActions.Shoot);
        await PhysicsFrames.Wait(2);
        var ticks = near.Hits;
        await PhysicsFrames.Wait(12);

        AssertBool(burning).IsTrue();
        AssertObject(near.LastAttack).IsEqual(Attack.Flame);
        AssertInt(near.Hits).IsEqual(ticks);
        AssertInt(far.Hits).IsEqual(ticks);
        AssertInt(covered.Hits).IsEqual(0);
        AssertInt(player.Weapon.Rounds ?? 0).IsEqual(50 - ticks);
        AssertBool(player.GetNode<FlameJet>("%Flame").Visible).IsFalse();
    }

    [TestCase]
    public async Task PressShoot_Standing_FiresForwardFromTheGun()
    {
        using var runner = ISceneRunner.Load<TestArena>(TestArena.ScenePath, autoFree: true);
        var player = await SpawnPlayer(runner.Scene(), StartX);

        var shot = await Shoot(runner, player, "%AimForward/Muzzle");

        AssertShot(shot, Vector2.Right);
    }

    [TestCase]
    public async Task PressShoot_HoldingUp_FiresUpFromTheRaisedGun()
    {
        using var runner = ISceneRunner.Load<TestArena>(TestArena.ScenePath, autoFree: true);
        var player = await SpawnPlayer(runner.Scene(), StartX);

        runner.SimulateActionPress(InputActions.MoveUp);
        var shot = await Shoot(runner, player, "%AimUp/Muzzle");

        AssertShot(shot, Vector2.Up);
    }

    [TestCase]
    public async Task PressShoot_TurningLeftWhileCrouched_FiresLeftFromTheLowGun()
    {
        using var runner = ISceneRunner.Load<TestArena>(TestArena.ScenePath, autoFree: true);
        var player = await SpawnPlayer(runner.Scene(), StartX);
        runner.SimulateActionPress(InputActions.MoveDown);
        await PhysicsFrames.Wait(2);

        // Pressed together between two steps, left and shoot count from the same step: the player must turn first.
        await PhysicsFrames.WaitUntilBetweenSteps();
        runner.SimulateActionPress(InputActions.MoveLeft);
        var shot = await Shoot(runner, player, "%AimCrouching/Muzzle");

        AssertShot(shot, Vector2.Left);
    }

    [TestCase]
    public async Task PressShoot_HoldingDownInTheAir_FiresDownFromTheLoweredGun()
    {
        using var runner = ISceneRunner.Load<TestArena>(TestArena.ScenePath, autoFree: true);
        var player = await SpawnPlayer(runner.Scene(), StartX);
        runner.SimulateActionPress(InputActions.Jump);
        await PhysicsFrames.Wait(15);

        runner.SimulateActionPress(InputActions.MoveDown);
        var shot = await Shoot(runner, player, "%AimDown/Muzzle");

        AssertShot(shot, Vector2.Down);
    }

    [TestCase]
    public async Task PressGrenade_Standing_ThrowsOneForwardFromTheHand()
    {
        using var runner = ISceneRunner.Load<TestArena>(TestArena.ScenePath, autoFree: true);
        var player = await SpawnPlayer(runner.Scene(), StartX);

        var thrown = await ThrowGrenade(runner, player, "%Hand");

        AssertThrow(thrown, Facing.Right);
        AssertInt(player.Grenades.Count).IsEqual(WeaponTuning.GrenadesAtStart - 1);
    }

    [TestCase]
    public async Task PressGrenade_TurningLeftWhileCrouched_ThrowsLeftFromTheLowHand()
    {
        using var runner = ISceneRunner.Load<TestArena>(TestArena.ScenePath, autoFree: true);
        var player = await SpawnPlayer(runner.Scene(), StartX);
        runner.SimulateActionPress(InputActions.MoveDown);
        await PhysicsFrames.Wait(2);

        await PhysicsFrames.WaitUntilBetweenSteps();
        runner.SimulateActionPress(InputActions.MoveLeft);
        var thrown = await ThrowGrenade(runner, player, "%CrouchingHand");

        AssertThrow(thrown, Facing.Left);
    }

    [TestCase]
    [GodotExceptionMonitor]
    public async Task PressGrenade_WithNoneLeft_ThrowsNothing()
    {
        using var runner = ISceneRunner.Load<TestArena>(TestArena.ScenePath, autoFree: true);
        var player = await SpawnPlayer(runner.Scene(), StartX);
        while (player.Grenades.Count > 0)
        {
            player.Grenades.Take();
        }

        runner.SimulateActionPress(InputActions.Grenade);
        await PhysicsFrames.Wait(10);

        AssertInt(player.GetNode("%ThrownGrenades").GetChildCount()).IsEqual(0);
    }

    [TestCase]
    public async Task PressShoot_Standing_CracksAsItFires()
    {
        using var runner = ISceneRunner.Load<TestArena>(TestArena.ScenePath, autoFree: true);
        var arena = runner.Scene();
        var player = await SpawnPlayer(arena, StartX);
        var bullets = player.GetNode<BulletPool>("%Bullets");
        var cracks = SoundLog.Add(arena, player.GetNode("%ShotSound"), () => bullets.Flying > 0 ? "fired" : "unfired");
        var swishes = SoundLog.Add(arena, player.GetNode("%SlashSound"));

        runner.SimulateActionPress(InputActions.Shoot);
        await PhysicsFrames.Wait(10);

        AssertArray(cracks.Plays).ContainsExactly("unfired -> fired");
        AssertArray(swishes.Plays).IsEmpty();
    }

    [TestCase]
    public async Task PressShoot_NextToATarget_SwishesWithoutACrack()
    {
        using var runner = ISceneRunner.Load<TestArena>(TestArena.ScenePath, autoFree: true);
        var arena = runner.Scene();
        var dummy = AddTargetDummyAhead(arena, gap: 4);
        var player = await SpawnPlayer(arena, StartX);
        var swishes = SoundLog.Add(arena, player.GetNode("%SlashSound"), () => dummy.Hits > 0 ? "slashed" : "whole");
        var cracks = SoundLog.Add(arena, player.GetNode("%ShotSound"));

        runner.SimulateActionPress(InputActions.Shoot);
        await PhysicsFrames.Wait(10);

        AssertArray(swishes.Plays).ContainsExactly("whole -> slashed");
        AssertArray(cracks.Plays).IsEmpty();
    }

    [TestCase]
    public async Task PressGrenade_Standing_ThrowsItWithAWhoosh()
    {
        using var runner = ISceneRunner.Load<TestArena>(TestArena.ScenePath, autoFree: true);
        var arena = runner.Scene();
        var player = await SpawnPlayer(arena, StartX);
        var thrown = player.GetNode("%ThrownGrenades");
        var whooshes = SoundLog.Add(
            arena, player.GetNode("%ThrowSound"), () => thrown.GetChildCount() > 0 ? "thrown" : "in hand");

        runner.SimulateActionPress(InputActions.Grenade);
        await PhysicsFrames.Wait(10);

        AssertArray(whooshes.Plays).ContainsExactly("in hand -> thrown");
    }

    [TestCase]
    public async Task PressJump_OnTheFloor_BlipsAsHeLeavesItAndThudsAsHeLands()
    {
        using var runner = ISceneRunner.Load<TestArena>(TestArena.ScenePath, autoFree: true);
        var arena = runner.Scene();
        // Logged from his first step: coming to stand where he starts is no landing.
        var player = arena.AddPlayer(new Vector2(StartX, arena.FloorY));
        var footing = () => player.IsOnFloor() ? "on the floor" : "in the air";
        var blips = SoundLog.Add(arena, player.GetNode("%JumpSound"), footing);
        var thuds = SoundLog.Add(arena, player.GetNode("%LandSound"), footing);
        await PhysicsFrames.Wait(2);

        runner.SimulateActionPress(InputActions.Jump);
        await PhysicsFrames.Wait(10);
        runner.SimulateActionRelease(InputActions.Jump);
        await PhysicsFrames.Wait(60);

        AssertArray(blips.Plays).ContainsExactly("on the floor -> in the air");
        AssertArray(thuds.Plays).ContainsExactly("in the air -> on the floor");
    }

    [TestCase]
    public async Task PressJump_RunningOnTheFloor_RaisesDustWhereHeLeavesItAndWhereHeLands()
    {
        using var runner = ISceneRunner.Load<TestArena>(TestArena.ScenePath, autoFree: true);
        var arena = runner.Scene();
        var player = await SpawnPlayer(arena, StartX);
        var jumpDust = player.GetNode<Node2D>("%JumpDust");
        var landDust = player.GetNode<Node2D>("%LandDust");

        await PhysicsFrames.WaitUntilBetweenSteps();
        runner.SimulateActionPress(InputActions.MoveRight);
        runner.SimulateActionPress(InputActions.Jump);
        await PhysicsFrames.Wait(6);
        var raisedAsHeLeft = jumpDust.Visible;
        var landed = await PhysicsFrames.WaitUntil(() => landDust.Visible, 90);
        var feet = player.GlobalPosition;

        // The dust stays where it is raised, while he runs on.
        var tolerance = new Vector2(0.5f, 0.5f);
        AssertBool(raisedAsHeLeft).IsTrue();
        AssertVector(jumpDust.GlobalPosition).IsEqualApprox(new Vector2(StartX, arena.FloorY), tolerance);
        AssertBool(landed).IsTrue();
        AssertVector(landDust.GlobalPosition).IsEqualApprox(feet, tolerance);
    }

    private static Task<Player> SpawnPlayer(TestArena arena, float x) => SpawnPlayer(arena, new Vector2(x, arena.FloorY));

    /// <summary>
    /// Stands a target dummy on the floor, its hurtbox <paramref name="gap"/> pixels ahead of a player at
    /// <see cref="StartX"/>, facing right.
    /// </summary>
    private static TargetDummy AddTargetDummyAhead(TestArena arena, float gap) =>
        arena.AddTargetDummy(new Vector2(StartX + PlayerHalfWidth + gap + DummyHalfWidth, arena.FloorY));

    private static async Task<Player> SpawnPlayer(TestArena arena, Vector2 feet)
    {
        var player = arena.AddPlayer(feet);
        await PhysicsFrames.Wait(2);
        return player;
    }

    /// <summary>
    /// Presses shoot, and returns the bullet it fires, a step after the shot, with where the muzzle at
    /// <paramref name="muzzlePath"/> was at the end of the step of the shot.
    /// </summary>
    private static async Task<(Bullet Bullet, Vector2 Muzzle)> Shoot(ISceneRunner runner, Player player, string muzzlePath)
    {
        // Pressed during a step or between two, shoot counts as just pressed in the next step: the step of the shot.
        runner.SimulateActionPress(InputActions.Shoot);
        await PhysicsFrames.Wait(2);
        var muzzle = player.GetNode<Marker2D>(muzzlePath).GlobalPosition;
        await PhysicsFrames.Wait(1);
        var bullet = player.GetNode("%Bullets").GetChildren().OfType<Bullet>().Single(bullet => bullet.IsFlying);
        return (bullet, muzzle);
    }

    private static void AssertShot((Bullet Bullet, Vector2 Muzzle) shot, Vector2 direction)
    {
        var tolerance = new Vector2(0.01f, 0.01f);
        AssertVector(shot.Bullet.Origin).IsEqualApprox(shot.Muzzle, tolerance);
        AssertVector((shot.Bullet.GlobalPosition - shot.Bullet.Origin).Normalized()).IsEqualApprox(direction, tolerance);
    }

    /// <summary>
    /// Presses grenade, and returns the grenade it throws, a step after the throw, with where the hand at
    /// <paramref name="handPath"/> was at the end of the step of the throw.
    /// </summary>
    private static async Task<(Grenade Grenade, Vector2 Hand)> ThrowGrenade(
        ISceneRunner runner, Player player, string handPath)
    {
        runner.SimulateActionPress(InputActions.Grenade);
        await PhysicsFrames.Wait(2);
        var hand = player.GetNode<Marker2D>(handPath).GlobalPosition;
        await PhysicsFrames.Wait(1);
        var grenade = player.GetNode("%ThrownGrenades").GetChildren().OfType<Grenade>().Single();
        return (grenade, hand);
    }

    private static void AssertThrow((Grenade Grenade, Vector2 Hand) thrown, Facing facing)
    {
        AssertVector(thrown.Grenade.Origin).IsEqualApprox(thrown.Hand, new Vector2(0.01f, 0.01f));
        AssertFloat(thrown.Grenade.Velocity.X).IsEqualApprox(GrenadeFlight.ThrowVelocity(facing).X, 0.01);
    }

    /// <summary>Tilts the left stick of a gamepad horizontally, as the scene runner simulates keys and mouse only.</summary>
    private static void TiltLeftStick(float x)
    {
        Input.ParseInputEvent(new InputEventJoypadMotion { Axis = JoyAxis.LeftX, AxisValue = x });
        Input.FlushBufferedEvents();
    }
}
