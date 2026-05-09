using NUnit.Framework;
using QCore.Math;

namespace QCore.Math.Tests
{
    [TestFixture]
    public class ParseRoundTripTests
    {
        private static readonly TycoonNumber Tol = TycoonNumber.FromDouble(1e-9);

        // ============================================================
        // Layer 0 — plain decimal
        // ============================================================

        [TestCase("0",       0.0)]
        [TestCase("1",       1.0)]
        [TestCase("-1",     -1.0)]
        [TestCase("123.45",  123.45)]
        [TestCase("-1e-10", -1e-10)]
        public void Parse_Layer0(string input, double expected)
        {
            var n = TycoonNumber.Parse(input);
            Assert.That(n.EqTolerance(TycoonNumber.FromDouble(expected), Tol), Is.True);
        }

        // ============================================================
        // Layer 1 — scientific
        // ============================================================

        [TestCase("1e100")]
        [TestCase("-1e100")]
        [TestCase("1.5e308")]
        [TestCase("2.5e500")]      // beyond double range, must be layer 1
        [TestCase("1e-200")]
        public void Parse_Layer1_AndBack(string input)
        {
            var n = TycoonNumber.Parse(input);
            // Round-trip the value through string form and re-parse.
            string canonical = n.ToInvariantString();
            var n2 = TycoonNumber.Parse(canonical);
            Assert.That(n2.EqTolerance(n, Tol), Is.True,
                $"round-trip failed: {input} → {canonical} → {n2.ToInvariantString()}");
        }

        // ============================================================
        // Special tokens
        // ============================================================

        [Test]
        public void Parse_NaN()
        {
            Assert.That(TycoonNumber.Parse("NaN").IsNaN, Is.True);
        }

        [Test]
        public void Parse_PositiveInfinity()
        {
            Assert.That(TycoonNumber.Parse("Infinity").IsInfinity, Is.True);
            Assert.That(TycoonNumber.Parse("Infinity").Sign, Is.EqualTo((sbyte)1));
        }

        [Test]
        public void Parse_NegativeInfinity()
        {
            var n = TycoonNumber.Parse("-Infinity");
            Assert.That(n.IsInfinity, Is.True);
            Assert.That(n.Sign, Is.EqualTo((sbyte)-1));
        }

        // ============================================================
        // Eternity form  (e^N)mag
        // ============================================================

        [Test]
        public void Parse_EternityForm_RoundTrip()
        {
            // Force a layer-2 value via FromComponents bypass + Normalize, to
            // get something whose ToInvariantString returns the (e^N) form.
            var n = TycoonNumber.Normalize(1, 2, 50);
            Assert.That(n.Layer, Is.EqualTo(2));
            string s = n.ToInvariantString();
            var n2 = TycoonNumber.Parse(s);
            Assert.That(n2, Is.EqualTo(n),
                $"round-trip eternity form: {s}");
        }

        // ============================================================
        // Failure cases — TryParse returns false, Parse throws
        // ============================================================

        [TestCase("")]
        [TestCase("abc")]
        [TestCase("1.2.3")]
        [TestCase("--1")]
        public void TryParse_Invalid_ReturnsFalse(string input)
        {
            Assert.That(TycoonNumber.TryParse(input, out _), Is.False);
        }

        [Test]
        public void Parse_Null_Throws()
        {
            Assert.Throws<System.ArgumentNullException>(() => TycoonNumber.Parse((string)null));
        }
    }
}
