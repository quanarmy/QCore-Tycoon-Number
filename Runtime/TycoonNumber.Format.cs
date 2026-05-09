using System;

namespace QCore.Math
{
    public readonly partial struct TycoonNumber
    {
        // -------------------------------------------------------------------
        // High-level format API. Pulls the active notation from
        // NotationManager (or accepts an explicit override) and produces
        // either a string or writes into a Span<char> for non-alloc paths.
        // -------------------------------------------------------------------

        /// <summary>
        /// Format this number using the active notation
        /// (<see cref="NotationManager.Default"/>) or an explicit override.
        /// </summary>
        public string ToFormatted(INotation notation = null, int decimals = 2)
            => (notation ?? NotationManager.Default).Format(this, decimals);

        /// <summary>
        /// Non-allocating format into a caller-supplied span.
        /// Use with <c>stackalloc Span&lt;char&gt;[64]</c> on the hot path.
        /// </summary>
        public bool TryFormat(Span<char> destination, out int written,
                              INotation notation = null, int decimals = 2)
            => (notation ?? NotationManager.Default)
                .TryFormat(this, decimals, destination, out written);

        /// <summary>
        /// IFormattable. Format spec mapping:
        /// <list type="bullet">
        ///   <item>"" / "G"  → default notation (NotationManager)</item>
        ///   <item>"S"        → StandardNotation (suffix)</item>
        ///   <item>"E"        → ScientificNotation</item>
        ///   <item>"N"        → EngineeringNotation</item>
        ///   <item>"L"        → LetterNotation</item>
        ///   <item>"R"        → canonical round-trip form (ToInvariantString)</item>
        ///   <item>otherwise  → default</item>
        /// </list>
        /// </summary>
        public string ToString(string format, IFormatProvider provider = null)
        {
            if (string.IsNullOrEmpty(format) || format == "G")
                return ToFormatted();
            return format[0] switch
            {
                'S' or 's' => StandardNotation.Instance.Format(this),
                'E' or 'e' => ScientificNotation.Instance.Format(this),
                'N' or 'n' => EngineeringNotation.Instance.Format(this),
                'L' or 'l' => LetterNotation.Instance.Format(this),
                'R' or 'r' => ToInvariantString(),
                _          => ToFormatted(),
            };
        }
    }
}
