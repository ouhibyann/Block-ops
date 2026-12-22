namespace BlockOps.Core.Combat;

/// <summary>What a hit did: see <see cref="Health.TakeHit"/> and <see cref="PlayerLife.TakeHit"/>.</summary>
public enum HitOutcome
{
    /// <summary>Nothing: the target was already dead, or can't be hurt for now.</summary>
    Ignored,

    /// <summary>The target lost hit points, and lives on.</summary>
    Hurt,

    /// <summary>The hit took the last hit points.</summary>
    Killed,
}
