using Godot;

namespace BlockOps.Game;

public static class AnimatedSpriteExtensions
{
    /// <summary>
    /// Shows <paramref name="animation"/>: plays it from its first frame if the sprite shows another one, or if
    /// <paramref name="restart"/>; otherwise lets it play on, or rest on its last frame once it has ended.
    /// </summary>
    public static void ShowAnimation(this AnimatedSprite2D sprite, StringName animation, bool restart = false)
    {
        if (restart || sprite.Animation != animation)
        {
            sprite.Stop();
            sprite.Play(animation);
        }
    }
}
