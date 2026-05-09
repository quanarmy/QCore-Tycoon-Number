using System;
using System.Runtime.CompilerServices;

namespace QCore.Math.Internal
{
    /// <summary>
    /// Deterministic, bit-exact implementations of <c>log</c>, <c>exp</c>,
    /// <c>pow</c> and friends. Designed to produce byte-identical results
    /// on every IEEE 754-compliant device — Win/macOS x64, Apple Silicon,
    /// iOS, Android arm64 / arm32, IL2CPP and Mono alike.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Algorithm: ports of Sun Microsystems' FDLIBM
    /// <c>__ieee754_log</c> / <c>__ieee754_exp</c> (public-domain). FDLIBM
    /// uses a Cody-Waite argument reduction followed by a low-degree
    /// polynomial / minimax approximation, with all arithmetic restricted
    /// to plain IEEE 754 +/-/×/÷ — no <c>Math.Log</c> / <c>Math.Exp</c>
    /// / FMA. That keeps the result 1-ULP correct across every platform.
    /// </para>
    /// <para>
    /// Why not <see cref="System.Math"/>? Each runtime ships its own libm
    /// (or its own intrinsics on ARM64). They produce results that differ
    /// in the last 1-2 bits for the same input, which breaks save-game
    /// determinism after a few thousand operations.
    /// </para>
    /// </remarks>
    internal static class DetMath
    {
        // ------------------------------------------------------------------
        // Log (natural log) — FDLIBM __ieee754_log
        // ------------------------------------------------------------------

        /// <summary>Natural log. Bit-exact across IEEE 754 devices.</summary>
        public static double Ln(double x)
        {
            // Domain checks.
            if (double.IsNaN(x))            return double.NaN;
            if (x < 0.0)                    return double.NaN;
            if (x == 0.0)                   return double.NegativeInfinity;
            if (double.IsPositiveInfinity(x)) return double.PositiveInfinity;

            long bits = BitConverter.DoubleToInt64Bits(x);
            int  hx   = (int)(bits >> 32);
            uint lx   = (uint)bits;

            int k = 0;

            // Subnormal: scale up by 2^54, adjust k.
            if (hx < 0x0010_0000)
            {
                k -= 54;
                x *= DetMathCoeffs.TWO54;
                bits = BitConverter.DoubleToInt64Bits(x);
                hx   = (int)(bits >> 32);
                lx   = (uint)bits;
            }

            k += (hx >> 20) - 1023;
            hx &= 0x000F_FFFF;
            int i = (hx + 0x95F64) & 0x0010_0000;

            // Normalize x to [1, 2).
            long newBits = (((long)(hx | (i ^ 0x3FF0_0000))) << 32) | lx;
            x = BitConverter.Int64BitsToDouble(newBits);
            k += (i >> 20);

            double f = x - 1.0;

            // Tiny-f shortcut: |f| < 2^-20.
            if ((0x000F_FFFF & (2 + hx)) < 3)
            {
                if (f == 0.0)
                {
                    if (k == 0) return 0.0;
                    double dk0 = k;
                    return dk0 * DetMathCoeffs.LN2_HI + dk0 * DetMathCoeffs.LN2_LO;
                }
                double R0 = f * f * (0.5 - 0.33333333333333333 * f);
                if (k == 0) return f - R0;
                double dk1 = k;
                return dk1 * DetMathCoeffs.LN2_HI - ((R0 - dk1 * DetMathCoeffs.LN2_LO) - f);
            }

            double s  = f / (2.0 + f);
            double dk = k;
            double z  = s * s;
            double w  = z * z;
            double t1 = w * (DetMathCoeffs.LG2 + w * (DetMathCoeffs.LG4 + w * DetMathCoeffs.LG6));
            double t2 = z * (DetMathCoeffs.LG1 +
                             w * (DetMathCoeffs.LG3 +
                                  w * (DetMathCoeffs.LG5 + w * DetMathCoeffs.LG7)));
            double R  = t2 + t1;

            int j = 0x6B851 - hx;
            int ii = (hx - 0x6147A) | j;

            if (ii > 0)
            {
                double hfsq = 0.5 * f * f;
                if (k == 0) return f - (hfsq - s * (hfsq + R));
                return dk * DetMathCoeffs.LN2_HI -
                       ((hfsq - (s * (hfsq + R) + dk * DetMathCoeffs.LN2_LO)) - f);
            }
            else
            {
                if (k == 0) return f - s * (f - R);
                return dk * DetMathCoeffs.LN2_HI -
                       ((s * (f - R) - dk * DetMathCoeffs.LN2_LO) - f);
            }
        }

        // ------------------------------------------------------------------
        // Log10 / Log2 — derived from Ln via division by ln(10) / ln(2).
        // Bit-exactness preserved because INV_LN10 / INV_LN2 are encoded
        // through Int64BitsToDouble and × is IEEE 754 deterministic.
        // ------------------------------------------------------------------

        /// <summary>Log base 10. Bit-exact.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double Log10(double x) => Ln(x) * DetMathCoeffs.INV_LN10;

        /// <summary>Log base 2. Bit-exact.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double Log2(double x) => Ln(x) * DetMathCoeffs.INV_LN2_BITS;

        // ------------------------------------------------------------------
        // Exp — FDLIBM __ieee754_exp
        // ------------------------------------------------------------------

        /// <summary>Exponential. Bit-exact.</summary>
        public static double Exp(double x)
        {
            if (double.IsNaN(x)) return double.NaN;
            if (x >= DetMathCoeffs.EXP_OVERFLOW)  return double.PositiveInfinity;
            if (x <= DetMathCoeffs.EXP_UNDERFLOW) return 0.0;
            if (x == 0.0) return 1.0;

            // Argument reduction: x = k*ln(2) + r, |r| <= ln(2)/2.
            // k = round(x / ln(2)).
            int k;
            double hi, lo;
            double absX = x < 0.0 ? -x : x;

            if (absX > 0.5 * DetMathCoeffs.LN2_HI_HI)
            {
                if (absX < 1.5 * DetMathCoeffs.LN2_HI_HI)
                {
                    if (x > 0)
                    {
                        hi = x - DetMathCoeffs.LN2_HI_HI;
                        lo = DetMathCoeffs.LN2_LO_LO;
                        k = 1;
                    }
                    else
                    {
                        hi = x + DetMathCoeffs.LN2_HI_HI;
                        lo = -DetMathCoeffs.LN2_LO_LO;
                        k = -1;
                    }
                }
                else
                {
                    k = (int)(DetMathCoeffs.INV_LN2 * x + (x > 0 ? 0.5 : -0.5));
                    double t = k;
                    hi = x - t * DetMathCoeffs.LN2_HI_HI;
                    lo = t * DetMathCoeffs.LN2_LO_LO;
                }
            }
            else
            {
                // |x| < 2^-28: exp(x) ≈ 1 + x to within 1 ULP.
                if (absX < BitConverter.Int64BitsToDouble(unchecked((long)0x3E30000000000000UL)))
                    return 1.0 + x;
                k  = 0;
                hi = x;
                lo = 0.0;
            }

            double r = hi - lo;
            double t2 = r * r;
            double c  = r - t2 * (DetMathCoeffs.EXP_P1 +
                                  t2 * (DetMathCoeffs.EXP_P2 +
                                        t2 * (DetMathCoeffs.EXP_P3 +
                                              t2 * (DetMathCoeffs.EXP_P4 +
                                                    t2 * DetMathCoeffs.EXP_P5))));
            double y;
            if (k == 0)
                return 1.0 - ((lo - (r * c) / (2.0 - c)) - hi);

            y = 1.0 - ((lo - (r * c) / (2.0 - c)) - hi);

            // Scale by 2^k. We use bit-fiddling to avoid Math.Pow.
            return Scalbn(y, k);
        }

        /// <summary>10^x. Same bit-exact semantics as <see cref="Exp"/>.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double Pow10(double x) => Exp(x * DetMathCoeffs.LN10);

        /// <summary>2^x.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double Pow2(double x) => Exp(x * DetMathCoeffs.LN2);

        /// <summary>a^b — for tycoon use cases (positive base).</summary>
        public static double Pow(double a, double b)
        {
            if (a == 0.0) return b == 0.0 ? 1.0 : 0.0;
            if (a < 0.0)  return double.NaN;     // complex result avoided
            if (b == 0.0) return 1.0;
            if (b == 1.0) return a;
            return Exp(b * Ln(a));
        }

        // ------------------------------------------------------------------
        // Helpers
        // ------------------------------------------------------------------

        /// <summary>x * 2^n via bit-manipulation of the exponent field.</summary>
        private static double Scalbn(double x, int n)
        {
            if (x == 0.0 || double.IsInfinity(x) || double.IsNaN(x)) return x;

            long bits = BitConverter.DoubleToInt64Bits(x);
            int hx = (int)(bits >> 32);
            int k = (hx & 0x7FF0_0000) >> 20;

            if (k == 0)
            {
                // Subnormal: pre-scale up.
                x *= DetMathCoeffs.TWO54;
                bits = BitConverter.DoubleToInt64Bits(x);
                hx = (int)(bits >> 32);
                k = ((hx & 0x7FF0_0000) >> 20) - 54;
            }

            k += n;
            if (k > 0x7FE) return double.PositiveInfinity * (x < 0 ? -1 : 1);  // overflow
            if (k <= -54)  return 0.0 * (x < 0 ? -1 : 1);                       // underflow
            if (k > 0)
            {
                int newHx = (hx & ~0x7FF0_0000) | (k << 20);
                long newBits = ((long)newHx << 32) | (bits & 0xFFFF_FFFFL);
                return BitConverter.Int64BitsToDouble(newBits);
            }
            else
            {
                // Subnormal result.
                k += 54;
                int newHx = (hx & ~0x7FF0_0000) | (k << 20);
                long newBits = ((long)newHx << 32) | (bits & 0xFFFF_FFFFL);
                return BitConverter.Int64BitsToDouble(newBits) * DetMathCoeffs.TWOM54;
            }
        }
    }
}
