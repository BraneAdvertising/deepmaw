#nullable enable
using System;

namespace Deepmaw.Net;

/// <summary>Packs values of any number of bits into a caller's buffer. Never allocates; Overflow instead of an exception, so a too long packet can be cut.</summary>
public ref struct BitWriter
{
    private readonly Span<byte> _b;
    private int _bit;
    public bool Overflow;
    public BitWriter(Span<byte> buffer) { _b = buffer; _bit = 0; Overflow = false; buffer.Clear(); }
    public readonly int Bits => _bit;
    public readonly int Bytes => (_bit + 7) >> 3;

    public void U(uint v, int bits)
    {
        if (_bit + bits > _b.Length * 8) { Overflow = true; return; }
        for (int left = bits; left > 0;)
        {
            int at = _bit & 7, n = Math.Min(8 - at, left);
            _b[_bit >> 3] |= (byte)((v & ((1u << n) - 1)) << at);
            v = n == 32 ? 0 : v >> n; _bit += n; left -= n;
        }
    }
    public void Bool(bool v) => U(v ? 1u : 0u, 1);
    /// <summary>signed, small numbers short: zigzag in groups of 4 bits, each with a "more" bit</summary>
    public void Var(int v) => VarU((uint)((v << 1) ^ (v >> 31)));
    public void VarU(uint z) { do { U(z & 15, 4); z >>= 4; Bool(z != 0); } while (z != 0 && !Overflow); }
}

/// <summary>Reads what BitWriter wrote. Everything from the network is untrusted: reading past the end gives zeros and sets Bad.</summary>
public ref struct BitReader
{
    private readonly ReadOnlySpan<byte> _b;
    private int _bit;
    public bool Bad;
    public BitReader(ReadOnlySpan<byte> buffer) { _b = buffer; _bit = 0; Bad = false; }
    public readonly int BitsLeft => _b.Length * 8 - _bit;

    public uint U(int bits)
    {
        if (Bad || _bit + bits > _b.Length * 8) { Bad = true; return 0; }
        uint v = 0;
        for (int got = 0; got < bits;)
        {
            int at = _bit & 7, n = Math.Min(8 - at, bits - got);
            v |= (uint)((_b[_bit >> 3] >> at) & ((1 << n) - 1)) << got;
            _bit += n; got += n;
        }
        return v;
    }
    public bool Bool() => U(1) != 0;
    public int Var() { uint z = VarU(); return (int)(z >> 1) ^ -(int)(z & 1); }
    public uint VarU() { uint z = 0; for (int s = 0; ; s += 4) { if (s >= 32) { Bad = true; return 0; } z |= U(4) << s; if (!Bool()) return z; } }
}
