using System;
using System.Globalization;
using QCore.Math.Internal;
using SMath = System.Math;

namespace QCore.Math
{
    public readonly partial struct TycoonNumber
    {
        // -------------------------------------------------------------------
        // ToDouble — collapses to a regular double, returning ±Infinity for
        // anything beyond IEEE 754 range. Useful for plotting curves, anim
        // tweens and any third-party API that takes a double.
        // -------------------------------------------------------------------

        public double ToDouble()
        {
            if (IsNaN) return double.NaN;
            if (_sign == 0) return 0.0;
            if (IsInfinity) return _sign > 0 ? double.PositiveInfinity : double.NegativeInfinity;

            switch (_layer)
            {
                case 0:
                    return _sign * _mag;
                case 1:
                    // sign × 10^mag — overflow to ±Infinity if mag > 308.
                    if (_mag > 308) return _sign > 0 ? double.PositiveInfinity : double.NegativeInfinity;
                    if (_mag < -324) return 0.0;     // underflow
                    return _sign * DetMath.Pow10(_mag);
                default:
                    // Layer ≥ 2 always overflows a double.
                    return _sign > 0 ? double.PositiveInfinity : double.NegativeInfinity;
            }
        }

        // -------------------------------------------------------------------
        // ToInvariantString — canonical, round-trip-safe representation
        // matching break_eternity.js.
        //
        // Phase 1 supports layer 0 and layer 1 only. Layer ≥ 2 returns a
        // best-effort form that is still parseable (e.g. "ee15") but
        // formatting precision/edge-cases are tightened in Phase 2.
        // -------------------------------------------------------------------

        public string ToInvariantString()
        {
            if (IsNaN) return "NaN";
            if (IsInfinity) return _sign > 0 ? "Infinity" : "-Infinity";
            if (_sign == 0) return "0";

            switch (_layer)
            {
                case 0:
                    // "R" round-trip format already handles small/large doubles
                    // with scientific notation when needed, so we don't need
                    // an explicit threshold check here.
                    return (_sign * _mag).ToString("R", CultureInfo.InvariantCulture);

                case 1:
                    {
                        // mag is the log10; render as "[sign]<mantissa>e<sign><exp>".
                        // Pick a mantissa in [1, 10) by splitting mag into integer
                        // + fractional parts. DetMath.Pow10 keeps the rendered
                        // string deterministic across devices.
                        double exp = SMath.Floor(_mag);
                        double mant = DetMath.Pow10(_mag - exp);
                        if (_sign < 0) mant = -mant;
                        long expLong = (long)exp;

                        // Manual sign prefix to keep formatting predictable.
                        string mantPart = mant.ToString("R", CultureInfo.InvariantCulture);
                        string expSign  = expLong >= 0 ? "+" : "-";
                        string expPart  = SMath.Abs(expLong)
                            .ToString(CultureInfo.InvariantCulture);
                        return string.Concat(mantPart, "e", expSign, expPart);
                    }

                default:
                    {
                        // Layer 2..5  →  "ee...mag" with a chain of `e`s.
                        // Layer ≥ 6   →  "(e^N)mag" because the chain gets unwieldy.
                        string magStr = _mag.ToString("R", CultureInfo.InvariantCulture);
                        if (_layer <= MAX_ES_IN_A_ROW)
                        {
                            // Build prefix with `_layer` 'e' characters.
                            int prefixLen = _layer + (_sign < 0 ? 1 : 0);
                            System.Span<char> prefix = stackalloc char[prefixLen];
                            int i = 0;
                            if (_sign < 0) prefix[i++] = '-';
                            for (int k = 0; k < _layer; k++) prefix[i++] = 'e';
                            return string.Concat(new string(prefix), magStr);
                        }
                        else
                        {
                            string headPrefix = _sign < 0 ? "-(e^" : "(e^";
                            return string.Concat(
                                headPrefix,
                                _layer.ToString(CultureInfo.InvariantCulture),
                                ")",
                                magStr);
                        }
                    }
            }
        }

        // -------------------------------------------------------------------
        // Parse — accepts the same canonical forms produced by
        // ToInvariantString as well as common alternatives:
        //
        //   "0", "123", "-5"                      → layer 0
        //   "1.5e10", "-1.5e-308"                 → layer 1 via mantissa/exp
        //   "NaN", "Infinity", "-Infinity"        → special
        //   "(e^N)mag", "-(e^N)mag"               → layer N (Phase 1 only the
        //                                            exact form produced by
        //                                            ToInvariantString)
        //
        // Layer ≥ 2 forms like "ee15", "10^^3" are deferred to Phase 2.
        // -------------------------------------------------------------------

        public static TycoonNumber Parse(string s)
        {
            if (s == null) throw new ArgumentNullException(nameof(s));
            if (!TryParse(s.AsSpan(), out var result))
                throw new FormatException($"TycoonNumber: cannot parse '{s}'.");
            return result;
        }

        public static TycoonNumber Parse(ReadOnlySpan<char> s)
        {
            if (!TryParse(s, out var result))
                throw new FormatException($"TycoonNumber: cannot parse '{s.ToString()}'.");
            return result;
        }

        public static bool TryParse(string s, out TycoonNumber result)
        {
            if (s == null) { result = default; return false; }
            return TryParse(s.AsSpan(), out result);
        }

        public static bool TryParse(ReadOnlySpan<char> s, out TycoonNumber result)
        {
            // Trim whitespace.
            s = s.Trim();
            if (s.IsEmpty) { result = default; return false; }

            // Special tokens — case-sensitive to match break_eternity.js output.
            if (s.SequenceEqual("NaN".AsSpan()))      { result = NaN; return true; }
            if (s.SequenceEqual("Infinity".AsSpan())) { result = PositiveInfinity; return true; }
            if (s.SequenceEqual("-Infinity".AsSpan())){ result = NegativeInfinity; return true; }

            // (e^N)mag form — explicit layer encoding.
            if (TryParseEternityForm(s, out result)) return true;

            // "ee...mag" form — chain of e's, layer = chain length.
            if (TryParseStackedEForm(s, out result)) return true;

            // First attempt: regular double parse. Covers "123", "-5.5", and
            // "1.5e10" so long as the value is within IEEE 754 range.
            //
            // We do NOT trust this for inputs like "1e500": modern .NET parses
            // those to ±Infinity, while older Mono returns false. Either way
            // we lose information, so we always check for an 'e' first and
            // route those through the mantissa/exponent split below.
            int eIdx = IndexOfExpMarker(s);

            if (eIdx < 0)
            {
                // No exponent marker — pure decimal. Safe to use double.TryParse.
                if (double.TryParse(
                        s,
                        NumberStyles.Float | NumberStyles.AllowThousands,
                        CultureInfo.InvariantCulture,
                        out double v))
                {
                    result = FromDouble(v);
                    return true;
                }
                result = default;
                return false;
            }

            // Mantissa/exponent split — handles arbitrarily large exponents
            // that double.TryParse can't represent.
            ReadOnlySpan<char> mantissaSpan = s[..eIdx];
            ReadOnlySpan<char> exponentSpan = s[(eIdx + 1)..];

            if (!double.TryParse(
                    mantissaSpan,
                    NumberStyles.Float,
                    CultureInfo.InvariantCulture,
                    out double mantissa))
            {
                result = default;
                return false;
            }

            // Exponent itself can be huge (e.g. "1e1e10" — though that form
            // is layer-2 territory and only appears in Phase 2+). For Phase 1
            // we accept any double-parseable exponent.
            if (!double.TryParse(
                    exponentSpan,
                    NumberStyles.Float,
                    CultureInfo.InvariantCulture,
                    out double exponent))
            {
                result = default;
                return false;
            }

            result = FromMantissaExponent(mantissa, exponent);
            return true;
        }

        // Parse "ee...mag" form (layer 2-5 typically). The number of leading
        // e's tells us the layer. Skips optional leading minus.
        private static bool TryParseStackedEForm(ReadOnlySpan<char> s, out TycoonNumber result)
        {
            result = default;
            sbyte sign = 1;
            int idx = 0;
            if (s.Length > 0 && s[0] == '-')
            {
                sign = -1;
                idx = 1;
            }

            // Need at least "ee<digit>".
            if (idx >= s.Length || s[idx] != 'e') return false;

            int eCount = 0;
            while (idx < s.Length && s[idx] == 'e') { eCount++; idx++; }

            // A single 'e' is scientific notation, handled by the double parse
            // path. We only take ownership when there are 2+ e's.
            if (eCount < 2) return false;

            ReadOnlySpan<char> magSpan = s[idx..];
            if (magSpan.IsEmpty) return false;

            if (!double.TryParse(magSpan, NumberStyles.Float, CultureInfo.InvariantCulture, out double mag))
                return false;

            result = Normalize(sign, eCount, mag);
            return true;
        }

        private static int IndexOfExpMarker(ReadOnlySpan<char> s)
        {
            // Skip a leading sign so we don't confuse, e.g., "-1.5e10".
            int start = (s.Length > 0 && (s[0] == '+' || s[0] == '-')) ? 1 : 0;
            for (int i = start; i < s.Length; i++)
            {
                char c = s[i];
                if (c == 'e' || c == 'E') return i;
            }
            return -1;
        }

        // (e^N)mag  or  -(e^N)mag — produced by ToInvariantString for layer ≥ 2.
        private static bool TryParseEternityForm(ReadOnlySpan<char> s, out TycoonNumber result)
        {
            result = default;

            sbyte sign = 1;
            if (s.Length > 0 && s[0] == '-')
            {
                sign = -1;
                s = s[1..];
            }

            // Must start with "(e^"
            if (s.Length < 5 || s[0] != '(' || s[1] != 'e' || s[2] != '^') return false;
            s = s[3..];

            // Find the closing ')'.
            int closeIdx = s.IndexOf(')');
            if (closeIdx <= 0) return false;

            ReadOnlySpan<char> layerSpan = s[..closeIdx];
            ReadOnlySpan<char> magSpan   = s[(closeIdx + 1)..];

            if (!int.TryParse(layerSpan, NumberStyles.Integer, CultureInfo.InvariantCulture, out int layer))
                return false;
            if (!double.TryParse(magSpan, NumberStyles.Float, CultureInfo.InvariantCulture, out double mag))
                return false;

            result = Normalize(sign, layer, mag);
            return true;
        }
    }
}
