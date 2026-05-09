using System.Runtime.CompilerServices;
using QCore.Math.Internal;
using SMath = System.Math;

namespace QCore.Math
{
    public readonly partial struct TycoonNumber
    {
        // -------------------------------------------------------------------
        // FromComponents — fast path that does NOT normalize. Use only when
        // you can prove (sign, layer, mag) already form a canonical instance,
        // typically inside arithmetic methods that have just performed a
        // step that guarantees the invariants. Public surface should call
        // Normalize instead.
        // -------------------------------------------------------------------

        /// <summary>
        /// Construct a TycoonNumber directly from its components without
        /// running normalization. Use only when invariants are guaranteed.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static TycoonNumber FromComponents(sbyte sign, int layer, double mag)
            => new(sign, layer, mag);

        /// <summary>
        /// Construct from raw components and run normalization. Always safe.
        /// </summary>
        public static TycoonNumber Normalize(sbyte sign, int layer, double mag)
        {
            // ---------- 1. Trivial zero ----------
            // Either sign is 0, or we're at layer 0 with mag exactly 0.
            // Note: sign 0 implies value is 0 regardless of mag/layer.
            if (sign == 0 || (layer == 0 && mag == 0.0))
                return Zero;

            // ---------- 2. NaN / Infinity propagation ----------
            if (double.IsNaN(mag))
                return NaN;
            if (double.IsPositiveInfinity(mag))
                return sign > 0 ? PositiveInfinity : NegativeInfinity;
            if (double.IsNegativeInfinity(mag))
                return sign > 0 ? NegativeInfinity : PositiveInfinity;

            // ---------- 3. Sign extraction at layer 0 ----------
            // mag at layer 0 must be non-negative; the sign lives in `sign`.
            if (layer == 0 && mag < 0)
            {
                mag = -mag;
                sign = (sbyte)(-sign);
            }

            // ---------- 4. Tiny mag at layer 0 → promote to layer 1 ----------
            // E.g. 1e-400 cannot be held in a double mantissa, so we lift it
            // to layer 1 with a (negative) log10 mag.
            if (layer == 0 && mag < FIRST_NEG_LAYER && mag > 0.0)
            {
                layer = 1;
                mag = DetMath.Log10(mag);     // ← deterministic
            }

            // ---------- 5. Promote: |mag| ≥ EXP_LIMIT ----------
            double absMag = SMath.Abs(mag);
            int    signMag = (int)SMath.Sign(mag);

            while (absMag >= EXP_LIMIT)
            {
                layer += 1;
                mag    = signMag * DetMath.Log10(absMag);   // ← deterministic
                absMag = SMath.Abs(mag);
                signMag = (int)SMath.Sign(mag);

                if (layer > 1_000_000)
                    return sign > 0 ? PositiveInfinity : NegativeInfinity;
            }

            // ---------- 6. Demote: |mag| small at layer ≥ 1 ----------
            while (absMag < LAYER_DOWN && layer > 0)
            {
                layer -= 1;
                if (layer == 0)
                    mag = DetMath.Pow10(mag);              // ← deterministic
                else
                    mag = signMag * DetMath.Pow10(absMag); // ← deterministic

                absMag = SMath.Abs(mag);
                signMag = (int)SMath.Sign(mag);
            }

            // ---------- 7. Final cleanup at layer 0 ----------
            if (layer == 0)
            {
                if (mag < 0)
                {
                    mag  = -mag;
                    sign = (sbyte)(-sign);
                }
                else if (mag == 0.0)
                {
                    return Zero;
                }
            }

            return new TycoonNumber(sign, layer, mag);
        }

        // -------------------------------------------------------------------
        // FromDouble — the most common factory in tycoon code. Handles ±0,
        // ±Infinity, NaN, and any finite value. Always returns a normalized
        // instance.
        // -------------------------------------------------------------------

        public static TycoonNumber FromDouble(double value)
        {
            if (double.IsNaN(value)) return NaN;
            if (double.IsPositiveInfinity(value)) return PositiveInfinity;
            if (double.IsNegativeInfinity(value)) return NegativeInfinity;
            if (value == 0.0) return Zero;

            sbyte sign = (sbyte)(value < 0 ? -1 : 1);
            return Normalize(sign, 0, SMath.Abs(value));
        }

        public static TycoonNumber FromLong(long value)
        {
            if (value == 0) return Zero;
            sbyte sign = (sbyte)(value < 0 ? -1 : 1);
            return Normalize(sign, 0, SMath.Abs((double)value));
        }

        public static TycoonNumber FromInt(int value) => FromLong(value);

        // -------------------------------------------------------------------
        // FromMantissaExponent — convenience for "1.23 × 10^45" style input
        // without going through the string parser.
        // -------------------------------------------------------------------

        public static TycoonNumber FromMantissaExponent(double mantissa, double exponent)
        {
            if (double.IsNaN(mantissa) || double.IsNaN(exponent)) return NaN;
            if (mantissa == 0.0) return Zero;

            sbyte sign = (sbyte)(mantissa < 0 ? -1 : 1);
            double absM = SMath.Abs(mantissa);
            // result = sign × absM × 10^exponent  =>  layer 1 mag = exponent + log10(absM)
            double mag = exponent + DetMath.Log10(absM);
            return Normalize(sign, 1, mag);
        }
    }
}
