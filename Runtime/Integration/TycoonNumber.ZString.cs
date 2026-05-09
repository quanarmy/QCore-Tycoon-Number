// Optional ZString (Cysharp/ZString) integration. Auto-enabled when the
// consumer project has `com.cysharp.zstring` installed, via the
// `versionDefines` block in QCore.Math.asmdef.
//
// Without ZString, every label update allocates a fresh string. With
// ZString these extensions write directly into a stack-allocated builder,
// eliminating the GC pressure that hurts on mobile tycoon games.

#if QCORE_HAS_ZSTRING
using System;
using Cysharp.Text;

namespace QCore.Math
{
    public static class TycoonNumberZStringExtensions
    {
        /// <summary>
        /// Append the formatted number into a ZString builder. 0 alloc.
        /// </summary>
        public static void AppendTo(this in TycoonNumber n,
                                    ref Utf16ValueStringBuilder sb,
                                    INotation notation = null,
                                    int decimals = 2)
        {
            notation ??= NotationManager.Default;
            Span<char> tmp = stackalloc char[64];
            if (notation.TryFormat(n, decimals, tmp, out int written))
                sb.Append(tmp[..written]);
            else
                sb.Append(n.ToInvariantString());
        }

        /// <summary>
        /// Format via ZString builder. Allocates exactly one final string
        /// (vs ~3 with default `string.Format` on a multi-part composite).
        /// </summary>
        public static string FormatZ(this in TycoonNumber n,
                                     INotation notation = null,
                                     int decimals = 2)
        {
            using var sb = ZString.CreateStringBuilder();
            n.AppendTo(ref sb, notation, decimals);
            return sb.ToString();
        }

        /// <summary>
        /// Concat-style formatter: <c>n.FormatZ("$ ", " /sec")</c> →
        /// <c>"$ 1.23 K /sec"</c>. Single allocation for the result string.
        /// </summary>
        public static string FormatZ(this in TycoonNumber n, string prefix, string suffix,
                                     INotation notation = null, int decimals = 2)
        {
            using var sb = ZString.CreateStringBuilder();
            if (prefix != null) sb.Append(prefix);
            n.AppendTo(ref sb, notation, decimals);
            if (suffix != null) sb.Append(suffix);
            return sb.ToString();
        }
    }
}
#endif
