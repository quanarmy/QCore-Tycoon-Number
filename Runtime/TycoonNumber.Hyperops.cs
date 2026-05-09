using QCore.Math.Internal;
using SMath = System.Math;

namespace QCore.Math
{
    public readonly partial struct TycoonNumber
    {
        // -------------------------------------------------------------------
        // Hyperoperations — Tetration, super-log, Lambert W, Pentation.
        //
        // These operate at scales where the conventional (sign, layer, mag)
        // representation starts to creak; correctness here is the whole
        // point of break_eternity, so we stay close to the JS reference.
        // -------------------------------------------------------------------

        // ============================================================
        // Tetrate — base ↑↑ height.
        //
        //   base ↑↑ 0 = 1
        //   base ↑↑ 1 = base
        //   base ↑↑ 2 = base ^ base
        //   base ↑↑ n = base ^ (base ↑↑ (n-1))
        //
        // For non-integer height we interpolate via the analytic critical
        // table (bases 2..10) or linear approximation (other bases / linear
        // flag).
        // ============================================================

        /// <summary>this ↑↑ height with default payload of 1.</summary>
        public TycoonNumber Tetrate(double height, bool linear = false)
            => TetrateImpl(height, One, linear);

        /// <summary>this ↑↑ height with explicit tower-top payload.</summary>
        /// <remarks>
        /// Equivalent to applying <c>this^(...)</c> to <paramref name="payload"/>
        /// <paramref name="height"/> times. Default-payload form (above) uses
        /// <see cref="One"/>, matching break_eternity.js convention.
        /// </remarks>
        public TycoonNumber TetrateWithPayload(double height, in TycoonNumber payload, bool linear = false)
            => TetrateImpl(height, payload, linear);

        private TycoonNumber TetrateImpl(double height, in TycoonNumber payload, bool linear)
        {
            if (IsNaN || double.IsNaN(height)) return NaN;
            if (height == 0)  return payload;
            if (height == 1)  return Pow(payload);
            if (height < 0)   return IteratedLog(-height, this, linear);

            int intHeight = (int)SMath.Floor(height);
            double frac = height - intHeight;

            // Decide starting value (the "top of the tower"):
            //   * Non-default payload → start there, fractional via linear mix.
            //   * Default payload (One) + analytic table → use critical value.
            //   * Otherwise → start at One, linear approx for fractional.
            TycoonNumber result;
            bool isDefaultPayload = payload.Equals(One);

            if (!isDefaultPayload)
            {
                result = payload;
                if (frac > 0)
                {
                    TycoonNumber stepped = Pow(result);
                    result = result + (stepped - result) * FromDouble(frac);
                }
            }
            else if (frac > 0 && !linear &&
                     _layer == 0 && _sign > 0 &&
                     CriticalTetrTable.HasTable(_mag))
            {
                // Critical table holds  this ↑↑ frac  directly (for bases 2..10).
                result = FromDouble(CriticalTetrTable.InterpolateAtHeight(_mag, frac));
            }
            else
            {
                result = One;
                if (frac > 0)
                {
                    // Linear approx: 1 + (this - 1) * frac.
                    result = result + (this - One) * FromDouble(frac);
                }
            }

            // Integer iterations: result ← this^result, intHeight times.
            for (int i = 0; i < intHeight; i++)
            {
                if (result.IsInfinity) return result;
                result = Pow(result);
                if (result._layer > 1_000_000) return PositiveInfinity;
            }

            return result;
        }

        public static TycoonNumber Tetrate(in TycoonNumber baseValue, double height)
            => baseValue.Tetrate(height);

        /// <summary>Alias of <see cref="Tetrate(double, bool)"/>.</summary>
        public TycoonNumber IteratedExp(double height, bool linear = false)
            => Tetrate(height, linear);

        // ============================================================
        // IteratedLog — apply log_base `times` times.
        //
        //   iteratedLog(x, b, n) = log_b(log_b(...log_b(x))) (n times)
        //
        // Equivalently the inverse of Tetrate: if y = b ↑↑ h then
        // iteratedlog(y, b, h) = the original argument.
        // ============================================================

        public TycoonNumber IteratedLog(double times, in TycoonNumber baseValue, bool linear = false)
        {
            if (IsNaN || double.IsNaN(times)) return NaN;
            if (times == 0) return this;

            if (times < 0)
                return baseValue.TetrateWithPayload(-times, this, linear);

            TycoonNumber result = this;
            int intTimes = (int)SMath.Floor(times);
            double frac = times - intTimes;

            for (int i = 0; i < intTimes; i++)
            {
                if (result._sign <= 0) return NaN;
                result = result.Log(baseValue);
                if (result.IsInfinity) return result;
            }

            // Fractional remainder — same linear approximation as in Tetrate.
            if (frac > 0)
                result = result - (result - result.Log(baseValue)) * FromDouble(frac);

            return result;
        }

        // ============================================================
        // Slog — super-logarithm. Inverse of tetration: tells you the
        // tower height needed to reach this value with the given base.
        //
        //   slog(b ↑↑ n, b) = n
        // ============================================================

        public TycoonNumber Slog(in TycoonNumber baseValue = default, bool linear = false)
        {
            // Default base = 10 — when caller writes `x.Slog()` without a base,
            // the `default(TycoonNumber)` sentinel surfaces here.
            TycoonNumber b = (baseValue._sign == 0 && baseValue._mag == 0) ? Ten : baseValue;
            if (IsNaN) return NaN;
            if (_sign <= 0) return NegativeInfinity;
            if (b.Lte(One)) return NaN;

            // Bisection — find h such that base ↑↑ h ≈ this.
            double lo = -1, hi = 1e6;
            while (b.Tetrate(hi, linear).Lt(this) && hi < 1e15) hi *= 2;
            while (b.Tetrate(lo, linear).Gt(this) && lo > -1e6) lo *= 2;

            for (int i = 0; i < 100; i++)
            {
                double mid = (lo + hi) / 2;
                TycoonNumber v = b.Tetrate(mid, linear);
                if (v.Lt(this)) lo = mid; else hi = mid;
                if (hi - lo < 1e-12) break;
            }
            return FromDouble((lo + hi) / 2);
        }

        // ============================================================
        // LambertW — solves z = w * e^w for w (principal branch).
        //
        // Halley's method, seeded with an asymptotic expansion. Used
        // internally by tetrate/pentate for analytic continuation.
        // ============================================================

        public TycoonNumber LambertW()
        {
            if (IsNaN) return NaN;
            if (_sign < 0)
            {
                // Real domain: principal branch valid for x ≥ -1/e.
                if (Lt(FromDouble(-0.36787944117144233))) return NaN;
            }

            // Use Halley's method on the double approximation when we can.
            if (_layer <= 1 && Abs().Lte(FromDouble(1e15)))
            {
                double x = ToDouble();
                double w = x < 1 ? x : DetMath.Ln(x + 1);  // deterministic initial guess
                for (int i = 0; i < 100; i++)
                {
                    double ew = DetMath.Exp(w);
                    double wew = w * ew;
                    double delta = (wew - x) / (ew * (w + 1) - (w + 2) * (wew - x) / (2 * w + 2));
                    double newW = w - delta;
                    if (SMath.Abs(newW - w) < 1e-14 * SMath.Abs(newW)) { w = newW; break; }
                    w = newW;
                }
                return FromDouble(w);
            }

            // For very large values: W(x) ≈ ln(x) - ln(ln(x)).
            TycoonNumber lnX = Ln();
            return lnX - lnX.Ln();
        }

        public static TycoonNumber LambertW(in TycoonNumber x) => x.LambertW();

        // ============================================================
        // Pentate — base ↑↑↑ height = iterated tetration.
        // Rare; mostly for completeness.
        // ============================================================

        /// <summary>
        /// Pentation: <c>this ↑↑↑ height</c>. Iterated tetration.
        /// </summary>
        /// <remarks>
        /// Phase 3 implementation handles only integer heights with default
        /// payload (= 1). For tycoon use cases pentation is rarely needed;
        /// when it is, the result usually saturates to <c>PositiveInfinity</c>
        /// after a few iterations regardless.
        /// </remarks>
        public TycoonNumber Pentate(double height, bool linear = true)
        {
            if (IsNaN || double.IsNaN(height)) return NaN;
            if (height == 0) return One;
            if (height == 1) return this;

            TycoonNumber result = this;
            int intHeight = (int)SMath.Floor(height);

            // Each step: result = this ↑↑ result. Casts to double can truncate,
            // but at this scale anything fitting in a double already produces
            // an effectively-infinite tetration result.
            for (int i = 1; i < intHeight; i++)
            {
                if (result.IsInfinity) return result;
                double h = result.ToDouble();
                if (double.IsInfinity(h) || h > 1_000_000) return PositiveInfinity;
                result = Tetrate(h, linear);
            }
            return result;
        }

        // ============================================================
        // Factorial / Gamma / LnGamma — Stirling approximation.
        // Useful for tycoon mechanics that scale with permutations.
        // ============================================================

        public TycoonNumber Factorial()
        {
            if (IsNaN || _sign < 0) return NaN;
            // Gamma(n+1) = n!
            return (this + One).Gamma();
        }

        public TycoonNumber Gamma()
        {
            if (IsNaN) return NaN;
            if (_sign < 0) return NaN;
            // Reflection identity Γ(x) = π / (sin(πx) Γ(1-x)) is not implemented
            // (we don't need it for tycoon use cases — values are always ≥ 1).
            // Just return NaN below 0.5 rather than a bogus partial answer.
            if (_layer == 0 && _mag < 0.5) return NaN;

            if (_layer == 0 && _mag <= 170)
            {
                // Stirling's approximation. All transcendentals via DetMath
                // for cross-device determinism.
                double x = _mag;
                double approx = SMath.Sqrt(2 * SMath.PI) *
                                DetMath.Exp((x - 0.5) * DetMath.Ln(x)) *   // x^(x-0.5) = exp((x-0.5)·ln(x))
                                DetMath.Exp(-x);
                return FromDouble(approx);
            }
            // Larger: use ln(Gamma) then exp.
            return LnGamma().Exp();
        }

        public TycoonNumber LnGamma()
        {
            if (IsNaN) return NaN;
            if (_sign < 0) return NaN;

            // ln Gamma(x) ≈ (x - 1/2) ln(x) - x + (1/2) ln(2π) + 1/(12x) - ...
            // For tycoon needs the leading term suffices at large x.
            TycoonNumber lnX = Ln();
            return (this - FromDouble(0.5)) * lnX - this + FromDouble(0.91893853320467267);
        }
    }
}
