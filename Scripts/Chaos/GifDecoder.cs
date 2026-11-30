using Godot;
using System;
using System.Collections.Generic;

public static class GifDecoder
{
    public sealed class Frame { public byte[] Rgba; public int DelayMs; }
    public sealed class Gif { public int W, H; public List<Frame> Frames = new(); }

    public static Gif TryDecode(byte[] d)
    {
        try { return Decode(d); }
        catch (Exception e) { GD.Print("[GIF] exception: " + e.Message); return null; }
    }

    static Gif Fail(string why) { GD.Print("[GIF] fail: " + why); return null; }

    static Gif Decode(byte[] d)
    {
        if (d == null || d.Length < 13) return Fail("file too small");
        if (d[0] != 'G' || d[1] != 'I' || d[2] != 'F') return Fail("not a GIF header (renamed file?)");
        int p = 6;
        int U8() => d[p++];
        int U16() { int a = d[p++]; int b = d[p++]; return a | (b << 8); }
        byte[] Read(int n) { var a = new byte[n]; Array.Copy(d, p, a, 0, n); p += n; return a; }
        void SkipBlocks() { while (true) { int n = U8(); if (n == 0) return; p += n; } }

        int w = U16(), h = U16();
        if (w <= 0 || h <= 0 || w > 2048 || h > 2048) return Fail($"bad canvas {w}x{h}");
        int packed = U8(); U8(); U8();
        byte[] gct = (packed & 0x80) != 0 ? Read(3 * (2 << (packed & 7))) : null;

        var gif = new Gif { W = w, H = h };
        var canvas = new byte[w * h * 4];
        byte[] savedRegion = null;
        int prevDisposal = 0, px = 0, py = 0, pw = 0, ph = 0;
        int delayCs = 10, trans = -1, disposal = 0;

        while (p < d.Length)
        {
            int b = U8();
            if (b == 0x3B) break;
            if (b == 0x21)
            {
                int label = U8();
                if (label == 0xF9)
                {
                    // exactly: size(1) packed(1) delay(2) transIndex(1) terminator(1)
                    int size = U8();
                    int gp = U8();
                    delayCs = U16();
                    int ti = U8();
                    int term = U8();
                    if (size != 4 || term != 0) return Fail($"bad GCE size={size} term={term}");
                    disposal = (gp >> 2) & 7;
                    trans = (gp & 1) != 0 ? ti : -1;
                }
                else SkipBlocks();
                continue;
            }
            if (b != 0x2C) return Fail($"unknown block 0x{b:X2} at {p - 1}");

            int l = U16(), t = U16(), iw = U16(), ih = U16();
            int ip = U8();
            byte[] pal = (ip & 0x80) != 0 ? Read(3 * (2 << (ip & 7))) : gct;
            bool interlaced = (ip & 0x40) != 0;
            if (pal == null) return Fail("no color table");
            if (iw <= 0 || ih <= 0 || l + iw > w || t + ih > h) return Fail($"bad image rect {l},{t} {iw}x{ih}");
            int minCode = U8();
            if (minCode < 2 || minCode > 11) return Fail($"bad minCode {minCode}");

            var data = new List<byte>();
            while (true)
            {
                int n = U8(); if (n == 0) break;
                data.AddRange(Read(n));
                if (data.Count > w * h * 4 + 8192) return Fail("image data too large");
            }
            byte[] idx = Lzw(data.ToArray(), minCode, iw * ih);
            if (idx == null) return Fail("LZW decode failed");

            if (prevDisposal == 2)
                for (int y = py; y < py + ph; y++)
                    for (int x = px; x < px + pw; x++)
                        Array.Clear(canvas, (y * w + x) * 4, 4);
            else if (prevDisposal == 3 && savedRegion != null)
                for (int y = 0; y < ph; y++)
                    Array.Copy(savedRegion, y * pw * 4, canvas, ((py + y) * w + px) * 4, pw * 4);

            savedRegion = null;
            if (disposal == 3)
            {
                savedRegion = new byte[pw * ph * 4];
                for (int y = 0; y < ph; y++)
                    Array.Copy(canvas, ((py + y) * w + px) * 4, savedRegion, y * pw * 4, pw * 4);
            }

            int src = 0;
            int[] starts = { 0, 4, 2, 1 }, steps = { 8, 8, 4, 2 };
            for (int pass = 0; pass < (interlaced ? 4 : 1); pass++)
            {
                int start = interlaced ? starts[pass] : 0;
                int step = interlaced ? steps[pass] : 1;
                for (int y = start; y < ih; y += step)
                    for (int x = 0; x < iw; x++)
                    {
                        int ci = idx[src++];
                        if (ci == trans || ci * 3 + 2 >= pal.Length) continue;
                        int dst = ((t + y) * w + (l + x)) * 4;
                        canvas[dst] = pal[ci * 3];
                        canvas[dst + 1] = pal[ci * 3 + 1];
                        canvas[dst + 2] = pal[ci * 3 + 2];
                        canvas[dst + 3] = 255;
                    }
            }

            gif.Frames.Add(new Frame { Rgba = (byte[])canvas.Clone(), DelayMs = Math.Max(delayCs * 10, 20) });
            prevDisposal = disposal; px = l; py = t; pw = iw; ph = ih;
            if (gif.Frames.Count >= 240 || (long)w * h * gif.Frames.Count > 30_000_000) break;
        }
        return gif.Frames.Count > 0 ? gif : Fail("no frames found");
    }

    static byte[] Lzw(byte[] data, int minCode, int expected)
    {
        var outp = new List<byte>(expected);
        int clear = 1 << minCode, end = clear + 1;
        var dict = new List<byte[]>(4096);
        int codeSize = 0, next = 0, buf = 0, acc = 0, pos = 0;
        byte[] prev = null;

        void Reset()
        {
            dict.Clear();
            for (int i = 0; i < clear; i++) dict.Add(new byte[] { (byte)i });
            dict.Add(null); dict.Add(null);
            next = end + 1; codeSize = minCode + 1; prev = null;
        }
        Reset();

        while (outp.Count < expected)
        {
            while (acc < codeSize)
            {
                if (pos >= data.Length) return Finish(outp, expected);
                buf |= data[pos++] << acc; acc += 8;
            }
            int code = buf & ((1 << codeSize) - 1);
            buf >>= codeSize; acc -= codeSize;

            if (code == clear) { Reset(); continue; }
            if (code == end) break;

            byte[] entry;
            if (code < dict.Count && dict[code] != null) entry = dict[code];
            else if (code == next && prev != null)
            {
                entry = new byte[prev.Length + 1];
                Array.Copy(prev, entry, prev.Length);
                entry[prev.Length] = prev[0];
            }
            else { GD.Print($"[GIF] LZW bad code {code} (next={next}, dict={dict.Count})"); return null; }

            outp.AddRange(entry);
            if (prev != null && next < 4096)
            {
                var ne = new byte[prev.Length + 1];
                Array.Copy(prev, ne, prev.Length);
                ne[prev.Length] = entry[0];
                dict.Add(ne); next++;
                if (next == (1 << codeSize) && codeSize < 12) codeSize++;
            }
            prev = entry;
        }
        return Finish(outp, expected);
    }

    static byte[] Finish(List<byte> outp, int expected)
    {
        var a = new byte[expected];
        Array.Copy(outp.ToArray(), a, Math.Min(outp.Count, expected));
        return a;
    }
}