using System.Globalization;
using System.Threading.Tasks;
using BlockOps.Core.Weapons;
using GdUnit4;
using Godot;
using static GdUnit4.Assertions;

namespace BlockOps.Game.Tests;

[TestSuite]
[RequireGodotRuntime]
public class HudTests
{
    private const float StartX = 100;

    [TestCase]
    public void AddHud_AfterThePlayAlreadyChangedThem_ShowsTheCurrentValues()
    {
        using var runner = ISceneRunner.Load<TestArena>(TestArena.ScenePath, autoFree: true);
        var arena = runner.Scene();
        var player = AddPlayer(arena);
        player.Life.TakeHit();
        player.Grenades.Take();
        player.Weapon.PickUp(WeaponKind.HeavyMachineGun);
        arena.RunTimer.Step(61);
        arena.Events.RaiseEnemyKilled(100);

        var hud = arena.AddHud(player);

        AssertString(Text(hud, "%Lives")).IsEqual("2");
        AssertBool(hud.GetNode<CanvasItem>("%HeavyMachineGun").Visible).IsTrue();
        AssertBool(hud.GetNode<CanvasItem>("%Pistol").Visible).IsFalse();
        AssertString(Text(hud, "%Ammo")).IsEqual("200");
        AssertString(Text(hud, "%Grenades")).IsEqual("9");
        AssertString(Text(hud, "%RunTime")).IsEqual("1:01");
        AssertString(Text(hud, "%Score")).IsEqual("0000100");
    }

    [TestCase]
    public void RaiseEvents_OfTheLevel_ShowTheNewValuesAtOnce()
    {
        using var runner = ISceneRunner.Load<TestArena>(TestArena.ScenePath, autoFree: true);
        var arena = runner.Scene();
        var hud = arena.AddHud(AddPlayer(arena));

        arena.Events.RaiseLivesChanged(1);
        arena.Events.RaiseAmmoChanged(200);
        arena.Events.RaiseGrenadesChanged(7);
        arena.Events.RaiseRunTimeChanged(75);
        arena.Events.RaiseScoreChanged(1234);

        AssertString(Text(hud, "%Lives")).IsEqual("1");
        AssertString(Text(hud, "%Ammo")).IsEqual("200");
        AssertString(Text(hud, "%Grenades")).IsEqual("7");
        AssertString(Text(hud, "%RunTime")).IsEqual("1:15");
        AssertString(Text(hud, "%Score")).IsEqual("0001234");
    }

    [TestCase]
    public void RaiseAmmoChanged_WithoutRounds_ShowsUnlimitedAmmo()
    {
        using var runner = ISceneRunner.Load<TestArena>(TestArena.ScenePath, autoFree: true);
        var arena = runner.Scene();
        var hud = arena.AddHud(AddPlayer(arena));
        arena.Events.RaiseAmmoChanged(30);

        arena.Events.RaiseAmmoChanged(null);

        AssertString(Text(hud, "%Ammo")).IsEqual(Hud.Unlimited);
    }

    [TestCase]
    public async Task PressGrenade_ShowsOneGrenadeLess()
    {
        using var runner = ISceneRunner.Load<TestArena>(TestArena.ScenePath, autoFree: true);
        var arena = runner.Scene();
        var hud = arena.AddHud(AddPlayer(arena));
        await PhysicsFrames.Wait(2);

        runner.SimulateActionPress(InputActions.Grenade);
        await PhysicsFrames.Wait(10);

        AssertString(Text(hud, "%Grenades"))
            .IsEqual((WeaponTuning.GrenadesAtStart - 1).ToString(CultureInfo.InvariantCulture));
    }

    [TestCase]
    public async Task PlayASecond_ShowsTheRunTimeOfTheLevel()
    {
        using var runner = ISceneRunner.Load<TestArena>(TestArena.ScenePath, autoFree: true);
        var arena = runner.Scene();
        var hud = arena.AddHud(AddPlayer(arena));
        var atFirst = Text(hud, "%RunTime");

        // A second is 60 physics steps, and the arena started counting before the HUD came.
        var shown = await PhysicsFrames.WaitUntil(() => Text(hud, "%RunTime") == "0:01", 70);

        AssertString(atFirst).IsEqual("0:00");
        AssertBool(shown).IsTrue();
    }

    [TestCase]
    public void ScoreChanged_WhileOutOfTheTree_ShowsOnlyOnceBack()
    {
        using var runner = ISceneRunner.Load<TestArena>(TestArena.ScenePath, autoFree: true);
        var arena = runner.Scene();
        var hud = arena.AddHud(AddPlayer(arena));
        arena.RemoveChild(hud);

        arena.Events.RaiseEnemyKilled(100);
        var whileOut = Text(hud, "%Score");
        arena.AddChild(hud);

        AssertString(whileOut).IsEqual("0000000");
        AssertString(Text(hud, "%Score")).IsEqual("0000100");
    }

    private static Player AddPlayer(TestArena arena) => arena.AddPlayer(new Vector2(StartX, arena.FloorY));

    private static string Text(Hud hud, string label) => hud.GetNode<Label>(label).Text;
}
