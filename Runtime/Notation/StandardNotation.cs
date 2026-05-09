using System;
using System.Globalization;
using QCore.Math.Internal;
using SMath = System.Math;

namespace QCore.Math
{
    /// <summary>
    /// Short-scale tycoon notation: <c>1.23 K</c>, <c>9.87 aa</c>,
    /// <c>1.23 zz</c>, <c>1.23 aaa</c>. Falls back to scientific when the
    /// tier exceeds <see cref="MaxTier"/> (default 10000) or the value is
    /// at layer ≥ 2.
    /// </summary>
    public sealed class StandardNotation : INotation
    {
        /// <summary>Tier above which we fall back to scientific notation.</summary>
        public int MaxTier { get; }

        /// <summary>Notation used when value is too big or too small for suffixes.</summary>
        public INotation Fallback { get; }

        public StandardNotation(int maxTier = 10000, INotation fallback = null)
        {
            MaxTier  = maxTier;
            Fallback = fallback ?? ScientificNotation.Instance;
        }

        public static readonly StandardNotation Instance = new();

        public string Format(in TycoonNumber value, int decimals = 2)
        {
            Span<char> buf = stackalloc char[64];
            return TryFormat(value, decimals, buf, out int n)
                ? new string(buf[..n])
                : Fallback.Format(value, decimals);
        }

        // Pre-computed 10^k for k = 0..15. Avoids non-deterministic Math.Pow.
        private static readonly double[] _powTen =
        {
            1, 10, 100, 1e3, 1e4, 1e5, 1e6, 1e7,
            1e8, 1e9, 1e10, 1e11, 1e12, 1e13, 1e14, 1e15,
        };

        public bool TryFormat(in TycoonNumber value, int decimals, Span<char> dst, out int written)
        {
            written = 0;
            if (value.IsNaN)      return WriteSpecial(dst, "NaN", out written);
            if (value.IsInfinity) return WriteSpecial(dst, value.Sign > 0 ? "Infinity" : "-Infinity", out written);
            if (value.IsZero)     return WriteSpecial(dst, "0", out written);

            // Layer >= 2  → fall back; suffix system can't represent.
            // Layer 1 with negative mag = very tiny number → also fall back
            // (suffix says nothing meaningful for 10^(-1000)).
            if (value.Layer >= 2 || (value.Layer == 1 && value.Mag < 0))
                return Fallback.TryFormat(value, decimals, dst, out written);

            // Determine tier from log10. For layer 1, log10 = mag (positive).
            double absLog10 = value.Layer == 0 ? DetMath.Log10(value.Mag) : value.Mag;
            int tier = (int)SMath.Floor(absLog10 / 3);
            if (tier < 0) tier = 0;

            if (tier > MaxTier)
                return Fallback.TryFormat(value, decimals, dst, out written);

            // Mantissa.
            double mantissaLog10 = absLog10 - tier * 3;
            double mantissa = DetMath.Pow10(mantissaLog10);
            if (value.Sign < 0) mantissa = -mantissa;

            // Round small accumulated error (e.g. 1.99999998 → 2).
            double scale = decimals >= 0 && decimals < _powTen.Length
                ? _powTen[decimals]
                : 1.0;
            mantissa = SMath.Round(mantissa * scale) / scale;

            string mantissaStr = mantissa.ToString("F" + decimals, CultureInfo.InvariantCulture);
            string suffix      = SuffixTable.Get(tier);

            int needed = mantissaStr.Length + (suffix.Length > 0 ? 1 + suffix.Length : 0);
            if (dst.Length < needed) return false;

            mantissaStr.AsSpan().CopyTo(dst);
            int idx = mantissaStr.Length;
            if (suffix.Length > 0)
            {
                dst[idx++] = ' ';
                suffix.AsSpan().CopyTo(dst[idx..]);
                idx += suffix.Length;
            }
            written = idx;
            return true;
        }

        private static bool WriteSpecial(Span<char> dst, string text, out int written)
        {
            if (dst.Length < text.Length) { written = 0; return false; }
            text.AsSpan().CopyTo(dst);
            written = text.Length;
            return true;
        }
    }
}
