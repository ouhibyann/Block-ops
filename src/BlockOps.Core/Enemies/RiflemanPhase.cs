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

    /// <summary>It holds its rifle down after a shot.</summary>
    Cooldown,

    /// <summary>It runs at the player, or stands near enough, until it aims again.</summary>
    Assault,

    /// <summary>It is dead, and does nothing more.</summary>
    Dead,
}
