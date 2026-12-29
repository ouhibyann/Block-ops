namespace BlockOps.Core.Weapons;

/// <summary>
/// Trigger of a weapon. The pistol attacks once per press: holding the button doesn't attack again. An automatic weapon
/// attacks for as long as the button is held. An attack shoots, or slashes with the knife when an enemy is within
/// reach. It comes once the cooldown of the last attack has passed: the weapon's fire interval after a shot,
/// <see cref="WeaponTuning.KnifeSlashInterval"/> after a slash. A shot also needs fewer than the weapon's maximum of
/// shots on screen, while the knife ignores them. A press made before the trigger is ready attacks as soon as it is,
/// within <see cref="WeaponTuning.ShotBufferTime"/>, so tapping faster than the fire rate fires at the fire rate.
/// </summary>
public static class Trigger
{
    /// <summary>Decides the attack, if any, during a physics frame of <paramref name="delta"/> seconds.</summary>
    public static TriggerStep Step(TriggerState state, WeaponStats weapon, TriggerInput input, float delta)
    {
        var cooldownLeft = Timers.CountDown(state.CooldownLeft, delta);
        var shotBufferLeft = weapon.Continuous ? 0
            : input.Pressed ? WeaponTuning.ShotBufferTime
            : Timers.CountDown(state.ShotBufferLeft, delta);
        var attack = input.EnemyInReach ? Attack.Knife : Attack.Shot;
        var ready = cooldownLeft <= 0 && (attack == Attack.Knife || input.ShotsOnScreen < weapon.MaxShotsOnScreen);
        var wanted = shotBufferLeft > 0 || (weapon.Automatic && input.Held);
        if (!wanted || !ready)
        {
            var waiting = new TriggerState { CooldownLeft = cooldownLeft, ShotBufferLeft = shotBufferLeft };
            return new TriggerStep(waiting, null);
        }

        var cooldown = attack == Attack.Knife ? WeaponTuning.KnifeSlashInterval : weapon.FireInterval;
        return new TriggerStep(new TriggerState { CooldownLeft = cooldown }, attack);
    }
}
