using System;
using System.Globalization;
using QCore.Math.Internal;

namespace QCore.Math
{
    /// <summary>
    /// Eternity notation for very deep tetration: <c>(e^7) 1.23</c>,
    /// <c>(e^15) 4.56</c>. Mirrors break_eternity.js's late-game form
    /// but with a space for readability.
    /// </summary>
    public sealed class EternityNotation : INotation
    {
        public static readonly EternityNotation Instance = new();

        public string Format(in TycoonNumber value, int decimals = 2)
        {
            if (value.IsNaN)      return "NaN";
            if (value.IsInfinity) return value.Sign > 0 ? "Infinity" : "-Infinity";
            if (value.IsZero)     return "0";

            if (value.Layer < 2)
                return ScientificNotation.Instance.Format(value, decimals);

            string sign  = value.Sign < 0 ? "-" : "";
            string magStr = value.Mag.ToString("F" + decimals, CultureInfo.InvariantCulture);
            return $"{sign}(e^{value.Layer}) {magStr}";
        }

        public bool TryFormat(in TycoonNumber value, int decimals, Span<char> dst, out int written)
        {
            string s = Format(value, decimals);
            if (dst.Length < s.Length) { written = 0; return false; }
            s.AsSpan().CopyTo(dst);
            written = s.Length;
            return true;
        }
    }
}
