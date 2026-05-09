using NUnit.Framework;
using QCore.Math;

namespace QCore.Math.Tests
{
    [TestFixture]
    public class ArithmeticTests
    {
        // Tolerance for "approximately equal" — looser than DefaultTolerance
        // because Phase 1 uses System.Math which is platform-dependent (the
        // Phase 2.5 DetMath module will tighten this to bit-exact).
        private static readonly TycoonNumber Tol = TycoonNumber.FromDouble(1e-9);

        // ============================================================
        // Constants and identities
        // ============================================================

        [Test]
        public void Zero_IsIdentityForAdd()
        {
            var x = TycoonNumber.FromDouble(123.45);
            Assert.That(x + TycoonNumber.Zero, Is.EqualTo(x));
            Assert.That(TycoonNumber.Zero + x, Is.EqualTo(x));
        }

        [Test]
        public void One_IsIdentityForMul()
        {
            var x = TycoonNumber.FromDouble(123.45);
            Assert.That((x * TycoonNumber.One).EqTolerance(x, Tol), Is.True);
            Assert.That((TycoonNumber.One * x).EqTolerance(x, Tol), Is.True);
        }

        [Test]
        public void NegOne_TimesX_EqualsNegX()
        {
            var x = TycoonNumber.FromDouble(123.45);
            Assert.That((TycoonNumber.NegOne * x).EqTolerance(x.Neg(), Tol), Is.True);
        }

        // ============================================================
        // Layer 0 arithmetic
        // ============================================================

        [TestCase( 1.0,  2.0,  3.0)]
        [TestCase( 0.5,  0.25, 0.75)]
        [TestCase(-1.0,  1.0,  0.0)]
        [TestCase(-5.0, -3.0, -8.0)]
        [TestCase( 0.0,  0.0,  0.0)]
        public void Add_Layer0(double a, double b, double expected)
        {
            var x = TycoonNumber.FromDouble(a);
            var y = TycoonNumber.FromDouble(b);
            var sum = x + y;
            Assert.That(sum.EqTolerance(TycoonNumber.FromDouble(expected), Tol), Is.True,
                $"({a}) + ({b}) = {(double)sum}, expected {expected}");
        }

        [TestCase( 2.0,  3.0,  6.0)]
        [TestCase( 0.5,  4.0,  2.0)]
        [TestCase(-2.0,  3.0, -6.0)]
        [TestCase(-2.0, -3.0,  6.0)]
        public void Mul_Layer0(double a, double b, double expected)
        {
            var x = TycoonNumber.FromDouble(a);
            var y = TycoonNumber.FromDouble(b);
            var product = x * y;
            Assert.That(product.EqTolerance(TycoonNumber.FromDouble(expected), Tol), Is.True);
        }

        [TestCase(10.0, 2.0, 5.0)]
        [TestCase(1.0, 4.0, 0.25)]
        public void Div_Layer0(double a, double b, double expected)
        {
            var x = TycoonNumber.FromDouble(a);
            var y = TycoonNumber.FromDouble(b);
            var quotient = x / y;
            Assert.That(quotient.EqTolerance(TycoonNumber.FromDouble(expected), Tol), Is.True);
        }

        [Test]
        public void Sub_Layer0()
        {
            var a = TycoonNumber.FromDouble(10);
            var b = TycoonNumber.FromDouble(3);
            Assert.That((a - b).EqTolerance(TycoonNumber.FromDouble(7), Tol), Is.True);
        }

        // ============================================================
        // Cross-layer arithmetic (layer 0 + layer 1 etc.)
        // ============================================================

        [Test]
        public void Add_LargeNumber_AbsorbsSmall()
        {
            var huge  = TycoonNumber.Parse("1e100");
            var tiny  = TycoonNumber.FromDouble(123);
            // huge + tiny ≈ huge because tiny is below ULP at this scale.
            Assert.That((huge + tiny).EqTolerance(huge, Tol), Is.True);
        }

        [Test]
        public void Add_TwoLargeNumbers_OfSameMagnitude()
        {
            // 1e100 + 1e100 = 2e100
            var a = TycoonNumber.Parse("1e100");
            var b = TycoonNumber.Parse("1e100");
            var expected = TycoonNumber.Parse("2e100");
            var sum = a + b;
            Assert.That(sum.EqTolerance(expected, Tol), Is.True,
                $"got {sum}, expected {expected}");
        }

        [Test]
        public void Mul_PromotesToHigherLayer()
        {
            // 1e150 × 1e200 = 1e350 (overflow double, must use layer 1)
            var a = TycoonNumber.Parse("1e150");
            var b = TycoonNumber.Parse("1e200");
            var product = a * b;

            Assert.That(product.Layer, Is.EqualTo(1));
            Assert.That(product.Sign, Is.EqualTo((sbyte)1));
            // mag should be ≈ 350.0
            Assert.That(product.Mag, Is.EqualTo(350.0).Within(1e-9));
        }

        [Test]
        public void Div_VeryLargeBySmall_StaysHuge()
        {
            // 1e500 / 1e100 = 1e400
            var a = TycoonNumber.Parse("1e500");
            var b = TycoonNumber.Parse("1e100");
            var quotient = a / b;
            Assert.That(quotient.Layer, Is.EqualTo(1));
            Assert.That(quotient.Mag, Is.EqualTo(400.0).Within(1e-9));
        }

        // ============================================================
        // Sign / negation / reciprocal
        // ============================================================

        [Test]
        public void Neg_FlipsSign()
        {
            var x = TycoonNumber.Parse("1e50");
            var nx = -x;
            Assert.That(nx.Sign, Is.EqualTo((sbyte)-1));
            Assert.That((x + nx).IsZero, Is.True);
        }

        [Test]
        public void Abs_OnNegative_ReturnsPositive()
        {
            var x = TycoonNumber.FromDouble(-7.5);
            Assert.That(x.Abs().Sign, Is.EqualTo((sbyte)1));
            Assert.That(x.Abs().Mag, Is.EqualTo(7.5));
        }

        [Test]
        public void Recip_OfTen_IsOneTenth()
        {
            var ten = TycoonNumber.Ten;
            var oneTenth = ten.Recip();
            Assert.That(oneTenth.EqTolerance(TycoonNumber.FromDouble(0.1), Tol), Is.True);
        }

        [Test]
        public void Recip_OfRecip_IsIdentity()
        {
            var x = TycoonNumber.Parse("1e123");
            var rr = x.Recip().Recip();
            Assert.That(rr.EqTolerance(x, Tol), Is.True);
        }

        // ============================================================
        // Special values: NaN, Infinity
        // ============================================================

        [Test]
        public void NaN_PropagatesThroughAdd()
        {
            var nan = TycoonNumber.NaN;
            var x   = TycoonNumber.One;
            Assert.That((nan + x).IsNaN, Is.True);
            Assert.That((x + nan).IsNaN, Is.True);
        }

        [Test]
        public void InfinityMinusInfinity_IsNaN()
        {
            Assert.That((TycoonNumber.PositiveInfinity + TycoonNumber.NegativeInfinity).IsNaN, Is.True);
        }

        [Test]
        public void ZeroTimesInfinity_IsNaN()
        {
            Assert.That((TycoonNumber.Zero * TycoonNumber.PositiveInfinity).IsNaN, Is.True);
        }

        [Test]
        public void Infinity_PlusFinite_StaysInfinity()
        {
            var inf = TycoonNumber.PositiveInfinity;
            var sum = inf + TycoonNumber.One;
            Assert.That(sum.IsInfinity, Is.True);
            Assert.That(sum.Sign, Is.EqualTo((sbyte)1));
        }

        // ============================================================
        // Comparison
        // ============================================================

        [Test]
        public void Cmp_AcrossLayers()
        {
            var small = TycoonNumber.FromDouble(1e10);
            var big   = TycoonNumber.Parse("1e500");
            Assert.That(small < big, Is.True);
            Assert.That(big > small, Is.True);
            Assert.That(small <= big, Is.True);
            Assert.That(big >= small, Is.True);
        }

        [Test]
        public void Cmp_NegativeLessThanPositive()
        {
            var neg = TycoonNumber.Parse("-1e500");
            var pos = TycoonNumber.FromDouble(1);
            Assert.That(neg < pos, Is.True);
        }

        [Test]
        public void EqTolerance_AccumulatedError_StillEqual()
        {
            // Build (1 + 1 + 1 + ... 100 times) and compare against 100.
            var sum = TycoonNumber.Zero;
            for (int i = 0; i < 100; i++) sum += TycoonNumber.One;
            Assert.That(sum.EqTolerance(TycoonNumber.FromDouble(100), Tol), Is.True);
        }

        // ============================================================
        // Tycoon-typical scenarios — sanity checks
        // ============================================================

        [Test]
        public void Tycoon_IncomeOverTime_GrowsCorrectly()
        {
            // 1 unit/sec for 1e6 seconds — verify simple accumulation works.
            var perSec = TycoonNumber.FromDouble(1.5);
            var seconds = TycoonNumber.FromDouble(1e6);
            var total = perSec * seconds;
            Assert.That(total.EqTolerance(TycoonNumber.FromDouble(1.5e6), Tol), Is.True);
        }

        [Test]
        public void Tycoon_PrestigeMultiplier_StacksLinearly()
        {
            // Money × 2^10 (1024×) — still in double range.
            var money = TycoonNumber.FromDouble(1e9);
            var mult  = TycoonNumber.FromDouble(1024);
            var total = money * mult;
            Assert.That(total.EqTolerance(TycoonNumber.FromDouble(1.024e12), Tol), Is.True);
        }
    }
}
