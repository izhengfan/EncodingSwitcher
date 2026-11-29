using System;
using System.IO;
using System.Text;

namespace EncodingSwitcher
{
    // EUC-CN representation of GB 2312-80, plus single-byte ASCII.
    internal sealed class Gb2312Encoding : Encoding
    {
        private const int Width = 94;
        private static readonly char[] Characters = new char[87 * Width];
        private static readonly ushort[] Pairs = new ushort[65536];

        static Gb2312Encoding()
        {
            // Little-endian Unicode code points generated from Python's strict gb2312
            // codec for rows A1-F7 and columns A1-FE. Zero marks an unassigned cell.
            using (var stream = typeof(Gb2312Encoding).Assembly.GetManifestResourceStream("Gb2312.map"))
            using (var reader = new BinaryReader(stream))
            {
                for (int i = 0; i < Characters.Length; i++)
                {
                    char ch = (char)reader.ReadUInt16();
                    Characters[i] = ch;
                    if (ch != 0) Pairs[ch] = (ushort)(((0xA1 + i / Width) << 8) | (0xA1 + i % Width));
                }
            }
        }

        internal Gb2312Encoding() : base(20936, EncoderFallback.ExceptionFallback, DecoderFallback.ExceptionFallback) { }
        public override string EncodingName => "GB2312";
        public override string WebName => "gb2312";

        private static void CheckRange(Array array, int index, int count)
        {
            if (array == null) throw new ArgumentNullException(nameof(array));
            if (index < 0 || count < 0 || index > array.Length - count) throw new ArgumentOutOfRangeException();
        }

        private static int Encode(char[] chars, int index, int count, byte[] output, int dest)
        {
            CheckRange(chars, index, count);
            int start = dest;
            for (int i = index; i < index + count; i++)
            {
                int ch = chars[i];
                int value = ch < 128 ? ch : Pairs[ch];
                if (ch >= 128 && value == 0)
                    throw new EncoderFallbackException(Messages.Unencodable(ch, i));
                if (output != null)
                {
                    if (output.Length - dest < (ch < 128 ? 1 : 2)) throw new ArgumentException(Messages.BufferTooSmall);
                    if (ch >= 128) output[dest++] = (byte)(value >> 8);
                    output[dest++] = (byte)value;
                }
                else dest = checked(dest + (ch < 128 ? 1 : 2));
            }
            return dest - start;
        }

        private static int Decode(byte[] bytes, int index, int count, char[] output, int dest, ref int lead, bool flush)
        {
            CheckRange(bytes, index, count);
            int start = dest;
            for (int i = index; i < index + count; i++)
            {
                int b = bytes[i];
                char ch;
                if (lead != 0)
                {
                    ch = b >= 0xA1 && b <= 0xFE ? Characters[(lead - 0xA1) * Width + b - 0xA1] : '\0';
                    if (ch == 0) throw new DecoderFallbackException(Messages.InvalidPair(lead, b, i));
                    lead = 0;
                }
                else if (b < 128) ch = (char)b;
                else if (b >= 0xA1 && b <= 0xF7) { lead = b; continue; }
                else throw new DecoderFallbackException(Messages.InvalidByte(b, i));
                if (output != null)
                {
                    if (dest >= output.Length) throw new ArgumentException(Messages.BufferTooSmall);
                    output[dest] = ch;
                }
                dest++;
            }
            if (flush && lead != 0) throw new DecoderFallbackException(Messages.Incomplete(lead));
            return dest - start;
        }

        public override int GetByteCount(char[] chars, int index, int count) => Encode(chars, index, count, null, 0);
        public override int GetBytes(char[] chars, int index, int count, byte[] bytes, int offset)
        {
            CheckRange(bytes, offset, 0);
            return Encode(chars, index, count, bytes, offset);
        }
        public override int GetCharCount(byte[] bytes, int index, int count)
        {
            int lead = 0;
            return Decode(bytes, index, count, null, 0, ref lead, true);
        }
        public override int GetChars(byte[] bytes, int index, int count, char[] chars, int offset)
        {
            CheckRange(chars, offset, 0);
            int lead = 0;
            return Decode(bytes, index, count, chars, offset, ref lead, true);
        }
        public override int GetMaxByteCount(int count) => count >= 0 ? checked(count * 2) : throw new ArgumentOutOfRangeException();
        public override int GetMaxCharCount(int count) => count >= 0 ? count : throw new ArgumentOutOfRangeException();
        public override Decoder GetDecoder() => new ChunkDecoder();

        private sealed class ChunkDecoder : Decoder
        {
            private int lead;
            public override int GetCharCount(byte[] bytes, int index, int count) => GetCharCount(bytes, index, count, false);
            public override int GetCharCount(byte[] bytes, int index, int count, bool flush)
            {
                int pending = lead;
                return Decode(bytes, index, count, null, 0, ref pending, flush);
            }

            public override int GetChars(byte[] bytes, int index, int count, char[] chars, int offset)
                => GetChars(bytes, index, count, chars, offset, false);
            public override int GetChars(byte[] bytes, int index, int count, char[] chars, int offset, bool flush)
            {
                CheckRange(chars, offset, 0);
                int pending = lead;
                int written = Decode(bytes, index, count, chars, offset, ref pending, flush);
                lead = pending;
                return written;
            }
            public override void Reset() { lead = 0; base.Reset(); }
        }
    }
}