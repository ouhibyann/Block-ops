using System;
using System.Threading.Tasks;
using Godot;

namespace BlockOps.Game.Tests;

public static class SceneChange
{
    /// <summary>
    /// Runs <paramref name="act"/>, waits for the game to change scene, and returns the path of the new scene, which it
    /// unloads. The runner shows its scene in a viewport of its own, so the new one is the only current scene.
    /// </summary>
    public static async Task<string> PathAfter(Action act)
    {
        var tree = (SceneTree)Engine.GetMainLoop();
        var changed = tree.ToSignal(tree, SceneTree.SignalName.SceneChanged);

        act();
        await changed;

        var path = tree.CurrentScene.SceneFilePath;
        tree.UnloadCurrentScene();
        return path;
    }
}
