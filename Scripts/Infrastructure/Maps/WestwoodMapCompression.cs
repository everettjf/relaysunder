// WestwoodMapCompression.cs — 解开红警 2 地图中分块存放的 LZO1X 和 LCW 数据。
// 学习顺序：RedAlert2MapImport.cs → Read → ExpandLzo/ExpandLcw。
// 使用方式：仅处理有界字节缓冲区，与游戏状态无关；损坏、截断或越界统一报告 InvalidDataException。
using System;
using System.Buffers.Binary;
using System.IO;

namespace SignalFront;

internal static class WestwoodMapCompression
{
    internal static byte[] Read(byte[] packed, int limit, bool lzo)
    {
        using var result = new MemoryStream();
        var input = new Block(packed, Span<byte>.Empty);
        while (!input.AtEnd)
        {
            int stored = input.Word();
            int expanded = input.Word();
            if (stored == 0 && expanded == 0 && input.RemainingIsZero()) break;
            Require(stored > 0 && expanded > 0 && expanded <= limit - result.Length);
            var output = new byte[expanded];
            var chunk = new Block(input.Take(stored), output);
            if (lzo) ExpandLzo(ref chunk);
            else ExpandLcw(ref chunk);
            Require(chunk.AtEnd && chunk.Written == expanded);
            result.Write(output);
        }
        return result.ToArray();
    }

    // Map packs use the original LZO1X stream. State is the number of immediate
    // literals from the previous instruction, or 4 after a standalone literal run.
    private static void ExpandLzo(ref Block block)
    {
        int token = block.Byte();
        int state = 0;
        if (token > 17)
        {
            int first = token - 17;
            block.Literals(first);
            state = Math.Min(first, 4);
            token = block.Byte();
        }

        while (true)
        {
            if (token < 16 && state == 0)
            {
                block.Literals(3 + Length(ref block, token, 15));
                state = 4;
            }
            else
            {
                int count, distance, following;
                if (token < 16)
                {
                    count = state == 4 ? 3 : 2;
                    distance = (block.Byte() << 2) + (token >> 2) + (state == 4 ? 2049 : 1);
                    following = token & 3;
                }
                else if (token < 64)
                {
                    bool far = token < 32;
                    count = 2 + Length(ref block, token, far ? 7 : 31);
                    int operand = block.Word();
                    int offset = (operand >> 2) + (far ? (token & 8) << 11 : 0);
                    if (far && offset == 0)
                    {
                        Require(count == 3);
                        return;
                    }
                    distance = offset + (far ? 16384 : 1);
                    following = operand & 3;
                }
                else
                {
                    count = (token >> 5) + 1;
                    distance = (block.Byte() << 3) + ((token >> 2) & 7) + 1;
                    following = token & 3;
                }
                block.Copy(block.Written - distance, count);
                block.Literals(following);
                state = following;
            }
            token = block.Byte();
        }
    }

    private static int Length(ref Block block, int token, int mask)
    {
        int length = token & mask;
        if (length != 0) return length;
        length = mask;
        int next;
        while ((next = block.Byte()) == 0) length += 255;
        return length + next;
    }

    private static void ExpandLcw(ref Block block)
    {
        int token = block.Byte();
        bool relative = token == 0;
        if (relative) token = block.Byte();
        while (token != 0x80)
        {
            if (token < 0x80)
            {
                int distance = ((token & 15) << 8) + block.Byte();
                block.Copy(block.Written - distance, (token >> 4) + 3);
            }
            else if (token < 0xc0) block.Literals(token & 63);
            else if (token == 0xfe)
            {
                int count = block.Word();
                block.Fill(block.Byte(), count);
            }
            else
            {
                int count = token == 0xff ? block.Word() : (token & 63) + 3;
                int position = block.Word();
                block.Copy(relative ? block.Written - position : position, count);
            }
            token = block.Byte();
        }
    }

    private static void Require(bool valid)
    {
        if (!valid) throw new InvalidDataException("Invalid Red Alert 2 compressed map data.");
    }

    private ref struct Block
    {
        private readonly ReadOnlySpan<byte> input;
        private readonly Span<byte> output;
        private int read;
        private int written;

        public Block(ReadOnlySpan<byte> input, Span<byte> output)
        {
            this.input = input;
            this.output = output;
        }

        public readonly int Written => written;
        public readonly bool AtEnd => read == input.Length;
        public readonly bool RemainingIsZero() => input[read..].IndexOfAnyExcept((byte)0) < 0;

        public ReadOnlySpan<byte> Take(int count)
        {
            Require(count <= input.Length - read);
            var bytes = input.Slice(read, count);
            read += count;
            return bytes;
        }

        public int Byte() => Take(1)[0];
        public int Word() => BinaryPrimitives.ReadUInt16LittleEndian(Take(2));

        public void Literals(int count)
        {
            Require(count <= output.Length - written);
            Take(count).CopyTo(output[written..]);
            written += count;
        }

        public void Fill(int value, int count)
        {
            Require(count <= output.Length - written);
            output.Slice(written, count).Fill((byte)value);
            written += count;
        }

        public void Copy(int from, int count)
        {
            Require(from >= 0 && from < written && count <= output.Length - written);
            int end = written + count;
            while (written < end) output[written++] = output[from++];
        }
    }
}
