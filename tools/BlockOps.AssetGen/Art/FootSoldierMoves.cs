namespace BlockOps.AssetGen.Art;

/// <summary>
/// How the enemies on foot move alike, whatever they carry: the speeds of their animations, their legs, and how their
/// bodies ride on them.
/// </summary>
internal static class FootSoldierMoves
{
    // Speeds, in frames a second. The walk matches the patrol speed: a foot on the ground keeps still.
    public const double IdleSpeed = 2;
    public const double WalkSpeed = 7;
    public const double RunSpeed = 12;
    public const double AlertSpeed = 8;
    public const double ActionSpeed = 10;
    public const double DieSpeed = 12;

    /// <summary>How far they bend forward on the run, in degrees.</summary>
    public const double RunLean = 20;

    public static readonly (LegPose Near, LegPose Far) Standing = (new(5), new(-5));

    /// <summary>Rows the upper body rides up by at each frame of <c>walk</c>: up as a foot passes under it.</summary>
    public static readonly int[] WalkBob = [0, -1, 0, 0, -1, 0];

    /// <summary>Rows the upper body rides up by at each frame of <c>run</c>: up as they push off.</summary>
    public static readonly int[] RunBob = [0, 0, -1, 0, 0, -1];

    /// <summary>
    /// One leg through a step: the foot sets down in front, carries the body back, lifts behind and swings through. The
    /// far leg walks half a step apart.
    /// </summary>
    private static readonly LegPose[] Step = [new(20, 5), new(5, 5), new(-12, 5), new(-20, 30), new(0, 45), new(15, 20)];

    /// <summary>The legs at each frame of a walk.</summary>
    public static IReadOnlyList<(LegPose Near, LegPose Far)> Walk { get; } =
        [.. Step.Select((near, frame) => (near, Step[(frame + (Step.Length / 2)) % Step.Length]))];
}
