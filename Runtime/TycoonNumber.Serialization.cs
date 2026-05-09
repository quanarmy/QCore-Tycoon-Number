using System;
using System.Buffers.Binary;
using System.IO;

namespace QCore.Math
{
    public readonly partial struct TycoonNumber
    {
        // -------------------------------------------------------------------
        // Binary serialization — 13 bytes, little-endian, platform-independent.
        //
        // Layout:
        //   [0]      sbyte sign     (1 byte, sign-extended)
        //   [1..5)   int32 layer    (4 bytes, little-endian)
        //   [5..13)  float64 mag    (8 bytes, IEEE 754 little-endian bit pattern)
        //
        // Choice of LE: matches IL2CPP/Mono on every common Unity target
        // (x86_64, ARM64, ARM32 mobile). BinaryPrimitives takes care of
        // unaligned writes so we don't pay for misaligned access on ARM.
        // -------------------------------------------------------------------

        /// <summary>Number of bytes a single TycoonNumber occupies in binary form.</summary>
        public const int BinarySize = 13;

        // --- Span<byte> path — preferred, alloc-free ---

        /// <summary>Writes the binary representation into <paramref name="dst"/>.</summary>
        public void WriteTo(Span<byte> dst)
        {
            if (dst.Length < BinarySize)
                throw new ArgumentException(
                    $"Buffer too small (need {BinarySize}).", nameof(dst));

            dst[0] = (byte)_sign;
            BinaryPrimitives.WriteInt32LittleEndian(dst.Slice(1, 4), _layer);
            BinaryPrimitives.WriteInt64LittleEndian(
                dst.Slice(5, 8), BitConverter.DoubleToInt64Bits(_mag));
        }

        /// <summary>Reads a TycoonNumber from <paramref name="src"/> (consumes 13 bytes).</summary>
        public static TycoonNumber ReadFrom(ReadOnlySpan<byte> src)
        {
            if (src.Length < BinarySize)
                throw new ArgumentException(
                    $"Buffer too small (need {BinarySize}).", nameof(src));

            sbyte sign  = (sbyte)src[0];
            int   layer = BinaryPrimitives.ReadInt32LittleEndian(src.Slice(1, 4));
            long  bits  = BinaryPrimitives.ReadInt64LittleEndian(src.Slice(5, 8));
            double mag  = BitConverter.Int64BitsToDouble(bits);

            // We assume the bytes were produced by a previous WriteTo on a
            // normalized instance, so we skip the normalize pass for speed.
            // If the input might be hand-crafted, callers should round-trip
            // via Normalize themselves.
            return new TycoonNumber(sign, layer, mag);
        }

        // --- Stream path — convenience for save files ---

        public void WriteTo(BinaryWriter w)
        {
            if (w == null) throw new ArgumentNullException(nameof(w));
            Span<byte> buf = stackalloc byte[BinarySize];
            WriteTo(buf);
            w.Write(buf);
        }

        public static TycoonNumber ReadFrom(BinaryReader r)
        {
            if (r == null) throw new ArgumentNullException(nameof(r));
            Span<byte> buf = stackalloc byte[BinarySize];
            int read = r.Read(buf);
            if (read != BinarySize)
                throw new EndOfStreamException(
                    $"Expected {BinarySize} bytes, read {read}.");
            return ReadFrom(buf);
        }
    }
}
