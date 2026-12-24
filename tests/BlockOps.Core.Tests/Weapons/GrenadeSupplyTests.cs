using BlockOps.Core.Events;
using BlockOps.Core.Weapons;

namespace BlockOps.Core.Tests.Weapons;

public class GrenadeSupplyTests
{
    private GameEvents _events = null!;
    private List<int> _changes = null!;

    [SetUp]
    public void ListChanges()
    {
        _events = new GameEvents();
        _changes = [];
        _events.GrenadesChanged += _changes.Add;
    }

    [Test]
    public void Take_WithGrenadesLeft_TakesOneAndRaisesGrenadesChanged()
    {
        var supply = new GrenadeSupply(_events);

        supply.Take();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(supply.Count, Is.EqualTo(WeaponTuning.GrenadesAtStart - 1));
            Assert.That(_changes, Is.EqualTo(new[] { WeaponTuning.GrenadesAtStart - 1 }));
        }
    }

    [Test]
    public void Take_WithNoneLeft_ThrowsInvalidOperation()
    {
        var supply = new GrenadeSupply(_events);
        for (var i = 0; i < WeaponTuning.GrenadesAtStart; i++)
        {
            supply.Take();
        }

        Assert.That(supply.Take, Throws.InvalidOperationException);
    }

    [Test]
    public void Add_BelowTheMaximum_AddsAllAndRaisesGrenadesChanged()
    {
        var supply = new GrenadeSupply(_events);

        supply.Add(5);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(supply.Count, Is.EqualTo(WeaponTuning.GrenadesAtStart + 5));
            Assert.That(_changes, Is.EqualTo(new[] { WeaponTuning.GrenadesAtStart + 5 }));
        }
    }

    [Test]
    public void Add_PastTheMaximum_StopsAtTheMaximum()
    {
        var supply = new GrenadeSupply(_events);

        supply.Add(WeaponTuning.MaxGrenades);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(supply.Count, Is.EqualTo(WeaponTuning.MaxGrenades));
            Assert.That(_changes, Is.EqualTo(new[] { WeaponTuning.MaxGrenades }));
        }
    }

    [Test]
    public void Add_AtTheMaximum_RaisesNothing()
    {
        var supply = new GrenadeSupply(_events);
        supply.Add(WeaponTuning.MaxGrenades);
        _changes.Clear();

        supply.Add(5);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(supply.Count, Is.EqualTo(WeaponTuning.MaxGrenades));
            Assert.That(_changes, Is.Empty);
        }
    }

    [TestCase(0)]
    [TestCase(-1)]
    public void Add_AmountBelowOne_ThrowsArgumentOutOfRange(int amount)
    {
        var supply = new GrenadeSupply(_events);

        Assert.That(() => supply.Add(amount), Throws.TypeOf<ArgumentOutOfRangeException>());
    }

    [Test]
    public void Refill_BelowTheStart_TopsUpToTheStartAndRaisesGrenadesChanged()
    {
        var supply = new GrenadeSupply(_events);
        supply.Take();
        supply.Take();
        _changes.Clear();

        supply.Refill();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(supply.Count, Is.EqualTo(WeaponTuning.GrenadesAtStart));
            Assert.That(_changes, Is.EqualTo(new[] { WeaponTuning.GrenadesAtStart }));
        }
    }

    [Test]
    public void Refill_AboveTheStart_KeepsThemAndRaisesNothing()
    {
        var supply = new GrenadeSupply(_events);
        supply.Add(5);
        _changes.Clear();

        supply.Refill();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(supply.Count, Is.EqualTo(WeaponTuning.GrenadesAtStart + 5));
            Assert.That(_changes, Is.Empty);
        }
    }

    [TestCase(0)]
    [TestCase(WeaponTuning.MaxGrenades)]
    public void SetCount_WithinTheRange_SetsItAndRaisesGrenadesChanged(int count)
    {
        var supply = new GrenadeSupply(_events);

        supply.SetCount(count);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(supply.Count, Is.EqualTo(count));
            Assert.That(_changes, Is.EqualTo(new[] { count }));
        }
    }

    [Test]
    public void SetCount_TheSameCount_RaisesNothing()
    {
        var supply = new GrenadeSupply(_events);

        supply.SetCount(WeaponTuning.GrenadesAtStart);

        Assert.That(_changes, Is.Empty);
    }

    [TestCase(-1)]
    [TestCase(WeaponTuning.MaxGrenades + 1)]
    public void SetCount_OutOfRange_ThrowsArgumentOutOfRange(int count)
    {
        var supply = new GrenadeSupply(_events);

        Assert.That(() => supply.SetCount(count), Throws.TypeOf<ArgumentOutOfRangeException>());
    }
}
