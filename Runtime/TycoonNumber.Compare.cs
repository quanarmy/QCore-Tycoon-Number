using System.Runtime.CompilerServices;
using SMath = System.Math;

namespace QCore.Math
{
    public readonly partial struct TycoonNumber
    {
        // -------------------------------------------------------------------
        // Comparison primitives.
        //
        // CmpInternal returns -1 / 0 / +1 strictly. Higher-level callers
        // (operators, IComparable.CompareTo) wrap this.
        //
        // The algorithm is identical to break_eternity.js: compare by sign
        // first; for same-sign values, compare by signed-layer (where the
        // layer is conceptually negated when mag < 0 so that "1e-300" sorts
        // below "1e-1"); within the same signed-layer, compare by mag.
        // -------------------------------------------------------------------

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static int CmpInternal(in TycoonNumber a, in TycoonNumber b)
        {
            if (a._sign != b._sign)
                return a._sign > b._sign ? 1 : -1;

            int absCmp = CmpAbsInternal(a, b);
            return a._sign * absCmp;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static int CmpAbsInternal(in TycoonNumber a, in TycoonNumber b)
        {
            // signedLayer treats negative mag at layer ≥ 1 as "smaller layer"
            // because such a value represents 10^(-|mag|) which is less than
            // any layer-0 value. This matches break_eternity.js.
            int la = a._mag > 0 ? a._layer : -a._layer;
            int lb = b._mag > 0 ? b._layer : -b._layer;

            if (la != lb) return la > lb ? 1 : -1;
            if (a._mag != b._mag) return a._mag > b._mag ? 1 : -1;
            return 0;
        }

        // -------------------------------------------------------------------
        // Public comparison API.
        // -------------------------------------------------------------------

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public int Cmp(in TycoonNumber other) => CmpInternal(this, other);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public int CmpAbs(in TycoonNumber other) => CmpAbsInternal(this, other);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool Eq (in TycoonNumber other) => Equals(other);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool Neq(in TycoonNumber other) => !Equals(other);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool Lt (in TycoonNumber other) => CmpInternal(this, other) <  0;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool Lte(in TycoonNumber other) => CmpInternal(this, other) <= 0;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool Gt (in TycoonNumber other) => CmpInternal(this, other) >  0;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool Gte(in TycoonNumber other) => CmpInternal(this, other) >= 0;

        // -------------------------------------------------------------------
        // Tolerance comparison.
        //
        // For tycoon use cases where 1.0000001 and 1.0 should be considered
        // equal due to accumulated float error. Compares relative magnitude:
        // |a - b| / max(|a|, |b|) < tolerance.
        //
        // This is the typical "almost equal" used in idle-game saves to
        // detect cheat detection without false positives from drift.
        // -------------------------------------------------------------------

        public bool EqTolerance(in TycoonNumber other, in TycoonNumber tolerance)
        {
            // Exact equality short-circuit is fine for normalized instances.
            if (Equals(other)) return true;

            // Different signs (and neither is zero) → never approximately equal.
            if (_sign != other._sign && _sign != 0 && other._sign != 0)
                return false;

            // Compute |a - b| and compare against tolerance × max(|a|, |b|).
            TycoonNumber diff = (this - other).Abs();
            TycoonNumber scale = MaxAbs(this, other);
            // tolerance is dimensionless: scale * tolerance
            return diff.Lte(scale * tolerance);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool EqTolerance(in TycoonNumber other) => EqTolerance(other, DefaultTolerance);

        // -------------------------------------------------------------------
        // Min/Max helpers. Static and instance forms.
        // -------------------------------------------------------------------

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static TycoonNumber Max(in TycoonNumber a, in TycoonNumber b)
            => CmpInternal(a, b) >= 0 ? a : b;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static TycoonNumber Min(in TycoonNumber a, in TycoonNumber b)
            => CmpInternal(a, b) <= 0 ? a : b;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static TycoonNumber MaxAbs(in TycoonNumber a, in TycoonNumber b)
            => CmpAbsInternal(a, b) >= 0 ? a : b;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static TycoonNumber MinAbs(in TycoonNumber a, in TycoonNumber b)
            => CmpAbsInternal(a, b) <= 0 ? a : b;

        public TycoonNumber Clamp(in TycoonNumber min, in TycoonNumber max)
            => Max(min, Min(max, this));
    }
}
