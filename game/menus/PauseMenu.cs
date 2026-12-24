using Godot;

namespace BlockOps.Game;

/// <summary>
/// The pause menu of a level. Escape, P or Start opens it, unless something else already stops the game, and closes it,
/// as its Resume button does. Its Quit button leaves the level.
/// </summary>
public partial class PauseMenu : LevelMenu
{
    public const string ScenePath = "res://menus/PauseMenu.tscn";

    private Button _resume = null!;

    public override void _Ready()
    {
        _resume = GetNode<Button>("%Resume");
        _resume.Pressed += Close;
        GetNode<Button>("%Quit").Pressed += Quit;
    }

    public override void _UnhandledInput(InputEvent @event)
    {
        if (IsOpen && (@event.IsActionPressed(InputActions.Pause) || @event.IsActionPressed(Cancel)))
        {
            Close();
        }
        else if (!GetTree().Paused && @event.IsActionPressed(InputActions.Pause))
        {
            Open();
            _resume.GrabFocus();
        }
        else
        {
            return;
        }

        GetViewport().SetInputAsHandled();
    }
}
