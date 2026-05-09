using NUnit.Framework;
using QCore.Math;

namespace QCore.Math.Tests
{
    [TestFixture]
    public class NormalizeTests
    {
        // ============================================================
        // Zero handling
        // ============================================================

        [Test]
        public void Sign0_AlwaysCollapsesToZero()
        {
            var n = TycoonNumber.Normalize(0, 5, 1234);
            Assert.That(n.IsZero, Is.True);
            Assert.That(n, Is.EqualTo(TycoonNumber.Zero));
        }

        [Test]
        public void Mag0Layer0_CollapsesToZero()
        {
            var n = TycoonNumber.Normalize(1, 0, 0);
            Assert.That(n, Is.EqualTo(TycoonNumber.Zero));
        }

        [Test]
        public void NegativeZeroDouble_NormalizesToZero()
        {
            var n = TycoonNumber.FromDouble(-0.0);
            Assert.That(n, Is.EqualTo(TycoonNumber.Zero));
        }

        // ============================================================
        // Sign extraction
        // ============================================================

        [Test]
        public void NegativeMagAtLayer0_FlipsSign()
        {
            // Pretend the user constructed (1, 0, -5). After normalize it
            // should become (-1, 0, 5).
            var n = TycoonNumber.Normalize(1, 0, -5);
            Assert.That(n.Sign, Is.EqualTo((sbyte)-1));
            Assert.That(n.Layer, Is.EqualTo(0));
            Assert.That(n.Mag, Is.EqualTo(5));
        }

        // ============================================================
        // Promotion to layer 1
        // ============================================================

        [Test]
        public void HugeLayer0Mag_PromotesToLayer1()
        {
            // 1e20 is below EXP_LIMIT (9e15) so... wait it's bigger.
            // 1e20 > 9e15 → promote.
            var n = TycoonNumber.Normalize(1, 0, 1e20);
            Assert.That(n.Layer, Is.EqualTo(1));
            Assert.That(n.Mag, Is.EqualTo(20.0).Within(1e-9));
        }

        [Test]
        public void TinyPositiveMag_PromotesViaNegativeMag()
        {
            // Mag below FIRST_NEG_LAYER (~1.11e-16) needs to go to layer 1
            // with a negative log10 mag.
            var n = TycoonNumber.Normalize(1, 0, 1e-200);
            Assert.That(n.Layer, Is.EqualTo(1));
            Assert.That(n.Mag, Is.EqualTo(-200.0).Within(1e-9));
        }

        // ============================================================
        // Demotion
        // ============================================================

        [Test]
        public void Layer1WithSmallMag_DemotesToLayer0()
        {
            // Layer 1 mag = 2 means 10^2 = 100 — easily fits in a double.
            var n = TycoonNumber.Normalize(1, 1, 2);
            Assert.That(n.Layer, Is.EqualTo(0));
            Assert.That(n.Mag, Is.EqualTo(100.0).Within(1e-9));
        }

        [Test]
        public void Layer1WithLargeMag_StaysAtLayer1()
        {
            // Layer 1 mag = 100 → 10^100 still needs layer 1.
            var n = TycoonNumber.Normalize(1, 1, 100);
            Assert.That(n.Layer, Is.EqualTo(1));
            Assert.That(n.Mag, Is.EqualTo(100.0));
        }

        // ============================================================
        // Round-trip via FromMantissaExponent
        // ============================================================

        [Test]
        public void FromMantissaExponent_BuildsCorrectLayer1()
        {
            // 1.5 × 10^200 = 1.5e200
            var n = TycoonNumber.FromMantissaExponent(1.5, 200);
            Assert.That(n.Layer, Is.EqualTo(1));
            // log10(1.5) + 200 = 200.176...
            Assert.That(n.Mag, Is.EqualTo(200 + System.Math.Log10(1.5)).Within(1e-12));
        }

        // ============================================================
        // Idempotence
        // ============================================================

        [Test]
        public void NormalizeOfNormalized_IsIdentity()
        {
            var n  = TycoonNumber.Parse("1.234e500");
            var n2 = TycoonNumber.Normalize(n.Sign, n.Layer, n.Mag);
            Assert.That(n2, Is.EqualTo(n));
        }
    }
}
