// Cysharp ZString integration. This file lives in its own assembly
// (QCore.Math.Integration.ZString) gated by `defineConstraints`:
// QCORE_HAS_ZSTRING. The asmdef adds an actual reference to ZString,
// so when ZString isn't installed the asmdef is skipped entirely and
// no compile error appears. When ZString IS installed, the symbol is
// auto-defined via versionDefines and these extensions become available.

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
        /// <remarks>
        /// We use try/finally instead of `using var` because the builder
        /// is a mutable struct that we need to pass by `ref` to the
        /// AppendTo extension; `using var` creates a readonly binding
        /// that cannot be passed by ref (CS1657).
        /// </remarks>
        public static string FormatZ(this in TycoonNumber n,
                                     INotation notation = null,
                                     int decimals = 2)
        {
            var sb = ZString.CreateStringBuilder();
            try
            {
                n.AppendTo(ref sb, notation, decimals);
                return sb.ToString();
            }
            finally
            {
                sb.Dispose();
            }
        }

        /// <summary>
        /// Concat-style formatter: <c>n.FormatZ("$ ", " /sec")</c> →
        /// <c>"$ 1.23 K /sec"</c>. Single allocation for the result string.
        /// </summary>
        public static string FormatZ(this in TycoonNumber n, string prefix, string suffix,
                                     INotation notation = null, int decimals = 2)
        {
            var sb = ZString.CreateStringBuilder();
            try
            {
                if (prefix != null) sb.Append(prefix);
                n.AppendTo(ref sb, notation, decimals);
                if (suffix != null) sb.Append(suffix);
                return sb.ToString();
            }
            finally
            {
                sb.Dispose();
            }
        }
    }
}
