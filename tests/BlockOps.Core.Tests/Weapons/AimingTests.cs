using System.Numerics;
using BlockOps.Core.Movement;
using BlockOps.Core.Weapons;

namespace BlockOps.Core.Tests.Weapons;

public class AimingTests
{
    private const float Up = -1;
    private const float Down = 1;

    [TestCase(true)]
    [TestCase(false)]
    public void Resolve_NoVerticalInput_AimsForward(bool onFloor)
    {
        var aim = Aiming.Resolve(0, onFloor, crouching: false);

        Assert.That(aim, Is.EqualTo(Aim.Forward));
    }

    [TestCase(true)]
    [TestCase(false)]
    public void Resolve_HoldUp_AimsUp(bool onFloor)
    {
        var aim = Aiming.Resolve(Up, onFloor, crouching: false);

        Assert.That(aim, Is.EqualTo(Aim.Up));
    }

    [TestCase(false, Aim.Down)]
    [TestCase(true, Aim.Forward)]
    public void Resolve_HoldDown_AimsDownOnlyInTheAir(bool onFloor, Aim expected)
    {
        // On the floor, holding down crouches.
        var aim = Aiming.Resolve(Down, onFloor, crouching: onFloor);

        Assert.That(aim, Is.EqualTo(expected));
    }

    [TestCase(0f)]
    [TestCase(Down)]
    [TestCase(Up)]
    public void Resolve_Crouching_AimsForward(float vertical)
    {
        // Up while crouched: down released under a low ceiling, where the player can't stand up.
        var aim = Aiming.Resolve(vertical, onFloor: true, crouching: true);

        Assert.That(aim, Is.EqualTo(Aim.Forward));
    }

    [TestCase(Aim.Forward, Facing.Right, 1, 0)]
    [TestCase(Aim.Forward, Facing.Left, -1, 0)]
    [TestCase(Aim.Up, Facing.Left, 0, -1)]
    [TestCase(Aim.Down, Facing.Left, 0, 1)]
    public void Direction_EachAim_PointsThatWay(Aim aim, Facing facing, float x, float y)
    {
        var direction = Aiming.Direction(aim, facing);

        Assert.That(direction, Is.EqualTo(new Vector2(x, y)));
    }
}
