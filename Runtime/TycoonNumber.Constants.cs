using System;

namespace QCore.Math
{
    public readonly partial struct TycoonNumber
    {
        // -------------------------------------------------------------------
        // Constants ported verbatim from break_eternity.js so that arithmetic
        // results match the JS reference. Do not change without re-running
        // the parity test fixture.
        // -------------------------------------------------------------------

        /// <summary>Number of significant digits a normalized double holds.</summary>
        internal const int    MAX_SIGNIFICANT_DIGITS = 17;

        /// <summary>Threshold above which mag is promoted to the next layer.</summary>
        internal const double EXP_LIMIT = 9e15;

        /// <summary><c>log10(EXP_LIMIT)</c>. Threshold below which a layer is demoted.</summary>
        internal const double LAYER_DOWN = 15.954589770191003;     // pre-computed log10(9e15)

        /// <summary><c>1 / EXP_LIMIT</c>. Below this, layer-0 mags are promoted.</summary>
        internal const double FIRST_NEG_LAYER = 1.1111111111111112e-16;

        /// <summary>Largest exponent representable by a normal IEEE 754 double.</summary>
        internal const int NUMBER_EXP_MAX = 308;

        /// <summary>Smallest exponent representable by a denormal IEEE 754 double.</summary>
        internal const int NUMBER_EXP_MIN = -324;

        /// <summary>Maximum number of stacked "e"s before <see cref="ToInvariantString"/> switches to <c>(e^N)x</c> form.</summary>
        internal const int MAX_ES_IN_A_ROW = 5;

        /// <summary>Default tolerance used by <c>EqTolerance</c> when none is supplied.</summary>
        public static readonly TycoonNumber DefaultTolerance = FromDouble(1e-7);

        // -------------------------------------------------------------------
        // Frequently-used static instances. These are normalized at static
        // initialization and never mutated.
        // -------------------------------------------------------------------

        /// <summary>The number 0.</summary>
        public static readonly TycoonNumber Zero = new(0, 0, 0);

        /// <summary>The number 1.</summary>
        public static readonly TycoonNumber One = new(1, 0, 1);

        /// <summary>The number -1.</summary>
        public static readonly TycoonNumber NegOne = new(-1, 0, 1);

        /// <summary>The number 2.</summary>
        public static readonly TycoonNumber Two = new(1, 0, 2);

        /// <summary>The number 10.</summary>
        public static readonly TycoonNumber Ten = new(1, 0, 10);

        /// <summary>Not a number.</summary>
        public static readonly TycoonNumber NaN = new(0, 0, double.NaN);

        /// <summary>Positive infinity.</summary>
        public static readonly TycoonNumber PositiveInfinity =
            new(1, int.MaxValue, double.PositiveInfinity);

        /// <summary>Negative infinity.</summary>
        public static readonly TycoonNumber NegativeInfinity =
            new(-1, int.MaxValue, double.PositiveInfinity);

        // -------------------------------------------------------------------
        // Quick predicates.
        // -------------------------------------------------------------------

        public bool IsNaN
        {
            [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
            get => double.IsNaN(_mag);
        }

        public bool IsInfinity
        {
            [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
            get => double.IsPositiveInfinity(_mag);
        }

        public bool IsFinite
        {
            [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
            get => !IsNaN && !IsInfinity;
        }

        public bool IsZero
        {
            [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
            get => _sign == 0;
        }

        public bool IsNegative
        {
            [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
            get => _sign < 0;
        }
    }
}
