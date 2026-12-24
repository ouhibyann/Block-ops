namespace BlockOps.Core.Animation;

/// <summary>What the trooper's legs show, from his movement: see <see cref="TrooperPose.Legs"/>.</summary>
public enum LegsPose
{
    /// <summary>Standing still on the floor.</summary>
    Idle,

    /// <summary>Running on the floor.</summary>
    Run,

    /// <summary>In the air, going up.</summary>
    Jump,

    /// <summary>In the air, coming down.</summary>
    Fall,

    /// <summary>Crouched still, or crouched in the air.</summary>
    Crouch,

    /// <summary>Crouched and moving on the floor.</summary>
    Crawl,
}
