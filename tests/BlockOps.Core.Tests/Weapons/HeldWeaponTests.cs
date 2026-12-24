using BlockOps.Core.Events;
using BlockOps.Core.Weapons;

namespace BlockOps.Core.Tests.Weapons;

public class HeldWeaponTests
{
    private static readonly WeaponStats HeavyMachineGun = WeaponTuning.HeavyMachineGun;

    [Test]
    public void PickUp_WeaponAlreadyHeld_AddsItsRoundsUpToTheMaximum()
    {
        var weapon = new HeldWeapon(new GameEvents());
        weapon.PickUp(WeaponKind.HeavyMachineGun);
        weapon.UseRound();

        weapon.PickUp(WeaponKind.HeavyMachineGun);
        var second = weapon.Rounds;
        weapon.PickUp(WeaponKind.HeavyMachineGun);
        var third = weapon.Rounds;

        Assert.That((second, third), Is.EqualTo(((2 * HeavyMachineGun.CrateRounds) - 1, HeavyMachineGun.MaxRounds)));
    }

    [Test]
    public void UseRound_TheLastOne_GoesBackToThePistolAndSaysSo()
    {
        var events = new GameEvents();
        var weapon = new HeldWeapon(events);
        weapon.PickUp(WeaponKind.HeavyMachineGun);
        var weapons = new List<WeaponKind>();
        var rounds = new List<int?>();
        events.WeaponChanged += weapons.Add;
        events.AmmoChanged += rounds.Add;

        for (var shot = 0; shot < HeavyMachineGun.CrateRounds; shot++)
        {
            weapon.UseRound();
        }

        using (Assert.EnterMultipleScope())
        {
            Assert.That(weapon.Kind, Is.EqualTo(WeaponKind.Pistol));
            Assert.That(weapons, Is.EqualTo(new[] { WeaponKind.Pistol }));
            Assert.That(rounds, Has.Count.EqualTo(HeavyMachineGun.CrateRounds));
            Assert.That(rounds[^1], Is.Null);
        }
    }
}
