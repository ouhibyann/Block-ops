using System;
using System.Collections.Generic;
using System.Linq;
using BlockOps.Core.Animation;
using BlockOps.Core.Enemies;
using BlockOps.Core.Weapons;
using GdUnit4;
using Godot;
using static GdUnit4.Assertions;

namespace BlockOps.Game.Tests;

/// <summary>
/// The animations the game plays are in the sprite frames that play them. Godot shows none it lacks: a sprite told to
/// play one goes on showing the last, a scene that starts a sprite on one shows another, and one that autoplays it
/// shows nothing moving.
/// </summary>
[TestSuite]
[RequireGodotRuntime]
public class AnimationTests
{
    private static readonly bool[] Both = [false, true];

    [TestCase]
    public void Player_EveryAnimationItShows_IsInItsFrames()
    {
        var player = Instantiate(GD.Load<PackedScene>(Player.ScenePath));
        var torsoAnimations =
            from action in Enum.GetValues<ArmsAction>()
            from aim in Enum.GetValues<Aim>()
            from crouching in Both
            select TrooperAnimations.Torso(action, aim, crouching);

        var missing = Missing(player, "%Legs", Enum.GetValues<LegsPose>().Select(TrooperAnimations.Legs))
            .Concat(Missing(player, "%Torso", torsoAnimations))
            .Concat(Missing(player, "%DeadLook", [TrooperAnimations.Die]));

        AssertNone(missing);
    }

    [TestCase]
    public void Rifleman_EveryAnimationItShows_IsInItsFrames()
    {
        var rifleman = Instantiate(GD.Load<PackedScene>(Rifleman.ScenePath));
        var bodyAnimations =
            from phase in Enum.GetValues<RiflemanPhase>()
            from walking in Both
            select RiflemanAnimations.Body(phase, walking);

        var missing = Missing(rifleman, "%Body", bodyAnimations)
            .Concat(Missing(rifleman, "%DeadLook", [RiflemanAnimations.Die]));

        AssertNone(missing);
    }

    [TestCase]
    public void Bullet_EveryShootersShotLook_IsInItsFrames()
    {
        var bullet = Instantiate(GD.Load<PackedScene>(Bullet.ScenePath));
        var shotLooks = new[] { Player.ScenePath, Rifleman.ScenePath }
            .Select(shooter => Instantiate(GD.Load<PackedScene>(shooter)).GetNode<BulletPool>("%Bullets").ShotLook);

        AssertNone(Missing(bullet, "%Shot", shotLooks));
    }

    /// <summary>
    /// Covers the scenes the game makes, and the scenes they instance, such as the muzzle flash, which plays the
    /// animation it starts on. Godot replaces a name the frames lack once it loads the scene, so the names are read
    /// from the scene files.
    /// </summary>
    [TestCase]
    public void Scenes_EveryAnimationTheyStartOnOrAutoplay_IsInItsSpritesFrames()
    {
        var scenes = WithTheScenesTheyInstance(
            Boot.StartScenePath, Player.ScenePath, Rifleman.ScenePath, Bullet.ScenePath, Grenade.ScenePath);

        var wrong =
            from scene in scenes
            let root = Instantiate(scene)
            from named in AnimationsNamedIn(scene)
            let sprite = root.GetNode(named.Sprite) as AnimatedSprite2D
            where sprite is not null
            // A sprite set to an animation before its frames shows another too.
            where !sprite.SpriteFrames.HasAnimation(named.Animation)
                || sprite.Get(named.Property).AsString() != named.Animation
            select $"{scene.ResourcePath}: {named.Sprite} {named.Property} {named.Animation}";

        AssertNone(wrong);
    }

    private static Node Instantiate(PackedScene scene) => AutoFree(scene.Instantiate())!;

    /// <summary>Fails with the list of what is <paramref name="wrong"/>, if anything.</summary>
    private static void AssertNone(IEnumerable<string> wrong) => AssertString(string.Join("; ", wrong)).IsEmpty();

    /// <summary>
    /// The <paramref name="animations"/> missing from the frames of the sprite at <paramref name="sprite"/> in
    /// <paramref name="scene"/>.
    /// </summary>
    private static IEnumerable<string> Missing(Node scene, string sprite, IEnumerable<StringName> animations)
    {
        var frames = scene.GetNode<AnimatedSprite2D>(sprite).SpriteFrames;
        return animations
            .Select(animation => (string)animation)
            .Distinct()
            .Where(animation => !frames.HasAnimation(animation))
            .Select(animation => $"{sprite} {animation}");
    }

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

    /// <summary>
    /// The animations that <paramref name="scene"/> names in its file, as its nodes' <c>animation</c> or
    /// <c>autoplay</c>: the ones its animated sprites start on and autoplay.
    /// </summary>
    private static IEnumerable<(NodePath Sprite, string Property, string Animation)> AnimationsNamedIn(
        PackedScene scene)
    {
        var state = scene.GetState();
        for (var node = 0; node < state.GetNodeCount(); node++)
        {
            for (var property = 0; property < state.GetNodePropertyCount(node); property++)
            {
                var name = (string)state.GetNodePropertyName(node, property);
                if (name == "animation" || name == "autoplay")
                {
                    yield return (state.GetNodePath(node), name, state.GetNodePropertyValue(node, property).AsString());
                }
            }
        }
    }
}
