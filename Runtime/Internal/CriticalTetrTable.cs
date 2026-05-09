namespace QCore.Math.Internal
{
    /// <summary>
    /// Pre-computed critical points for analytic tetration of bases 2..10.
    ///
    /// <para>
    /// For fractional-height tetration like <c>10 ↑↑ 2.5</c>, we need a
    /// smooth interpolant. break_eternity.js uses Andrew Robbins' analytic
    /// continuation (Kneser's tetration), pre-tabulated at heights 0..1
    /// for bases 2..10. The values below are copied verbatim from
    /// <c>break_eternity.js/src/break_eternity.ts</c>.
    /// </para>
    /// <para>
    /// Each row corresponds to a base (2 through 10). The 11 entries within
    /// a row sample <c>base ↑↑ h</c> at <c>h = 0.0, 0.1, 0.2, ..., 1.0</c>.
    /// During tetration we linearly interpolate within this row, then use
    /// the recurrence <c>tetrate(b, h) = b ^ tetrate(b, h-1)</c> to extend.
    /// </para>
    /// </summary>
    internal static class CriticalTetrTable
    {
        // Bases 2..10 (index = base - 2).
        // Each row has 11 samples for h ∈ [0, 1].
        public static readonly double[][] CRITICAL_TETR_VALUES = new double[][]
        {
            // base 2
            new double[]
            {
                1.0,
                1.0891180521811202527,
                1.1789767925673958433,
                1.2701455431742086633,
                1.3632090180450091941,
                1.4587818160364217007,
                1.5575237916251418333,
                1.6601571006859253673,
                1.7674858188369780800,
                1.8804192098842727786,
                2.0,
            },
            // base 3
            new double[]
            {
                1.0,
                1.1187738849693603, 1.2464963939368214, 1.38527004473025,
                1.5376664685821402, 1.7068895236551784, 1.897001227148399,
                2.1132403089001035, 2.362480153784171, 2.65358979693323,
                3.0,
            },
            // base 4
            new double[]
            {
                1.0,
                1.1367350847096405, 1.2889510672956703, 1.4606478703324786,
                1.6570295196661111, 1.8850062585672889, 2.1539465047453485,
                2.476829779693097, 2.872061932789197, 3.3664204535587183,
                4.0,
            },
            // base 5
            new double[]
            {
                1.0,
                1.1494592900767588, 1.319708228183931, 1.5166291280087583,
                1.748171114438024, 2.0253263297298045, 2.3636668498288547,
                2.7858359149579424, 3.3257226212448145, 4.035730287722532,
                5.0,
            },
            // base 6
            new double[]
            {
                1.0,
                1.159225940787673, 1.343712473580932, 1.5611293155111927,
                1.8221199554561318, 2.14183924486326, 2.542468319282638,
                3.0574682501653316, 3.7390572020926873, 4.6719550537360774,
                6.0,
            },
            // base 7
            new double[]
            {
                1.0,
                1.1670905356972596, 1.3632807444991446, 1.5979222279405536,
                1.8842640123816674, 2.2416069644878687, 2.69893426559423,
                3.3012632110403577, 4.121250340630165, 5.281493033448316,
                7.0,
            },
            // base 8
            new double[]
            {
                1.0,
                1.1736630594087796, 1.379783782386201, 1.6292821855668218,
                1.9378971836180754, 2.3289975651071977, 2.8384347394720835,
                3.5232708454565906, 4.478242031114584, 5.868592218478328,
                8.0,
            },
            // base 9
            new double[]
            {
                1.0,
                1.1793017514670474, 1.394054150657457, 1.65664127441059,
                1.985170999970283, 2.4069682290577457, 2.9647310119960752,
                3.7278665320924946, 4.814462547283592, 6.436522247411611,
                9.0,
            },
            // base 10
            new double[]
            {
                1.0,
                1.1840100523355392, 1.4061375836156214, 1.6802272208863964,
                2.026757028388619, 2.4770056063449646, 3.080525271755456,
                3.918959855184089, 5.137188023819016, 6.989700043360187,
                10.0,
            },
        };

        /// <summary>Number of samples per base — h grid resolution.</summary>
        public const int RESOLUTION = 11;

        /// <summary>True if base is in the precomputed range [2, 10].</summary>
        public static bool HasTable(double baseValue)
            => baseValue >= 2.0 && baseValue <= 10.0;

        /// <summary>
        /// Interpolated value of <c>base ↑↑ h</c> for h ∈ [0, 1].
        /// Linear interpolation between adjacent samples.
        /// </summary>
        public static double InterpolateAtHeight(double baseValue, double h)
        {
            int idx = (int)System.Math.Round(baseValue) - 2;
            if (idx < 0 || idx > 8) return double.NaN;
            double[] row = CRITICAL_TETR_VALUES[idx];

            double scaled = h * (RESOLUTION - 1);
            int    lo     = (int)System.Math.Floor(scaled);
            double frac   = scaled - lo;

            if (lo >= RESOLUTION - 1) return row[RESOLUTION - 1];
            if (lo < 0) return row[0];

            return row[lo] * (1 - frac) + row[lo + 1] * frac;
        }
    }
}
