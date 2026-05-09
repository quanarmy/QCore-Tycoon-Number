using System.IO;
using NUnit.Framework;
using QCore.Math;

namespace QCore.Math.Tests
{
    [TestFixture]
    public class SerializationTests
    {
        // ============================================================
        // Span<byte> path
        // ============================================================

        [Test]
        public void RoundTrip_Span_Layer0()
        {
            var original = TycoonNumber.FromDouble(123.45);
            System.Span<byte> buf = stackalloc byte[TycoonNumber.BinarySize];
            original.WriteTo(buf);

            var restored = TycoonNumber.ReadFrom(buf);
            Assert.That(restored, Is.EqualTo(original));
        }

        [Test]
        public void RoundTrip_Span_Layer1()
        {
            var original = TycoonNumber.Parse("1.5e300");
            System.Span<byte> buf = stackalloc byte[TycoonNumber.BinarySize];
            original.WriteTo(buf);

            var restored = TycoonNumber.ReadFrom(buf);
            Assert.That(restored, Is.EqualTo(original));
        }

        [Test]
        public void RoundTrip_Span_NegativeAndSpecial()
        {
            var values = new[]
            {
                TycoonNumber.Zero,
                TycoonNumber.One,
                TycoonNumber.NegOne,
                TycoonNumber.PositiveInfinity,
                TycoonNumber.NegativeInfinity,
                TycoonNumber.NaN,
                TycoonNumber.FromDouble(-1e-100),
                TycoonNumber.Parse("-1e500"),
            };

            System.Span<byte> buf = stackalloc byte[TycoonNumber.BinarySize];
            foreach (var v in values)
            {
                v.WriteTo(buf);
                var restored = TycoonNumber.ReadFrom(buf);
                if (v.IsNaN)
                    Assert.That(restored.IsNaN, Is.True);
                else
                    Assert.That(restored, Is.EqualTo(v), $"round-trip failed for {v}");
            }
        }

        // ============================================================
        // Stream path — simulates real save file
        // ============================================================

        [Test]
        public void RoundTrip_Stream_MultipleNumbers()
        {
            var inputs = new[]
            {
                TycoonNumber.FromDouble(1234),
                TycoonNumber.Parse("1.5e308"),
                TycoonNumber.Zero,
                TycoonNumber.NegOne,
                TycoonNumber.Parse("-2.3e-50"),
            };

            byte[] bytes;
            using (var ms = new MemoryStream())
            using (var w = new BinaryWriter(ms))
            {
                foreach (var v in inputs) v.WriteTo(w);
                bytes = ms.ToArray();
            }

            Assert.That(bytes.Length, Is.EqualTo(inputs.Length * TycoonNumber.BinarySize));

            using (var ms = new MemoryStream(bytes))
            using (var r = new BinaryReader(ms))
            {
                foreach (var expected in inputs)
                {
                    var got = TycoonNumber.ReadFrom(r);
                    Assert.That(got, Is.EqualTo(expected));
                }
            }
        }

        // ============================================================
        // Buffer too small → exception
        // ============================================================

        [Test]
        public void Write_BufferTooSmall_Throws()
        {
            var v = TycoonNumber.One;
            byte[] tooSmall = new byte[5];
            Assert.Throws<System.ArgumentException>(() => v.WriteTo(tooSmall));
        }

        [Test]
        public void Read_BufferTooSmall_Throws()
        {
            byte[] tooSmall = new byte[5];
            Assert.Throws<System.ArgumentException>(() => TycoonNumber.ReadFrom(tooSmall));
        }

        // ============================================================
        // Binary format determinism — two normalized instances of the same
        // value must produce byte-identical output. This is the property
        // that makes cross-device save sync work.
        // ============================================================

        [Test]
        public void SameValue_ProducesIdenticalBytes()
        {
            var a = TycoonNumber.FromDouble(1234.5);
            var b = TycoonNumber.Parse("1234.5");

            byte[] ba = new byte[TycoonNumber.BinarySize];
            byte[] bb = new byte[TycoonNumber.BinarySize];
            a.WriteTo(ba);
            b.WriteTo(bb);

            Assert.That(ba, Is.EqualTo(bb));
        }
    }
}
