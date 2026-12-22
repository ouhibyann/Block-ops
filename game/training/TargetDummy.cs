using Godot;

namespace BlockOps.Game;

/// <summary>
/// Training target that nothing destroys. It counts the hits it takes, whatever their damage, and flashes on each.
/// </summary>
public partial class TargetDummy : Node2D
{
    public const string ScenePath = "res://training/TargetDummy.tscn";

    private const double FlashTime = 0.1;

    private Node2D _look = null!;
    private Tween? _flash;

    /// <summary>Number of hits taken.</summary>
    public int Hits { get; private set; }

    public override void _Ready()
    {
        _look = GetNode<Node2D>("%Look");
        GetNode<Hurtbox>("%Hurtbox").Hit += OnHit;
    }

    private void OnHit(int damage)
    {
        Hits++;
        _flash?.Kill();
        // Colours multiplied past 1 saturate, so every part of the look turns white, then fades back.
        _look.Modulate = new Color(10, 10, 10);
        _flash = CreateTween();
        _flash.TweenProperty(_look, "modulate", Colors.White, FlashTime);
    }
}
