using BlockOps.Core.Combat;
using BlockOps.Core.Weapons;
using Godot;

namespace BlockOps.Game;

/// <summary>
/// A blow that <paramref name="striker"/> strikes ahead of him, with a blade or a shield: while it lasts, it kills the
/// player within <paramref name="reach"/> pixels of his feet, and up to <paramref name="height"/> above them.
/// </summary>
internal sealed class Blow(Node2D striker, float reach, float height)
{
    private readonly PhysicsShapeQueryParameters2D _query = new()
    {
        Shape = new RectangleShape2D { Size = new Vector2(reach, height) },
        CollisionMask = 1u << (PhysicsLayers.PlayerHurtbox - 1),
        CollideWithAreas = true,
        CollideWithBodies = false,
    };

    private float _timeLeft;

    /// <summary>Whether he is striking.</summary>
    public bool Lasts => _timeLeft > 0;

    /// <summary>Strikes for <paramref name="time"/> seconds.</summary>
    public void Strike(float time) => _timeLeft = time;

    /// <summary>
    /// Hits the player if the blow touches him, on the right of the striker if <paramref name="side"/> is 1, on his left
    /// if it is -1. It is over <paramref name="delta"/> seconds nearer, or at once if it hits.
    /// </summary>
    public void Step(int side, float delta)
    {
        if (Lasts)
        {
            _timeLeft = Hits(side) ? 0 : _timeLeft - delta;
        }
    }

    private bool Hits(int side)
    {
        _query.Transform = new Transform2D(0, striker.GlobalPosition + new Vector2(side * reach / 2, -height / 2));
        foreach (var hit in striker.GetWorld2D().DirectSpaceState.IntersectShape(_query))
        {
            using (hit)
            {
                if (hit["collider"].AsGodotObject() is Hurtbox hurtbox)
                {
                    hurtbox.TakeHit(new Hit(Attack.Knife, 1));
                    return true;
                }
            }
        }

        return false;
    }
}
