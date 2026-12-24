using System.Drawing;
using System.Numerics;
using BlockOps.Core.Combat;
using BlockOps.Core.Events;

namespace BlockOps.Core.Weapons;

/// <summary>
/// Explosion of a grenade, in pixels with y pointing down as in Godot. It hits every target within
/// <see cref="WeaponTuning.GrenadeBlastRadius"/> of its centre, behind blocks too, and counts the enemies that its hits
/// kill, as <see cref="HitRule.Resolve"/> tells it. Once every target is hit, <see cref="End"/> raises
/// <see cref="GameEvents.Exploded"/>, and <see cref="GameEvents.GrenadeMultiKill"/> too when the kills are
/// <see cref="WeaponTuning.GrenadeMultiKillMinimum"/> or more.
/// </summary>
public sealed class Blast
{
    private readonly Vector2 _centre;
    private readonly GameEvents _events;

    public Blast(Vector2 centre, GameEvents events)
    {
        _centre = centre;
        _events = events;
    }

    /// <summary>Number of enemies that the hits of the blast have killed so far.</summary>
    public int Kills { get; private set; }

    /// <summary>Hit that each target in reach takes.</summary>
    public Hit Hit => new(Attack.Grenade, WeaponTuning.GrenadeDamage, this);

    /// <summary>
    /// Whether the blast reaches <paramref name="target"/>, such as an enemy's hurtbox: whether the point of the target
    /// nearest to the centre is within the radius. A target exactly at the radius is in reach.
    /// </summary>
    public bool Reaches(RectangleF target)
    {
        var nearest = new Vector2(
            Math.Clamp(_centre.X, target.Left, target.Right), Math.Clamp(_centre.Y, target.Top, target.Bottom));
        var radius = WeaponTuning.GrenadeBlastRadius;
        return Vector2.DistanceSquared(_centre, nearest) <= radius * radius;
    }

    /// <summary>
    /// Raises <see cref="GameEvents.Exploded"/>, then <see cref="GameEvents.GrenadeMultiKill"/> if the blast has killed
    /// enough enemies. Call it once, when every target in reach has taken its hit.
    /// </summary>
    public void End()
    {
        _events.RaiseExploded(Kills);
        if (Kills >= WeaponTuning.GrenadeMultiKillMinimum)
        {
            _events.RaiseGrenadeMultiKill(Kills);
        }
    }

    internal void CountKill() => Kills++;
}
