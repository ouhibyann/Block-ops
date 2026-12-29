using System.Linq;
using System.Threading.Tasks;
using BlockOps.Core.Animals;
using BlockOps.Core.Combat;
using BlockOps.Core.Pickups;
using BlockOps.Core.Weapons;
using GdUnit4;
using Godot;
using static GdUnit4.Assertions;

namespace BlockOps.Game.Tests;

[TestSuite]
[RequireGodotRuntime]
[GodotExceptionMonitor]
public class AnimalCageTests
{
    [TestCase]
    public async Task Strike_SquirrelCage_FreesItOnceAndTheFoodAddsALife()
    {
        using var runner = ISceneRunner.Load<TestArena>(TestArena.ScenePath, autoFree: true);
        var arena = runner.Scene();
        var player = arena.AddPlayer(new Vector2(124, arena.FloorY));
        var lives = player.Life.Lives;
        var hud = arena.AddHud(player);
        var cage = GD.Load<PackedScene>(AnimalCage.ScenePath).Instantiate<AnimalCage>();
        cage.Plan = new CagePlan(0, Species.Squirrel, PickupKind.Food);
        arena.Spawn(cage, player.Position);
        var bars = cage.GetNode<Hurtbox>("%Hurtbox");
        var shot = new Hit(Attack.Shot, 1);
        bars.TakeHit(shot);
        var worn = cage.GetNode<AnimatedSprite2D>("%Bars").Animation;
        var before = hud.GetNode<Label>("%Rescues").Text;

        bars.TakeHit(shot);
        bars.TakeHit(shot);
        bars.TakeHit(shot);
        var drop = arena.GetChildren().OfType<Pickup>().Single();
        var taken = await PhysicsFrames.WaitUntil(() => player.Life.Lives > lives, 90);

        AssertString(worn).IsEqual("worn");
        AssertString(before).IsEqual("0/1");
        AssertString(hud.GetNode<Label>("%Rescues").Text).IsEqual("1/1");
        AssertObject(drop.Kind).IsEqual(PickupKind.Food);
        AssertBool(taken).IsTrue();
        AssertInt(player.Life.Lives).IsEqual(lives + 1);
        AssertInt(arena.Score.Total).IsEqual(0);
    }

    [TestCase]
    public async Task Reseed_AfterCombatDraws_RepeatsTheCagesAsEachScreenAppears()
    {
        using var runner = ISceneRunner.Load<TestArena>(TestArena.ScenePath, autoFree: true);
        var arena = runner.Scene();
        var player = arena.AddPlayer(new Vector2(40, arena.FloorY));
        var camera = arena.AddCamera(player, 768);
        var spots = new[] { new Vector2(120, arena.FloorY), new Vector2(200, arena.FloorY), new Vector2(300, arena.FloorY) };
        arena.Reseed(42);
        var here = arena.Spawn(new CageSpots { Spots = spots }, Vector2.Zero);
        var next = arena.Spawn(new CageSpots { Spots = spots }, new Vector2(384, 0));
        await PhysicsFrames.Wait(3);
        var plans = here.GetChildren().OfType<AnimalCage>().Select(cage => cage.Plan).ToArray();
        AssertInt(plans.Length).IsGreater(0);
        AssertInt(arena.Rescues.Total).IsEqual(plans.Length);
        AssertInt(next.GetChildCount()).IsEqual(0);

        arena.Reseed(42);
        arena.Random.NextDouble();
        await PhysicsFrames.Wait(4);
        var repeated = here.GetChildren().OfType<AnimalCage>().Select(cage => cage.Plan).ToArray();
        camera.JumpTo(384);
        await PhysicsFrames.Wait(3);

        AssertArray(repeated).ContainsExactly(plans);
        AssertInt(next.GetChildCount()).IsGreater(0);
        AssertInt(arena.Rescues.Total).IsEqual(plans.Length + next.GetChildCount());
    }
}
