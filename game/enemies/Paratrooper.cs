using BlockOps.Core.Enemies;
using Godot;

namespace BlockOps.Game;

/// <summary>
/// A <see cref="Rifleman"/> who drops in under a parachute, above where the level puts him, from the top of the screen.
/// He hangs helpless until he lands, then goes for the player at once. Shot on his way down, he falls, and his
/// parachute flies off.
/// </summary>
public partial class Paratrooper : Rifleman
{
    public new const string ScenePath = "res://enemies/Paratrooper.tscn";

    private Parachute _parachute = null!;
    private bool _hangs = true;

    protected override float FallSpeed =>
        Phase == FootSoldierPhase.Descent ? FootSoldierTuning.DescentSpeed : base.FallSpeed;

    public override void _Ready()
    {
        _parachute = GetNode<Parachute>("%Parachute");
        base._Ready();
        GlobalPosition = new Vector2(GlobalPosition.X, this.GetScreenRect().Position.Y);
        Brain.Drop();
    }

    public override void _PhysicsProcess(double delta)
    {
        base._PhysicsProcess(delta);
        if (!_hangs || Phase == FootSoldierPhase.Descent)
        {
            return;
        }

        _hangs = false;
        // It ends on its own, in the level: his body may vanish before it does.
        _parachute.Reparent(GetParent());
        if (IsDead)
        {
            _parachute.FlyOff();
        }
        else
        {
            _parachute.Collapse();
        }
    }
}
