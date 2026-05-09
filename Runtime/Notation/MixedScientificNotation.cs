using System;

namespace QCore.Math
{
    /// <summary>
    /// Default tycoon notation. Uses <see cref="StandardNotation"/> for
    /// values within suffix range, falls back to <see cref="ScientificNotation"/>
    /// past tier 10000 or layer ≥ 2.
    /// </summary>
    public sealed class MixedScientificNotation : INotation
    {
        public static readonly MixedScientificNotation Instance = new();

        private readonly StandardNotation _standard;

        public MixedScientificNotation()
        {
            _standard = new StandardNotation(maxTier: 10000, fallback: ScientificNotation.Instance);
        }

        public string Format(in TycoonNumber value, int decimals = 2)
            => _standard.Format(value, decimals);

        public bool TryFormat(in TycoonNumber value, int decimals, Span<char> destination, out int written)
            => _standard.TryFormat(value, decimals, destination, out written);
    }
}
