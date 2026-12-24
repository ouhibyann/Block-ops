using BlockOps.Core.Debugging;
using BlockOps.Core.Weapons;

namespace BlockOps.Core.Tests.Debugging;

public class CommandParserTests
{
    private readonly CommandParser _parser = new(weapons: ["pistol", "Shotgun"], enemies: ["rifleman"]);

    private static IEnumerable<TestCaseData> CommandLines()
    {
        yield return new TestCaseData("god", new ConsoleCommand.God());
        yield return new TestCaseData("give pistol", new ConsoleCommand.Give("pistol"));
        yield return new TestCaseData("give shotgun", new ConsoleCommand.Give("shotgun"));
        yield return new TestCaseData("ammo", new ConsoleCommand.Ammo());
        yield return new TestCaseData("grenades 0", new ConsoleCommand.Grenades(0));
        yield return new TestCaseData(
            $"grenades {WeaponTuning.MaxGrenades}", new ConsoleCommand.Grenades(WeaponTuning.MaxGrenades));
        yield return new TestCaseData("lives 1", new ConsoleCommand.Lives(1));
        yield return new TestCaseData($"lives {CommandParser.MaxLives}", new ConsoleCommand.Lives(CommandParser.MaxLives));
        yield return new TestCaseData("warp 1", new ConsoleCommand.Warp(1));
        yield return new TestCaseData("warp 12", new ConsoleCommand.Warp(12));
        yield return new TestCaseData("spawn rifleman", new ConsoleCommand.Spawn("rifleman"));
        yield return new TestCaseData("kill_all", new ConsoleCommand.KillAll());
        yield return new TestCaseData("seed", new ConsoleCommand.Seed(null));
        yield return new TestCaseData("seed 18446744073709551615", new ConsoleCommand.Seed(ulong.MaxValue));
        yield return new TestCaseData("timescale 0.5", new ConsoleCommand.TimeScale(0.5f));
        yield return new TestCaseData("timescale 0,5", new ConsoleCommand.TimeScale(0.5f));
        yield return new TestCaseData("timescale 0.1", new ConsoleCommand.TimeScale(CommandParser.MinTimeScale));
        yield return new TestCaseData("timescale 4", new ConsoleCommand.TimeScale(CommandParser.MaxTimeScale));
        yield return new TestCaseData("help", new ConsoleCommand.Help());
        yield return new TestCaseData("  GIVE   Pistol ", new ConsoleCommand.Give("pistol"));
        yield return new TestCaseData("Kill_All", new ConsoleCommand.KillAll());
    }

    [TestCaseSource(nameof(CommandLines))]
    public void TryParse_ACommand_ReadsIt(string line, ConsoleCommand expected)
    {
        var parsed = _parser.TryParse(line, out var command, out var error);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(parsed, Is.True);
            Assert.That(command, Is.EqualTo(expected));
            Assert.That(error, Is.Null);
        }
    }

    [TestCase("god now", "god")]
    [TestCase("give", "give <pistol|shotgun>")]
    [TestCase("give rocket", "give <pistol|shotgun>")]
    [TestCase("give pistol shotgun", "give <pistol|shotgun>")]
    [TestCase("ammo 5", "ammo")]
    [TestCase("grenades", "grenades <0-20>")]
    [TestCase("grenades 21", "grenades <0-20>")]
    [TestCase("grenades -1", "grenades <0-20>")]
    [TestCase("grenades 1.5", "grenades <0-20>")]
    [TestCase("grenades ten", "grenades <0-20>")]
    [TestCase("lives 0", "lives <1-9>")]
    [TestCase("lives 10", "lives <1-9>")]
    [TestCase("warp 0", "warp <screen>")]
    [TestCase("warp 99999999999", "warp <screen>")]
    [TestCase("spawn dragon", "spawn <rifleman>")]
    [TestCase("kill_all now", "kill_all")]
    [TestCase("seed -1", "seed [number]")]
    [TestCase("seed 1 2", "seed [number]")]
    [TestCase("timescale", "timescale <0.1-4>")]
    [TestCase("timescale 0", "timescale <0.1-4>")]
    [TestCase("timescale 0.05", "timescale <0.1-4>")]
    [TestCase("timescale 4.5", "timescale <0.1-4>")]
    [TestCase("timescale -1", "timescale <0.1-4>")]
    [TestCase("timescale NaN", "timescale <0.1-4>")]
    [TestCase("timescale 1e1", "timescale <0.1-4>")]
    [TestCase("help me", "help")]
    public void TryParse_ACommandWithWrongArguments_SaysHowToTypeIt(string line, string usage)
    {
        var parsed = _parser.TryParse(line, out var command, out var error);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(parsed, Is.False);
            Assert.That(command, Is.Null);
            Assert.That(error, Is.EqualTo($"usage: {usage}"));
        }
    }

    [Test]
    public void TryParse_AnUnknownCommand_SaysToTypeHelp()
    {
        var parsed = _parser.TryParse("Fly away", out var command, out var error);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(parsed, Is.False);
            Assert.That(command, Is.Null);
            Assert.That(error, Is.EqualTo($"unknown command fly: {CommandParser.NoCommand}"));
        }
    }

    [TestCase("")]
    [TestCase("   ")]
    public void TryParse_ABlankLine_SaysToTypeHelp(string line)
    {
        var parsed = _parser.TryParse(line, out _, out var error);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(parsed, Is.False);
            Assert.That(error, Is.EqualTo(CommandParser.NoCommand));
        }
    }
}
