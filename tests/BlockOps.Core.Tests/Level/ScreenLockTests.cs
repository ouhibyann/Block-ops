using BlockOps.Core.Level;

namespace BlockOps.Core.Tests.Level;

public class ScreenLockTests
{
    [Test]
    public void Lock_WithEnemiesLeft_LocksTheScreen()
    {
        var screenLock = new ScreenLock(2);

        screenLock.Lock();

        Assert.That(screenLock.Phase, Is.EqualTo(LockPhase.Locked));
    }

    [Test]
    public void EnemyDefeated_SomeLeftWhileLocked_StaysLocked()
    {
        var screenLock = new ScreenLock(2);
        screenLock.Lock();

        screenLock.EnemyDefeated();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(screenLock.Phase, Is.EqualTo(LockPhase.Locked));
            Assert.That(screenLock.EnemiesLeft, Is.EqualTo(1));
        }
    }

    [Test]
    public void EnemyDefeated_TheLastWhileLocked_ClearsTheZone()
    {
        var screenLock = new ScreenLock(2);
        screenLock.Lock();
        screenLock.EnemyDefeated();

        screenLock.EnemyDefeated();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(screenLock.Phase, Is.EqualTo(LockPhase.Cleared));
            Assert.That(screenLock.EnemiesLeft, Is.Zero);
        }
    }

    [Test]
    public void EnemyDefeated_BeforeTheCameraReachesTheZone_CountsWithoutLocking()
    {
        var screenLock = new ScreenLock(2);

        screenLock.EnemyDefeated();
        screenLock.EnemyDefeated();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(screenLock.Phase, Is.EqualTo(LockPhase.Idle));
            Assert.That(screenLock.EnemiesLeft, Is.Zero);
        }
    }

    [TestCase(0, 0)]
    [TestCase(2, 2)]
    public void Lock_NoEnemyLeft_ClearsAtOnce(int enemies, int defeatedBefore)
    {
        var screenLock = new ScreenLock(enemies);
        for (var i = 0; i < defeatedBefore; i++)
        {
            screenLock.EnemyDefeated();
        }

        screenLock.Lock();

        Assert.That(screenLock.Phase, Is.EqualTo(LockPhase.Cleared));
    }

    [Test]
    public void Lock_OnceCleared_StaysCleared()
    {
        var screenLock = new ScreenLock(1);
        screenLock.Lock();
        screenLock.EnemyDefeated();

        screenLock.Lock();

        Assert.That(screenLock.Phase, Is.EqualTo(LockPhase.Cleared));
    }

    [Test]
    public void EnemyDefeated_NoneLeft_IsIgnored()
    {
        var screenLock = new ScreenLock(1);
        screenLock.Lock();
        screenLock.EnemyDefeated();

        screenLock.EnemyDefeated();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(screenLock.Phase, Is.EqualTo(LockPhase.Cleared));
            Assert.That(screenLock.EnemiesLeft, Is.Zero);
        }
    }

    [Test]
    public void New_NegativeEnemies_ThrowsArgumentOutOfRange()
    {
        Assert.That(() => new ScreenLock(-1), Throws.TypeOf<ArgumentOutOfRangeException>());
    }

    [Test]
    public void Clear_WithEnemiesLeft_ClearsTheZoneAndIgnoresTheirDefeat()
    {
        var screenLock = new ScreenLock(2);
        screenLock.Lock();

        screenLock.Clear();
        screenLock.EnemyDefeated();
        screenLock.Lock();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(screenLock.Phase, Is.EqualTo(LockPhase.Cleared));
            Assert.That(screenLock.EnemiesLeft, Is.Zero);
        }
    }
}
