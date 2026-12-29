using System.Numerics;
using BlockOps.Core.Movement;
using BlockOps.Core.Weapons;

namespace BlockOps.Core.Tests.Weapons;

public class GrenadeFlightTests
{
    private const float Frame = 1f / 60;

    /// <summary>Height of a standing player's hand above the floor, where a throw starts.</summary>
    private const float StandingHandHeight = 24;

    private const float Tolerance = 1e-3f;

    [Test]
    public void ThrowVelocity_FacingLeft_MirrorsTheThrowToTheRight()
    {
        var right = GrenadeFlight.ThrowVelocity(Facing.Right);

        var left = GrenadeFlight.ThrowVelocity(Facing.Left);

        Assert.That(left, Is.EqualTo(right with { X = -right.X }));
    }

    [TestCase(80f, 184f)]
    [TestCase(320f, 136f)]
    public void LobVelocity_OverTheFlightTime_ReachesTheTarget(float x, float y)
    {
        var position = new Vector2(200, 156);
        var target = new Vector2(x, y);
        var velocity = GrenadeFlight.LobVelocity(position, target, WeaponTuning.LobTime);

        var frames = (int)MathF.Round(WeaponTuning.LobTime / Frame);
        for (var frame = 0; frame < frames; frame++)
        {
            velocity = GrenadeFlight.Fall(velocity, Frame);
            position += velocity * Frame;
        }

        // Gravity acts at the start of each step, so the grenade lands up to half a step low.
        Assert.That(position.X, Is.EqualTo(x).Within(Tolerance));
        Assert.That(position.Y, Is.EqualTo(y).Within(6));
    }

    [Test]
    public void Fall_AfterAStandingThrow_LandsAbout96PixelsAhead()
    {
        var position = new Vector2(0, -StandingHandHeight);
        var velocity = GrenadeFlight.ThrowVelocity(Facing.Right);

        while (position.Y < 0)
        {
            velocity = GrenadeFlight.Fall(velocity, Frame);
            position += velocity * Frame;
        }

        Assert.That(position.X, Is.EqualTo(96).Within(4));
    }

    [Test]
    public void Bounce_OffTheFloor_BouncesUpSlowerAndSlowsAlongIt()
    {
        var velocity = GrenadeFlight.Bounce(new Vector2(100, 200), -Vector2.UnitY);

        var expected = new Vector2(100 * WeaponTuning.GrenadeFriction, -200 * WeaponTuning.GrenadeRestitution);
        AssertVector(velocity, expected);
    }

    [Test]
    public void Bounce_OffAWallOnTheRight_TurnsBack()
    {
        var velocity = GrenadeFlight.Bounce(new Vector2(150, -50), -Vector2.UnitX);

        var expected = new Vector2(-150 * WeaponTuning.GrenadeRestitution, -50 * WeaponTuning.GrenadeFriction);
        AssertVector(velocity, expected);
    }

    [Test]
    public void Bounce_TooSlowToBounceBackFast_RestsOnTheSurface()
    {
        var speedIn = (WeaponTuning.GrenadeRestSpeed / WeaponTuning.GrenadeRestitution) - 1;

        var velocity = GrenadeFlight.Bounce(new Vector2(50, speedIn), -Vector2.UnitY);

        AssertVector(velocity, new Vector2(50 * WeaponTuning.GrenadeFriction, 0));
    }

    [Test]
    public void Bounce_MovingAwayFromTheSurface_KeepsItsVelocity()
    {
        var velocity = GrenadeFlight.Bounce(new Vector2(50, -70), -Vector2.UnitY);

        AssertVector(velocity, new Vector2(50, -70));
    }

    [TestCase(0f, WeaponTuning.GrenadeKnockSpeed, 0f, -1f, true)]
    [TestCase(0f, WeaponTuning.GrenadeKnockSpeed - 1, 0f, -1f, false)]
    [TestCase(-WeaponTuning.GrenadeKnockSpeed, 0f, 1f, 0f, true)]
    [TestCase(300f, -50f, 0f, -1f, false)]
    public void Knocks_AnySurface_KnocksFromTheKnockSpeedIntoIt(float x, float y, float normalX, float normalY, bool knocks)
    {
        var knocked = GrenadeFlight.Knocks(new Vector2(x, y), new Vector2(normalX, normalY));

        Assert.That(knocked, Is.EqualTo(knocks));
    }

    [Test]
    public void Knocks_RestingOnTheFloor_StaysQuiet()
    {
        var resting = GrenadeFlight.Fall(Vector2.Zero, Frame);

        Assert.That(GrenadeFlight.Knocks(resting, -Vector2.UnitY), Is.False);
    }

    private static void AssertVector(Vector2 actual, Vector2 expected)
    {
        using (Assert.EnterMultipleScope())
        {
            Assert.That(actual.X, Is.EqualTo(expected.X).Within(Tolerance));
            Assert.That(actual.Y, Is.EqualTo(expected.Y).Within(Tolerance));
        }
    }
}
