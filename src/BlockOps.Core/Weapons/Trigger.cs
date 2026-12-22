namespace BlockOps.Core.Weapons;

/// <summary>
/// Trigger of a weapon that attacks once per press, such as the pistol: holding the button doesn't attack again. A
/// press shoots, or slashes with the knife when an enemy is within reach. It attacks once the cooldown of the last
/// attack has passed: the weapon's fire interval after a shot, <see cref="WeaponTuning.KnifeSlashInterval"/> after a
/// slash. A shot also needs fewer than the weapon's maximum of shots on screen, while the knife ignores them. A press
/// made before the trigger is ready attacks as soon as it is, within <see cref="WeaponTuning.ShotBufferTime"/>, so
/// tapping faster than the fire rate fires at the fire rate.
/// </summary>
public static class Trigger
{
    /// <summary>
    /// Time left that counts as none. Counting a timer down by the frame time leaves float rounding errors of a few
    /// nanoseconds, which would make a 6-frame interval last 7 frames.
    /// </summary>
    private const float Tolerance = 1e-4f;

    /// <summary>Decides the attack, if any, during a physics frame of <paramref name="delta"/> seconds.</summary>
    public static TriggerStep Step(TriggerState state, WeaponStats weapon, TriggerInput input, float delta)
    {
        var cooldownLeft = CountDown(state.CooldownLeft, delta);
        var shotBufferLeft = input.Pressed ? WeaponTuning.ShotBufferTime : CountDown(state.ShotBufferLeft, delta);
        var attack = input.EnemyInReach ? Attack.Knife : Attack.Shot;
        var ready = cooldownLeft <= 0 && (attack == Attack.Knife || input.ShotsOnScreen < weapon.MaxShotsOnScreen);
        if (shotBufferLeft <= 0 || !ready)
        {
            var waiting = new TriggerState { CooldownLeft = cooldownLeft, ShotBufferLeft = shotBufferLeft };
            return new TriggerStep(waiting, null);
        }

        var cooldown = attack == Attack.Knife ? WeaponTuning.KnifeSlashInterval : weapon.FireInterval;
        return new TriggerStep(new TriggerState { CooldownLeft = cooldown }, attack);
    }

    private static float CountDown(float timeLeft, float delta) => timeLeft - delta > Tolerance ? timeLeft - delta : 0;
}
