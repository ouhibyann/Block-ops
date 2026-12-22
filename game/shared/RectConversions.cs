namespace BlockOps.Game;

/// <summary>Conversions between the rectangles of Core (<c>System.Drawing</c>) and those of Godot.</summary>
public static class RectConversions
{
    public static Godot.Rect2 ToGodot(this System.Drawing.RectangleF rect) => new(rect.X, rect.Y, rect.Width, rect.Height);

    public static System.Drawing.RectangleF ToRectangleF(this Godot.Rect2 rect) =>
        new(rect.Position.X, rect.Position.Y, rect.Size.X, rect.Size.Y);
}
