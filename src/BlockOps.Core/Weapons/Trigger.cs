namespace BlockOps.Core.Weapons;

/// <summary>
/// Trigger of a weapon that fires one shot per press, such as the pistol: holding the button doesn't fire again. A
/// press fires when the weapon is ready, once its fire interval has passed since the last shot, with fewer than its
/// maximum of shots on screen. A press made before then fires as soon as the weapon is ready, within
/// <see cref="WeaponTuning.ShotBufferTime"/>, so tapping faster than the fire rate fires at the fire rate.
/// </summary>
public static class Trigger
{
    /// <summary>
    /// Time left that counts as none. Counting a timer down by the frame time leaves float rounding errors of a few
    /// nanoseconds, which would make a 6-frame interval last 7 frames.
    /// </summary>
    private const float Tolerance = 1e-4f;

    /// <summary>
    /// Decides whether the weapon fires during a physics frame of <paramref name="delta"/> seconds, from whether the
    /// button was pressed since the last frame and how many of its shots are flying.
    /// </summary>
    public static TriggerStep Step(TriggerState state, WeaponStats weapon, bool pressed, int shotsOnScreen, float delta)
    {
        var cooldownLeft = CountDown(state.CooldownLeft, delta);
        var shotBufferLeft = pressed ? WeaponTuning.ShotBufferTime : CountDown(state.ShotBufferLeft, delta);
        var fires = shotBufferLeft > 0 && cooldownLeft <= 0 && shotsOnScreen < weapon.MaxShotsOnScreen;

        var next = fires
            ? new TriggerState { CooldownLeft = weapon.FireInterval }
            : new TriggerState { CooldownLeft = cooldownLeft, ShotBufferLeft = shotBufferLeft };
        return new TriggerStep(next, fires);
    }

    private static float CountDown(float timeLeft, float delta) => timeLeft - delta > Tolerance ? timeLeft - delta : 0;
}
