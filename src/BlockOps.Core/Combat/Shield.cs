using BlockOps.Core.Movement;
using BlockOps.Core.Weapons;

namespace BlockOps.Core.Combat;

/// <summary>
/// A tall shield, held in front. It stops the shots that come at it, and nothing else: a blade gets round it, a grenade
/// bursts behind it, and a shot from behind or from right above misses it.
/// </summary>
public static class Shield
{
    /// <summary>
    /// How level a shot must fly for the shield to stop it: the share of its way that it goes along x, here within 60
    /// degrees of level.
    /// </summary>
    private const float Level = 0.5f;

    /// <summary>Whether the shield of someone facing <paramref name="facing"/> stops <paramref name="hit"/>.</summary>
    public static bool Stops(Hit hit, Facing facing) =>
        hit.Attack == Attack.Shot && (facing == Facing.Right ? -hit.Direction.X : hit.Direction.X) > Level;
}
