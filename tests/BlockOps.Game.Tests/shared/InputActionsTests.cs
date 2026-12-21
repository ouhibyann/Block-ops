using System;
using System.Linq;
using GdUnit4;
using Godot;
using static GdUnit4.Assertions;

namespace BlockOps.Game.Tests;

[TestSuite]
[RequireGodotRuntime]
public class InputActionsTests
{
    [TestCase]
    public void All_MatchesTheActionsOfTheInputMap()
    {
        // Godot's built-in ui_* actions are not game actions.
        var mapped = InputMap.GetActions()
            .Select(action => action.ToString())
            .Where(name => !name.StartsWith("ui_", StringComparison.Ordinal))
            .ToArray();

        AssertArray(mapped).ContainsExactlyInAnyOrder(InputActions.All.Select(action => action.ToString()).ToArray());
    }
}
