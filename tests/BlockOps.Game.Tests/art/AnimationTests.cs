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
            from torso in new[]
            {
                TrooperAnimations.Torso(action, aim, crouching),
                TrooperAnimations.LongGunTorso(WeaponKind.Shotgun, action, aim, crouching),
                TrooperAnimations.LongGunTorso(WeaponKind.Flamethrower, action, aim, crouching),
                TrooperAnimations.LongGunTorso(WeaponKind.RocketLauncher, action, aim, crouching),
            }
            select torso;
        var heavyTorsoAnimations =
            from action in Enum.GetValues<ArmsAction>()
            from angle in Enumerable.Range(-90, 181)
            from crouching in Both
            select TrooperAnimations.HeavyTorso(action, angle, crouching);

        var missing = Missing(player, "%Legs", Enum.GetValues<LegsPose>().Select(TrooperAnimations.Legs))
            .Concat(Missing(player, "%Torso", torsoAnimations.Concat(heavyTorsoAnimations)))
            .Concat(Missing(player, "%DeadLook", [TrooperAnimations.Die]));

        AssertNone(missing);
    }

    [TestCase(Rifleman.ScenePath)]
    [TestCase(KnifeRusher.ScenePath)]
    [TestCase(BazookaTrooper.ScenePath)]
    [TestCase(Paratrooper.ScenePath)]
    public void FootSoldier_EveryAnimationItShows_IsInItsFrames(string scenePath)
    {
        var soldier = Instantiate(GD.Load<PackedScene>(scenePath));

        // Only the Paratrooper drops in.
        var bodyAnimations =
            from phase in Enum.GetValues<FootSoldierPhase>()
            where phase != FootSoldierPhase.Descent || soldier is Paratrooper
            from moving in Both
            from airborne in Both
            select FootSoldierAnimations.Body(phase, moving, airborne);

        var missing = Missing(soldier, "%Body", bodyAnimations)
            .Concat(Missing(soldier, "%DeadLook", [FootSoldierAnimations.Die]));

        AssertNone(missing);
    }

    [TestCase]
    public void Parachute_TheHeapItFallsIn_IsInItsFrames()
    {
        var paratrooper = Instantiate(GD.Load<PackedScene>(Paratrooper.ScenePath));

        AssertNone(Missing(paratrooper, "%Parachute", [Parachute.Heap]));
    }

    [TestCase]
    public void Bullet_EveryShootersShotLook_IsInItsFrames()
    {
        var bullet = Instantiate(GD.Load<PackedScene>(Bullet.ScenePath));
        var shotLooks = new[] { Player.ScenePath, Rifleman.ScenePath }
            .Select(shooter => Instantiate(GD.Load<PackedScene>(shooter)))
            .SelectMany(shooter => shooter.FindChildren("*", owned: false).OfType<BulletPool>())
            .Select(pool => pool.ShotLook);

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
        var wrong =
            from scene in GameScenes.All()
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
