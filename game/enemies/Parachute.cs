using Godot;

namespace BlockOps.Game;

/// <summary>
/// The parachute of a <see cref="Paratrooper"/>. It sways over him on the way down, then falls in a heap once he has
/// landed, or flies off without him.
/// </summary>
public partial class Parachute : AnimatedSprite2D
{
    /// <summary>Animation of its fall in a heap.</summary>
    public static readonly StringName Heap = "collapse";

    /// <summary>How long it takes to fade away, in seconds.</summary>
    private const float FadeTime = 0.8f;

    /// <summary>How far it flies up and away before it is gone, in pixels.</summary>
    private static readonly Vector2 Drift = new(28, -36);

    /// <summary>It falls down on its own, then fades away.</summary>
    public void Collapse()
    {
        Play(Heap);
        FadeOut();
    }

    /// <summary>It flies up and away, as it fades.</summary>
    public void FlyOff()
    {
        CreateTween().TweenProperty(this, "position", Position + Drift, FadeTime);
        FadeOut();
    }

    private void FadeOut()
    {
        var fade = CreateTween();
        fade.TweenProperty(this, "modulate:a", 0f, FadeTime / 2).SetDelay(FadeTime / 2);
        fade.TweenCallback(Callable.From(QueueFree));
    }
}
