namespace BlockOps.Core.Weapons;

/// <summary>
/// Fuse of a thrown grenade, lit as it leaves the hand. It burns frame by frame, and burns out
/// <see cref="WeaponTuning.GrenadeFuseTime"/> after the throw: the grenade then explodes.
/// </summary>
public sealed class GrenadeFuse
{
    private float _timeLeft = WeaponTuning.GrenadeFuseTime;

    /// <summary>Whether the fuse has burnt out.</summary>
    public bool HasBurntOut => _timeLeft <= 0;

    /// <summary>Burns the fuse during a physics frame of <paramref name="delta"/> seconds.</summary>
    public void Burn(float delta) => _timeLeft = Timers.CountDown(_timeLeft, delta);
}
