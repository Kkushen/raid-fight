using System;
using RaidFight.Sim;

namespace RaidFight;

/// <summary>
/// Sound made from nothing but maths: oscillators, noise, filters and a small echo chamber. No audio files.
/// A buffer is mono samples at <see cref="Rate"/>; each Make... method composes one sound.
/// </summary>
public static class Synth
{
    public const int Rate = 32000;

    // ---- building blocks ------------------------------------------------------------------------

    private static float[] Silence(float seconds) => new float[(int)(seconds * Rate)];

    /// <summary>Quick rise, then a natural exponential fall.</summary>
    private static float Pluck(float t, float attack, float decay) => t < 0 ? 0 : t < attack ? t / attack : MathF.Exp(-(t - attack) / decay);

    /// <summary>Adds a tone whose pitch glides from one frequency to another, with a stack of softer harmonics.</summary>
    private static void Tone(float[] b, float at, float from, float to, float glide, float attack, float decay, float gain, int harmonics = 1, float roll = 0.5f, float vibrato = 0f)
    {
        double phase = 0;
        int start = (int)(at * Rate), end = Math.Min(b.Length, start + (int)((attack + decay * 9) * Rate));
        for (int i = start; i < end; i++)
        {
            float t = (i - start) / (float)Rate;
            float hz = to + (from - to) * MathF.Exp(-t / glide);
            if (vibrato > 0) hz *= 1f + vibrato * MathF.Sin(t * 34f);
            phase += hz / Rate;
            float v = 0, g = 1;
            for (int h = 1; h <= harmonics; h++, g *= roll) v += g * MathF.Sin((float)(phase * h % 1.0) * MathF.Tau);
            b[i] += v * gain * Pluck(t, attack, decay);
        }
    }

    /// <summary>Adds noise through a resonant band filter that sweeps, for wind, fire, blades and rubble.</summary>
    private static void Hiss(float[] b, float at, float from, float to, float glide, float width, float attack, float decay, float gain, int seed, float crackle = 0f)
    {
        var rng = new Random(seed);
        float low = 0, band = 0, pop = 0;
        int start = (int)(at * Rate), end = Math.Min(b.Length, start + (int)((attack + decay * 9) * Rate));
        for (int i = start; i < end; i++)
        {
            float t = (i - start) / (float)Rate;
            float hz = to + (from - to) * MathF.Exp(-t / glide);
            float n = rng.NextSingle() * 2f - 1f;
            if (crackle > 0) { if (rng.NextSingle() < 0.004f) pop = 1f; pop *= 0.985f; n *= 1f - crackle + crackle * pop * 3f; }
            float f = 2f * MathF.Sin(MathF.PI * MathF.Min(hz, Rate * 0.2f) / Rate);
            low += f * band;
            band += f * (n - low - width * band);
            b[i] += band * gain * Pluck(t, attack, decay);
        }
    }

    /// <summary>A stone hall: a few feedback delays of unrelated lengths, darkened on every pass.</summary>
    private static float[] Hall(float[] dry, float amount, float seconds)
    {
        var wet = new float[dry.Length + (int)(seconds * Rate)];
        foreach (int delay in new[] { 1187, 1423, 1777, 2089 })
        {
            var line = new float[delay];
            float dark = 0, keep = MathF.Pow(0.001f, delay / (seconds * Rate));
            for (int i = 0, p = 0; i < wet.Length; i++, p = (p + 1) % delay)
            {
                dark += 0.35f * (line[p] - dark);
                wet[i] += dark * amount * 0.5f;
                line[p] = (i < dry.Length ? dry[i] : 0) + dark * keep;
            }
        }
        for (int i = 0; i < dry.Length; i++) wet[i] += dry[i];
        return wet;
    }

    /// <summary>Brings the peak to a set level with a soft knee, and fades the very end so nothing clicks.</summary>
    private static float[] Finish(float[] b, float level = 0.8f)
    {
        float peak = 0.0001f;
        foreach (float v in b) peak = MathF.Max(peak, MathF.Abs(v));
        int tail = Math.Min(b.Length, Rate / 50);
        for (int i = 0; i < b.Length; i++)
        {
            b[i] = MathF.Tanh(b[i] / peak * 1.6f) / MathF.Tanh(1.6f) * level;
            if (i >= b.Length - tail) b[i] *= (b.Length - i) / (float)tail;
        }
        return b;
    }

    // ---- fighting -----------------------------------------------------------------------------------

    public static float[] Swing(int v)
    {
        float[] b = Silence(0.4f);
        Hiss(b, 0, 500 + v * 120, 1900 + v * 200, 0.09f, 0.7f, 0.07f, 0.05f, 1f, v);
        return Finish(b, 0.4f);
    }

    public static float[] Steel(int v)
    {
        float[] b = Silence(0.7f);
        Hiss(b, 0, 3800, 1500, 0.02f, 0.9f, 0.001f, 0.03f, 1f, v);
        Tone(b, 0, 150, 70, 0.03f, 0.001f, 0.05f, 0.8f);
        float f = 1150 + v * 210;
        foreach (float r in new[] { 1f, 1.51f, 2.38f, 3.17f, 4.23f }) Tone(b, 0, f * r, f * r, 1, 0.001f, 0.14f / r, 0.17f);
        return Finish(Hall(b, 0.12f, 0.5f), 0.55f);
    }

    public static float[] Thud(int v)
    {
        float[] b = Silence(0.5f);
        Tone(b, 0, 190 - v * 15, 55, 0.035f, 0.001f, 0.08f, 1f, 2);
        Hiss(b, 0, 900, 260, 0.03f, 0.8f, 0.001f, 0.04f, 0.6f, v);
        return Finish(b, 0.6f);
    }

    /// <summary>A giant hitting the floor.</summary>
    public static float[] Slam()
    {
        float[] b = Silence(2f);
        Tone(b, 0, 130, 32, 0.09f, 0.002f, 0.42f, 1.3f, 2, 0.4f);
        Hiss(b, 0, 1400, 140, 0.10f, 0.7f, 0.002f, 0.28f, 1.1f, 3);
        for (int i = 0; i < 9; i++) Hiss(b, 0.12f + i * 0.075f + i % 3 * 0.02f, 900 - i * 60, 300, 0.03f, 0.5f, 0.002f, 0.03f, 0.35f - i * 0.025f, 20 + i);
        return Finish(Hall(b, 0.35f, 1.8f), 0.95f);
    }

    public static float[] Roar()
    {
        float[] b = Silence(2.1f);
        var rng = new Random(5);
        double p1 = 0, p2 = 0;
        float low = 0, band = 0, low2 = 0, band2 = 0;
        for (int i = 0; i < b.Length; i++)
        {
            float t = i / (float)Rate, env = MathF.Min(1, t / 0.18f) * MathF.Exp(-MathF.Max(0, t - 0.9f) / 0.3f);
            float hz = 62f + 34f * MathF.Sin(MathF.Min(1, t / 1.6f) * MathF.PI) + 5f * MathF.Sin(t * 60f) + rng.NextSingle() * 9f;
            p1 += hz / Rate; p2 += hz * 1.493 / Rate;
            float raw = (float)(p1 % 1.0) * 2 - 1 + 0.6f * ((float)(p2 % 1.0) * 2 - 1) + (rng.NextSingle() - 0.5f) * 0.9f;
            float open = 380f + 520f * MathF.Sin(MathF.Min(1, t / 1.5f) * MathF.PI); // the mouth opens and closes
            float f = 2 * MathF.Sin(MathF.PI * open / Rate), g = 2 * MathF.Sin(MathF.PI * open * 2.7f / Rate);
            low += f * band; band += f * (raw - low - 0.25f * band);
            low2 += g * band2; band2 += g * (raw - low2 - 0.3f * band2);
            b[i] = (band + band2 * 0.45f + low * 0.5f) * env;
        }
        return Finish(Hall(b, 0.4f, 2f), 0.9f);
    }

    // ---- magic ---------------------------------------------------------------------------------------

    public static float[] Launch(School s)
    {
        float[] b = Silence(0.9f);
        switch (s)
        {
            case School.Fire: Hiss(b, 0, 300, 1300, 0.12f, 0.8f, 0.05f, 0.13f, 1f, 1, 0.4f); Tone(b, 0, 220, 90, 0.1f, 0.02f, 0.1f, 0.5f); break;
            case School.Frost: Hiss(b, 0, 5200, 2600, 0.12f, 0.5f, 0.02f, 0.10f, 0.6f, 2); for (int i = 0; i < 4; i++) Tone(b, i * 0.03f, 1900 + i * 510, 1700 + i * 500, 0.1f, 0.002f, 0.09f, 0.2f); break;
            case School.Holy: foreach (float f in new[] { 523f, 659f, 784f }) Tone(b, 0, f * 0.98f, f, 0.05f, 0.05f, 0.2f, 0.3f, 3, 0.35f); break;
            case School.Nature: Hiss(b, 0, 900, 2300, 0.08f, 0.5f, 0.04f, 0.08f, 0.8f, 4); Tone(b, 0, 330, 494, 0.08f, 0.02f, 0.14f, 0.35f, 2); break;
            case School.Shadow: Tone(b, 0, 300, 120, 0.16f, 0.05f, 0.2f, 0.6f, 5, 0.6f, 0.05f); Hiss(b, 0, 500, 1100, 0.2f, 0.4f, 0.08f, 0.13f, 0.6f, 5); break;
            case School.Storm: Zap(b, 0, 0.16f, 6); break;
            case School.Arcane: Tone(b, 0, 420, 980, 0.12f, 0.02f, 0.15f, 0.5f, 3, 0.5f, 0.03f); break;
            default: Hiss(b, 0, 2600, 900, 0.05f, 0.6f, 0.004f, 0.05f, 0.8f, 7); Tone(b, 0, 240, 150, 0.03f, 0.001f, 0.06f, 0.6f, 4); break; // a bowstring
        }
        return Finish(Hall(b, 0.18f, 0.7f), 0.45f);
    }

    public static float[] Impact(School s)
    {
        float[] b = Silence(1f);
        switch (s)
        {
            case School.Fire: Tone(b, 0, 170, 46, 0.05f, 0.002f, 0.16f, 1f); Hiss(b, 0, 2200, 260, 0.10f, 0.7f, 0.002f, 0.18f, 1f, 11, 0.5f); break;
            case School.Frost: Hiss(b, 0, 6000, 2200, 0.05f, 0.4f, 0.001f, 0.07f, 0.8f, 12); for (int i = 0; i < 7; i++) Tone(b, i * 0.022f, 1500 + i * 733 % 2600, 1400 + i * 733 % 2600, 0.1f, 0.001f, 0.07f, 0.2f); break;
            case School.Holy: foreach (float f in new[] { 523f, 784f, 1047f, 1568f }) Tone(b, 0, f, f, 1, 0.004f, 0.28f, 0.3f, 2, 0.3f); break;
            case School.Nature: Tone(b, 0, 210, 90, 0.05f, 0.002f, 0.1f, 0.8f, 2); Hiss(b, 0, 1700, 600, 0.07f, 0.5f, 0.002f, 0.09f, 0.8f, 13); break;
            case School.Shadow: Tone(b, 0, 130, 41, 0.12f, 0.004f, 0.25f, 1f, 4, 0.6f, 0.04f); Hiss(b, 0, 700, 200, 0.15f, 0.4f, 0.01f, 0.16f, 0.7f, 14); break;
            case School.Storm: Zap(b, 0, 0.12f, 15); Tone(b, 0, 160, 45, 0.04f, 0.001f, 0.14f, 0.9f); break;
            case School.Arcane: Tone(b, 0, 1200, 260, 0.08f, 0.002f, 0.2f, 0.6f, 3, 0.5f, 0.04f); break;
            default: return Thud(1);
        }
        return Finish(Hall(b, 0.25f, 1f), 0.6f);
    }

    private static void Zap(float[] b, float at, float decay, int seed)
    {
        var rng = new Random(seed);
        float hold = 0, left = 0;
        for (int i = (int)(at * Rate); i < b.Length; i++)
        {
            float t = i / (float)Rate - at;
            if (left-- <= 0) { hold = rng.NextSingle() * 2 - 1; left = 4 + rng.Next(38); }
            b[i] += hold * Pluck(t, 0.001f, decay) * (0.6f + 0.4f * MathF.Sin(t * 720f));
        }
    }

    // ---- signals a raid leader listens for -----------------------------------------------------------

    /// <summary>Rising alarm for a cast that must be interrupted.</summary>
    public static float[] Alarm()
    {
        float[] b = Silence(0.9f);
        for (int i = 0; i < 3; i++) Tone(b, i * 0.13f, 587 + i * 110, 622 + i * 118, 0.03f, 0.004f, 0.09f, 0.6f, 5, 0.55f);
        return Finish(Hall(b, 0.2f, 0.8f), 0.6f);
    }

    public static float[] Interrupted()
    {
        float[] b = Silence(1f);
        Hiss(b, 0, 7000, 1500, 0.05f, 0.4f, 0.001f, 0.09f, 1f, 31);
        foreach (float f in new[] { 740f, 1109f, 1865f, 2637f }) Tone(b, 0, f, f * 0.97f, 0.2f, 0.001f, 0.16f, 0.3f);
        Tone(b, 0, 260, 60, 0.04f, 0.001f, 0.12f, 0.9f);
        return Finish(Hall(b, 0.3f, 1.2f), 0.8f);
    }

    public static float[] Order()
    {
        float[] b = Silence(0.25f);
        Tone(b, 0, 660, 660, 1, 0.002f, 0.03f, 0.6f, 2);
        Tone(b, 0.05f, 990, 990, 1, 0.002f, 0.04f, 0.5f, 2);
        return Finish(b, 0.3f);
    }

    public static float[] Select()
    {
        float[] b = Silence(0.12f);
        Tone(b, 0, 520, 470, 0.02f, 0.001f, 0.02f, 0.6f, 2);
        return Finish(b, 0.22f);
    }

    public static float[] Ward()
    {
        float[] b = Silence(1f);
        foreach (float f in new[] { 294f, 440f, 587f }) Tone(b, 0, f * 0.8f, f, 0.06f, 0.03f, 0.25f, 0.4f, 4, 0.45f);
        Hiss(b, 0, 600, 3000, 0.15f, 0.4f, 0.08f, 0.1f, 0.5f, 33);
        return Finish(Hall(b, 0.3f, 1f), 0.5f);
    }

    /// <summary>A bell for the dead.</summary>
    public static float[] Toll()
    {
        float[] b = Silence(2f);
        foreach (var (r, g) in new[] { (0.5f, 0.6f), (1f, 1f), (1.19f, 0.5f), (1.5f, 0.35f), (2f, 0.4f), (2.74f, 0.2f) }) Tone(b, 0, 220 * r, 220 * r, 1, 0.003f, 0.7f / r, g * 0.4f);
        return Finish(Hall(b, 0.4f, 2f), 0.55f);
    }

    /// <summary>War horns: a new phase begins.</summary>
    public static float[] Horn(bool triumph)
    {
        float[] b = Silence(triumph ? 4.2f : 2.4f);
        (float At, float Hz, float Hold)[] notes = triumph ? [(0, 196, 0.3f), (0.35f, 262, 0.3f), (0.7f, 330, 0.3f), (1.05f, 392, 1.4f), (1.05f, 262, 1.4f), (1.05f, 131, 1.4f)] : [(0, 98, 0.8f), (0, 147, 0.8f), (0.75f, 117, 1f), (0.75f, 175, 1f)];
        foreach (var n in notes)
            foreach (float detune in new[] { 0.996f, 1.004f }) Brass(b, n.At, n.Hz * detune, n.Hold, 0.4f);
        return Finish(Hall(b, 0.4f, 2.2f), 0.7f);
    }

    private static void Brass(float[] b, float at, float hz, float hold, float gain)
    {
        float low = 0, band = 0;
        int start = (int)(at * Rate), end = Math.Min(b.Length, start + (int)((hold + 0.6f) * Rate));
        for (int i = start; i < end; i++)
        {
            float t = (i - start) / (float)Rate, env = MathF.Min(1, t / 0.07f) * MathF.Exp(-MathF.Max(0, t - hold) / 0.14f);
            float raw = hz * t % 1f * 2f - 1f;
            float f = 2 * MathF.Sin(MathF.PI * (hz * 1.5f + hz * 4.5f * env) / Rate);
            low += f * band; band += f * (raw - low - 0.9f * band);
            b[i] += low * env * gain;
        }
    }

    // ---- music ---------------------------------------------------------------------------------------

    /// <summary>
    /// A seamless battle loop of sixteen bars: war drums, bowed bass on the off-beats, a slow choir-like chord bed and,
    /// in the second half, a horn line. Every arena has its own root note and pace. Written around the wrap, so it loops.
    /// </summary>
    public static float[] Battle(float root, float bpm, int seed)
    {
        float beat = 60f / bpm, length = beat * 4 * 16;
        var loop = new float[(int)(length * Rate)];
        int[] chords = [0, 0, -4, -4, 3, 3, -2, -2, 0, 0, 5, 5, -4, -4, -5, -5]; // semitones, one per bar, natural minor
        bool Minor(int c) => c is 0 or 5;
        void Mix(float[] s, float at, float gain)
        {
            int start = (int)(at * Rate);
            for (int i = 0; i < s.Length; i++) loop[(start + i) % loop.Length] += s[i] * gain;
        }
        float Hz(float semis) => root * MathF.Pow(2, semis / 12f);

        float[] big = Silence(0.9f), small = Silence(0.4f), tick = Silence(0.12f);
        Tone(big, 0, 120, 47, 0.05f, 0.002f, 0.22f, 1f); Hiss(big, 0, 700, 180, 0.03f, 0.8f, 0.001f, 0.05f, 0.5f, seed);
        big = Hall(big, 0.3f, 1.2f);
        Tone(small, 0, 210, 105, 0.03f, 0.001f, 0.08f, 0.8f); Hiss(small, 0, 1300, 500, 0.02f, 0.8f, 0.001f, 0.03f, 0.5f, seed + 1);
        small = Hall(small, 0.25f, 0.8f);
        Hiss(tick, 0, 5200, 4000, 0.02f, 0.6f, 0.001f, 0.014f, 1f, seed + 2);

        for (int bar = 0; bar < 16; bar++)
        {
            float t0 = bar * 4 * beat;
            bool full = bar >= 8;
            foreach (float at in new[] { 0f, 1.5f, 2f, 3.25f }) Mix(big, t0 + at * beat, at == 0 ? 0.95f : 0.65f);
            foreach (float at in full ? new[] { 0.75f, 1f, 1.25f, 2.5f, 2.75f, 3f, 3.5f, 3.75f } : new[] { 1f, 2.75f, 3f, 3.75f }) Mix(small, t0 + at * beat, 0.34f);
            for (int e = 0; e < 8; e++) Mix(tick, t0 + e * 0.5f * beat, e % 2 == 0 ? 0.10f : 0.17f);

            int c = chords[bar];
            for (int e = 0; e < 8; e++) // galloping bass
            {
                float[] s = Silence(0.3f);
                Brass(s, 0, Hz(c + (e == 7 ? 7 : 0)), beat * 0.22f, 0.5f);
                Mix(s, t0 + e * 0.5f * beat, e % 4 == 0 ? 0.5f : 0.33f);
            }
            if (bar % 2 == 0) // the chord bed, two bars long, overlapping the next
            {
                float hold = 8 * beat;
                float[] pad = Silence(hold + 1.2f);
                foreach (int n in new[] { 12, Minor(c) ? 15 : 16, 19, 24 })
                    foreach (float d in new[] { 0.995f, 1f, 1.006f }) Choir(pad, Hz(c + n) * d, hold, 0.075f);
                Mix(pad, t0, full ? 0.9f : 0.65f);
            }
        }
        (float Beat, int Note, float Hold)[] horn = [(0, 12, 2.5f), (3, 15, 0.8f), (4, 19, 3f), (8, 17, 2.5f), (11, 15, 0.8f), (12, 12, 3f), (16, 15, 2.5f), (19, 17, 0.8f), (20, 20, 3f), (24, 19, 5f)];
        foreach (var n in horn)
        {
            float[] s = Silence(n.Hold * beat + 0.7f);
            Brass(s, 0, Hz(n.Note + 12), n.Hold * beat, 0.35f);
            Brass(s, 0, Hz(n.Note) * 1.003f, n.Hold * beat, 0.35f);
            Mix(Hall(s, 0.35f, 1.6f), (32 + n.Beat) * beat, 0.62f);
        }
        float peak = 0;
        foreach (float v in loop) peak = MathF.Max(peak, MathF.Abs(v));
        for (int i = 0; i < loop.Length; i++) loop[i] = MathF.Tanh(loop[i] / peak * 1.8f) * 0.6f;
        return loop;
    }

    /// <summary>A soft vowel: a few harmonics with slow, uneven vibrato.</summary>
    private static void Choir(float[] b, float hz, float hold, float gain)
    {
        for (int i = 0; i < b.Length; i++)
        {
            float t = i / (float)Rate, env = MathF.Min(1, t / 0.8f) * MathF.Exp(-MathF.Max(0, t - hold) / 0.3f);
            float p = MathF.Tau * (hz * t % 1f) + 0.5f * MathF.Sin(t * 29f + hz);
            b[i] += (MathF.Sin(p) + 0.5f * MathF.Sin(2 * p) + 0.32f * MathF.Sin(3 * p) + 0.12f * MathF.Sin(4 * p)) * env * gain;
        }
    }
}
