using BlockOps.Core.Ports;

namespace BlockOps.Core.Tests.TestDoubles;

/// <summary><see cref="IClock"/> whose time only moves when the test sets or advances it.</summary>
public sealed class FakeClock : IClock
{
    /// <summary>Start time used when the test does not care about the date.</summary>
    public static readonly DateTimeOffset DefaultStart = new(2026, 1, 1, 12, 0, 0, TimeSpan.Zero);

    private DateTimeOffset _utcNow;

    public FakeClock()
        : this(DefaultStart)
    {
    }

    public FakeClock(DateTimeOffset start)
    {
        UtcNow = start;
    }

    public DateTimeOffset UtcNow
    {
        get => _utcNow;
        set => _utcNow = value.ToUniversalTime();
    }

    public void Advance(TimeSpan duration) => UtcNow += duration;
}
