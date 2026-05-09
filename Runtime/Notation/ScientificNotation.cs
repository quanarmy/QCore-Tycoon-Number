using System;
using System.Globalization;
using QCore.Math.Internal;
using SMath = System.Math;

namespace QCore.Math
{
    /// <summary>
    /// Scientific notation: <c>1.23e10</c>, <c>1.23e1.5e10</c> (layer 2 form).
    /// Always succeeds (every TycoonNumber has a scientific form).
    /// </summary>
    public sealed class ScientificNotation : INotation
    {
        public static readonly ScientificNotation Instance = new();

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

            switch (value.Layer)
            {
                case 0:
                    {
                        double v = value.Sign * value.Mag;
                        string s = v.ToString("E" + decimals, CultureInfo.InvariantCulture);
                        return Copy(dst, s, out written);
                    }
                case 1:
                    {
                        double exp = SMath.Floor(value.Mag);
                        double mant = DetMath.Pow10(value.Mag - exp);
                        if (value.Sign < 0) mant = -mant;
                        string mantStr = mant.ToString("F" + decimals, CultureInfo.InvariantCulture);
                        string expStr  = ((long)exp).ToString(CultureInfo.InvariantCulture);
                        string composed = mantStr + "e" + expStr;
                        return Copy(dst, composed, out written);
                    }
                default:
                    {
                        // Use canonical form for very high layers.
                        string s = value.ToInvariantString();
                        return Copy(dst, s, out written);
                    }
            }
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
