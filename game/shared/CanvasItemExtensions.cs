using Godot;

namespace BlockOps.Game;

public static class CanvasItemExtensions
{
    /// <summary>Part of the level that the screen shows, wherever the view is, in global coordinates.</summary>
    public static Rect2 GetScreenRect(this CanvasItem item) =>
        item.GetCanvasTransform().AffineInverse() * item.GetViewportRect();
}
