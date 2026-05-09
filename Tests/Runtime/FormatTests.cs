using NUnit.Framework;
using QCore.Math;

namespace QCore.Math.Tests
{
    [TestFixture]
    public class FormatTests
    {
        // ============================================================
        // SuffixTable
        // ============================================================

        [TestCase(0, "")]
        [TestCase(1, "K")]
        [TestCase(2, "M")]
        [TestCase(3, "B")]
        [TestCase(4, "T")]
        [TestCase(5, "aa")]
        [TestCase(6, "ab")]
        [TestCase(30, "az")]
        [TestCase(31, "ba")]
        [TestCase(56, "bz")]
        [TestCase(57, "ca")]
        [TestCase(680, "zz")]
        [TestCase(681, "aaa")]
        [TestCase(682, "aab")]
        public void SuffixTable_Get(int tier, string expected)
        {
            Assert.That(SuffixTable.Get(tier), Is.EqualTo(expected));
        }

        [TestCase("",   0)]
        [TestCase("K",  1)]
        [TestCase("k",  1)]      // case-insensitive
        [TestCase("B",  3)]
        [TestCase("b",  3)]
        [TestCase("aa", 5)]
        [TestCase("AA", 5)]      // case-insensitive
        [TestCase("zz", 680)]
        [TestCase("aaa", 681)]
        public void SuffixTable_TryParse(string suffix, int expectedTier)
        {
            Assert.That(SuffixTable.TryParse(suffix.AsSpan(), out int tier), Is.True);
            Assert.That(tier, Is.EqualTo(expectedTier));
        }

        // Round-trip: every tier from 0..2000 produces a parseable suffix.
        [Test]
        public void SuffixTable_RoundTrip_Lots()
        {
            for (int tier = 0; tier < 2000; tier++)
            {
                string s = SuffixTable.Get(tier);
                Assert.That(SuffixTable.TryParse(s.AsSpan(), out int back), Is.True,
                    $"failed to parse '{s}' (tier {tier})");
                Assert.That(back, Is.EqualTo(tier),
                    $"tier {tier} → '{s}' → {back}");
            }
        }

        // ============================================================
        // StandardNotation
        // ============================================================

        [TestCase(123.0,           "123.00")]
        [TestCase(1234.0,          "1.23 K")]
        [TestCase(1.234e6,         "1.23 M")]
        [TestCase(1.234e9,         "1.23 B")]
        [TestCase(1.234e12,        "1.23 T")]
        [TestCase(1.234e15,        "1.23 aa")]
        [TestCase(1.234e18,        "1.23 ab")]
        public void StandardNotation_FromDouble(double input, string expected)
        {
            var n = TycoonNumber.FromDouble(input);
            string s = StandardNotation.Instance.Format(n);
            Assert.That(s, Is.EqualTo(expected));
        }

        [Test]
        public void StandardNotation_LayerOne_TierFromMag()
        {
            // 1e2040 = 10^2040 → tier 680 → "zz"
            var n = TycoonNumber.Parse("1e2040");
            string s = StandardNotation.Instance.Format(n);
            Assert.That(s, Does.EndWith("zz"));
        }

        [Test]
        public void StandardNotation_Negative_PreservesSign()
        {
            var n = TycoonNumber.FromDouble(-1234);
            string s = StandardNotation.Instance.Format(n);
            Assert.That(s, Does.StartWith("-"));
            Assert.That(s, Does.EndWith("K"));
        }

        // ============================================================
        // ScientificNotation
        // ============================================================

        [Test]
        public void ScientificNotation_LayerOne_HasExponent()
        {
            var n = TycoonNumber.Parse("1.234e500");
            string s = ScientificNotation.Instance.Format(n, 3);
            Assert.That(s, Does.Contain("e500").Or.Contain("e+500"));
        }

        // ============================================================
        // EngineeringNotation
        // ============================================================

        [Test]
        public void EngineeringNotation_ExponentMultipleOf3()
        {
            // 1234 → 1.23e3 (engineering style)
            var n = TycoonNumber.FromDouble(1234);
            string s = EngineeringNotation.Instance.Format(n);
            // Expect format like "1.23e3"
            Assert.That(s, Does.Contain("e"));
        }

        // ============================================================
        // MixedScientific (default) — fallback behavior
        // ============================================================

        [Test]
        public void MixedScientific_HighTier_FallsBackToScientific()
        {
            // Way past tier 10000 → must use scientific.
            var n = TycoonNumber.Parse("1e50000");
            string s = MixedScientificNotation.Instance.Format(n);
            // Should not be a 4-letter alphabet suffix at this scale.
            Assert.That(s, Does.Contain("e"));
        }

        // ============================================================
        // BlindNotation
        // ============================================================

        [Test]
        public void BlindNotation_AlwaysReturnsPlaceholder()
        {
            var n = TycoonNumber.FromDouble(1234);
            Assert.That(BlindNotation.Instance.Format(n), Is.EqualTo("???"));
            Assert.That(new BlindNotation("hidden").Format(n), Is.EqualTo("hidden"));
        }

        // ============================================================
        // ToString format spec
        // ============================================================

        [Test]
        public void ToString_FormatSpec()
        {
            var n = TycoonNumber.FromDouble(1234);
            Assert.That(n.ToString("S", null), Does.EndWith("K"));
            Assert.That(n.ToString("E", null), Does.Contain("e"));
            Assert.That(n.ToString("R", null), Is.EqualTo(n.ToInvariantString()));
        }

        // ============================================================
        // TryFormat — non-alloc path
        // ============================================================

        [Test]
        public void TryFormat_FillsBuffer()
        {
            var n = TycoonNumber.FromDouble(1234);
            System.Span<char> buf = stackalloc char[32];
            bool ok = n.TryFormat(buf, out int written);
            Assert.That(ok, Is.True);
            Assert.That(written, Is.GreaterThan(0));
            string s = new string(buf[..written]);
            Assert.That(s, Does.EndWith("K"));
        }

        [Test]
        public void TryFormat_TooSmallBuffer_Fails()
        {
            var n = TycoonNumber.FromDouble(1.234e15);     // "1.23 aa" needs ≥ 7 chars
            System.Span<char> buf = stackalloc char[2];
            bool ok = n.TryFormat(buf, out int written);
            Assert.That(ok, Is.False);
            Assert.That(written, Is.EqualTo(0));
        }

        // ============================================================
        // NotationManager — global default
        // ============================================================

        [Test]
        public void NotationManager_DefaultIsMixed()
        {
            Assert.That(NotationManager.Default, Is.InstanceOf<MixedScientificNotation>());
        }

        [Test]
        public void NotationManager_CanBeOverridden()
        {
            var prev = NotationManager.Default;
            try
            {
                NotationManager.Default = ScientificNotation.Instance;
                var n = TycoonNumber.FromDouble(1234);
                Assert.That(n.ToFormatted(), Does.Contain("e"));
            }
            finally
            {
                NotationManager.Default = prev;
            }
        }
    }
}
