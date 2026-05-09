using System;

namespace QCore.Math
{
    /// <summary>
    /// "Streamer mode" notation — replaces every value with a fixed string
    /// like <c>???</c> so screen-shareable footage doesn't leak progression.
    /// </summary>
    public sealed class BlindNotation : INotation
    {
        public string Placeholder { get; }

        public BlindNotation(string placeholder = "???")
        {
            Placeholder = placeholder ?? "???";
        }

        public static readonly BlindNotation Instance = new();

        public string Format(in TycoonNumber value, int decimals = 2) => Placeholder;

        public bool TryFormat(in TycoonNumber value, int decimals, Span<char> dst, out int written)
        {
            if (dst.Length < Placeholder.Length) { written = 0; return false; }
            Placeholder.AsSpan().CopyTo(dst);
            written = Placeholder.Length;
            return true;
        }
    }
}
