namespace BlockOps.Game;

/// <summary>Edges of the screen where the enemies of a <see cref="Spawner"/> come in.</summary>
public enum SpawnEdges
{
    /// <summary>The right edge, ahead of the player.</summary>
    Right,

    /// <summary>The left edge, behind him.</summary>
    Left,

    /// <summary>Both in turn, the right one first.</summary>
    Both,

    /// <summary>The top edge, anywhere along it but over the player, for enemies who drop in.</summary>
    Top,
}
