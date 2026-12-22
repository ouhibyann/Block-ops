using System.Drawing;
using BlockOps.Core.Movement;

namespace BlockOps.Core.Weapons;

/// <summary>
/// Reach of the player's knife: in front of the body, from its centre line to <see cref="WeaponTuning.KnifeReach"/>
/// pixels past its front edge, between the top and the bottom of the body. Rectangles are in pixels, with y pointing
/// down as in Godot.
/// </summary>
public static class Knife
{
    /// <summary>
    /// Whether the knife reaches <paramref name="target"/>, such as an enemy's hurtbox, from <paramref name="body"/>
    /// facing <paramref name="facing"/>. A target that only touches the edge of the reach is out of it.
    /// </summary>
    public static bool Reaches(RectangleF body, Facing facing, RectangleF target) =>
        Zone(body, facing).IntersectsWith(target);

    /// <summary>Area within reach of the knife, from <paramref name="body"/> facing <paramref name="facing"/>.</summary>
    public static RectangleF Zone(RectangleF body, Facing facing)
    {
        var centre = body.Left + (body.Width / 2);
        return facing == Facing.Left
            ? RectangleF.FromLTRB(body.Left - WeaponTuning.KnifeReach, body.Top, centre, body.Bottom)
            : RectangleF.FromLTRB(centre, body.Top, body.Right + WeaponTuning.KnifeReach, body.Bottom);
    }
}
