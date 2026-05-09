using System;
using System.Globalization;
using QCore.Math.Internal;

namespace QCore.Math
{
    /// <summary>
    /// Logarithm notation: just shows the log10 of the value.
    /// E.g. <c>e308.0</c> for 1e308, <c>ee15.5</c> for 10^10^15.5.
    /// </summary>
    public sealed class LogarithmNotation : INotation
    {
        public static readonly LogarithmNotation Instance = new();

        public string Format(in TycoonNumber value, int decimals = 2)
        {
            if (value.IsNaN)      return "NaN";
            if (value.IsInfinity) return value.Sign > 0 ? "Infinity" : "-Infinity";
            if (value.IsZero)     return "0";

            int eCount = value.Layer == 0 ? 1 : value.Layer;
            double mag = value.Layer == 0 ? DetMath.Log10(value.Mag) : value.Mag;
            string magStr = mag.ToString("F" + decimals, CultureInfo.InvariantCulture);

            // For very deep towers (e^N is more compact past N=5) fall back to
            // the canonical (e^N)mag form so the output stays reasonable.
            if (eCount > 5)
            {
                string sign = value.Sign < 0 ? "-" : "";
                return $"{sign}(e^{eCount}){magStr}";
            }

            // Buffer must fit: optional minus + up to 5 e's + magStr. 8 bytes
            // of slack handles any double formatting quirks.
            Span<char> buf = stackalloc char[8 + magStr.Length];
            int idx = 0;
            if (value.Sign < 0) buf[idx++] = '-';
            for (int i = 0; i < eCount; i++) buf[idx++] = 'e';
            magStr.AsSpan().CopyTo(buf[idx..]);
            idx += magStr.Length;
            return new string(buf[..idx]);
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
