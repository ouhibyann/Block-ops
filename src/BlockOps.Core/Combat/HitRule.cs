using BlockOps.Core.Events;
using BlockOps.Core.Weapons;

namespace BlockOps.Core.Combat;

/// <summary>Rules of the player's attacks on enemies.</summary>
public static class HitRule
{
    /// <summary>
    /// Takes the damage of <paramref name="hit"/> from the <paramref name="health"/> of an enemy, and keeps track of the
    /// style kills: it raises <see cref="GameEvents.KnifeKill"/> when a slash kills the enemy, and counts a kill by a
    /// grenade towards the multi-kill of its <see cref="Blast"/>.
    /// </summary>
    public static HitOutcome Resolve(Health health, Hit hit, GameEvents events)
    {
        var outcome = health.TakeHit(hit.Damage);
        if (outcome == HitOutcome.Killed)
        {
            if (hit.Attack == Attack.Knife)
            {
                events.RaiseKnifeKill();
            }

            hit.Blast?.CountKill();
        }

        return outcome;
    }
}
