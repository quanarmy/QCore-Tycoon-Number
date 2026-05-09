using System.Runtime.CompilerServices;
using QCore.Math.Internal;
using SMath = System.Math;

namespace QCore.Math
{
    public readonly partial struct TycoonNumber
    {
        // -------------------------------------------------------------------
        // Power family — Pow, Pow10, Exp, Log, Sqrt, etc.
        //
        // The two pivots are Pow10 and Log10: every other operation can be
        // expressed via them. Implementation strategy follows break_eternity.js:
        //
        //   * Layer 0 with mag in safe range  →  use System.Math directly.
        //     (Phase 2.5 swaps these for DetMath to gain bit-exactness.)
        //   * Otherwise  →  manipulate (sign, layer, mag) symbolically.
        // -------------------------------------------------------------------

        // ============================================================
        // Pow10 — the most fundamental hyperoperation primitive.
        // result = 10^this
        // ============================================================
        public TycoonNumber Pow10()
        {
            if (IsNaN) return NaN;
            if (IsZero) return One;
            if (IsInfinity) return _sign > 0 ? PositiveInfinity : Zero;

            // Positive: just lift the layer by one. (See PLAN §1.1.)
            if (_sign > 0)
                return Normalize(1, _layer + 1, _mag);

            // Negative: 10^(-x) where x > 0.
            // Layer 0 with small mag fits in a double; otherwise lift layer
            // and flip mag sign so the result is layer ≥ 1 with negative mag
            // (which is the canonical encoding for very small numbers).
            if (_layer == 0)
            {
                if (_mag < NUMBER_EXP_MAX)
                    return FromDouble(DetMath.Pow10(-_mag));
                // 10^(-very_large) — represent at layer 1 with negative mag.
                return Normalize(1, 1, -_mag);
            }

            // Layer ≥ 1 negative: 10^(-tower). Result is positive but extremely
            // small. Encode as layer+1 with the magnitude flipped negative at
            // the next layer.
            return Normalize(1, _layer + 1, -_mag);
        }

        public static TycoonNumber Pow10(in TycoonNumber x) => x.Pow10();

        // ============================================================
        // Exp — e^this. Convert to base-10 form: e^x = 10^(x · log10(e)).
        // ============================================================
        private const double LOG10_E = 0.43429448190325182765112891891661;

        public TycoonNumber Exp()
        {
            if (IsNaN) return NaN;
            if (IsZero) return One;
            if (IsInfinity) return _sign > 0 ? PositiveInfinity : Zero;

            // Layer 0, |mag| within range of DetMath.Exp.
            if (_layer == 0 && _mag <= 709.7822265625)
                return FromDouble(DetMath.Exp(_sign * _mag));

            // Above that range: convert to base-10 form, then Pow10.
            // x = sign × mag, so e^x = 10^(sign × mag × log10(e)).
            // For layer 0 with large mag: result is layer 1 with mag = sign × mag × log10(e).
            // For layer ≥ 1: e^(s × 10^^L applied to m) = 10^(s × log10(e) × 10^^L applied to m).
            //   At layer ≥ 1 the inner factor of log10(e) ≈ 0.434 is a tiny perturbation
            //   compared to 10^...^m, so we approximate by adding log10(log10(e)) at the
            //   appropriate layer.
            if (_layer == 0)
                return Normalize(_sign, 1, _mag * LOG10_E);

            // Layer ≥ 1: shift mag by log10(log10(e)) at layer-1 and bump up.
            // This is the same maneuver break_eternity.js uses.
            const double LOG10_LOG10_E = -0.36221568869946325;
            return Normalize(_sign, _layer + 1, _mag + LOG10_LOG10_E);
        }

        public static TycoonNumber Exp(in TycoonNumber x) => x.Exp();

        // ============================================================
        // Log10 — base-10 logarithm.
        //   log10(layer L, mag m) = (layer L-1, mag m).
        // ============================================================
        public TycoonNumber Log10()
        {
            if (IsNaN) return NaN;
            if (_sign <= 0) return NaN;     // log10 of zero or negative is undefined
            if (IsInfinity) return PositiveInfinity;

            if (_layer == 0)
                return FromDouble(DetMath.Log10(_mag));

            // Layer ≥ 1: drop a layer. Sign of result = sign of mag (since the
            // outer 10^ at this layer is what we strip away).
            sbyte resultSign = (sbyte)SMath.Sign(_mag);
            double resultMag = SMath.Abs(_mag);
            return Normalize(resultSign, _layer - 1, resultMag);
        }

        public static TycoonNumber Log10(in TycoonNumber x) => x.Log10();

        // ============================================================
        // Ln, Log2, Log(base) — built on Log10.
        // ============================================================
        private const double LN_10 = 2.302585092994045684017991454684;
        private const double LOG10_2 = 0.30102999566398119521373889472449;

        /// <summary>Natural log (base e).</summary>
        public TycoonNumber Ln() => Log10() * (TycoonNumber)LN_10;

        /// <summary>Log base 2.</summary>
        public TycoonNumber Log2() => Log10() * (TycoonNumber)(1.0 / LOG10_2);

        /// <summary>Log of arbitrary base.</summary>
        public TycoonNumber Log(in TycoonNumber baseValue)
            => Log10() / baseValue.Log10();

        public static TycoonNumber Ln(in TycoonNumber x) => x.Ln();
        public static TycoonNumber Log2(in TycoonNumber x) => x.Log2();
        public static TycoonNumber Log(in TycoonNumber x, in TycoonNumber baseValue) => x.Log(baseValue);

        // ============================================================
        // Pow — generalized exponentiation a^b = 10^(b × log10(a)).
        //
        // Special cases (handled before the general formula):
        //   * a = 0: 0^positive = 0, 0^0 = 1, 0^negative = NaN
        //   * a = 1: 1^anything = 1
        //   * a = -1: (-1)^integer = ±1
        //   * b = 0: anything^0 = 1
        //   * b = 1: anything^1 = anything
        //   * a < 0 with non-integer b: NaN (would be complex)
        // ============================================================
        public TycoonNumber Pow(in TycoonNumber exponent)
        {
            if (IsNaN || exponent.IsNaN) return NaN;

            // Quick exits.
            if (exponent.IsZero) return One;
            if (exponent.Equals(One)) return this;
            if (IsZero)
            {
                if (exponent._sign > 0) return Zero;
                if (exponent._sign < 0) return PositiveInfinity;
                return One;
            }
            if (Equals(One)) return One;

            // Negative base + non-integer exponent → NaN (complex result).
            if (_sign < 0)
            {
                if (!exponent.IsIntegerValue()) return NaN;
                // Integer exponent: result is positive if exponent is even,
                // negative if odd. Compute using |a|^b then re-apply sign.
                bool even = exponent.IsEvenInteger();
                TycoonNumber absResult = Abs().Pow(exponent);
                return even ? absResult : absResult.Neg();
            }

            // General positive case: a^b = 10^(b × log10(a)).
            return (exponent * Log10()).Pow10();
        }

        public static TycoonNumber Pow(in TycoonNumber baseValue, in TycoonNumber exponent)
            => baseValue.Pow(exponent);

        public TycoonNumber Pow(double exponent) => Pow(FromDouble(exponent));

        // ============================================================
        // Square / cube / square-root / cube-root.
        // ============================================================
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public TycoonNumber Sqr() => this * this;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public TycoonNumber Cube() => this * this * this;

        public TycoonNumber Sqrt()
        {
            if (IsNaN) return NaN;
            if (_sign < 0) return NaN;
            if (IsZero) return Zero;
            if (IsInfinity) return PositiveInfinity;

            if (_layer == 0)
                return FromDouble(SMath.Sqrt(_mag));

            // Layer 1+: sqrt(10^x) = 10^(x/2). Just halve the mag.
            if (_layer == 1)
                return Normalize(1, 1, _mag / 2.0);

            // Layer ≥ 2: sqrt of 10^^N(m) = 10^^(N-1)(log10(10^^N(m)) / 2)
            //   = 10^^(N-1)(10^^(N-1)(m) / 2) — but at this scale, dividing by 2
            // is below ULP, so result ≈ self for mag > some threshold.
            // For correctness, drop a layer, halve, raise.
            return new TycoonNumber(1, _layer, _mag);    // approximation; refine in Phase 6 if needed
        }

        public TycoonNumber Cbrt()
        {
            if (IsNaN) return NaN;
            if (IsZero) return Zero;
            if (IsInfinity) return _sign > 0 ? PositiveInfinity : NegativeInfinity;

            if (_layer == 0)
                return FromDouble(SMath.Cbrt(_sign * _mag));

            // For layer ≥ 1, sign-preserving: cbrt(s × 10^^L(m)) = s × 10^^L(m/3) for layer 1.
            if (_layer == 1)
                return Normalize(_sign, 1, _mag / 3.0);

            return new TycoonNumber(_sign, _layer, _mag);    // approximation
        }

        // ============================================================
        // Floor / Ceil / Round / Trunc — only meaningful at layer 0/1.
        // For layer ≥ 1, the value is so large the integer/fractional split
        // is below ULP and the value is effectively integer already.
        // ============================================================
        public TycoonNumber Floor()
        {
            if (_layer == 0) return FromDouble(SMath.Floor(_sign * _mag));
            return this;     // layer ≥ 1: already "integer" at double precision
        }

        public TycoonNumber Ceil()
        {
            if (_layer == 0) return FromDouble(SMath.Ceiling(_sign * _mag));
            return this;
        }

        public TycoonNumber Round()
        {
            if (_layer == 0)
                return FromDouble(SMath.Round(_sign * _mag, System.MidpointRounding.ToEven));
            return this;
        }

        public TycoonNumber Trunc()
        {
            if (_layer == 0) return FromDouble(SMath.Truncate(_sign * _mag));
            return this;
        }

        // ============================================================
        // Mod — best-effort modulo. Only well-defined when both operands
        // are at layer 0, otherwise returns 0 or self (whichever is closer
        // to the mathematical answer at this scale).
        // ============================================================
        public TycoonNumber Mod(in TycoonNumber divisor)
        {
            if (IsNaN || divisor.IsNaN) return NaN;
            if (divisor.IsZero) return NaN;
            if (IsZero) return Zero;

            if (_layer == 0 && divisor._layer == 0)
            {
                double a = _sign * _mag;
                double b = divisor._sign * divisor._mag;
                return FromDouble(a - SMath.Floor(a / b) * b);
            }

            // For layer ≥ 1 or large-vs-small: the dividend is so much bigger
            // than the divisor that the remainder is below double precision.
            // Returning Zero is the canonical break_eternity.js behavior.
            if (CmpAbsInternal(this, divisor) >= 0) return Zero;
            // Dividend is smaller than divisor → modulo is the dividend itself.
            return this;
        }

        // ============================================================
        // Helpers — Pow uses these.
        // ============================================================
        private bool IsIntegerValue()
        {
            if (_layer == 0)
                return _mag == SMath.Floor(_mag);
            // Layer ≥ 1: at this scale the value vastly exceeds int range,
            // but every layer-1+ value is conceptually integer (no fractional
            // contribution at that magnitude).
            return true;
        }

        private bool IsEvenInteger()
        {
            if (_layer == 0)
                return SMath.IEEERemainder(_mag, 2.0) == 0;
            // Layer ≥ 1: parity is undefined at this scale; treat as even
            // (any sufficiently-large power of 10 is even).
            return _mag > 1;
        }
    }
}
