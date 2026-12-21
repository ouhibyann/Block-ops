using System.Threading.Tasks;
using GdUnit4;
using Godot;
using static GdUnit4.Assertions;

namespace BlockOps.Game.Tests;

[TestSuite]
[RequireGodotRuntime]
public class BootTests
{
    private const string ScenePath = "res://boot/Boot.tscn";

    [TestCase]
    public void Ready_ShowsTheProjectVersion()
    {
        // Loading the scene adds it to the tree, which runs _Ready.
        using var runner = ISceneRunner.Load<Boot>(ScenePath, autoFree: true);

        var version = ProjectSettings.GetSetting("application/config/version").AsString();
        AssertString(runner.Scene().GetNode<Label>("%Version").Text).IsEqual($"v{version}");
    }

    [TestCase(Timeout = 2000)]
    public async Task PressJump_OpensTheStartScene()
    {
        using var runner = ISceneRunner.Load<Boot>(ScenePath, autoFree: true);
        var tree = runner.Scene().GetTree();
        // The runner shows the scene in its own viewport, so the change has no current scene to replace.
        AssertObject(tree.CurrentScene).IsNull();
        var sceneChanged = tree.ToSignal(tree, SceneTree.SignalName.SceneChanged);

        runner.SimulateActionPress(InputActions.Jump);
        await sceneChanged;

        try
        {
            AssertString(tree.CurrentScene.SceneFilePath).IsEqual(Boot.StartScenePath);
        }
        finally
        {
            tree.UnloadCurrentScene();
        }
    }
}
