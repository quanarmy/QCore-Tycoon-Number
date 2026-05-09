using System;

namespace QCore.Math.Internal
{
    /// <summary>
    /// Constants for <see cref="DetMath"/>.
    ///
    /// <para>
    /// All values are stored as their IEEE 754 bit pattern via
    /// <see cref="BitConverter.Int64BitsToDouble"/> rather than as decimal
    /// literals. This eliminates the (very small but real) risk that some C#
    /// compiler / runtime parses "0.6931471805599453" into a double whose
    /// last-bit pattern differs from another. By going through the bits,
    /// the loaded constant is byte-identical on every IEEE 754 device.
    /// </para>
    ///
    /// <para>
    /// Coefficients are taken from <c>FDLIBM</c> (Sun Microsystems'
    /// freely-distributable math library, public-domain). FDLIBM has been
    /// the reference for IEEE 754 transcendentals across glibc, MUSL,
    /// MSVC and many others, with errors bounded to ≤1 ULP.
    /// </para>
    /// </summary>
    internal static class DetMathCoeffs
    {
        // -------------------------------------------------------------------
        // log() — Lg1..Lg7 + ln2_hi/lo
        // -------------------------------------------------------------------

        /// <summary>ln(2) high part (53 - 32 = 21 bits of precision).</summary>
        public static readonly double LN2_HI = BitConverter.Int64BitsToDouble(unchecked((long)0x3FE62E42FEE00000UL));

        /// <summary>ln(2) low part — captures the bits the high part rounded off.</summary>
        public static readonly double LN2_LO = BitConverter.Int64BitsToDouble(unchecked((long)0x3DEA39EF35793C76UL));

        public static readonly double LG1 = BitConverter.Int64BitsToDouble(unchecked((long)0x3FE5555555555593UL));
        public static readonly double LG2 = BitConverter.Int64BitsToDouble(unchecked((long)0x3FD999999997FA04UL));
        public static readonly double LG3 = BitConverter.Int64BitsToDouble(unchecked((long)0x3FD2492494229359UL));
        public static readonly double LG4 = BitConverter.Int64BitsToDouble(unchecked((long)0x3FCC71C51D8E78AFUL));
        public static readonly double LG5 = BitConverter.Int64BitsToDouble(unchecked((long)0x3FC7466496CB03DEUL));
        public static readonly double LG6 = BitConverter.Int64BitsToDouble(unchecked((long)0x3FC39A09D078C69FUL));
        public static readonly double LG7 = BitConverter.Int64BitsToDouble(unchecked((long)0x3FC2F112DF3E5244UL));

        public static readonly double TWO54     = BitConverter.Int64BitsToDouble(unchecked((long)0x4350000000000000UL)); // 2^54
        public static readonly double TWOM54    = BitConverter.Int64BitsToDouble(unchecked((long)0x3C90000000000000UL)); // 2^-54

        // -------------------------------------------------------------------
        // exp() — P1..P5 + invln2
        // -------------------------------------------------------------------

        public static readonly double EXP_P1 = BitConverter.Int64BitsToDouble(unchecked((long)0x3FC555555555553EUL));
        public static readonly double EXP_P2 = BitConverter.Int64BitsToDouble(unchecked((long)0xBF66C16C16BEBD93UL));
        public static readonly double EXP_P3 = BitConverter.Int64BitsToDouble(unchecked((long)0x3F11566AAF25DE2CUL));
        public static readonly double EXP_P4 = BitConverter.Int64BitsToDouble(unchecked((long)0xBEBBBD41C5D26BF1UL));
        public static readonly double EXP_P5 = BitConverter.Int64BitsToDouble(unchecked((long)0x3E66376972BEA4D0UL));

        public static readonly double INV_LN2 = BitConverter.Int64BitsToDouble(unchecked((long)0x3FF71547652B82FEUL));

        public static readonly double LN2_HI_HI = BitConverter.Int64BitsToDouble(unchecked((long)0x3FE62E42FEE00000UL));
        public static readonly double LN2_LO_LO = BitConverter.Int64BitsToDouble(unchecked((long)0x3DEA39EF35793C76UL));

        // exp() argument-reduction thresholds.
        /// <summary>If x &gt; this, exp(x) overflows to +∞.</summary>
        public static readonly double EXP_OVERFLOW  = BitConverter.Int64BitsToDouble(unchecked((long)0x40862E42FEFA39EFUL));   // 709.78272...

        /// <summary>If x &lt; this, exp(x) underflows to 0.</summary>
        public static readonly double EXP_UNDERFLOW = BitConverter.Int64BitsToDouble(unchecked((long)0xC0874910D52D3051UL));   // -745.13321...

        // -------------------------------------------------------------------
        // Common logs of common bases — used by Log10 / Log2 wrappers.
        // -------------------------------------------------------------------

        /// <summary>1 / ln(10) — used to convert ln to log10.</summary>
        public static readonly double INV_LN10 = BitConverter.Int64BitsToDouble(unchecked((long)0x3FDBCB7B1526E50EUL)); // 0.4342944819...

        /// <summary>ln(10) — used to convert log10 to ln.</summary>
        public static readonly double LN10     = BitConverter.Int64BitsToDouble(unchecked((long)0x40026BB1BBB55516UL)); // 2.302585092994046

        /// <summary>1 / ln(2).</summary>
        public static readonly double INV_LN2_BITS = BitConverter.Int64BitsToDouble(unchecked((long)0x3FF71547652B82FEUL));

        /// <summary>ln(2).</summary>
        public static readonly double LN2 = BitConverter.Int64BitsToDouble(unchecked((long)0x3FE62E42FEFA39EFUL));
    }
}
