using System.Threading.Tasks;
using GdUnit4;

namespace BlockOps.Game.Tests;

public static class PhysicsFrames
{
    /// <summary>Waits until Godot has run <paramref name="count"/> physics steps (60 per second of game time).</summary>
    public static async Task Wait(int count)
    {
        for (var i = 0; i < count; i++)
        {
            await ISceneRunner.SyncPhysicsFrame;
        }
    }
}
