using System.Numerics;
using BlockOps.Core.Weapons;

namespace BlockOps.Core.Tests.Weapons;

public class RocketFlightTests
{
    [Test]
    public void NearestAhead_TargetsAllAround_ChoosesByDistanceInFrontOnly()
    {
        var origin = new Vector2(120, 80);
        var nearest = origin + new Vector2(-4, -10);
        Vector2[] targets = [origin + Vector2.UnitX, origin, origin - Vector2.UnitY, origin - (15 * Vector2.UnitX), nearest];

        var target = RocketFlight.NearestAhead(origin, -Vector2.UnitX, targets);

        Assert.That(target, Is.EqualTo(nearest));
    }

    [Test]
    public void NearestAhead_NoTargetInFront_FliesStraight()
    {
        var target = RocketFlight.NearestAhead(Vector2.Zero, -Vector2.UnitY, [Vector2.UnitY, Vector2.UnitX]);

        var heading = RocketFlight.Steer(Vector2.Zero, -Vector2.UnitY, target, 0.1f);

        Assert.That(target, Is.Null);
        Assert.That(heading, Is.EqualTo(-Vector2.UnitY));
    }

    [TestCase(1f)]
    [TestCase(-1f)]
    public void Steer_DiagonalTarget_LimitsTheTurnWithoutOvershooting(float side)
    {
        var target = new Vector2(1, side);

        var turn = RocketFlight.Steer(Vector2.Zero, Vector2.UnitX, target, 0.1f);
        var aimed = RocketFlight.Steer(Vector2.Zero, turn, target, 1f);

        Assert.That(MathF.Atan2(turn.Y, turn.X), Is.EqualTo(side * WeaponTuning.RocketTurnRate * 0.1f).Within(1e-5));
        Assert.That(turn.Length(), Is.EqualTo(1).Within(1e-5));
        Assert.That(Vector2.Distance(aimed, Vector2.Normalize(target)), Is.LessThan(1e-5));
    }
}
