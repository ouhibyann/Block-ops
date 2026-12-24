using System;
using Godot;

namespace BlockOps.Game;

/// <summary>
/// Shadow of a soldier on the ground or the platform below his feet, which shows where he would land: the higher he is
/// above it, the smaller. Over a pit, he casts none. A child of his look, it hides with it.
/// </summary>
public partial class GroundShadow : Sprite2D
{
    /// <summary>How far below the feet the ground is looked for, in pixels: from the top of the screen down.</summary>
    private const float Reach = 240;

    /// <summary>How far above the feet the ground is looked for, in pixels: a body may rest a hair into it.</summary>
    private const float Slack = 1;

    /// <summary>How much higher the feet are at each smaller size of the shadow, in pixels.</summary>
    private const float SizeStep = 16;

    private PhysicsRayQueryParameters2D _ray = null!;

    public override void _Ready() => _ray = new PhysicsRayQueryParameters2D
    {
        CollisionMask = (1u << (PhysicsLayers.World - 1)) | (1u << (PhysicsLayers.Platforms - 1)),
    };

    /// <summary>Moves the shadow to the ground. It runs after the soldier's own step, as his child.</summary>
    public override void _PhysicsProcess(double delta)
    {
        var feet = GetParent<Node2D>().GlobalPosition;
        _ray.From = feet + (Vector2.Up * Slack);
        _ray.To = feet + (Vector2.Down * Reach);
        using var hit = GetWorld2D().DirectSpaceState.IntersectRay(_ray);
        Visible = hit.Count > 0;
        if (Visible)
        {
            GlobalPosition = hit["position"].AsVector2();
            Frame = Math.Min((int)((GlobalPosition.Y - feet.Y) / SizeStep), Hframes - 1);
        }
    }
}
