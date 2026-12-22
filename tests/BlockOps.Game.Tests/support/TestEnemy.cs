using System;
using Godot;

namespace BlockOps.Game.Tests;

/// <summary>Stand-in enemy that tests defeat at will, to clear the <see cref="LockZone"/> it stands in.</summary>
public partial class TestEnemy : Node2D, IEnemy
{
    public event Action? Defeated;

    /// <summary>Defeats the enemy, as the player's attacks would.</summary>
    public void Defeat() => Defeated?.Invoke();
}
