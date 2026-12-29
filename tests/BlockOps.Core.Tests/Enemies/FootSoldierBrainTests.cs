using System.Numerics;
using BlockOps.Core.Enemies;
using BlockOps.Core.Movement;
using BlockOps.Core.Weapons;

namespace BlockOps.Core.Tests.Enemies;

public class FootSoldierBrainTests
{
    private const float Frame = 1f / 60;
    private const float Post = 100f;
    private const float Range = 20f;
    private const float StandOff = 100f;

    private static readonly FootSoldierTuning Rifleman = FootSoldierTuning.Rifleman;
    private static readonly FootSoldierTuning Rusher = FootSoldierTuning.KnifeRusher;
    private static readonly int AlertFrames = Frames(FootSoldierTuning.AlertTime);
    private static readonly int AimFrames = Frames(Rifleman.AimTime);
    private static readonly int CooldownFrames = Frames(Rifleman.CooldownTime);
    private static readonly int AssaultFrames = Frames(Rifleman.AssaultTime);

    [TestCase(Facing.Right, 1)]
    [TestCase(Facing.Left, -1)]
    public void Step_OnPatrol_WalksAheadAtPatrolSpeed(Facing facing, int direction)
    {
        var brain = new FootSoldierBrain(Rifleman, Post, Range, StandOff, facing);

        var orders = brain.Step(At(Post), Frame);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(orders.VelocityX, Is.EqualTo(direction * FootSoldierTuning.PatrolSpeed));
            Assert.That(orders.Attacks, Is.False);
            Assert.That(brain.Phase, Is.EqualTo(FootSoldierPhase.Patrol));
        }
    }

    [TestCase(Facing.Right, Post + Range - 1, Facing.Right)]
    [TestCase(Facing.Right, Post + Range, Facing.Left)]
    [TestCase(Facing.Left, Post - Range + 1, Facing.Left)]
    [TestCase(Facing.Left, Post - Range, Facing.Right)]
    public void Step_OnPatrol_TurnsBackAtTheEndsOfItsPatrol(Facing facing, float x, Facing expected)
    {
        var brain = new FootSoldierBrain(Rifleman, Post, Range, StandOff, facing);

        var orders = brain.Step(At(x), Frame);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(brain.Facing, Is.EqualTo(expected));
            Assert.That(orders.VelocityX, Is.EqualTo(Sign(expected) * FootSoldierTuning.PatrolSpeed));
        }
    }

    [Test]
    public void Step_OnPatrolBlockedByAWall_TurnsBack()
    {
        var brain = new FootSoldierBrain(Rifleman, Post, Range, StandOff, Facing.Right);

        var orders = brain.Step(At(Post + 5, blocked: true), Frame);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(brain.Facing, Is.EqualTo(Facing.Left));
            Assert.That(orders.VelocityX, Is.EqualTo(-FootSoldierTuning.PatrolSpeed));
        }
    }

    [Test]
    public void Step_WithoutPatrolRange_StandsGuard()
    {
        var brain = new FootSoldierBrain(Rifleman, Post, patrolRange: 0, StandOff, Facing.Left);

        var orders = brain.Step(At(Post), Frame);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(orders, Is.EqualTo(default(FootSoldierOrders)));
            Assert.That(brain.Facing, Is.EqualTo(Facing.Left));
            Assert.That(brain.Phase, Is.EqualTo(FootSoldierPhase.Patrol));
        }
    }

    [TestCase(FootSoldierTuning.SightRange, Facing.Left, Facing.Right)]
    [TestCase(-FootSoldierTuning.SightRange, Facing.Right, Facing.Left)]
    public void Step_PlayerAtTheEdgeOfSight_StopsAndTurnsToHim(float playerOffset, Facing facing, Facing expected)
    {
        var brain = new FootSoldierBrain(Rifleman, Post, Range, StandOff, facing);

        var orders = brain.Step(At(Post, playerX: Post + playerOffset), Frame);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(brain.Phase, Is.EqualTo(FootSoldierPhase.Alert));
            Assert.That(brain.Facing, Is.EqualTo(expected));
            Assert.That(orders, Is.EqualTo(new FootSoldierOrders { Spots = true }));
        }
    }

    [Test]
    public void Step_PlayerStaysInSight_SpotsHimOnlyOnce()
    {
        var brain = new FootSoldierBrain(Rifleman, Post, Range, StandOff, Facing.Right);
        var frames = AlertFrames + (2 * (AimFrames + CooldownFrames + AssaultFrames));

        var spots = FramesWhen(brain, At(Post, playerX: Post - 50), frames, orders => orders.Spots);

        Assert.That(spots, Is.EqualTo(new[] { 1 }));
    }

    [TestCase(Facing.Right)]
    [TestCase(Facing.Left)]
    public void Step_PlayerRightAboveIt_KeepsItsFacing(Facing facing)
    {
        var brain = new FootSoldierBrain(Rifleman, Post, Range, StandOff, facing);

        brain.Step(At(Post, playerX: Post), Frame);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(brain.Phase, Is.EqualTo(FootSoldierPhase.Alert));
            Assert.That(brain.Facing, Is.EqualTo(facing));
        }
    }

    [Test]
    public void Step_PlayerBeyondSight_GoesOnPatrolling()
    {
        var brain = new FootSoldierBrain(Rifleman, Post, Range, StandOff, Facing.Right);

        var orders = brain.Step(At(Post, playerX: Post + FootSoldierTuning.SightRange + 1), Frame);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(brain.Phase, Is.EqualTo(FootSoldierPhase.Patrol));
            Assert.That(orders.VelocityX, Is.EqualTo(FootSoldierTuning.PatrolSpeed));
        }
    }

    [Test]
    public void Step_OffTheScreen_WaitsWithoutSpottingThePlayer()
    {
        var brain = new FootSoldierBrain(Rifleman, Post, Range, StandOff, Facing.Right);

        var orders = brain.Step(At(Post, playerX: Post + 10) with { OnScreen = false }, Frame);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(orders, Is.EqualTo(default(FootSoldierOrders)));
            Assert.That(brain.Phase, Is.EqualTo(FootSoldierPhase.Patrol));
        }
    }

    [Test]
    public void Step_OffTheScreenOnceAlerted_HoldsItsFire()
    {
        var brain = Spotting(Post - 50);

        var shots = FiringFrames(brain, At(Post, playerX: Post - 50) with { OnScreen = false }, frames: 200);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(shots, Is.Empty);
            Assert.That(brain.Phase, Is.EqualTo(FootSoldierPhase.Alert));
        }
    }

    [Test]
    public void Step_AfterTheAlert_Aims()
    {
        var brain = Spotting(Post - 50);

        FiringFrames(brain, At(Post, playerX: Post - 50), AlertFrames - 1);
        var phaseBefore = brain.Phase;
        brain.Step(At(Post, playerX: Post - 50), Frame);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(phaseBefore, Is.EqualTo(FootSoldierPhase.Alert));
            Assert.That(brain.Phase, Is.EqualTo(FootSoldierPhase.Aim));
        }
    }

    [Test]
    public void Step_AfterTheAim_FiresOnceThenCoolsDown()
    {
        var brain = Spotting(Post - 50);

        var shots = FiringFrames(brain, At(Post, playerX: Post - 50), AlertFrames + AimFrames);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(shots, Is.EqualTo(new[] { AlertFrames + AimFrames }));
            Assert.That(brain.Phase, Is.EqualTo(FootSoldierPhase.Cooldown));
        }
    }

    [Test]
    public void Step_PlayerStaysInSight_FiresAtTheRateOfItsRifle()
    {
        var brain = Spotting(Post - 50);
        var firstShot = AlertFrames + AimFrames;
        var interval = Frames(WeaponTuning.Rifle.FireInterval);

        var shots = FiringFrames(brain, At(Post, playerX: Post - 50), firstShot + (2 * interval));

        Assert.That(shots, Is.EqualTo(new[] { firstShot, firstShot + interval, firstShot + (2 * interval) }));
    }

    [Test]
    public void Step_WhileAiming_KeepsItsFacing()
    {
        var brain = Spotting(Post - 50);
        FiringFrames(brain, At(Post, playerX: Post - 50), AlertFrames);

        var shots = FiringFrames(brain, At(Post, playerX: Post + 50), AimFrames);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(shots, Is.EqualTo(new[] { AimFrames }));
            Assert.That(brain.Facing, Is.EqualTo(Facing.Left));
        }
    }

    [Test]
    public void Step_PlayerOutOfSightDuringTheAlert_GoesBackToPatrol()
    {
        var brain = Spotting(Post - 50);

        var orders = brain.Step(At(Post), Frame);
        var nextOrders = brain.Step(At(Post), Frame);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(brain.Phase, Is.EqualTo(FootSoldierPhase.Patrol));
            Assert.That(orders, Is.EqualTo(default(FootSoldierOrders)));
            Assert.That(nextOrders.VelocityX, Is.EqualTo(-FootSoldierTuning.PatrolSpeed));
        }
    }

    [Test]
    public void Step_AfterTheCooldown_LeavesItsPostAndRunsAtThePlayer()
    {
        var brain = Spotting(Post - 150);
        FiringFrames(brain, At(Post, playerX: Post - 150), AlertFrames + AimFrames + CooldownFrames);

        var orders = brain.Step(At(Post, playerX: Post - 150), Frame);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(brain.Phase, Is.EqualTo(FootSoldierPhase.Assault));
            Assert.That(orders.VelocityX, Is.EqualTo(-Rifleman.AssaultSpeed));
        }
    }

    [TestCase(1000f, Facing.Right)]
    [TestCase(-1000f, Facing.Left)]
    [TestCase(10f, Facing.Right)]
    public void Attack_OffTheScreen_RunsAtThePlayerHoweverFarOrNear(float playerOffset, Facing expected)
    {
        var brain = Attacking();

        var orders = brain.Step(At(Post, playerX: Post + playerOffset) with { OnScreen = false }, Frame);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(brain.Facing, Is.EqualTo(expected));
            Assert.That(orders.VelocityX, Is.EqualTo(Sign(expected) * Rifleman.AssaultSpeed));
        }
    }

    [Test]
    public void Step_OnTheAssaultAgainstAWall_HopsOverItRatherThanShootAtIt()
    {
        var brain = Attacking();
        var againstAWall = At(Post, playerX: Post - 50, blocked: true);

        var hops = FramesWhen(brain, againstAWall, AssaultFrames + 10, orders => orders.Hops && orders.VelocityX < 0);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(hops, Has.Count.EqualTo(AssaultFrames + 10));
            Assert.That(brain.Phase, Is.EqualTo(FootSoldierPhase.Assault));
        }
    }

    [Test]
    public void Step_OnTheAssaultAtAPit_StopsThere()
    {
        var brain = Attacking();

        var orders = brain.Step(At(Post, playerX: Post - 150) with { PitAhead = true }, Frame);

        Assert.That(orders, Is.EqualTo(default(FootSoldierOrders)));
    }

    [Test]
    public void Step_OnTheAssaultWithAWallInBetween_ComesOnWithoutFiring()
    {
        var brain = Attacking();
        var covered = At(Post, playerX: Post - 50) with { Covered = true };

        var runs = FramesWhen(brain, covered, AssaultFrames + 10, orders => orders.VelocityX < 0 && !orders.Attacks);

        Assert.That(runs, Has.Count.EqualTo(AssaultFrames + 10));
    }

    [TestCase(0f, true)]
    [TestCase(-48f, true)]
    [TestCase(-49f, false)]
    public void Step_OnTheAssaultAStoreyAboveThePlayer_RunsOnAndDropsOnceNear(float playerOffset, bool drops)
    {
        var brain = Attacking();

        var orders = brain.Step(At(Post) with { Player = new Vector2(Post + playerOffset, 48) }, Frame);

        Assert.That(orders, Is.EqualTo(new FootSoldierOrders { VelocityX = -Rifleman.AssaultSpeed, Drops = drops }));
    }

    [TestCase(32f, 0f, true)]
    [TestCase(33f, 0f, false)]
    [TestCase(14f, -28f, true)]
    [TestCase(14f, -29f, false)]
    public void Step_Rusher_RaisesItsBladeOnlyWithinReach(float distance, float height, bool raises)
    {
        var brain = Rushing();

        brain.Step(At(Post) with { Player = new Vector2(Post - distance, height) }, Frame);

        Assert.That(brain.Phase, Is.EqualTo(raises ? FootSoldierPhase.Aim : FootSoldierPhase.Assault));
    }

    [Test]
    public void Step_RusherStrikes_LungesFromTheBlowThenStands()
    {
        var brain = Rushing();
        var near = At(Post, playerX: Post - 20);
        FiringFrames(brain, near, Frames(Rusher.AimTime));

        var lunges = FramesWhen(brain, near, Frames(Rusher.CooldownTime), orders => orders.VelocityX == -Rusher.LungeSpeed);

        // The frame of the blow, then the 0.12 s of the lunge.
        Assert.That(lunges, Is.EqualTo(Enumerable.Range(1, 9)));
    }

    [TestCase(48f, true)]
    [TestCase(49f, false)]
    public void Step_RusherAStoreyBelowThePlayer_LeapsUpToHimOnceNear(float distance, bool leaps)
    {
        var orders = Rushing().Step(At(Post) with { Player = new Vector2(Post - distance, -48) }, Frame);

        Assert.That(orders, Is.EqualTo(new FootSoldierOrders { VelocityX = -Rusher.AssaultSpeed, Hops = leaps }));
    }

    [Test]
    public void Step_RusherAtAPit_LeapsOverIt()
    {
        var orders = Rushing().Step(At(Post, playerX: Post - 150) with { PitAhead = true }, Frame);

        Assert.That(orders, Is.EqualTo(new FootSoldierOrders { VelocityX = -Rusher.AssaultSpeed, Hops = true }));
    }

    [Test]
    public void Step_RusherAlertedOutOfReach_RunsAtThePlayerRatherThanStrikeAtNothing()
    {
        var brain = new FootSoldierBrain(Rusher, Post, Range, Rusher.MinFirstStandOff, Facing.Right);

        FiringFrames(brain, At(Post, playerX: Post + 100), AlertFrames + 1);

        Assert.That(brain.Phase, Is.EqualTo(FootSoldierPhase.Assault));
    }

    [Test]
    public void Step_ShieldTrooperWithThePlayerBehind_TakesTimeToTurn()
    {
        var tuning = FootSoldierTuning.ShieldTrooper;
        var brain = new FootSoldierBrain(tuning, Post, Range, StandOff, Facing.Right);
        brain.Attack();
        var behind = At(Post, playerX: Post - 60);
        var turn = Frames(tuning.TurnTime);

        var facingPlayer = FramesWhen(brain, behind, turn, _ => brain.Facing == Facing.Left);

        Assert.That(facingPlayer, Is.EqualTo(new[] { turn }));
    }

    [Test]
    public void Step_GrenadierWithThePlayerBehindCover_LobsOverIt()
    {
        var tuning = FootSoldierTuning.Grenadier;
        var brain = new FootSoldierBrain(tuning, Post, Range, StandOff, Facing.Left);
        var covered = At(Post, playerX: Post - 90) with { Covered = true };
        brain.Step(covered, Frame);
        var firstLob = AlertFrames + Frames(tuning.AimTime);

        var lobs = FiringFrames(brain, covered, firstLob + 1);

        Assert.That(lobs, Is.EqualTo(new[] { firstLob }));
    }

    [Test]
    public void Step_HeavyGunner_FiresOnlyAfterTheFullWindUp()
    {
        var brain = new FootSoldierBrain(FootSoldierTuning.HeavyGunner, Post, Range, StandOff, Facing.Left);
        var target = At(Post, playerX: Post - 90);
        brain.Step(target, Frame);
        var firstBurst = AlertFrames + Frames(0.75f);

        var bursts = FiringFrames(brain, target, firstBurst + 1);

        Assert.That(bursts, Is.EqualTo(new[] { firstBurst }));
    }

    [Test]
    public void Drop_UntilItLands_HangsHelplessThenRunsAtThePlayer()
    {
        var brain = Attacking();
        var inTheAir = At(Post, playerX: Post - 150) with { OnFloor = false };

        brain.Drop();
        var active = FramesWhen(brain, inTheAir, frames: 200, orders => orders != default);
        var landed = brain.Step(inTheAir with { OnFloor = true }, Frame);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(active, Is.Empty);
            Assert.That(landed.VelocityX, Is.EqualTo(-Rifleman.AssaultSpeed));
        }
    }

    [TestCase(StandOff + 1, false, true)]
    [TestCase(StandOff, false, false)]
    [TestCase(StandOff, true, true)]
    [TestCase(32f, true, false)]
    public void Step_OnTheAssault_RunsUntilItIsNearEnoughWithElbowRoom(float distance, bool crowded, bool runs)
    {
        var brain = Attacking();

        var orders = brain.Step(At(Post, playerX: Post - distance) with { Crowded = crowded }, Frame);

        Assert.That(orders.VelocityX, Is.EqualTo(runs ? -Rifleman.AssaultSpeed : 0));
    }

    [Test]
    public void Step_AfterEachShot_ComesNearerUntilItIsRightNextToThePlayer()
    {
        var brain = Attacking();
        var cycle = AssaultFrames + AimFrames + CooldownFrames;

        var standOffs = new List<float>();
        for (var shot = 0; shot < 4; shot++)
        {
            standOffs.Add(FindStandOff(brain));
            FiringFrames(brain, At(Post, playerX: Post - Rifleman.MinStandOff), cycle - 1);
        }

        Assert.That(standOffs, Is.EqualTo(new[] { 100f, 76f, 52f, Rifleman.MinStandOff }));
    }

    [Test]
    public void Step_LeftOffTheScreenWhileAiming_RunsAfterThePlayer()
    {
        var brain = Spotting(Post - 50);
        FiringFrames(brain, At(Post, playerX: Post - 50), AlertFrames);

        var orders = brain.Step(At(Post, playerX: Post + 300) with { OnScreen = false }, Frame);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(brain.Phase, Is.EqualTo(FootSoldierPhase.Assault));
            Assert.That(orders.VelocityX, Is.EqualTo(Rifleman.AssaultSpeed));
        }
    }

    [Test]
    public void Step_OnTheAssaultWithThePlayerDead_StandsWithoutFiring()
    {
        var brain = Attacking();

        var active = FramesWhen(brain, At(Post), frames: 200, orders => orders != default);

        Assert.That(active, Is.Empty);
    }

    [Test]
    public void Die_WhileAiming_NeverFires()
    {
        var brain = Spotting(Post - 50);
        FiringFrames(brain, At(Post, playerX: Post - 50), AlertFrames);

        brain.Die();
        var shots = FiringFrames(brain, At(Post, playerX: Post - 50), frames: 200);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(shots, Is.Empty);
            Assert.That(brain.Phase, Is.EqualTo(FootSoldierPhase.Dead));
        }
    }

    [Test]
    public void Constructor_NegativePatrolRange_Throws()
    {
        Assert.That(
            () => new FootSoldierBrain(Rifleman, Post, patrolRange: -1, StandOff, Facing.Left),
            Throws.InstanceOf<ArgumentOutOfRangeException>());
    }

    private static FootSoldierSenses At(float x, float? playerX = null, bool blocked = false) =>
        new()
        {
            Feet = new Vector2(x, 0),
            Player = playerX is { } player ? new Vector2(player, 0) : null,
            PlayerOnFloor = true,
            OnScreen = true,
            OnFloor = true,
            Blocked = blocked,
        };

    /// <summary>
    /// A Rifleman on patrol at its post, facing right, that just spotted the player at x <paramref name="playerX"/>.
    /// </summary>
    private static FootSoldierBrain Spotting(float playerX)
    {
        var brain = new FootSoldierBrain(Rifleman, Post, Range, StandOff, Facing.Right);
        brain.Step(At(Post, playerX), Frame);
        return brain;
    }

    /// <summary>A Rifleman sent at the player, facing left.</summary>
    private static FootSoldierBrain Attacking()
    {
        var brain = new FootSoldierBrain(Rifleman, Post, patrolRange: 0, StandOff, Facing.Left);
        brain.Attack();
        return brain;
    }

    /// <summary>A Knife-rusher sent at the player, facing left.</summary>
    private static FootSoldierBrain Rushing()
    {
        var brain = new FootSoldierBrain(Rusher, Post, patrolRange: 0, Rusher.MinFirstStandOff, Facing.Left);
        brain.Attack();
        return brain;
    }

    /// <summary>
    /// The nearest that <paramref name="brain"/>, at the start of an assault, comes to the player: takes one frame.
    /// </summary>
    private static float FindStandOff(FootSoldierBrain brain)
    {
        // Stepping for no time leaves the brain as it is.
        var distance = FootSoldierTuning.SightRange;
        while (brain.Step(At(Post, playerX: Post - distance), delta: 0).VelocityX != 0)
        {
            distance--;
        }

        brain.Step(At(Post, playerX: Post - distance), Frame);
        return distance;
    }

    /// <summary>
    /// Steps <paramref name="brain"/> for <paramref name="frames"/> frames with <paramref name="senses"/>, and returns
    /// the frames on which it fires, counted from 1.
    /// </summary>
    private static List<int> FiringFrames(FootSoldierBrain brain, FootSoldierSenses senses, int frames) =>
        FramesWhen(brain, senses, frames, orders => orders.Attacks);

    /// <summary>
    /// Steps <paramref name="brain"/> for <paramref name="frames"/> frames with <paramref name="senses"/>, and returns
    /// the frames on which its orders match <paramref name="match"/>, counted from 1.
    /// </summary>
    private static List<int> FramesWhen(
        FootSoldierBrain brain, FootSoldierSenses senses, int frames, Func<FootSoldierOrders, bool> match)
    {
        var matches = new List<int>();
        for (var frame = 1; frame <= frames; frame++)
        {
            if (match(brain.Step(senses, Frame)))
            {
                matches.Add(frame);
            }
        }

        return matches;
    }

    private static int Frames(float seconds) => (int)MathF.Round(seconds / Frame);

    private static int Sign(Facing facing) => facing == Facing.Right ? 1 : -1;
}
