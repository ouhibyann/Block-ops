using System.Collections.Generic;
using System.Linq;
using Godot;

namespace BlockOps.Game.Tests;

/// <summary>The scenes of the game, for the tests that go through them all.</summary>
public static class GameScenes
{
    /// <summary>
    /// The scenes the game makes: the start screen, the level it opens, the console it loads with them, the ones it
    /// adds as it runs, and every scene they instance, nested or not, each once.
    /// </summary>
    public static List<PackedScene> All() => WithTheScenesTheyInstance(
        Boot.ScenePath, Boot.StartScenePath, Player.ScenePath, Rifleman.ScenePath, KnifeRusher.ScenePath,
        BazookaTrooper.ScenePath, Paratrooper.ScenePath, ShieldTrooper.ScenePath, Grenadier.ScenePath, HeavyGunner.ScenePath,
        Bullet.ScenePath, Grenade.ScenePath, Rocket.ScenePath, AnimalCage.ScenePath, DebugConsole.ScenePath);

    /// <summary>The scenes at <paramref name="paths"/>, and every scene they instance, nested or not, each once.</summary>
    private static List<PackedScene> WithTheScenesTheyInstance(params string[] paths)
    {
        var scenes = new List<PackedScene>();
        var toVisit = new Queue<PackedScene>(paths.Select(GD.Load<PackedScene>));
        while (toVisit.TryDequeue(out var scene))
        {
            if (scenes.Any(visited => visited.ResourcePath == scene.ResourcePath))
            {
                continue;
            }

            scenes.Add(scene);
            var state = scene.GetState();
            for (var node = 0; node < state.GetNodeCount(); node++)
            {
                if (state.GetNodeInstance(node) is { } instanced)
                {
                    toVisit.Enqueue(instanced);
                }
            }
        }

        return scenes;
    }
}
