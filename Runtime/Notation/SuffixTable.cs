using System.Threading;

namespace QCore.Math
{
    /// <summary>
    /// Short-scale suffix table: K, M, B, T, then base-26 alphabetic
    /// extension (aa, ab, ..., az, ba, ..., zz, aaa, ...).
    /// </summary>
    /// <remarks>
    /// <para>
    /// Tier definition:
    /// </para>
    /// <list type="bullet">
    ///   <item>tier 0 → "" (1..999)</item>
    ///   <item>tier 1 → "K" (1e3)</item>
    ///   <item>tier 2 → "M" (1e6)</item>
    ///   <item>tier 3 → "B" (1e9)</item>
    ///   <item>tier 4 → "T" (1e12)</item>
    ///   <item>tier 5 → "aa" (1e15)</item>
    ///   <item>tier 6 → "ab"</item>
    ///   <item>...</item>
    ///   <item>tier 30 → "az"</item>
    ///   <item>tier 31 → "ba"</item>
    ///   <item>tier 680 → "zz"</item>
    ///   <item>tier 681 → "aaa"</item>
    ///   <item>tier 18256 → "zzz"</item>
    ///   <item>tier 18257 → "aaaa"</item>
    /// </list>
    /// <para>Above tier 10000 callers should fall back to scientific notation.</para>
    /// </remarks>
    public static class SuffixTable
    {
        private static readonly string[] FIXED_TIER = { "", "K", "M", "B", "T" };
        private const int FIXED_LEN = 5;

        // Lazy cache for alphabet block. Tier 5..10240 covered without growth.
        private static readonly string[] _alphaCache = new string[10240];

        /// <summary>Get the suffix string for the given tier.</summary>
        public static string Get(int tier)
        {
            if (tier < 0) return string.Empty;
            if (tier < FIXED_LEN) return FIXED_TIER[tier];

            int alphaIdx = tier - FIXED_LEN;
            if (alphaIdx < _alphaCache.Length)
            {
                string cached = Volatile.Read(ref _alphaCache[alphaIdx]);
                if (cached != null) return cached;
                string fresh = Generate(alphaIdx);
                Interlocked.CompareExchange(ref _alphaCache[alphaIdx], fresh, null);
                return _alphaCache[alphaIdx] ?? fresh;
            }
            // Past cache size — generate fresh each call. Acceptable: tier
            // 10240+ is past the user-friendly threshold and notation should
            // already have switched to scientific by then.
            return Generate(alphaIdx);
        }

        /// <summary>
        /// Convert a 0-based alphabet index to a base-26 letter sequence.
        /// 0 → "aa", 1 → "ab", ..., 25 → "az", 26 → "ba", ..., 675 → "zz",
        /// 676 → "aaa", ...
        /// </summary>
        internal static string Generate(int alphaIdx)
        {
            // Determine block length (2 letters covers 0..675, 3 letters covers 676..18251, ...).
            int blockLen = 2;
            long blockSize = 676;       // 26^2
            int adjusted = alphaIdx;
            while (adjusted >= blockSize)
            {
                adjusted -= (int)blockSize;
                blockLen++;
                blockSize *= 26;
            }

            System.Span<char> buf = stackalloc char[blockLen];
            for (int i = blockLen - 1; i >= 0; i--)
            {
                buf[i] = (char)('a' + (adjusted % 26));
                adjusted /= 26;
            }
            return new string(buf);
        }

        /// <summary>
        /// Try to parse a suffix string back to its tier index.
        /// Case-insensitive: "B" == "b", "AA" == "aa".
        /// </summary>
        public static bool TryParse(System.ReadOnlySpan<char> suffix, out int tier)
        {
            if (suffix.IsEmpty) { tier = 0; return true; }

            // Single letter: K/M/B/T (case insensitive).
            if (suffix.Length == 1)
            {
                char c = char.ToLowerInvariant(suffix[0]);
                tier = c switch
                {
                    'k' => 1,
                    'm' => 2,
                    'b' => 3,
                    't' => 4,
                    _   => -1,
                };
                return tier >= 0;
            }

            // Multi-letter: must be all letters, length >= 2.
            int blockLen = suffix.Length;
            int adjusted = 0;
            for (int i = 0; i < blockLen; i++)
            {
                char c = char.ToLowerInvariant(suffix[i]);
                if (c < 'a' || c > 'z') { tier = -1; return false; }
                adjusted = adjusted * 26 + (c - 'a');
            }

            // Add up offsets for shorter blocks.
            int offset = 0;
            long blockSize = 676;
            for (int len = 2; len < blockLen; len++)
            {
                offset += (int)blockSize;
                blockSize *= 26;
            }

            tier = FIXED_LEN + offset + adjusted;
            return true;
        }
    }
}
