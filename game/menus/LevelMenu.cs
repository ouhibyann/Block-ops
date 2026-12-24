using Godot;

namespace BlockOps.Game;

/// <summary>
/// Screen over a level that stops the game while it is open, but goes on itself. The game goes on at the end of the
/// physics step after it closes, so that the button that closed it does nothing in the game: it doesn't make the
/// player jump or throw a grenade.
/// </summary>
public abstract partial class LevelMenu : CanvasLayer
{
    /// <summary>Goes back or quits: Escape, or the right face button of a gamepad.</summary>
    protected static readonly StringName Cancel = "ui_cancel";

    private bool _resumesTheGame;

    /// <summary>Whether the menu is open, over the game that it stops.</summary>
    public bool IsOpen => Visible;

    public override void _PhysicsProcess(double delta)
    {
        if (_resumesTheGame)
        {
            _resumesTheGame = false;
            GetTree().Paused = false;
        }
    }

    protected void Open()
    {
        Visible = true;
        _resumesTheGame = false;
        GetTree().Paused = true;
    }

    protected void Close()
    {
        Visible = false;
        _resumesTheGame = true;
    }

    /// <summary>Leaves the level for the start screen.</summary>
    protected void Quit()
    {
        var tree = GetTree();
        tree.Paused = false;
        tree.ChangeSceneToFile(Boot.ScenePath);
    }
}
