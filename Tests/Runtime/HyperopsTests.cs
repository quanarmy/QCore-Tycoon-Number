using NUnit.Framework;
using QCore.Math;

namespace QCore.Math.Tests
{
    [TestFixture]
    public class HyperopsTests
    {
        private static readonly TycoonNumber Tol = TycoonNumber.FromDouble(1e-6);

        // ============================================================
        // Tetrate — integer heights
        // ============================================================

        [Test]
        public void Tetrate_2_3_Is16()
        {
            // 2 ↑↑ 3 = 2^(2^2) = 2^4 = 16
            var result = TycoonNumber.FromDouble(2).Tetrate(3);
            Assert.That(result.EqTolerance(TycoonNumber.FromDouble(16), Tol),
                $"got {result}");
        }

        [Test]
        public void Tetrate_3_3_Is_3_Up_27()
        {
            // 3 ↑↑ 3 = 3^(3^3) = 3^27 = 7625597484987
            var result = TycoonNumber.FromDouble(3).Tetrate(3);
            Assert.That(result.EqTolerance(TycoonNumber.FromDouble(7625597484987.0), Tol),
                $"got {result}");
        }

        [Test]
        public void Tetrate_10_3_Is_10E10()
        {
            // 10 ↑↑ 3 = 10^(10^10) = 10^10000000000 — layer 2
            var result = TycoonNumber.FromDouble(10).Tetrate(3);
            Assert.That(result.Layer, Is.EqualTo(2),
                $"expected layer 2, got {result}");
        }

        [Test]
        public void Tetrate_HeightZero_IsOne()
        {
            var result = TycoonNumber.FromDouble(10).Tetrate(0);
            Assert.That(result.EqTolerance(TycoonNumber.One, Tol));
        }

        [Test]
        public void Tetrate_HeightOne_IsBase()
        {
            var result = TycoonNumber.FromDouble(7).Tetrate(1);
            Assert.That(result.EqTolerance(TycoonNumber.FromDouble(7), Tol));
        }

        // ============================================================
        // Tetrate fractional — analytic critical table
        // ============================================================

        [Test]
        public void Tetrate_10_HalfHeight_IsBetween1And10()
        {
            // 10 ↑↑ 0.5 should be roughly 2.5 per Robbins' analytic continuation
            var result = TycoonNumber.FromDouble(10).Tetrate(0.5);
            Assert.That(result.Gt(TycoonNumber.FromDouble(1)), Is.True);
            Assert.That(result.Lt(TycoonNumber.FromDouble(10)), Is.True);
        }

        // ============================================================
        // IteratedLog — inverse of tetrate
        // ============================================================

        [Test]
        public void IteratedLog_Inverts_Tetrate()
        {
            // tetrate(10, 3) starts from payload=1 and applies 10^ three times,
            // ending with 10^(10^10). Three applications of log_10 unwind the
            // tower back to the payload (1).
            var x = TycoonNumber.FromDouble(10).Tetrate(3);
            var back = x.IteratedLog(3, TycoonNumber.Ten);
            Assert.That(back.EqTolerance(TycoonNumber.One, TycoonNumber.FromDouble(1e-3)));
        }

        [Test]
        public void IteratedLog_OneStepBack_GivesTowerOfHeightMinus1()
        {
            // Apply log_10 twice to 10^(10^10) → 10. (height 3 - 2 applications = height 1)
            var x = TycoonNumber.FromDouble(10).Tetrate(3);
            var back = x.IteratedLog(2, TycoonNumber.Ten);
            Assert.That(back.EqTolerance(TycoonNumber.FromDouble(10), TycoonNumber.FromDouble(1e-3)));
        }

        // ============================================================
        // Slog — super-log (inverse of tetrate)
        // ============================================================

        [Test]
        public void Slog_Of_Tetrate_RoundTrip_Integer()
        {
            // slog_10(10 ↑↑ 5) ≈ 5
            var x = TycoonNumber.FromDouble(10).Tetrate(5);
            var s = x.Slog(TycoonNumber.Ten);
            Assert.That(s.EqTolerance(TycoonNumber.FromDouble(5), TycoonNumber.FromDouble(0.1)));
        }

        // ============================================================
        // LambertW
        // ============================================================

        [Test]
        public void LambertW_Of_E_Is_1()
        {
            // W(e) = 1
            var e = TycoonNumber.FromDouble(System.Math.E);
            var w = e.LambertW();
            Assert.That(w.EqTolerance(TycoonNumber.One, TycoonNumber.FromDouble(1e-10)));
        }

        [Test]
        public void LambertW_Of_0_Is_0()
        {
            var w = TycoonNumber.Zero.LambertW();
            Assert.That(w.EqTolerance(TycoonNumber.Zero, Tol));
        }

        [Test]
        public void LambertW_OfWeWFormulaHolds()
        {
            // W(z) satisfies W(z) * e^W(z) = z.
            for (double z = 1.0; z <= 1e10; z *= 10)
            {
                var zNum = TycoonNumber.FromDouble(z);
                var w = zNum.LambertW();
                var check = w * w.Exp();
                Assert.That(check.EqTolerance(zNum, TycoonNumber.FromDouble(1e-6)),
                    $"W({z})={(double)w}, w*e^w={(double)check}");
            }
        }

        // ============================================================
        // Pentate
        // ============================================================

        [Test]
        public void Pentate_HeightZero_IsOne()
        {
            var r = TycoonNumber.FromDouble(2).Pentate(0);
            Assert.That(r.EqTolerance(TycoonNumber.One, Tol));
        }

        [Test]
        public void Pentate_2_2_Is4()
        {
            // 2 ↑↑↑ 2 = 2 ↑↑ 2 = 4
            var r = TycoonNumber.FromDouble(2).Pentate(2);
            Assert.That(r.EqTolerance(TycoonNumber.FromDouble(4), Tol));
        }

        // ============================================================
        // Factorial / Gamma
        // ============================================================

        [TestCase(1.0,   1.0)]
        [TestCase(5.0, 120.0)]
        [TestCase(10.0, 3628800.0)]
        public void Factorial_Basics(double input, double expected)
        {
            var r = TycoonNumber.FromDouble(input).Factorial();
            // Stirling has ~1% error at small n; loosen tolerance.
            var rel = (double)r / expected;
            Assert.That(rel, Is.EqualTo(1.0).Within(0.05),
                $"{input}! ≈ {(double)r}, expected {expected}");
        }

        [Test]
        public void Factorial_LargeInput_IsHuge()
        {
            // 100! ≈ 9.33e157
            var r = TycoonNumber.FromDouble(100).Factorial();
            Assert.That(r.Layer, Is.GreaterThanOrEqualTo(1));
        }
    }
}
