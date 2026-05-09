using System.Runtime.CompilerServices;
using QCore.Math.Internal;
using SMath = System.Math;

namespace QCore.Math
{
    public readonly partial struct TycoonNumber
    {
        // -------------------------------------------------------------------
        // Unary helpers — cheap, all aggressively inlined.
        // -------------------------------------------------------------------

        /// <summary>Returns the negation of this number.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public TycoonNumber Neg() => _sign == 0
            ? Zero
            : new TycoonNumber((sbyte)(-_sign), _layer, _mag);

        /// <summary>Returns the absolute value of this number.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public TycoonNumber Abs() => _sign == 0
            ? Zero
            : new TycoonNumber(1, _layer, _mag);

        /// <summary>Returns 1 / this.</summary>
        public TycoonNumber Recip()
        {
            if (_sign == 0) return PositiveInfinity;       // 1 / 0
            if (IsInfinity) return Zero;                   // 1 / ∞
            if (_layer == 0)
                return Normalize(_sign, 0, 1.0 / _mag);
            // Layer ≥ 1: flip sign of mag (which represents the exponent
            // in some sense) — see break_eternity.js.recip
            return new TycoonNumber(_sign, _layer, -_mag);
        }

        // -------------------------------------------------------------------
        // Add — the most-called method in tycoon code (income tick, dmg add).
        //
        // Strategy follows break_eternity.js:
        //   * 0 + x = x.  ∞ + ∞ = ∞.  ∞ + (-∞) = NaN.
        //   * If either operand is at layer ≥ 2 and the other is much
        //     smaller, the larger one absorbs the smaller (bigger one wins).
        //   * Layer 0 + 0 → straight double arithmetic.
        //   * Layer 1 + 0 / 1 + 1 → recombine via log10.
        // -------------------------------------------------------------------

        public TycoonNumber Add(in TycoonNumber other)
        {
            // ---------- 1. Trivial / NaN / Infinity ----------
            if (IsNaN || other.IsNaN) return NaN;
            if (_sign == 0) return other;
            if (other._sign == 0) return this;

            // ∞ + (-∞) = NaN
            if (IsInfinity && other.IsInfinity)
            {
                if (_sign != other._sign) return NaN;
                return this;
            }
            if (IsInfinity)       return this;
            if (other.IsInfinity) return other;

            // Exact opposites cancel.
            if (_sign == -other._sign && _layer == other._layer && _mag == other._mag)
                return Zero;

            // ---------- 2. Order operands so |a| ≥ |b| ----------
            // Most of the algorithm assumes "a is the bigger one".
            TycoonNumber a, b;
            if (CmpAbsInternal(this, other) >= 0) { a = this;  b = other; }
            else                                   { a = other; b = this;  }

            // ---------- 3. Layer ≥ 2 → bigger one absorbs ----------
            // Once a is layer ≥ 2, the difference between a and b in linear
            // space exceeds double precision, so a + b ≈ a.
            if (a._layer >= 2)
                return a;

            // ---------- 4. Both at layer 0 → plain double arithmetic ----------
            if (a._layer == 0 && b._layer == 0)
            {
                double sum = a._sign * a._mag + b._sign * b._mag;
                return FromDouble(sum);
            }

            // ---------- 5. Layer-1 vs layer-0 ----------
            // a = a.sign × 10^a.mag,  b = b.sign × b.mag (linear value).
            // Factor the result in a's exponent space:
            //
            //   a + b = 10^a.mag × (a.sign + b.sign × b.mag × 10^(-a.mag))
            //         = 10^(a.mag + log10|mantissa|) × sign(mantissa)
            //
            // For very large a.mag the inner pow underflows to 0, which is
            // the correct behaviour (b is below ULP at this scale).
            if (a._layer == 1 && b._layer == 0)
            {
                // Quick reject: if b's order of magnitude is more than 17
                // digits below a.mag, b can't influence the result.
                double bLog10 = b._mag > 0 ? DetMath.Log10(b._mag) : double.NegativeInfinity;
                if (bLog10 - a._mag < -MAX_SIGNIFICANT_DIGITS)
                    return a;

                double scale    = DetMath.Pow10(-a._mag);            // = 10^(-a.mag)
                double mantissa = a._sign + b._sign * b._mag * scale;

                if (mantissa == 0.0) return Zero;
                sbyte  newSign = (sbyte)SMath.Sign(mantissa);
                double newMag  = a._mag + DetMath.Log10(SMath.Abs(mantissa));
                return Normalize(newSign, 1, newMag);
            }

            // ---------- 6. Layer-1 vs layer-1 ----------
            // a + b = 10^a.mag × (a.sign + b.sign × 10^(b.mag - a.mag))
            //
            // Operands are already ordered so a.mag ≥ b.mag (since we ordered
            // by absolute magnitude and both are at the same layer with
            // positive mag). The exponent difference (b.mag - a.mag) is ≤ 0,
            // so the inner pow is in [0, 1].
            if (a._layer == 1 && b._layer == 1)
            {
                if (a._mag - b._mag > MAX_SIGNIFICANT_DIGITS)
                    return a;

                double mantissa = a._sign + b._sign * DetMath.Pow10(b._mag - a._mag);

                if (mantissa == 0.0) return Zero;
                sbyte  newSign = (sbyte)SMath.Sign(mantissa);
                double newMag  = a._mag + DetMath.Log10(SMath.Abs(mantissa));
                return Normalize(newSign, 1, newMag);
            }

            // Should be unreachable: we ordered operands so a >= b in layer,
            // and a is at most layer 1 (we handled layer ≥ 2 in step 3).
            return a;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public TycoonNumber Sub(in TycoonNumber other) => Add(other.Neg());

        // -------------------------------------------------------------------
        // Mul — second-most called. Algorithm:
        //   * 0 × x = 0.  ∞ × ±∞ keeps sign; ∞ × 0 = NaN.
        //   * Layer 0 × 0 → straight double multiply.
        //   * Layer 1 × 0 → mag1 + log10(mag0).
        //   * Layer 1 × 1 → mag1 + mag2.
        //   * Layer 2 × {1, 2} → recurse on the layer-below representations.
        //   * Layer ≥ 3 or layer gap ≥ 2 → bigger one wins (its layer was
        //     already so much bigger than b that b's contribution is below
        //     ULP).
        // -------------------------------------------------------------------

        public TycoonNumber Mul(in TycoonNumber other)
        {
            // ---------- 1. NaN / 0 / ∞ ----------
            if (IsNaN || other.IsNaN) return NaN;
            if (_sign == 0 || other._sign == 0)
            {
                // 0 × ∞ = NaN; otherwise 0.
                if (IsInfinity || other.IsInfinity) return NaN;
                return Zero;
            }

            sbyte newSign = (sbyte)(_sign * other._sign);

            if (IsInfinity || other.IsInfinity)
                return newSign > 0 ? PositiveInfinity : NegativeInfinity;

            // ---------- 2. Order operands by magnitude ----------
            TycoonNumber a, b;
            if (CmpAbsInternal(this, other) >= 0) { a = this;  b = other; }
            else                                   { a = other; b = this;  }

            // ---------- 3. Layer 0 × 0 ----------
            if (a._layer == 0 && b._layer == 0)
                return FromDouble(newSign * a._mag * b._mag);

            // ---------- 4. Layer ≥ 3 or gap ≥ 2 → a absorbs b ----------
            if (a._layer >= 3 || a._layer - b._layer >= 2)
                return new TycoonNumber(newSign, a._layer, a._mag);

            // ---------- 5. Layer 1 × 0 ----------
            if (a._layer == 1 && b._layer == 0)
            {
                // a × b = a.sign × 10^a.mag × b.sign × b.mag
                //       = (a.sign × b.sign) × 10^(a.mag + log10(b.mag))
                double newMag = a._mag + DetMath.Log10(b._mag);
                return Normalize(newSign, 1, newMag);
            }

            // ---------- 6. Layer 1 × 1 ----------
            if (a._layer == 1 && b._layer == 1)
            {
                double newMag = a._mag + b._mag;
                return Normalize(newSign, 1, newMag);
            }

            // ---------- 7. Layer 2 × 1 / Layer 2 × 2 ----------
            // Decode each operand's mag as a TycoonNumber one layer lower,
            // sum them (because at layer 2, a*b = 10^(layer1(a) + layer1(b))),
            // then bump up.
            if (a._layer == 2 && (b._layer == 1 || b._layer == 2))
            {
                TycoonNumber aLower = new(
                    (sbyte)SMath.Sign(a._mag), a._layer - 1, SMath.Abs(a._mag));
                TycoonNumber bLower = new(
                    (sbyte)SMath.Sign(b._mag), b._layer - 1, SMath.Abs(b._mag));

                TycoonNumber sum = aLower.Add(bLower);
                // sum represents log10(a) + log10(b) packed; re-encode by
                // bumping its layer.
                return Normalize(newSign, sum._layer + 1, sum._sign * sum._mag);
            }

            // Should be unreachable.
            return new TycoonNumber(newSign, a._layer, a._mag);
        }

        // -------------------------------------------------------------------
        // Div — implemented via reciprocal. Common idiom; correctness is
        // delegated to Mul + Recip.
        // -------------------------------------------------------------------

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public TycoonNumber Div(in TycoonNumber other) => Mul(other.Recip());
    }
}
