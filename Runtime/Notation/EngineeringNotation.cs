using System;
using System.Globalization;
using QCore.Math.Internal;
using SMath = System.Math;

namespace QCore.Math
{
    /// <summary>
    /// Engineering notation: exponent always a multiple of 3.
    /// E.g. <c>123.45e6</c>, <c>1.23e9</c>, <c>456.78e12</c>.
    /// </summary>
    public sealed class EngineeringNotation : INotation
    {
        public static readonly EngineeringNotation Instance = new();

        public string Format(in TycoonNumber value, int decimals = 2)
        {
            Span<char> buf = stackalloc char[128];
            return TryFormat(value, decimals, buf, out int n)
                ? new string(buf[..n])
                : value.ToInvariantString();
        }

        public bool TryFormat(in TycoonNumber value, int decimals, Span<char> dst, out int written)
        {
            written = 0;
            if (value.IsNaN)      return Copy(dst, "NaN", out written);
            if (value.IsInfinity) return Copy(dst, value.Sign > 0 ? "Infinity" : "-Infinity", out written);
            if (value.IsZero)     return Copy(dst, "0", out written);

            if (value.Layer >= 2)
                return ScientificNotation.Instance.TryFormat(value, decimals, dst, out written);

            double absLog10 = value.Layer == 0 ? DetMath.Log10(value.Mag) : value.Mag;
            int tier = (int)SMath.Floor(absLog10 / 3);
            double mantissaLog10 = absLog10 - tier * 3;
            double mantissa = DetMath.Pow10(mantissaLog10);
            if (value.Sign < 0) mantissa = -mantissa;
            int exp = tier * 3;

            string mantStr = mantissa.ToString("F" + decimals, CultureInfo.InvariantCulture);
            string expStr  = exp.ToString(CultureInfo.InvariantCulture);
            string composed = mantStr + "e" + expStr;
            return Copy(dst, composed, out written);
        }

        private static bool Copy(Span<char> dst, string s, out int written)
        {
            if (dst.Length < s.Length) { written = 0; return false; }
            s.AsSpan().CopyTo(dst);
            written = s.Length;
            return true;
        }
    }
}
