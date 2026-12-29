using System.Drawing;
using System.Numerics;
using BlockOps.Core.Combat;
using BlockOps.Core.Events;

namespace BlockOps.Core.Weapons;

/// <summary>
/// Explosion of a grenade or rocket, in pixels with y pointing down as in Godot. It hits every target within
/// <see cref="WeaponTuning.GrenadeBlastRadius"/> of its centre, behind blocks too, and counts the enemies that its hits
/// kill, as <see cref="HitRule.Resolve"/> tells it. Once every target is hit, <see cref="End"/> raises
/// <see cref="GameEvents.Exploded"/>, and for a grenade, <see cref="GameEvents.GrenadeMultiKill"/> when the kills are
/// <see cref="WeaponTuning.GrenadeMultiKillMinimum"/> or more.
/// </summary>
public sealed class Blast
{
    private readonly Vector2 _centre;
    private readonly GameEvents _events;
    private readonly Attack _source;

    public Blast(Vector2 centre, GameEvents events, Attack source = Attack.Grenade)
    {
        _centre = centre;
        _events = events;
        _source = source;
    }

    /// <summary>Number of enemies that the hits of the blast have killed so far.</summary>
    public int Kills { get; private set; }

    /// <summary>Full damage, at the point of impact.</summary>
    public Hit Hit => new(
        _source, _source == Attack.Rocket ? WeaponTuning.RocketLauncher.Damage : WeaponTuning.GrenadeDamage, this);

    public bool Reaches(RectangleF target) => HitAt(target) is not null;

    /// <summary>
    /// A rocket loses damage with distance to the nearest point of the hurtbox, down to one at the rim. Grenades
    /// deal full damage throughout the circle. Both hit through cover.
    /// </summary>
    public Hit? HitAt(RectangleF target)
    {
        var nearest = new Vector2(
            Math.Clamp(_centre.X, target.Left, target.Right), Math.Clamp(_centre.Y, target.Top, target.Bottom));
        var distance = Vector2.Distance(_centre, nearest);
        if (distance > WeaponTuning.GrenadeBlastRadius)
        {
            return null;
        }

        if (_source != Attack.Rocket)
        {
            return Hit;
        }

        var fraction = 1 - (distance / WeaponTuning.GrenadeBlastRadius);
        return Hit with { Damage = Math.Max(1, (int)MathF.Ceiling(Hit.Damage * fraction)) };
    }

    /// <summary>
    /// Raises <see cref="GameEvents.Exploded"/>, then <see cref="GameEvents.GrenadeMultiKill"/> if the blast has killed
    /// enough enemies. Call it once, when every target in reach has taken its hit.
    /// </summary>
    public void End()
    {
        _events.RaiseExploded(Kills);
        if (_source == Attack.Grenade && Kills >= WeaponTuning.GrenadeMultiKillMinimum)
        {
            _events.RaiseGrenadeMultiKill(Kills);
        }
    }

    internal void CountKill() => Kills++;
}
