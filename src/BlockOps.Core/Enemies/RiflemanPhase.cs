namespace BlockOps.Core.Enemies;

/// <summary>What a Rifleman is doing: see <see cref="RiflemanBrain"/>.</summary>
public enum RiflemanPhase
{
    /// <summary>It walks to and fro around its post, or stands guard, until it spots the player.</summary>
    Patrol,

    /// <summary>It spotted the player: it stands still, facing him, and shows the alert.</summary>
    Alert,

    /// <summary>It aims, rifle raised and facing locked, then fires.</summary>
    Aim,

    /// <summary>It holds its rifle down after a shot, facing the player, before it aims again.</summary>
    Cooldown,

    /// <summary>It is dead, and does nothing more.</summary>
    Dead,
}
