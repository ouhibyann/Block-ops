using System.Numerics;
using BlockOps.Core.Combat;
using BlockOps.Core.Movement;
using BlockOps.Core.Weapons;

namespace BlockOps.Core.Tests.Combat;

public class ShieldTests
{
    [TestCase(Facing.Left, Attack.Shot, 1f, 0f, true)]
    [TestCase(Facing.Right, Attack.Shot, -1f, 0f, true)]
    [TestCase(Facing.Left, Attack.Shot, -1f, 0f, false)]
    [TestCase(Facing.Right, Attack.Shot, 1f, 0f, false)]
    [TestCase(Facing.Left, Attack.Shot, 0.6f, 0.8f, true)]
    [TestCase(Facing.Left, Attack.Shot, 0.5f, 0.8660254f, false)]
    [TestCase(Facing.Left, Attack.Shot, 0f, 1f, false)]
    [TestCase(Facing.Left, Attack.Shot, 0f, 0f, false)]
    [TestCase(Facing.Left, Attack.Knife, 1f, 0f, false)]
    [TestCase(Facing.Left, Attack.Grenade, 1f, 0f, false)]
    public void Stops_ShieldRaised_OnlyBlocksFrontalShots(Facing facing, Attack attack, float x, float y, bool expected)
    {
        var hit = new Hit(attack, 1, Direction: new Vector2(x, y));

        var stopped = Shield.Stops(hit, facing);

        Assert.That(stopped, Is.EqualTo(expected));
    }
}
