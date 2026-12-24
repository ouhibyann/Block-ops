using System.Globalization;
using BlockOps.Core.Combat;
using BlockOps.Core.Events;
using Godot;

namespace BlockOps.Game;

/// <summary>
/// Shows once the player has lost his last life, on <see cref="GameEvents.GameOver"/>. While the
/// <see cref="ContinueOffer"/> has a continue left, it counts down the seconds to take it, with a beep each: jump, shoot
/// or Start takes it, and Escape leaves the level, as the end of the countdown does. With none left, any of them leaves
/// the level.
/// </summary>
public partial class GameOverScreen : LevelMenu
{
    public const string ScenePath = "res://menus/GameOverScreen.tscn";

    private ContinueOffer _offer = null!;
    private Control _countdown = null!;
    private Label _seconds = null!;
    private Label _left = null!;
    private Label _prompt = null!;
    private AudioStreamPlayer _beep = null!;

    /// <summary>The player who goes on with a continue. The level scene sets it.</summary>
    [Export]
    public Player Player { get; set; } = null!;

    /// <summary>Continues in the level, or null when they never run out. Set it before the screen is ready.</summary>
    public int? Continues { get; set; } = LifeTuning.ContinuesAtStart;

    public override void _Ready()
    {
        _countdown = GetNode<Control>("%Countdown");
        _seconds = GetNode<Label>("%Seconds");
        _left = GetNode<Label>("%Left");
        _prompt = GetNode<Label>("%Prompt");
        _beep = GetNode<AudioStreamPlayer>("%Beep");
        _offer = new ContinueOffer(Continues);
        Level.EventsOf(this).GameOver += OnGameOver;
    }

    public override void _PhysicsProcess(double delta)
    {
        base._PhysicsProcess(delta);
        if (!_offer.IsOpen)
        {
            // Still counts the time before an answer counts.
            _offer.Step((float)delta);
            return;
        }

        var seconds = _offer.Seconds;
        _offer.Step((float)delta);
        if (!_offer.IsOpen)
        {
            Quit();
        }
        else if (_offer.Seconds != seconds)
        {
            ShowSeconds();
        }
    }

    public override void _UnhandledInput(InputEvent @event)
    {
        if (!IsOpen)
        {
            return;
        }

        // Escape is a pause key too, so it comes first.
        var quits = @event.IsActionPressed(Cancel);
        if (!quits
            && !@event.IsActionPressed(InputActions.Jump)
            && !@event.IsActionPressed(InputActions.Shoot)
            && !@event.IsActionPressed(InputActions.Pause))
        {
            return;
        }

        GetViewport().SetInputAsHandled();
        if (!_offer.TakesAnswers)
        {
            return;
        }

        if (quits || !_offer.IsOpen)
        {
            Quit();
        }
        else
        {
            _offer.Take();
            Player.Life.Continue();
            Close();
        }
    }

    private void OnGameOver()
    {
        Open();
        _offer.Open();
        _countdown.Visible = _offer.IsOpen;
        _prompt.Text = _offer.IsOpen ? "Space to continue, Esc to quit" : "Press Space";
        if (_offer.IsOpen)
        {
            _left.Text = $"Continues left: {_offer.Left?.ToString(CultureInfo.InvariantCulture) ?? Hud.Unlimited}";
            ShowSeconds();
        }
    }

    private void ShowSeconds()
    {
        _seconds.Text = _offer.Seconds.ToString(CultureInfo.InvariantCulture);
        _beep.Play();
    }
}
