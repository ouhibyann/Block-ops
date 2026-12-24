using System;
using System.Threading.Tasks;
using GdUnit4;
using Godot;
using static GdUnit4.Assertions;

namespace BlockOps.Game.Tests;

[TestSuite]
[RequireGodotRuntime]
public class BootTests
{
    [TestCase]
    public void Ready_ShowsTheProjectVersion()
    {
        // Loading the scene adds it to the tree, which runs _Ready.
        using var runner = ISceneRunner.Load<Boot>(Boot.ScenePath, autoFree: true);

        var version = ProjectSettings.GetSetting("application/config/version").AsString();
        AssertString(runner.Scene().GetNode<Label>("%Version").Text).IsEqual($"v{version}");
    }

    [TestCase(Timeout = 2000)]
    public async Task PressJump_OpensTheStartScene()
    {
        await AssertPressOpensTheStartScene(runner => runner.SimulateActionPress(InputActions.Jump));
    }

    [TestCase(Timeout = 2000)]
    public async Task PressSpace_OpensTheStartScene()
    {
        await AssertPressOpensTheStartScene(runner => runner.SimulateKeyPress(Key.Space));
    }

    private static async Task AssertPressOpensTheStartScene(Action<ISceneRunner> press)
    {
        using var runner = ISceneRunner.Load<Boot>(Boot.ScenePath, autoFree: true);

        var opened = await SceneChange.PathAfter(() => press(runner));

        AssertString(opened).IsEqual(Boot.StartScenePath);
    }
}
