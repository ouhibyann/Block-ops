using BlockOps.Core.Animals;
using BlockOps.Core.Combat;
using Godot;

namespace BlockOps.Game;

/// <summary>A cage on the enemy hurtbox layer. The animal escapes through the broken bars, leaving its pickup.</summary>
public partial class AnimalCage : Node2D
{
    public const string ScenePath = "res://animals/AnimalCage.tscn";

    private AnimatedSprite2D _bars = null!;
    private AnimatedSprite2D _animal = null!;
    private Hurtbox _hurtbox = null!;
    private CageBars _life = null!;
    private Tween? _flash;

    /// <summary>The spot and its contents, set before the cage is added to the level.</summary>
    public CagePlan Plan { get; set; }

    public override void _Ready()
    {
        _life = Level.Of(this)!.Rescues.Place(Plan);
        _animal = GetNode<AnimatedSprite2D>("%Animal");
        _animal.Play(Plan.Species.ToString().ToLowerInvariant());
        _bars = GetNode<AnimatedSprite2D>("%Bars");
        _hurtbox = GetNode<Hurtbox>("%Hurtbox");
        _hurtbox.HitTaken += OnHit;
    }

    private void OnHit(Hit hit)
    {
        if (_life.IsOpen)
        {
            return;
        }

        if (_life.Strike(hit.Damage) is not { } reward)
        {
            _bars.Play("worn");
            _flash?.Kill();
            _bars.Modulate = new Color(8, 8, 8);
            _flash = CreateTween();
            _flash.TweenProperty(_bars, "modulate", Colors.White, 0.12);
            GetNode<AudioStreamPlayer2D>("%Rattle").Play();
            return;
        }

        _hurtbox.CollisionLayer = 0;
        _bars.Hide();
        GetNode<BrickBurst>("%Pieces").Burst();
        GetNode<AudioStreamPlayer2D>("%Rescue").Play();
        Pickup.Drop(reward, GetParent(), GlobalPosition);
        Escape();
    }

    private void Escape()
    {
        _animal.Play($"{_animal.Animation}_free");
        var flight = Plan.Species == Species.Bluebird;
        var end = flight ? new Vector2(90, -90) : new Vector2(80, 0);
        var escape = CreateTween();
        escape.TweenProperty(_animal, "position", end, 1.3);
        escape.Parallel().TweenProperty(_animal, "modulate:a", 0, 0.3).SetDelay(1);
        escape.TweenCallback(Callable.From(QueueFree));
    }
}
