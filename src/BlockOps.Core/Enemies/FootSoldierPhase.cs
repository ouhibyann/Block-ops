namespace BlockOps.Core.Enemies;

/// <summary>What an enemy on foot is doing: see <see cref="FootSoldierBrain"/>.</summary>
public enum FootSoldierPhase
{
    /// <summary>It walks to and fro around its post, or stands guard, until it spots the player.</summary>
    Patrol,

    /// <summary>It hangs under its parachute, helpless, until it lands.</summary>
    Descent,

    /// <summary>It spotted the player: it stands still, facing him, and shows the alert.</summary>
    Alert,

    /// <summary>It aims, weapon raised and facing locked, then attacks.</summary>
    Aim,

    /// <summary>It recovers from its attack.</summary>
    Cooldown,

    /// <summary>It runs at the player, or stands near enough, until it aims again.</summary>
    Assault,

    /// <summary>It is dead, and does nothing more.</summary>
    Dead,
}
