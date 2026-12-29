using System;
using Godot;

namespace BlockOps.Game.Tests;

/// <summary>Stand-in enemy that tests defeat at will, to clear the <see cref="LockZone"/> it stands in.</summary>
public partial class TestEnemy : Node2D, IEnemy
{
    public event Action? Defeated;

    public bool Assaults { get; set; }

    public bool IsDead { get; private set; }

    public bool IsRoadkillImmune => false;

    /// <summary>Defeats the enemy, as the player's attacks would, unless it is dead.</summary>
    public void Defeat()
    {
        if (!IsDead)
        {
            IsDead = true;
            Defeated?.Invoke();
        }
    }

    public void Kill() => Defeat();
}
