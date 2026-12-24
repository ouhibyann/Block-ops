namespace BlockOps.Core.Weapons;

/// <summary>
/// Pace of the grenade throws: one per press of grenade, at most one every
/// <see cref="WeaponTuning.GrenadeThrowInterval"/>, and none without a grenade left. As for shots, a press made before
/// the next throw is allowed throws as soon as it is, within <see cref="WeaponTuning.ShotBufferTime"/>.
/// </summary>
public static class GrenadeThrow
{
    /// <summary>
    /// Decides whether the player throws a grenade during a physics frame of <paramref name="delta"/> seconds, with
    /// <paramref name="grenadesLeft"/> in the supply.
    /// </summary>
    public static GrenadeThrowStep Step(GrenadeThrowState state, bool pressed, int grenadesLeft, float delta)
    {
        var cooldownLeft = Timers.CountDown(state.CooldownLeft, delta);
        var pressBufferLeft = pressed ? WeaponTuning.ShotBufferTime : Timers.CountDown(state.PressBufferLeft, delta);
        if (pressBufferLeft <= 0 || cooldownLeft > 0 || grenadesLeft <= 0)
        {
            var waiting = new GrenadeThrowState { CooldownLeft = cooldownLeft, PressBufferLeft = pressBufferLeft };
            return new GrenadeThrowStep(waiting, Throws: false);
        }

        var thrown = new GrenadeThrowState { CooldownLeft = WeaponTuning.GrenadeThrowInterval };
        return new GrenadeThrowStep(thrown, Throws: true);
    }
}
