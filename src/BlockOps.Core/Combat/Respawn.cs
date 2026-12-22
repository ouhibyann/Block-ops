namespace BlockOps.Core.Combat;

/// <summary>Where the player respawns, if anywhere, at the end of a frame: see <see cref="PlayerLife.Step"/>.</summary>
public enum Respawn
{
    /// <summary>No respawn in the frame.</summary>
    None,

    /// <summary>Where the player last stood, after an attack killed him.</summary>
    OnTheSpot,

    /// <summary>At the last checkpoint, after a fall into a pit.</summary>
    AtCheckpoint,
}
