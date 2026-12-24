using Godot;

namespace BlockOps.Game;

public static class CanvasItemExtensions
{
    /// <summary>
    /// Part of the level that the screen shows, wherever the view is, in global coordinates. It leaves out the offset of
    /// the camera, which only shakes the view: what the edges of the screen stop doesn't shake with it.
    /// </summary>
    public static Rect2 GetScreenRect(this CanvasItem item)
    {
        var screen = item.GetCanvasTransform().AffineInverse() * item.GetViewportRect();
        screen.Position -= item.GetViewport().GetCamera2D()?.Offset ?? Vector2.Zero;
        return screen;
    }
}
