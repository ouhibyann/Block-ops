using BlockOps.Core.Enemies;
using BlockOps.Core.Movement;

namespace BlockOps.Core.Tests.Enemies;

public class RiflemanBrainTests
{
    private const float Frame = 1f / 60;
    private const float Post = 100f;
    private const float Range = 20f;
    private const float StandOff = 100f;

    private static readonly int AlertFrames = Frames(RiflemanTuning.AlertTime);
    private static readonly int AimFrames = Frames(RiflemanTuning.AimTime);
    private static readonly int CooldownFrames = Frames(RiflemanTuning.CooldownTime);
    private static readonly int AssaultFrames = Frames(RiflemanTuning.AssaultTime);

    [TestCase(Facing.Right, 1)]
    [TestCase(Facing.Left, -1)]
    public void Step_OnPatrol_WalksAheadAtPatrolSpeed(Facing facing, int direction)
    {
        var brain = new RiflemanBrain(Post, Range, StandOff, facing);

        var orders = brain.Step(At(Post), Frame);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(orders.VelocityX, Is.EqualTo(direction * RiflemanTuning.PatrolSpeed));
            Assert.That(orders.Fires, Is.False);
            Assert.That(brain.Phase, Is.EqualTo(RiflemanPhase.Patrol));
        }
    }

    [TestCase(Facing.Right, Post + Range - 1, Facing.Right)]
    [TestCase(Facing.Right, Post + Range, Facing.Left)]
    [TestCase(Facing.Left, Post - Range + 1, Facing.Left)]
    [TestCase(Facing.Left, Post - Range, Facing.Right)]
    public void Step_OnPatrol_TurnsBackAtTheEndsOfItsPatrol(Facing facing, float x, Facing expected)
    {
        var brain = new RiflemanBrain(Post, Range, StandOff, facing);

        var orders = brain.Step(At(x), Frame);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(brain.Facing, Is.EqualTo(expected));
            Assert.That(orders.VelocityX, Is.EqualTo(Sign(expected) * RiflemanTuning.PatrolSpeed));
        }
    }

    [Test]
    public void Step_OnPatrolBlockedByAWall_TurnsBack()
    {
        var brain = new RiflemanBrain(Post, Range, StandOff, Facing.Right);

        var orders = brain.Step(At(Post + 5, blocked: true), Frame);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(brain.Facing, Is.EqualTo(Facing.Left));
            Assert.That(orders.VelocityX, Is.EqualTo(-RiflemanTuning.PatrolSpeed));
        }
    }

    [Test]
    public void Step_WithoutPatrolRange_StandsGuard()
    {
        var brain = new RiflemanBrain(Post, patrolRange: 0, StandOff, Facing.Left);

        var orders = brain.Step(At(Post), Frame);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(orders, Is.EqualTo(default(RiflemanOrders)));
            Assert.That(brain.Facing, Is.EqualTo(Facing.Left));
            Assert.That(brain.Phase, Is.EqualTo(RiflemanPhase.Patrol));
        }
    }

    [TestCase(RiflemanTuning.SightRange, Facing.Left, Facing.Right)]
    [TestCase(-RiflemanTuning.SightRange, Facing.Right, Facing.Left)]
    public void Step_PlayerAtTheEdgeOfSight_StopsAndTurnsToHim(float playerOffset, Facing facing, Facing expected)
    {
        var brain = new RiflemanBrain(Post, Range, StandOff, facing);

        var orders = brain.Step(At(Post, playerX: Post + playerOffset), Frame);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(brain.Phase, Is.EqualTo(RiflemanPhase.Alert));
            Assert.That(brain.Facing, Is.EqualTo(expected));
            Assert.That(orders, Is.EqualTo(new RiflemanOrders { Spots = true }));
        }
    }

    [Test]
    public void Step_PlayerStaysInSight_SpotsHimOnlyOnce()
    {
        var brain = new RiflemanBrain(Post, Range, StandOff, Facing.Right);
        var frames = AlertFrames + (2 * (AimFrames + CooldownFrames + AssaultFrames));

        var spots = FramesWhen(brain, At(Post, playerX: Post - 50), frames, orders => orders.Spots);

        Assert.That(spots, Is.EqualTo(new[] { 1 }));
    }

    [TestCase(Facing.Right)]
    [TestCase(Facing.Left)]
    public void Step_PlayerRightAboveIt_KeepsItsFacing(Facing facing)
    {
        var brain = new RiflemanBrain(Post, Range, StandOff, facing);

        brain.Step(At(Post, playerX: Post), Frame);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(brain.Phase, Is.EqualTo(RiflemanPhase.Alert));
            Assert.That(brain.Facing, Is.EqualTo(facing));
        }
    }

    [Test]
    public void Step_PlayerBeyondSight_GoesOnPatrolling()
    {
        var brain = new RiflemanBrain(Post, Range, StandOff, Facing.Right);

        var orders = brain.Step(At(Post, playerX: Post + RiflemanTuning.SightRange + 1), Frame);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(brain.Phase, Is.EqualTo(RiflemanPhase.Patrol));
            Assert.That(orders.VelocityX, Is.EqualTo(RiflemanTuning.PatrolSpeed));
        }
    }

    [Test]
    public void Step_OffTheScreen_WaitsWithoutSpottingThePlayer()
    {
        var brain = new RiflemanBrain(Post, Range, StandOff, Facing.Right);

        var orders = brain.Step(At(Post, playerX: Post + 10) with { OnScreen = false }, Frame);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(orders, Is.EqualTo(default(RiflemanOrders)));
            Assert.That(brain.Phase, Is.EqualTo(RiflemanPhase.Patrol));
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
            Assert.That(brain.Phase, Is.EqualTo(RiflemanPhase.Alert));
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
            Assert.That(phaseBefore, Is.EqualTo(RiflemanPhase.Alert));
            Assert.That(brain.Phase, Is.EqualTo(RiflemanPhase.Aim));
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
            Assert.That(brain.Phase, Is.EqualTo(RiflemanPhase.Cooldown));
        }
    }

    [Test]
    public void Step_PlayerStaysInSight_FiresAtTheRateOfItsRifle()
    {
        var brain = Spotting(Post - 50);
        var firstShot = AlertFrames + AimFrames;
        var interval = Frames(RiflemanTuning.Rifle.FireInterval);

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
            Assert.That(brain.Phase, Is.EqualTo(RiflemanPhase.Patrol));
            Assert.That(orders, Is.EqualTo(default(RiflemanOrders)));
            Assert.That(nextOrders.VelocityX, Is.EqualTo(-RiflemanTuning.PatrolSpeed));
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
            Assert.That(brain.Phase, Is.EqualTo(RiflemanPhase.Assault));
            Assert.That(orders.VelocityX, Is.EqualTo(-RiflemanTuning.AssaultSpeed));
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
            Assert.That(orders.VelocityX, Is.EqualTo(Sign(expected) * RiflemanTuning.AssaultSpeed));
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
            Assert.That(brain.Phase, Is.EqualTo(RiflemanPhase.Assault));
        }
    }

    [Test]
    public void Step_OnTheAssaultAtAPit_StopsThere()
    {
        var brain = Attacking();

        var orders = brain.Step(At(Post, playerX: Post - 150) with { PitAhead = true }, Frame);

        Assert.That(orders, Is.EqualTo(default(RiflemanOrders)));
    }

    [TestCase(StandOff + 1, false, true)]
    [TestCase(StandOff, false, false)]
    [TestCase(StandOff, true, true)]
    [TestCase(RiflemanTuning.MinStandOff, true, false)]
    public void Step_OnTheAssault_RunsUntilItIsNearEnoughWithElbowRoom(float distance, bool crowded, bool runs)
    {
        var brain = Attacking();

        var orders = brain.Step(At(Post, playerX: Post - distance) with { Crowded = crowded }, Frame);

        Assert.That(orders.VelocityX, Is.EqualTo(runs ? -RiflemanTuning.AssaultSpeed : 0));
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
            FiringFrames(brain, At(Post, playerX: Post - RiflemanTuning.MinStandOff), cycle - 1);
        }

        Assert.That(standOffs, Is.EqualTo(new[] { 100f, 76f, 52f, RiflemanTuning.MinStandOff }));
    }

    [Test]
    public void Step_LeftOffTheScreenWhileAiming_RunsAfterThePlayer()
    {
        var brain = Spotting(Post - 50);
        FiringFrames(brain, At(Post, playerX: Post - 50), AlertFrames);

        var orders = brain.Step(At(Post, playerX: Post + 300) with { OnScreen = false }, Frame);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(brain.Phase, Is.EqualTo(RiflemanPhase.Assault));
            Assert.That(orders.VelocityX, Is.EqualTo(RiflemanTuning.AssaultSpeed));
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
            Assert.That(brain.Phase, Is.EqualTo(RiflemanPhase.Dead));
        }
    }

    [Test]
    public void Constructor_NegativePatrolRange_Throws()
    {
        Assert.That(
            () => new RiflemanBrain(Post, patrolRange: -1, StandOff, Facing.Left),
            Throws.InstanceOf<ArgumentOutOfRangeException>());
    }

    private static RiflemanSenses At(float x, float? playerX = null, bool blocked = false) =>
        new() { X = x, PlayerX = playerX, OnScreen = true, OnFloor = true, Blocked = blocked };

    /// <summary>
    /// A Rifleman on patrol at its post, facing right, that just spotted the player at x <paramref name="playerX"/>.
    /// </summary>
    private static RiflemanBrain Spotting(float playerX)
    {
        var brain = new RiflemanBrain(Post, Range, StandOff, Facing.Right);
        brain.Step(At(Post, playerX), Frame);
        return brain;
    }

    /// <summary>A Rifleman sent at the player, facing left.</summary>
    private static RiflemanBrain Attacking()
    {
        var brain = new RiflemanBrain(Post, patrolRange: 0, StandOff, Facing.Left);
        brain.Attack();
        return brain;
    }

    /// <summary>
    /// The nearest that <paramref name="brain"/>, at the start of an assault, comes to the player: takes one frame.
    /// </summary>
    private static float FindStandOff(RiflemanBrain brain)
    {
        // Stepping for no time leaves the brain as it is.
        var distance = RiflemanTuning.SightRange;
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
    private static List<int> FiringFrames(RiflemanBrain brain, RiflemanSenses senses, int frames) =>
        FramesWhen(brain, senses, frames, orders => orders.Fires);

    /// <summary>
    /// Steps <paramref name="brain"/> for <paramref name="frames"/> frames with <paramref name="senses"/>, and returns
    /// the frames on which its orders match <paramref name="match"/>, counted from 1.
    /// </summary>
    private static List<int> FramesWhen(
        RiflemanBrain brain, RiflemanSenses senses, int frames, Func<RiflemanOrders, bool> match)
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
