using System.Drawing;
using BlockOps.Core.Movement;
using BlockOps.Core.Weapons;

namespace BlockOps.Core.Tests.Weapons;

public class KnifeTests
{
    private const float Reach = WeaponTuning.KnifeReach;

    /// <summary>A standing player's body, 12 pixels wide and 30 tall, with its feet at (0, 0).</summary>
    private static readonly RectangleF Body = new(-6, -30, 12, 30);

    [TestCase(Facing.Right, 0f, true)]
    [TestCase(Facing.Right, Reach - 0.1f, true)]
    [TestCase(Facing.Right, Reach, false)]
    [TestCase(Facing.Right, Reach + 4, false)]
    [TestCase(Facing.Left, Reach - 0.1f, true)]
    [TestCase(Facing.Left, Reach, false)]
    public void Reaches_TargetInFront_OnlyCloserThanTheReach(Facing facing, float gap, bool expected)
    {
        var left = facing == Facing.Right ? Body.Right + gap : Body.Left - gap - 16;
        var target = new RectangleF(left, Body.Top, 16, Body.Height);

        var reaches = Knife.Reaches(Body, facing, target);

        Assert.That(reaches, Is.EqualTo(expected));
    }

    [TestCase(-2f, true)]
    [TestCase(-16f, false)]
    [TestCase(-30f, false)]
    public void Reaches_TargetOverlappingTheBody_OnlyPastItsCentreLine(float left, bool expected)
    {
        // 16 pixels wide: from the front half of the body, to just behind the centre line, to behind the body.
        var target = new RectangleF(left, Body.Top, 16, Body.Height);

        var reaches = Knife.Reaches(Body, Facing.Right, target);

        Assert.That(reaches, Is.EqualTo(expected));
    }

    [TestCase(-40f, true)]
    [TestCase(-46f, false)]
    [TestCase(0f, false)]
    public void Reaches_TargetInFront_OnlyAtTheHeightOfTheBody(float top, bool expected)
    {
        // 16 pixels tall: across the top of the body, just above the head, just below the feet.
        var target = new RectangleF(Body.Right, top, 16, 16);

        var reaches = Knife.Reaches(Body, Facing.Right, target);

        Assert.That(reaches, Is.EqualTo(expected));
    }
}
