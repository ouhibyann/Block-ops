using Godot;

namespace BlockOps.Game;

/// <summary>Temporary start screen: proves the project boots, shows the build version and starts on jump.</summary>
public partial class Boot : Control
{
    public const string ScenePath = "res://boot/Boot.tscn";

    /// <summary>Scene that pressing jump opens.</summary>
    public const string StartScenePath = "res://training/TrainingGround.tscn";

    public override void _Ready()
    {
        var version = ProjectSettings.GetSetting("application/config/version").AsString();
        GetNode<Label>("%Version").Text = $"v{version}";
        GD.Print($"Block Ops v{version} started (Godot {Engine.GetVersionInfo()["string"]}, .NET {System.Environment.Version})");
    }

    public override void _UnhandledInput(InputEvent @event)
    {
        if (@event.IsActionPressed(InputActions.Jump))
        {
            GetViewport().SetInputAsHandled();
            GetTree().ChangeSceneToFile(StartScenePath);
        }
    }
}
