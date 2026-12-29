using BlockOps.Core.Animals;
using BlockOps.Core.Events;
using BlockOps.Core.Pickups;
using BlockOps.Core.Ports;
using BlockOps.Core.Tests.TestDoubles;
using NSubstitute;

namespace BlockOps.Core.Tests.Animals;

public class RescueRunTests
{
    [TestCaseSource(typeof(TestRandom), nameof(TestRandom.Seeds))]
    public void PlanScreen_SameSeed_RepeatsSpotsAnimalsAndRewardsRegardlessOfRescues(ulong seed)
    {
        var first = new RescueRun(TestRandom.Create(seed), new GameEvents());
        var second = new RescueRun(TestRandom.Create(seed), new GameEvents());

        foreach (var spots in new[] { 0, 1, 2, 4, 5, 3 })
        {
            var plans = first.PlanScreen(spots);
            foreach (var plan in plans)
            {
                first.Place(plan).Strike(CageBars.Strength);
            }

            Assert.That(second.PlanScreen(spots), Is.EqualTo(plans));
            Assert.That(plans.Count, Is.InRange(Math.Min(1, spots), Math.Min(2, spots)));
            Assert.That(plans.Select(plan => plan.Spot), Is.Unique);
            Assert.That(plans.All(plan => plan.Spot >= 0 && plan.Spot < spots), Is.True);
        }

        Assert.That(first.Freed, Is.EqualTo(first.Total));
        Assert.That(second.Total, Is.Zero);
    }

    [TestCase(0, 0, Species.Rabbit, PickupKind.HeavyMachineGun)]
    [TestCase(12, 1, Species.Rabbit, PickupKind.Shotgun)]
    [TestCase(24, 2, Species.Rabbit, PickupKind.Flamethrower)]
    [TestCase(37, 3, Species.Rabbit, PickupKind.RocketLauncher)]
    [TestCase(38, 0, Species.Raccoon, PickupKind.Ammo)]
    [TestCase(67, 0, Species.Raccoon, PickupKind.Ammo)]
    [TestCase(68, 0, Species.Bluebird, PickupKind.Gold)]
    [TestCase(93, 0, Species.Bluebird, PickupKind.Gold)]
    [TestCase(94, 0, Species.Squirrel, PickupKind.Food)]
    [TestCase(99, 0, Species.Squirrel, PickupKind.Food)]
    public void PlanScreen_WeightedDraw_PicksTheSpeciesAndItsReward(int roll, int crate, Species animal, PickupKind drop)
    {
        var run = WithDraws(roll, crate);

        var plan = run.PlanScreen(1).Single();

        Assert.That(plan, Is.EqualTo(new CagePlan(0, animal, drop)));
    }

    [Test]
    public void PlanScreen_ManyScreens_StopsAtTwoSquirrelsEvenIfNoneAreFreed()
    {
        var run = WithDraws(99, 0);

        var species = Enumerable.Range(0, 8).SelectMany(_ => run.PlanScreen(1)).Select(plan => plan.Species);

        Assert.That(species.Count(animal => animal == Species.Squirrel), Is.EqualTo(2));
    }

    [Test]
    public void Strike_AfterTwoPistolHits_OpensOnceAndCountsOneRescue()
    {
        var run = WithDraws(99, 0);
        var cage = run.Place(run.PlanScreen(1).Single());

        var rewards = Enumerable.Range(0, 4).Select(_ => cage.Strike(1)).ToArray();

        Assert.That(rewards, Is.EqualTo(new PickupKind?[] { null, null, PickupKind.Food, null }));
        Assert.That((run.Freed, run.Total), Is.EqualTo((1, 1)));
    }

    private static RescueRun WithDraws(int roll, int crate)
    {
        var random = Substitute.For<IRandom>();
        random.Next(1, 2).Returns(1);
        random.Next(0, 100).Returns(roll);
        random.Next(0, 4).Returns(crate);
        return new RescueRun(random, new GameEvents());
    }
}
