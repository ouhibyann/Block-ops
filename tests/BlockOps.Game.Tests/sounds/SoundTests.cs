using System.Collections.Generic;
using System.Linq;
using GdUnit4;
using Godot;
using static GdUnit4.Assertions;

namespace BlockOps.Game.Tests;

/// <summary>
/// The sound players of the game play its sounds on the effects bus, and each sound in its folder is played. A sound
/// stops as soon as its player is freed, so the sounds of nodes that free themselves end first.
/// </summary>
[TestSuite]
[RequireGodotRuntime]
public class SoundTests
{
    private const string SoundsFolder = "res://sounds";
    private const string EffectsBus = "SFX";

    /// <summary>
    /// Covers the scenes the game makes, and the scenes they instance. Godot plays a sound for a bus it lacks on the
    /// Master bus, so the bus must be in the game's bus layout too.
    /// </summary>
    [TestCase]
    public void Scenes_EverySoundPlayer_PlaysASoundOnTheEffectsBus()
    {
        var wrong =
            from player in SoundPlayers()
            where player.Stream is null || player.Bus != EffectsBus
            select $"{player.Where}: {player.Stream?.ResourcePath ?? "no sound"} on {player.Bus}";

        AssertInt(AudioServer.GetBusIndex(EffectsBus)).IsGreaterEqual(0);
        AssertNone(wrong);
    }

    [TestCase]
    public void Sounds_EveryOneInTheFolder_IsPlayedInAScene()
    {
        var played = SoundPlayers().SelectMany(player => Files(player.Stream)).ToHashSet();
        var sounds = SoundFiles(SoundsFolder).ToList();

        AssertInt(sounds.Count).IsGreater(0);
        AssertNone(sounds.Where(sound => !played.Contains(sound)));
    }

    [TestCase]
    public void RiflemanDeathCry_EndsWithinTheCorpseTime()
    {
        var rifleman = Instantiate(Rifleman.ScenePath);

        // The body frees its cry with it once the corpse time is over.
        var cry = rifleman.GetNode<AudioStreamPlayer2D>("%DeathSound").Stream.GetLength();

        AssertFloat(cry).IsLessEqual(FootSoldier.CorpseTime);
    }

    [TestCase]
    public void BrickClatter_EndsBeforeTheBricksHaveFadedOut()
    {
        var bricks = Instantiate(Rifleman.ScenePath).GetNode<CpuParticles2D>("%Bricks");

        // A Rifleman's bricks free themselves, and their clatter, once they have all faded out.
        var clatter = bricks.GetNode<AudioStreamPlayer2D>("%ClatterSound").Stream.GetLength();

        AssertFloat(clatter).IsLessEqual(bricks.Lifetime);
    }

    private static Node Instantiate(string scenePath) => AutoFree(GD.Load<PackedScene>(scenePath).Instantiate())!;

    /// <summary>Fails with the list of what is <paramref name="wrong"/>, if anything.</summary>
    private static void AssertNone(IEnumerable<string> wrong) => AssertString(string.Join("; ", wrong)).IsEmpty();

    /// <summary>
    /// The sound players in the scenes the game makes, each where it plays: in its own scene, and in each scene that
    /// instances it, which may set it otherwise.
    /// </summary>
    private static IEnumerable<SoundPlayer> SoundPlayers()
    {
        foreach (var scene in GameScenes.All())
        {
            var root = AutoFree(scene.Instantiate())!;
            foreach (var node in root.FindChildren("*"))
            {
                var where = $"{scene.ResourcePath}: {root.GetPathTo(node)}";
                switch (node)
                {
                    case AudioStreamPlayer2D player:
                        yield return new SoundPlayer(where, player.Stream, player.Bus);
                        break;
                    case AudioStreamPlayer player:
                        yield return new SoundPlayer(where, player.Stream, player.Bus);
                        break;
                }
            }
        }
    }

    /// <summary>The sound files that <paramref name="stream"/> plays: its own, or those it picks from.</summary>
    private static IEnumerable<string> Files(AudioStream? stream) => stream switch
    {
        null => [],
        AudioStreamRandomizer picks => Enumerable.Range(0, picks.StreamsCount)
            .Select(index => picks.GetStream(index).ResourcePath),
        _ => [stream.ResourcePath],
    };

    /// <summary>The sound files in <paramref name="folder"/> and in its subfolders, nested or not.</summary>
    private static IEnumerable<string> SoundFiles(string folder)
    {
        // Lists the files as the project has them, before their import.
        foreach (var name in ResourceLoader.ListDirectory(folder))
        {
            if (name.EndsWith('/'))
            {
                foreach (var sound in SoundFiles($"{folder}/{name.TrimEnd('/')}"))
                {
                    yield return sound;
                }
            }
            else if (name.GetExtension() == "wav")
            {
                yield return $"{folder}/{name}";
            }
        }
    }

    private readonly record struct SoundPlayer(string Where, AudioStream? Stream, string Bus);
}
