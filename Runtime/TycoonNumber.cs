using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using UnityEngine;

namespace QCore.Math
{
    /// <summary>
    /// Big-number type for tycoon / idle games. Port of <c>break_eternity.js</c>.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Internal representation: <c>value = sign × 10↑↑layer</c> where <see cref="Mag"/>
    /// is the value at the top of the tower.
    /// </para>
    /// <list type="table">
    ///   <listheader><term>Layer</term><description>Meaning of <see cref="Mag"/></description></listheader>
    ///   <item><term>0</term><description>The number itself: <c>sign × mag</c>.</description></item>
    ///   <item><term>1</term><description>Exponent of 10: <c>sign × 10^mag</c>.</description></item>
    ///   <item><term>N ≥ 2</term><description>Top of an N-tower of 10s: <c>sign × 10^10^…^mag</c>.</description></item>
    /// </list>
    /// <para>
    /// All instances are normalized: see <see cref="Normalize(sbyte, int, double)"/>.
    /// Use <see cref="FromComponents"/> only when invariants are already guaranteed.
    /// </para>
    /// </remarks>
    [Serializable]
    [StructLayout(LayoutKind.Sequential)]
    public readonly partial struct TycoonNumber : IEquatable<TycoonNumber>, IComparable<TycoonNumber>
    {
        // -------------------------------------------------------------------
        // Storage — 16 bytes (1 + 3 padding + 4 + 8). [Serializable] makes
        // these visible to Unity's serializer; PropertyDrawer (Phase 5) gives
        // a friendlier inspector UI.
        // -------------------------------------------------------------------

        [SerializeField] private readonly sbyte _sign;
        [SerializeField] private readonly int   _layer;
        [SerializeField] private readonly double _mag;

        /// <summary>Sign component. -1, 0, or +1.</summary>
        public sbyte Sign
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)] get => _sign;
        }

        /// <summary>Tetration depth — number of nested <c>10^</c> operations.</summary>
        public int Layer
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)] get => _layer;
        }

        /// <summary>Magnitude at the top of the tower.</summary>
        public double Mag
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)] get => _mag;
        }

        // -------------------------------------------------------------------
        // Construction. Always private — go through one of the static
        // factories (FromComponents / FromDouble / Parse / Normalize).
        // -------------------------------------------------------------------

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private TycoonNumber(sbyte sign, int layer, double mag)
        {
            _sign  = sign;
            _layer = layer;
            _mag   = mag;
        }

        // -------------------------------------------------------------------
        // Equality.
        //
        // Follows IEEE 754: NaN compares unequal to everything including
        // itself. This matches break_eternity.js semantics. Normalized
        // instances use canonical +0.0 (never -0.0), so the bit-equality
        // and value-equality views agree on every non-NaN value — making
        // this also safe for cross-device save round-trip checks.
        //
        // Use EqTolerance for "approximately equal" semantics.
        // -------------------------------------------------------------------

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool Equals(TycoonNumber other)
        {
            // Note: `_mag == other._mag` returns false when either is NaN,
            // which is exactly the IEEE 754 behavior we want.
            return _sign == other._sign
                && _layer == other._layer
                && _mag == other._mag;
        }

        public override bool Equals(object obj) => obj is TycoonNumber n && Equals(n);

        public override int GetHashCode()
        {
            // Hash uses bit pattern so that NaNs (which never satisfy Equals)
            // still hash consistently — Dictionary<TycoonNumber, T> with a NaN
            // key will simply never find a match, but won't behave erratically.
            unchecked
            {
                long magBits = BitConverter.DoubleToInt64Bits(_mag);
                int h = _sign;
                h = (h * 397) ^ _layer;
                h = (h * 397) ^ (int)(magBits ^ (magBits >> 32));
                return h;
            }
        }

        public int CompareTo(TycoonNumber other) => CmpInternal(this, other);

        public override string ToString() => ToInvariantString();
    }
}
