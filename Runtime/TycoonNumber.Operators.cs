using System.Runtime.CompilerServices;

namespace QCore.Math
{
    public readonly partial struct TycoonNumber
    {
        // -------------------------------------------------------------------
        // Operator overloads.
        //
        // Note: comparison operators forward to Cmp/Equals to keep semantics
        // consistent with the explicit comparison API. Equality operators
        // suppress null/box warnings because TycoonNumber is a value type.
        //
        // Conversion operators are explicit by design — see PLAN §2.4. Mixing
        // raw double into expression chains silently loses precision at
        // tycoon scale, so we force the dev to opt in to the cast.
        // -------------------------------------------------------------------

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static TycoonNumber operator +(in TycoonNumber a, in TycoonNumber b) => a.Add(b);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static TycoonNumber operator -(in TycoonNumber a, in TycoonNumber b) => a.Sub(b);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static TycoonNumber operator *(in TycoonNumber a, in TycoonNumber b) => a.Mul(b);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static TycoonNumber operator /(in TycoonNumber a, in TycoonNumber b) => a.Div(b);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static TycoonNumber operator -(in TycoonNumber a) => a.Neg();

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static TycoonNumber operator +(in TycoonNumber a) => a;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool operator ==(in TycoonNumber a, in TycoonNumber b) => a.Equals(b);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool operator !=(in TycoonNumber a, in TycoonNumber b) => !a.Equals(b);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool operator < (in TycoonNumber a, in TycoonNumber b) => CmpInternal(a, b) <  0;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool operator <=(in TycoonNumber a, in TycoonNumber b) => CmpInternal(a, b) <= 0;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool operator > (in TycoonNumber a, in TycoonNumber b) => CmpInternal(a, b) >  0;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool operator >=(in TycoonNumber a, in TycoonNumber b) => CmpInternal(a, b) >= 0;

        // -------------------------------------------------------------------
        // Conversions — all explicit. Use TycoonNumber.FromDouble / .ToDouble
        // when readability matters more than terseness.
        // -------------------------------------------------------------------

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator TycoonNumber(double v) => FromDouble(v);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator TycoonNumber(long v)   => FromLong(v);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator TycoonNumber(int v)    => FromInt(v);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator double(in TycoonNumber v) => v.ToDouble();
    }
}
