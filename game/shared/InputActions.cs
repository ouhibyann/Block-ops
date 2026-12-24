using System.Collections.Generic;
using Godot;

namespace BlockOps.Game;

/// <summary>Names of the input actions declared in <c>project.godot</c> (keyboard and gamepad bindings).</summary>
public static class InputActions
{
    public static readonly StringName MoveLeft = "move_left";
    public static readonly StringName MoveRight = "move_right";
    public static readonly StringName MoveUp = "move_up";
    public static readonly StringName MoveDown = "move_down";
    public static readonly StringName Jump = "jump";
    public static readonly StringName Shoot = "shoot";
    public static readonly StringName Grenade = "grenade";
    public static readonly StringName Special = "special";
    public static readonly StringName Pause = "pause";

    /// <summary>Opens and closes the debug console, in development builds: F1, with no gamepad binding.</summary>
    public static readonly StringName ToggleConsole = "toggle_console";

    public static IReadOnlyList<StringName> All { get; } =
        [MoveLeft, MoveRight, MoveUp, MoveDown, Jump, Shoot, Grenade, Special, Pause, ToggleConsole];
}
