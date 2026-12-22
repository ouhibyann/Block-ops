using System.Threading.Tasks;
using GdUnit4;

namespace BlockOps.Game.Tests;

public static class PhysicsFrames
{
    /// <summary>
    /// Waits for the start of the <paramref name="count"/>th next physics step (60 per second of game time), before
    /// any node processes it.
    /// </summary>
    public static async Task Wait(int count)
    {
        for (var i = 0; i < count; i++)
        {
            await ISceneRunner.SyncPhysicsFrame;
        }
    }

    /// <summary>
    /// Waits until Godot has run the physics steps of the current frame. Actions pressed next arrive between two
    /// steps, as a player's do, and count from the next step both as held and as just pressed.
    /// </summary>
    public static async Task WaitUntilBetweenSteps() => await ISceneRunner.SyncProcessFrame;
}
