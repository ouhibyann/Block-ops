using System.Numerics;
using BlockOps.Core.Movement;

namespace BlockOps.Core.Tests.Movement;

public class PlayerMovementTests
{
    private const float Frame = 1f / 60;

    private static readonly BodySnapshot OnTheFloor = new() { OnFloor = true };
    private static readonly BodySnapshot InTheAir = new();
    private static readonly MovementInput PressJump = new() { JumpPressed = true, JumpHeld = true };
    private static readonly MovementInput HoldDown = new() { Down = true };

    [TestCase(1f, MovementTuning.RunSpeed, Facing.Right)]
    [TestCase(-1f, -MovementTuning.RunSpeed, Facing.Left)]
    [TestCase(0.3f, MovementTuning.RunSpeed, Facing.Right)]
    [TestCase(-0.3f, -MovementTuning.RunSpeed, Facing.Left)]
    public void Step_MoveOnTheFloor_RunsAtFullSpeedThatWay(float moveX, float expectedSpeed, Facing expectedFacing)
    {
        var step = PlayerMovement.Step(default, new MovementInput { MoveX = moveX }, OnTheFloor, Frame);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(step.Velocity.X, Is.EqualTo(expectedSpeed));
            Assert.That(step.State.Facing, Is.EqualTo(expectedFacing));
        }
    }

    [Test]
    public void Step_NoInputOnTheFloor_StopsAndKeepsFacing()
    {
        var runningLeft = PlayerMovement.Step(default, new MovementInput { MoveX = -1 }, OnTheFloor, Frame).State;

        var step = PlayerMovement.Step(runningLeft, default, OnTheFloor, Frame);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(step.Velocity.X, Is.Zero);
            Assert.That(step.State.Facing, Is.EqualTo(Facing.Left));
        }
    }

    [Test]
    public void Step_FallingAtMaxFallSpeed_FallsNoFaster()
    {
        var falling = InTheAir with { Velocity = new Vector2(0, MovementTuning.MaxFallSpeed) };

        var step = PlayerMovement.Step(default, default, falling, Frame);

        Assert.That(step.Velocity.Y, Is.EqualTo(MovementTuning.MaxFallSpeed));
    }

    [Test]
    public void Step_PressJumpOnTheFloor_TakesOffAtJumpSpeed()
    {
        var step = PlayerMovement.Step(default, PressJump, OnTheFloor, Frame);

        Assert.That(step.Velocity.Y, Is.EqualTo(-MovementTuning.JumpSpeed));
    }

    [Test]
    public void Step_JumpHeldPastTheApex_ReachesTheJumpHeight()
    {
        var peak = JumpPeak(holdFrames: 60);

        // Moving frame by frame, the body climbs a bit past the exact curve: less than one frame at take-off speed.
        Assert.That(peak, Is.EqualTo(MovementTuning.JumpHeight).Within(MovementTuning.JumpSpeed * Frame));
    }

    [Test]
    public void Step_JumpReleasedAtOnce_ReachesTheMinJumpHeight()
    {
        var peak = JumpPeak(holdFrames: 0);

        Assert.That(peak, Is.EqualTo(MovementTuning.MinJumpHeight).Within(MovementTuning.MinJumpSpeed * Frame));
    }

    [Test]
    public void Step_JumpHeldLonger_JumpsHigher()
    {
        int[] holds = [0, 2, 4, 6, 60];

        var peaks = holds.Select(JumpPeak).ToArray();

        Assert.That(peaks, Is.Ordered.Ascending.And.Unique);
    }

    [Test]
    public void Step_PressJumpAgainRightAfterTakeOff_DoesNotJumpAgain()
    {
        var takeOff = PlayerMovement.Step(default, PressJump, OnTheFloor, Frame);

        var step = PlayerMovement.Step(takeOff.State, PressJump, InTheAir with { Velocity = takeOff.Velocity }, Frame);

        Assert.That(step.Velocity.Y, Is.GreaterThan(-MovementTuning.JumpSpeed));
    }

    [Test]
    public void Step_TakeOff_ReportsTheJumpOnThatFrameOnly()
    {
        var takeOff = PlayerMovement.Step(default, PressJump, OnTheFloor, Frame);

        var rising = InTheAir with { Velocity = takeOff.Velocity };
        var step = PlayerMovement.Step(takeOff.State, PressJump with { JumpPressed = false }, rising, Frame);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(takeOff.Jumps, Is.True);
            Assert.That(step.Jumps, Is.False);
        }
    }

    [TestCase(5, true)]
    [TestCase(8, false)]
    public void Step_PressJumpAfterWalkingOffALedge_JumpsOnlyWithinTheCoyoteTime(int framesInTheAir, bool jumps)
    {
        var walking = PlayerMovement.Step(default, default, OnTheFloor, Frame).State;
        var falling = Fall(walking, framesInTheAir - 1);

        var step = PlayerMovement.Step(falling, PressJump, InTheAir, Frame);

        Assert.That(GoesUp(step), Is.EqualTo(jumps));
    }

    [TestCase(4, true)]
    [TestCase(8, false)]
    public void Step_LandAfterPressingJumpInTheAir_JumpsOnlyWithinTheJumpBuffer(int framesBeforeLanding, bool jumps)
    {
        var pressed = PlayerMovement.Step(default, PressJump, InTheAir, Frame).State;
        var falling = Fall(pressed, framesBeforeLanding - 1);

        var step = PlayerMovement.Step(falling, default, OnTheFloor, Frame);

        Assert.That(GoesUp(step), Is.EqualTo(jumps));
    }

    [TestCase(1f, -1f, -MovementTuning.RunSpeed, Facing.Left)]
    [TestCase(-1f, 1f, MovementTuning.RunSpeed, Facing.Right)]
    [TestCase(0f, 1f, MovementTuning.RunSpeed, Facing.Right)]
    [TestCase(0f, -1f, -MovementTuning.RunSpeed, Facing.Left)]
    public void Step_SteerInTheAirAfterAJump_FliesAtRunSpeedThatWay(
        float takeOffX,
        float moveX,
        float expectedSpeed,
        Facing expectedFacing)
    {
        var takeOff = PlayerMovement.Step(default, PressJump with { MoveX = takeOffX }, OnTheFloor, Frame);
        var rising = InTheAir with { Velocity = takeOff.Velocity };

        var step = PlayerMovement.Step(takeOff.State, new MovementInput { MoveX = moveX }, rising, Frame);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(step.Velocity.X, Is.EqualTo(expectedSpeed));
            Assert.That(step.State.Facing, Is.EqualTo(expectedFacing));
        }
    }

    [Test]
    public void Step_NoInputInTheAir_StopsMovingSidewaysAndKeepsFacing()
    {
        var takeOff = PlayerMovement.Step(default, PressJump with { MoveX = -1 }, OnTheFloor, Frame);
        var rising = InTheAir with { Velocity = takeOff.Velocity };

        var step = PlayerMovement.Step(takeOff.State, default, rising, Frame);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(step.Velocity.X, Is.Zero);
            Assert.That(step.State.Facing, Is.EqualTo(Facing.Left));
        }
    }

    [Test]
    public void Step_HoldDownAndMoveInTheAir_FliesAtRunSpeed()
    {
        var step = PlayerMovement.Step(default, HoldDown with { MoveX = 1 }, InTheAir, Frame);

        Assert.That(step.Velocity.X, Is.EqualTo(MovementTuning.RunSpeed));
    }

    [TestCase(true, true)]
    [TestCase(false, false)]
    public void Step_HoldDown_CrouchesOnlyOnTheFloor(bool onFloor, bool crouches)
    {
        var step = PlayerMovement.Step(default, HoldDown, new BodySnapshot { OnFloor = onFloor }, Frame);

        Assert.That(step.State.IsCrouching, Is.EqualTo(crouches));
    }

    [Test]
    public void Step_MoveWhileCrouched_CrawlsAtCrawlSpeed()
    {
        var step = PlayerMovement.Step(default, HoldDown with { MoveX = 1 }, OnTheFloor, Frame);

        Assert.That(step.Velocity.X, Is.EqualTo(MovementTuning.CrawlSpeed));
    }

    [TestCase(true, true)]
    [TestCase(false, false)]
    public void Step_ReleaseDown_StaysCrouchedOnlyUnderALowCeiling(bool underLowCeiling, bool staysCrouched)
    {
        var crouched = PlayerMovement.Step(default, HoldDown, OnTheFloor, Frame).State;

        var step = PlayerMovement.Step(crouched, default, OnTheFloor with { UnderLowCeiling = underLowCeiling }, Frame);

        Assert.That(step.State.IsCrouching, Is.EqualTo(staysCrouched));
    }

    [Test]
    public void Step_PressJumpUnderALowCeiling_StaysCrouched()
    {
        var crouched = PlayerMovement.Step(default, HoldDown, OnTheFloor, Frame).State;

        var step = PlayerMovement.Step(crouched, PressJump, OnTheFloor with { UnderLowCeiling = true }, Frame);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(GoesUp(step), Is.False);
            Assert.That(step.State.IsCrouching, Is.True);
        }
    }

    [Test]
    public void Step_DownAndJumpOnSolidGround_StandsUpAndJumps()
    {
        var step = PlayerMovement.Step(default, PressJump with { Down = true }, OnTheFloor, Frame);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(GoesUp(step), Is.True);
            Assert.That(step.State.IsCrouching, Is.False);
        }
    }

    [Test]
    public void Step_DownAndJumpOnAOneWayPlatform_DropsThroughWithoutJumping()
    {
        var step = DropThrough();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(step.State.IsDroppingThrough, Is.True);
            Assert.That(GoesUp(step), Is.False);
            Assert.That(step.Jumps, Is.False);
        }
    }

    [TestCase(11, true)]
    [TestCase(13, false)]
    public void Step_FallAfterADrop_IgnoresPlatformsOnlyForTheDropTime(int frames, bool droppingThrough)
    {
        var dropped = DropThrough().State;

        var falling = Fall(dropped, frames);

        Assert.That(falling.IsDroppingThrough, Is.EqualTo(droppingThrough));
    }

    [Test]
    public void Step_PressJumpRightAfterADrop_DoesNotJump()
    {
        var dropped = DropThrough().State;

        var step = PlayerMovement.Step(dropped, PressJump, InTheAir, Frame);

        Assert.That(GoesUp(step), Is.False);
    }

    [TestCase(1100f, 1100f)]
    [TestCase(1003f, 1006f)]
    [TestCase(1381f, 1378f)]
    public void KeepOnScreen_AnyPosition_KeepsTheBodyBetweenTheScreenEdges(float x, float expected)
    {
        var kept = PlayerMovement.KeepOnScreen(x, halfWidth: 6, left: 1000, right: 1384);

        Assert.That(kept, Is.EqualTo(expected));
    }

    private static bool GoesUp(MovementStep step) => step.Velocity.Y < 0;

    private static MovementStep DropThrough() =>
        PlayerMovement.Step(default, PressJump with { Down = true }, OnTheFloor with { OnOneWayPlatform = true }, Frame);

    private static MovementState Fall(MovementState state, int frames)
    {
        for (var frame = 0; frame < frames; frame++)
        {
            state = PlayerMovement.Step(state, default, InTheAir, Frame).State;
        }

        return state;
    }

    /// <summary>
    /// Jumps from a flat floor and returns the highest point reached. The button is held for the given number of frames;
    /// 0 releases it within the frame it is pressed.
    /// </summary>
    private static float JumpPeak(int holdFrames)
    {
        var state = default(MovementState);
        var body = OnTheFloor;
        var height = 0f;
        var peak = 0f;
        for (var frame = 0; frame < 120; frame++)
        {
            var input = new MovementInput { JumpPressed = frame == 0, JumpHeld = frame < holdFrames };
            var step = PlayerMovement.Step(state, input, body, Frame);
            state = step.State;
            height = Math.Max(0, height - (step.Velocity.Y * Frame));
            body = height > 0 ? InTheAir with { Velocity = step.Velocity } : OnTheFloor;
            peak = Math.Max(peak, height);
        }

        return peak;
    }
}
