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
        using var runner = ISceneRunner.Load<Boot>("res://boot/Boot.tscn", autoFree: true);

        var version = ProjectSettings.GetSetting("application/config/version").AsString();
        AssertString(runner.Scene().GetNode<Label>("%Version").Text).IsEqual($"v{version}");
    }
}
