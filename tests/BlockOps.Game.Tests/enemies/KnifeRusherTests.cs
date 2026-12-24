using System.Threading.Tasks;
using GdUnit4;
using Godot;
using static GdUnit4.Assertions;

namespace BlockOps.Game.Tests;

[TestSuite]
[RequireGodotRuntime]
public class KnifeRusherTests
{
    private const float PlayerX = 192;

    /// <summary>Where a Knife-rusher starts from, about a second away from the player.</summary>
    private const float StartX = 300;

    [TestCase]
    public async Task Assault_PlayerStandsStill_RaisesItsBladeThenKillsHim()
    {
        using var runner = ISceneRunner.Load<TestArena>(TestArena.ScenePath, autoFree: true);
        var arena = runner.Scene();
        var player = arena.AddPlayer(new Vector2(PlayerX, arena.FloorY));
        var rusher = arena.AddAttacker<KnifeRusher>(KnifeRusher.ScenePath, new Vector2(StartX, arena.FloorY));
        string PlayerState() => player.Life.IsDead ? "dead" : "alive";
        var draws = SoundLog.Add(arena, rusher.GetNode("%DrawSound"), PlayerState);

        var killed = await PhysicsFrames.WaitUntil(() => player.Life.IsDead, 150);

        AssertBool(killed).IsTrue();
        AssertArray(draws.Plays).ContainsExactly("alive -> alive");
    }

    [TestCase]
    public async Task Assault_PlayerOnAPlatform_LeapsUpAndKillsHim()
    {
        const float storey = 48;
        using var runner = ISceneRunner.Load<TestArena>(TestArena.ScenePath, autoFree: true);
        var arena = runner.Scene();
        arena.AddPlatform(new Rect2(PlayerX - 48, arena.FloorY - storey, 96, 8));
        var player = arena.AddPlayer(new Vector2(PlayerX, arena.FloorY - storey));
        var rusher = arena.AddAttacker<KnifeRusher>(KnifeRusher.ScenePath, new Vector2(StartX, arena.FloorY));

        var killed = await PhysicsFrames.WaitUntil(() => player.Life.IsDead, 240);

        AssertBool(killed).IsTrue();
        AssertFloat(rusher.GlobalPosition.Y).IsEqualApprox(arena.FloorY - storey, 1);
    }
}
