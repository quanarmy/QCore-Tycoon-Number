using System;
using System.Globalization;
using QCore.Math.Internal;
using SMath = System.Math;

namespace QCore.Math
{
    /// <summary>
    /// Single-letter alphabet notation: <c>1.23 a</c>, <c>4.56 b</c>, ...
    /// Each letter step = 1000×. After 'z' (1e78), wraps to "aa", "ab", ...
    /// </summary>
    public sealed class LetterNotation : INotation
    {
        public static readonly LetterNotation Instance = new();

        public string Format(in TycoonNumber value, int decimals = 2)
        {
            Span<char> buf = stackalloc char[64];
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
            if (tier <= 0)
                return ScientificNotation.Instance.TryFormat(value, decimals, dst, out written);

            string suffix = TierToLetters(tier);
            double mantissaLog10 = absLog10 - tier * 3;
            double mantissa = DetMath.Pow10(mantissaLog10);
            if (value.Sign < 0) mantissa = -mantissa;

            string mantStr = mantissa.ToString("F" + decimals, CultureInfo.InvariantCulture);
            string composed = mantStr + " " + suffix;
            return Copy(dst, composed, out written);
        }

        // 1 → 'a', 26 → 'z', 27 → 'aa', ...
        private static string TierToLetters(int tier)
        {
            int n = tier - 1;     // 0 → 'a'
            // Find length.
            int len = 1;
            int pow = 26;
            while (n >= pow) { n -= pow; pow *= 26; len++; }
            Span<char> buf = stackalloc char[len];
            for (int i = len - 1; i >= 0; i--)
            {
                buf[i] = (char)('a' + (n % 26));
                n /= 26;
            }
            return new string(buf);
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
