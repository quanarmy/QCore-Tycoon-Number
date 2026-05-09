using NUnit.Framework;
using QCore.Math;

namespace QCore.Math.Tests
{
    [TestFixture]
    public class PowerTests
    {
        private static readonly TycoonNumber Tol = TycoonNumber.FromDouble(1e-9);
        private static readonly TycoonNumber LooseTol = TycoonNumber.FromDouble(1e-6);

        // ============================================================
        // Pow10 — fundamental primitive
        // ============================================================

        [Test]
        public void Pow10_OfZero_IsOne()
            => Assert.That(TycoonNumber.Zero.Pow10().EqTolerance(TycoonNumber.One, Tol));

        [Test]
        public void Pow10_OfOne_IsTen()
            => Assert.That(TycoonNumber.One.Pow10().EqTolerance(TycoonNumber.Ten, Tol));

        [TestCase(2.0,  100.0)]
        [TestCase(308.0, 1e308)]
        public void Pow10_LayerZero_SmallExp(double exp, double expected)
        {
            var result = TycoonNumber.FromDouble(exp).Pow10();
            Assert.That(result.EqTolerance(TycoonNumber.FromDouble(expected), LooseTol));
        }

        [Test]
        public void Pow10_LargeExp_PromotesLayer()
        {
            // 10^500 — beyond double range
            var x = TycoonNumber.FromDouble(500);
            var r = x.Pow10();
            Assert.That(r.Layer, Is.EqualTo(1));
            Assert.That(r.Mag, Is.EqualTo(500.0).Within(1e-9));
        }

        // ============================================================
        // Pow — generalized exponentiation
        // ============================================================

        [TestCase(2.0,  10.0,   1024.0)]
        [TestCase(3.0,   3.0,    27.0)]
        [TestCase(10.0, 100.0,  1e100)]
        public void Pow_Basics(double a, double b, double expected)
        {
            var result = TycoonNumber.FromDouble(a).Pow(TycoonNumber.FromDouble(b));
            Assert.That(result.EqTolerance(TycoonNumber.FromDouble(expected), LooseTol),
                $"{a}^{b} = {result.ToInvariantString()}, expected {expected}");
        }

        [Test]
        public void Pow_AnythingToZero_IsOne()
        {
            Assert.That(TycoonNumber.FromDouble(123).Pow(TycoonNumber.Zero)
                .EqTolerance(TycoonNumber.One, Tol));
        }

        [Test]
        public void Pow_ZeroToZero_IsOne()
        {
            Assert.That(TycoonNumber.Zero.Pow(TycoonNumber.Zero).Equals(TycoonNumber.One));
        }

        [Test]
        public void Pow_ZeroToPositive_IsZero()
        {
            Assert.That(TycoonNumber.Zero.Pow(TycoonNumber.FromDouble(5)).IsZero);
        }

        [Test]
        public void Pow_NegativeToOddInteger_NegativeResult()
        {
            // (-2)^3 = -8
            var result = TycoonNumber.FromDouble(-2).Pow(TycoonNumber.FromDouble(3));
            Assert.That(result.EqTolerance(TycoonNumber.FromDouble(-8), Tol));
        }

        [Test]
        public void Pow_NegativeToEvenInteger_PositiveResult()
        {
            // (-2)^4 = 16
            var result = TycoonNumber.FromDouble(-2).Pow(TycoonNumber.FromDouble(4));
            Assert.That(result.EqTolerance(TycoonNumber.FromDouble(16), Tol));
        }

        [Test]
        public void Pow_NegativeToNonInteger_IsNaN()
        {
            // (-2)^0.5 = NaN (would be complex)
            var result = TycoonNumber.FromDouble(-2).Pow(TycoonNumber.FromDouble(0.5));
            Assert.That(result.IsNaN);
        }

        [Test]
        public void Pow_LargeBase_LargeExp_Layer1()
        {
            // 1e10 ^ 50 = 1e500 — must overflow into layer 1
            var b = TycoonNumber.FromDouble(1e10);
            var e = TycoonNumber.FromDouble(50);
            var r = b.Pow(e);
            Assert.That(r.Layer, Is.EqualTo(1));
            Assert.That(r.Mag, Is.EqualTo(500.0).Within(1e-6));
        }

        // ============================================================
        // Sqrt / Sqr / Cube / Cbrt
        // ============================================================

        [TestCase(0.0,   0.0)]
        [TestCase(1.0,   1.0)]
        [TestCase(4.0,   2.0)]
        [TestCase(100.0, 10.0)]
        public void Sqrt_Layer0(double input, double expected)
        {
            var result = TycoonNumber.FromDouble(input).Sqrt();
            Assert.That(result.EqTolerance(TycoonNumber.FromDouble(expected), Tol));
        }

        [Test]
        public void Sqrt_OfNegative_IsNaN()
            => Assert.That(TycoonNumber.FromDouble(-4).Sqrt().IsNaN);

        [Test]
        public void Sqrt_LargeNumber_HalvesLog()
        {
            // sqrt(1e500) = 1e250
            var x = TycoonNumber.Parse("1e500");
            var s = x.Sqrt();
            Assert.That(s.Layer, Is.EqualTo(1));
            Assert.That(s.Mag, Is.EqualTo(250.0).Within(1e-9));
        }

        [Test]
        public void Sqr_Then_Sqrt_RoundTrip()
        {
            var x = TycoonNumber.Parse("1e123");
            var roundTrip = x.Sqr().Sqrt();
            Assert.That(roundTrip.EqTolerance(x, Tol));
        }

        [Test]
        public void Cube_Then_Cbrt_RoundTrip()
        {
            var x = TycoonNumber.FromDouble(7.5);
            Assert.That(x.Cube().Cbrt().EqTolerance(x, LooseTol));
        }

        // ============================================================
        // Exp / Ln
        // ============================================================

        [Test]
        public void Exp_Of0_IsOne()
            => Assert.That(TycoonNumber.Zero.Exp().EqTolerance(TycoonNumber.One, Tol));

        [Test]
        public void Exp_OfLn_IsIdentity()
        {
            var x = TycoonNumber.FromDouble(7.5);
            Assert.That(x.Ln().Exp().EqTolerance(x, LooseTol));
        }

        [Test]
        public void Ln_OfExp_IsIdentity()
        {
            var x = TycoonNumber.FromDouble(3.5);
            Assert.That(x.Exp().Ln().EqTolerance(x, LooseTol));
        }

        [Test]
        public void Exp_HugeArgument_PromotesLayer()
        {
            // exp(1000) ≈ 1.97e434 — must be layer 1
            var r = TycoonNumber.FromDouble(1000).Exp();
            Assert.That(r.Layer, Is.EqualTo(1));
        }

        // ============================================================
        // Log10 / Log2 / Log(base)
        // ============================================================

        [TestCase(1.0,    0.0)]
        [TestCase(10.0,   1.0)]
        [TestCase(100.0,  2.0)]
        [TestCase(1e10,  10.0)]
        public void Log10_Basics(double input, double expected)
        {
            var result = TycoonNumber.FromDouble(input).Log10();
            Assert.That(result.EqTolerance(TycoonNumber.FromDouble(expected), Tol));
        }

        [Test]
        public void Log10_OfHugeNumber_GivesExponent()
        {
            // log10(1e500) = 500
            var x = TycoonNumber.Parse("1e500");
            var l = x.Log10();
            Assert.That(l.EqTolerance(TycoonNumber.FromDouble(500), Tol));
        }

        [Test]
        public void Log10_OfZero_IsNaN()
            => Assert.That(TycoonNumber.Zero.Log10().IsNaN);

        [Test]
        public void Log10_OfNegative_IsNaN()
            => Assert.That(TycoonNumber.FromDouble(-1).Log10().IsNaN);

        [Test]
        public void Log2_Of1024_Is10()
            => Assert.That(TycoonNumber.FromDouble(1024).Log2()
                .EqTolerance(TycoonNumber.FromDouble(10), Tol));

        // ============================================================
        // Floor / Ceil / Round / Trunc
        // ============================================================

        [TestCase(3.7,   3.0)]
        [TestCase(-3.7, -4.0)]
        [TestCase(5.0,   5.0)]
        public void Floor_Basics(double input, double expected)
            => Assert.That(TycoonNumber.FromDouble(input).Floor()
                .EqTolerance(TycoonNumber.FromDouble(expected), Tol));

        [TestCase(3.2,   4.0)]
        [TestCase(-3.7, -3.0)]
        public void Ceil_Basics(double input, double expected)
            => Assert.That(TycoonNumber.FromDouble(input).Ceil()
                .EqTolerance(TycoonNumber.FromDouble(expected), Tol));

        [TestCase(3.5,   4.0)]      // banker's rounding
        [TestCase(2.5,   2.0)]
        public void Round_Basics(double input, double expected)
            => Assert.That(TycoonNumber.FromDouble(input).Round()
                .EqTolerance(TycoonNumber.FromDouble(expected), Tol));

        // ============================================================
        // Mod
        // ============================================================

        [TestCase(10.0, 3.0,  1.0)]
        [TestCase(15.5, 5.0,  0.5)]
        [TestCase(-7.0, 3.0,  2.0)]   // floored modulo
        public void Mod_Basics(double a, double b, double expected)
            => Assert.That(TycoonNumber.FromDouble(a).Mod(TycoonNumber.FromDouble(b))
                .EqTolerance(TycoonNumber.FromDouble(expected), Tol));

        // ============================================================
        // Layer 2-5 string round-trip ("ee15", "eee50")
        // ============================================================

        [TestCase("ee15", 1)]
        [TestCase("ee100.5", 1)]
        [TestCase("eee50", 1)]
        [TestCase("eeee10", 1)]
        public void Parse_StackedEForm(string input, int expectedSign)
        {
            var n = TycoonNumber.Parse(input);
            Assert.That(n.Sign, Is.EqualTo((sbyte)expectedSign));
            string canonical = n.ToInvariantString();
            var roundTrip = TycoonNumber.Parse(canonical);
            Assert.That(roundTrip, Is.EqualTo(n),
                $"round-trip: {input} → {canonical} → {roundTrip.ToInvariantString()}");
        }

        [Test]
        public void Parse_EeForm_NegativeSign()
        {
            var n = TycoonNumber.Parse("-ee15");
            Assert.That(n.Sign, Is.EqualTo((sbyte)-1));
            Assert.That(n.Layer, Is.EqualTo(2));
            Assert.That(n.Mag, Is.EqualTo(15.0).Within(1e-9));
        }
    }
}
