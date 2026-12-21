using Godot;

namespace BlockOps.Game;

/// <summary>Temporary start screen: proves the project boots and shows the build version.</summary>
public partial class Boot : Control
{
    public override void _Ready()
    {
        var version = ProjectSettings.GetSetting("application/config/version").AsString();
        GetNode<Label>("%Version").Text = $"v{version}";
        GD.Print($"Block Ops v{version} started (Godot {Engine.GetVersionInfo()["string"]}, .NET {System.Environment.Version})");
    }
}
