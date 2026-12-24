namespace BlockOps.Game;

/// <summary>
/// Numbers of the 2D physics layers named in <c>project.godot</c>, as the collision layer and mask methods take them
/// (<c>SetCollisionMaskValue</c>...). Scene files store bit masks instead, where layer n is bit n - 1: a body on the
/// <see cref="Player"/> layer has <c>collision_layer = 4</c>.
/// </summary>
public static class PhysicsLayers
{
    /// <summary>Solid level geometry: floor, walls, crates and ceilings.</summary>
    public const int World = 1;

    /// <summary>One-way platforms, solid from above only. The player drops through them with down + jump.</summary>
    public const int Platforms = 2;

    public const int Player = 3;

    /// <summary>Areas where enemies and targets take the player's shots: see <see cref="Hurtbox"/>.</summary>
    public const int EnemyHurtboxes = 4;

    /// <summary>Area where the player takes the enemies' shots: see <see cref="Hurtbox"/>.</summary>
    public const int PlayerHurtbox = 5;
}
