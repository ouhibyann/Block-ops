using System;
using System.Collections.Generic;
using Godot;

namespace BlockOps.Game.Tests;

/// <summary>
/// Logs the sounds that a sound player plays. It checks the player at the end of each physics step, once every other
/// node has processed the step, so it catches a sound in the step it is played, however short the sound and however
/// late the next step comes. Each play counts, even one that cuts the last sound short: each makes a new playback. It
/// stops once the sound player is freed.
/// </summary>
public partial class SoundLog : Node
{
    private readonly List<string> _plays = [];
    private Node _sound = null!;
    private Func<ulong> _latestPlayback = () => 0;
    private Func<object?> _cue = () => null;
    private ulong _lastPlayback;
    private string _lastCue = "";

    public SoundLog()
    {
        // Each physics step processes the nodes in the order of their priority, the lowest first.
        ProcessPhysicsPriority = int.MaxValue;
    }

    /// <summary>
    /// One entry for each sound played, in order: how the cue went over the step of the sound, as "before -> after",
    /// from the end of the step before to the end of the step of the sound.
    /// </summary>
    public IReadOnlyList<string> Plays => _plays;

    /// <summary>
    /// Adds to <paramref name="parent"/> a log of the sounds that <paramref name="sound"/>, a sound player, plays from
    /// the current step on, with <paramref name="cue"/> around each, if given.
    /// </summary>
    public static SoundLog Add(Node parent, Node sound, Func<object?>? cue = null)
    {
        Func<ulong> latestPlayback = sound switch
        {
            AudioStreamPlayer2D player => () => player.HasStreamPlayback() ? player.GetStreamPlayback().GetInstanceId() : 0,
            AudioStreamPlayer player => () => player.HasStreamPlayback() ? player.GetStreamPlayback().GetInstanceId() : 0,
            _ => throw new ArgumentException($"{sound.Name} is not a sound player.", nameof(sound)),
        };
        var log = new SoundLog { _sound = sound, _latestPlayback = latestPlayback, _cue = cue ?? (() => null) };
        parent.AddChild(log);
        return log;
    }

    public override void _Ready()
    {
        _lastPlayback = _latestPlayback();
        _lastCue = Describe(_cue());
    }

    public override void _PhysicsProcess(double delta)
    {
        if (!IsInstanceValid(_sound))
        {
            SetPhysicsProcess(false);
            return;
        }

        var playback = _latestPlayback();
        var cue = Describe(_cue());
        if (playback != 0 && playback != _lastPlayback)
        {
            _plays.Add($"{_lastCue} -> {cue}");
        }

        _lastPlayback = playback;
        _lastCue = cue;
    }

    private static string Describe(object? cue) => cue?.ToString() ?? "";
}
