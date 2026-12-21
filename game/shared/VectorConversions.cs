namespace BlockOps.Game;

/// <summary>Conversions between the vectors of Core (<c>System.Numerics</c>) and those of Godot.</summary>
public static class VectorConversions
{
    public static Godot.Vector2 ToGodot(this System.Numerics.Vector2 vector) => new(vector.X, vector.Y);

    public static System.Numerics.Vector2 ToNumerics(this Godot.Vector2 vector) => new(vector.X, vector.Y);
}
