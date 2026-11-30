using Godot;
using System;
using System.Collections.Generic;

// Pure runtime audio synthesis. No asset files needed.
public static class AudioSynth
{
    const int Rate = 22050;

    public static AudioStreamWav Wav(float[] samples, bool loop)
    {
        var bytes = new byte[samples.Length * 2];
        for (int i = 0; i < samples.Length; i++)
        {
            short v = (short)(Mathf.Clamp(samples[i], -1f, 1f) * 32767);
            bytes[i * 2] = (byte)(v & 0xFF);
            bytes[i * 2 + 1] = (byte)((v >> 8) & 0xFF);
        }
        return new AudioStreamWav
        {
            Format = AudioStreamWav.FormatEnum.Format16Bits,
            MixRate = Rate, Stereo = false, Data = bytes,
            LoopMode = loop ? AudioStreamWav.LoopModeEnum.Forward : AudioStreamWav.LoopModeEnum.Disabled,
            LoopEnd = samples.Length
        };
    }

    static float[] Render(double dur, Func<double, double> gen)
    {
        int n = (int)(dur * Rate);
        var a = new float[n];
        for (int i = 0; i < n; i++) a[i] = (float)gen(i / (double)Rate);
        return a;
    }

    static double Gate(double t, double dur, double atk = 0.004, double rel = 0.03)
    {
        if (t < atk) return t / atk;
        if (t > dur - rel) return Math.Max(0, (dur - t) / rel);
        return 1;
    }

    static double Wave(string w, double ph) => w switch
    {
        "sq"   => 0.6 * (Math.Sin(ph) >= 0 ? 1 : -1) + 0.4 * Math.Sin(ph),
        "tri"  => 2 / Math.PI * Math.Asin(Math.Sin(ph)),
        "saw"  => 2 * ((ph / (2 * Math.PI)) % 1) - 1,
        _      => Math.Sin(ph)
    };

    static float[] Tone(double dur, double f0, double f1, double amp, string wave = "sq", double decay = 0)
    {
        double ph = 0;
        return Render(dur, t =>
        {
            double f = f0 + (f1 - f0) * (t / dur);
            ph += 2 * Math.PI * f / Rate;
            return Wave(wave, ph) * amp * Gate(t, dur) * Math.Exp(-decay * t);
        });
    }

    static float[] Noise(double dur, double amp, double decay, Random rng)
        => Render(dur, t => (rng.NextDouble() * 2 - 1) * amp * Gate(t, dur, 0.001, 0.01) * Math.Exp(-decay * t));

    static float[] Concat(params float[][] parts)
    {
        int n = 0; foreach (var p in parts) n += p.Length;
        var a = new float[n]; int o = 0;
        foreach (var p in parts) { Array.Copy(p, 0, a, o, p.Length); o += p.Length; }
        return a;
    }

    static float[] Mix(float[] a, float[] b)
    {
        var r = new float[Math.Max(a.Length, b.Length)];
        for (int i = 0; i < r.Length; i++)
            r[i] = (i < a.Length ? a[i] : 0) + (i < b.Length ? b[i] : 0);
        return r;
    }

    static float[] Silence(double dur) => new float[(int)(dur * Rate)];
    static double Freq(int midi) => 440.0 * Math.Pow(2, (midi - 69) / 12.0);

    // ---------------- SFX library ----------------
    public static Dictionary<string, AudioStreamWav> BuildSfx()
    {
        var rng = new Random(1234);
        var d = new Dictionary<string, AudioStreamWav>
        {
            ["ui_move"]  = Wav(Tone(0.025, 520, 520, 0.12, "sq"), false),
            ["ui_click"] = Wav(Tone(0.05, 660, 440, 0.20, "sq"), false),
            ["move"]     = Wav(Tone(0.03, 240, 240, 0.15, "sq", 10), false),
            ["rotate"]   = Wav(Tone(0.05, 330, 560, 0.20, "tri"), false),
            ["lock"]     = Wav(Tone(0.06, 150, 90, 0.30, "sine", 25), false),
            ["hard"]     = Wav(Mix(Noise(0.07, 0.35, 30, rng), Tone(0.09, 120, 60, 0.40, "sine", 20)), false),
            ["clear"]    = Wav(Concat(Tone(0.06, 523, 523, 0.25), Tone(0.06, 659, 659, 0.25), Tone(0.10, 784, 784, 0.25)), false),
            ["tetris"]   = Wav(Concat(Tone(0.06, 523, 523, 0.28), Tone(0.06, 659, 659, 0.28), Tone(0.06, 784, 784, 0.28),
                                      Mix(Tone(0.18, 1047, 1047, 0.26), Tone(0.18, 784, 784, 0.18, "tri"))), false),
            ["level"]    = Wav(Tone(0.28, 420, 980, 0.28, "tri"), false),
            ["over"]     = Wav(Concat(Tone(0.18, 330, 330, 0.30, "tri"), Tone(0.18, 262, 262, 0.30, "tri"),
                                      Tone(0.18, 220, 220, 0.30, "tri"), Mix(Tone(0.4, 175, 110, 0.32, "tri"), Noise(0.4, 0.1, 6, rng))), false),
            ["warning"]  = Wav(Concat(Tone(0.14, 640, 640, 0.28), Tone(0.14, 880, 880, 0.28),
                                      Tone(0.14, 640, 640, 0.28), Tone(0.14, 880, 880, 0.28)), false),
            ["invert"]   = Wav(Render(0.3, t => Wave("sq", 2 * Math.PI * (340 + 140 * Math.Sin(2 * Math.PI * 18 * t)) * t) * 0.25 * Gate(t, 0.3)), false),
            ["tilt"]     = Wav(Mix(Tone(0.55, 720, 110, 0.28, "saw"), Noise(0.55, 0.10, 4, rng)), false),
        };

        // 1-second looping TV static (used by the v3 GIF takeover; loud on purpose)
        var nrng = new Random(777);
        float[] noise = Render(1.0, t =>
        {
            double v = (nrng.NextDouble() * 2 - 1) * 0.45;
            if (nrng.NextDouble() < 0.02) v *= 1.7;              // crackle
            return v + Math.Sin(2 * Math.PI * 60 * t) * 0.08;    // low hum
        });
        d["noise"] = Wav(noise, true);
        return d;
    }

    // ---------------- Music: Korobeiniki (traditional, public domain) ----------------
    public static AudioStreamWav BuildTheme()
    {
        double beat = 60.0 / 149.0;
        // (MIDI note, beats) — 0 = rest. Classic A-section, 8 bars.
        (int n, double b)[] mel =
        {
            (76,1),(71,.5),(72,.5),(74,1),(72,.5),(71,.5),
            (69,1),(69,.5),(72,.5),(76,1),(74,.5),(72,.5),
            (71,1.5),(72,.5),(74,1),(76,1),
            (72,1),(69,1),(69,1),(0,1),
            (0,.5),(74,1),(77,.5),(81,1),(79,.5),(77,.5),
            (76,1.5),(72,.5),(76,1),(74,.5),(72,.5),
            (71,1),(71,.5),(72,.5),(74,1),(76,1),
            (72,1),(69,1),(69,1),(0,1),
        };
        int[] bassRoots = { 40, 45, 47, 45, 38, 36, 47, 45 }; // E A B A D C B A

        double total = 0; foreach (var m in mel) total += m.b;
        var buf = new float[(int)(total * beat * Rate) + Rate / 10];

        // lead
        double t0 = 0;
        foreach (var (n, b) in mel)
        {
            double dur = b * beat;
            if (n > 0)
            {
                double f = Freq(n), ph = 0;
                int start = (int)(t0 * Rate), len = (int)(dur * Rate);
                for (int i = 0; i < len && start + i < buf.Length; i++)
                {
                    double t = i / (double)Rate;
                    ph += 2 * Math.PI * f / Rate;
                    buf[start + i] += (float)(Wave("sq", ph) * 0.16 * Gate(t, dur, 0.005, 0.04) * Math.Exp(-0.5 * t));
                }
            }
            t0 += dur;
        }
        // bass: eighth-note root/octave pulses, triangle
        for (int bar = 0; bar < 8; bar++)
            for (int e = 0; e < 8; e++)
            {
                double dur = beat / 2, f = Freq(bassRoots[bar] + (e % 2 == 1 ? 12 : 0)), ph = 0;
                int start = (int)((bar * 4 * beat + e * dur) * Rate), len = (int)(dur * Rate);
                for (int i = 0; i < len && start + i < buf.Length; i++)
                {
                    double t = i / (double)Rate;
                    ph += 2 * Math.PI * f / Rate;
                    buf[start + i] += (float)(Wave("tri", ph) * 0.11 * Gate(t, dur, 0.003, 0.02));
                }
            }
        // hat ticks on each beat
        var rng = new Random(99);
        for (int b = 0; b < 32; b++)
        {
            int start = (int)(b * beat * Rate), len = (int)(0.03 * Rate);
            for (int i = 0; i < len && start + i < buf.Length; i++)
                buf[start + i] += (float)((rng.NextDouble() * 2 - 1) * 0.045 * Math.Exp(-60 * i / (double)Rate));
        }
        return Wav(buf, true);
    }
}