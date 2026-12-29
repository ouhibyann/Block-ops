using System.Numerics;
using BlockOps.Core.Weapons;

namespace BlockOps.Core.Combat;

/// <summary>
/// A hit of one of the player's attacks: its kind, the hit points it takes, for a grenade, the
/// <see cref="Weapons.Blast"/> that counts its kills, and for a shot, the unit vector along which it flies, which a
/// <see cref="Shield"/> looks at.
/// </summary>
public readonly record struct Hit(Attack Attack, int Damage, Blast? Blast = null, Vector2 Direction = default);
