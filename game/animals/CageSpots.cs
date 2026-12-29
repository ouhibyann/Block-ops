using System.Collections.Generic;
using BlockOps.Core.Animals;
using Godot;

namespace BlockOps.Game;

/// <summary>
/// At the left edge of one screen. Draw the layout in scene order, then bring its cages in as the screen arrives.
/// </summary>
public partial class CageSpots : Node2D
{
    private Level _level = null!;
    private IReadOnlyList<CagePlan> _plans = [];

    /// <summary>Possible positions of the cage bases, relative to the top left of the screen.</summary>
    [Export]
    public Vector2[] Spots { get; set; } = [];

    public override void _Ready()
    {
        _level = Level.Of(this)!;
        _level.Reseeded += Plan;
        Plan();
    }

    public override void _ExitTree() => _level.Reseeded -= Plan;

    private void Plan()
    {
        foreach (var child in GetChildren())
        {
            child.QueueFree();
        }

        _plans = _level.Rescues.PlanScreen(Spots.Length);
        SetPhysicsProcess(true);
    }

    public override void _PhysicsProcess(double delta)
    {
        var screen = this.GetScreenRect();
        if (screen.End.X <= GlobalPosition.X)
        {
            return;
        }

        SetPhysicsProcess(false);
        if (GlobalPosition.X + screen.Size.X <= screen.Position.X)
        {
            return;
        }

        foreach (var plan in _plans)
        {
            var cage = GD.Load<PackedScene>(AnimalCage.ScenePath).Instantiate<AnimalCage>();
            cage.Position = Spots[plan.Spot];
            cage.Plan = plan;
            AddChild(cage);
        }
    }
}
