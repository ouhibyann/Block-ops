namespace BlockOps.AssetGen.Audio;

/// <summary>
/// The sine and the powers of two, worked out with additions, multiplications and divisions only. The runtime's
/// <see cref="Math.Sin"/> and <see cref="Math.Pow"/> call the system's C library, whose last bits differ between Windows
/// and Linux: these give the same bits on every machine, so the sounds do too.
/// </summary>
internal static class PortableMath
{
    private const double Ln2 = 0.6931471805599453;

    // Terms of the series: the sine's run to x^15, the exponential's to x^13. Both stay within 1e-11 of the true value.
    private const int SineTerms = 15;
    private const int ExponentialTerms = 13;

    /// <summary>The sine of an angle given in turns: sin(2π <paramref name="turns"/>).</summary>
    public static double SinTurns(double turns)
    {
        // Fold the angle within a quarter turn of zero, where the series is the most precise.
        var turn = turns - Math.Floor(turns);
        var folded = turn < 0.25 ? turn : turn < 0.75 ? 0.5 - turn : turn - 1;
        var x = Math.Tau * folded;
        var squared = x * x;

        // sin x = x (1 - x²/(2·3) (1 - x²/(4·5) (1 - ...))), from the innermost term out.
        var sum = 1.0;
        for (var n = SineTerms; n >= 3; n -= 2)
        {
            sum = 1 - (squared / ((n - 1) * n) * sum);
        }

        return x * sum;
    }

    /// <summary>Two to the power <paramref name="x"/>.</summary>
    public static double Exp2(double x)
    {
        var whole = Math.Floor(x);
        var y = (x - whole) * Ln2;

        // e^y = 1 + y (1 + y/2 (1 + y/3 (1 + ...))), from the innermost term out; then 2^whole, exactly.
        var sum = 1.0;
        for (var n = ExponentialTerms; n >= 1; n--)
        {
            sum = 1 + (y / n * sum);
        }

        return Math.ScaleB(sum, (int)whole);
    }
}
