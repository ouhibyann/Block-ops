using System.Numerics;

namespace BlockOps.Core.Movement;

/// <summary>
/// Rules of the player movement: running, committed jumps, crouching and one-way platforms. The player node calls
/// <see cref="Step"/> once per physics frame, then moves its body with the returned velocity.
/// </summary>
public static class PlayerMovement
{
    /// <summary>Decides the movement for a physics frame of <paramref name="delta"/> seconds.</summary>
    public static MovementStep Step(MovementState state, MovementInput input, BodySnapshot body, float delta)
    {
        var direction = Math.Sign(input.MoveX);
        var coyoteTimeLeft = body.OnFloor ? MovementTuning.CoyoteTime : CountDown(state.CoyoteTimeLeft, delta);
        var jumpBufferLeft = input.JumpPressed ? MovementTuning.JumpBufferTime : CountDown(state.JumpBufferLeft, delta);
        var dropThroughTimeLeft = CountDown(state.DropThroughTimeLeft, delta);
        var isCrouching = (body.OnFloor && input.Down) || (state.IsCrouching && body.UnderLowCeiling);
        var isRising = state.IsRising;
        var jumps = false;

        // Gravity also pulls on the floor: every move then presses the body against the floor, so the physics engine
        // keeps reporting the floor contact.
        var velocityY = Math.Min(body.Velocity.Y + (MovementTuning.Gravity * delta), MovementTuning.MaxFallSpeed);

        if (jumpBufferLeft > 0)
        {
            if (body.OnFloor && input.Down && body.OnOneWayPlatform)
            {
                dropThroughTimeLeft = MovementTuning.DropThroughTime;
                jumpBufferLeft = 0;
                coyoteTimeLeft = 0;
            }
            else if (coyoteTimeLeft > 0 && !(isCrouching && body.UnderLowCeiling))
            {
                velocityY = -MovementTuning.JumpSpeed;
                isRising = true;
                isCrouching = false;
                jumps = true;
                jumpBufferLeft = 0;
                coyoteTimeLeft = 0;
            }
        }

        if (isRising && !input.JumpHeld && velocityY < -MovementTuning.MinJumpSpeed)
        {
            velocityY = -MovementTuning.MinJumpSpeed;
        }

        if (velocityY >= 0)
        {
            isRising = false;
        }

        // Jumps are committed: in the air, the body keeps its take-off speed and the input only turns it around.
        var velocityX = body.OnFloor || jumps
            ? direction * (isCrouching ? MovementTuning.CrawlSpeed : MovementTuning.RunSpeed)
            : state.AirSpeedX;

        var next = new MovementState
        {
            Facing = direction switch
            {
                < 0 => Facing.Left,
                > 0 => Facing.Right,
                _ => state.Facing,
            },
            IsCrouching = isCrouching,
            IsRising = isRising,
            AirSpeedX = velocityX,
            CoyoteTimeLeft = coyoteTimeLeft,
            JumpBufferLeft = jumpBufferLeft,
            DropThroughTimeLeft = dropThroughTimeLeft,
        };
        return new MovementStep(next, new Vector2(velocityX, velocityY)) { Jumps = jumps };
    }

    /// <summary>
    /// Horizontal position that keeps a body <paramref name="halfWidth"/> wide on each side of
    /// <paramref name="x"/> between the screen edges <paramref name="left"/> and <paramref name="right"/>.
    /// </summary>
    public static float KeepOnScreen(float x, float halfWidth, float left, float right) =>
        Math.Max(left + halfWidth, Math.Min(x, right - halfWidth));

    private static float CountDown(float timeLeft, float delta) => Math.Max(0, timeLeft - delta);
}
