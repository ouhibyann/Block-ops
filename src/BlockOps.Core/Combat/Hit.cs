using BlockOps.Core.Weapons;

namespace BlockOps.Core.Combat;

/// <summary>
/// A hit of one of the player's attacks: its kind, the hit points it takes and, for a grenade, the
/// <see cref="Weapons.Blast"/> that counts its kills.
/// </summary>
public readonly record struct Hit(Attack Attack, int Damage, Blast? Blast = null);
