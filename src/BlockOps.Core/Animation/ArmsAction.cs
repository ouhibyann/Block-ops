namespace BlockOps.Core.Animation;

/// <summary>What the trooper's arms show for a moment, over the aim: see <see cref="TrooperPose.Arms"/>.</summary>
public enum ArmsAction
{
    /// <summary>No action: the arms hold the gun along the aim.</summary>
    None,

    /// <summary>A shot: the gun recoils.</summary>
    Shoot,

    /// <summary>A slash of the knife.</summary>
    Slash,

    /// <summary>A grenade throw.</summary>
    Throw,
}
