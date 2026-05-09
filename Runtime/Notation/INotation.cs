using System;

namespace QCore.Math
{
    /// <summary>
    /// Strategy interface for formatting a <see cref="TycoonNumber"/> as a
    /// human-readable string. Different notations suit different scales:
    /// <see cref="StandardNotation"/> for early/mid game, scientific for
    /// late game, eternity-form for tetration territory.
    /// </summary>
    public interface INotation
    {
        /// <summary>Heap-allocating format. Returns a new string.</summary>
        string Format(in TycoonNumber value, int decimals = 2);

        /// <summary>
        /// Non-allocating format into a caller-provided buffer. Returns
        /// false (and leaves <paramref name="written"/> = 0) if the buffer
        /// is too small.
        /// </summary>
        bool TryFormat(in TycoonNumber value, int decimals, Span<char> destination, out int written);
    }
}
