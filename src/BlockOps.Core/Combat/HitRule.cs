using BlockOps.Core.Events;
using BlockOps.Core.Weapons;

namespace BlockOps.Core.Combat;

/// <summary>Rules of the player's attacks on enemies.</summary>
public static class HitRule
{
    /// <summary>
    /// Takes <paramref name="damage"/> from the <paramref name="health"/> of an enemy that <paramref name="attack"/>
    /// hits, and raises <see cref="GameEvents.KnifeKill"/> when a slash kills it.
    /// </summary>
    public static HitOutcome Resolve(Health health, Attack attack, int damage, GameEvents events)
    {
        var outcome = health.TakeHit(damage);
        if (outcome == HitOutcome.Killed && attack == Attack.Knife)
        {
            events.RaiseKnifeKill();
        }

        return outcome;
    }
}
