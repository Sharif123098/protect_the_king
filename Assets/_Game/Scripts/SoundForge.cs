using System;

namespace ProtectTheKing
{
    /// The workshop in which every sound is made from nothing but numbers: throats, wood, steel, wind and strings.
    /// Knows nothing of Unity, so that it can work beside the game. SoundRecipes says what to make with it.
    public sealed partial class SoundForge
    {
        const int Most = 330000, Step = 16; // samples; how often slow changes are worked out
        const float Tau = 6.2831853f;

        /// A value that changes over time, through points: second, value, second, value ...
        readonly struct Line
        {
            readonly float[] k;
            public Line(params float[] points) => k = points;
            public float At(float t)
            {
                if (k == null) return 0;
                if (t <= k[0]) return k[1];
                for (int i = 2; i < k.Length; i += 2)
                {
                    if (t > k[i]) continue;
                    float p = (t - k[i - 2]) / Math.Max(1e-5f, k[i] - k[i - 2]);
                    p = p * p * (3 - 2 * p);
                    return k[i - 1] + (k[i + 1] - k[i - 1]) * p;
                }
                return k[k.Length - 1];
            }
        }

        public readonly float[] Out = new float[Most];
        public int Count { get; private set; }
        public int Rate { get; private set; }
        uint seed;

        void Begin(int rate, uint dice)
        {
            Array.Clear(Out, 0, Most);
            Count = 0;
            Rate = rate;
            // Neighbouring numbers must give quite different sounds.
            seed = dice * 2654435761u + 12345;
            seed = (seed ^ (seed >> 15)) * 2246822519u;
            seed = (seed ^ (seed >> 13)) * 3266489917u;
            if (seed == 0) seed = 1;
        }

        uint Next() { seed ^= seed << 13; seed ^= seed >> 17; seed ^= seed << 5; return seed; }
        float Hiss() => (int)Next() * 4.6566129e-10f; // -1 to 1
        float Dice(float a, float b) => a + (b - a) * (Next() & 0xFFFFFF) / 16777215f;
        static float Sin(float x) => (float)Math.Sin(x);
        static float Exp(float x) => (float)Math.Exp(x);
        static float Soft(float x) => x > 3 ? 1 : x < -3 ? -1 : x * (27 + x * x) / (27 + 9 * x * x); // bends like a throat at its limit

        /// The samples from a start to an end, kept inside the clip.
        bool Span(float start, float lasts, out int from, out int to)
        {
            from = Math.Max(0, (int)(start * Rate));
            to = Math.Min(Most, from + (int)(lasts * Rate));
            Count = Math.Max(Count, to);
            return to > from;
        }

        /// Lets one band of a sound through. Its middle may move while it works.
        struct Band
        {
            float a, b, gain, y1, y2, x1, x2;
            public void Tune(float hz, float wide, int rate)
            {
                hz = Math.Min(hz, rate * 0.46f);
                float r = (float)Math.Exp(-Math.PI * wide / rate);
                a = 2 * r * (float)Math.Cos(Tau * hz / rate);
                b = -r * r;
                gain = (1 - r * r) * 0.5f;
            }
            public float Pass(float x)
            {
                float y = gain * (x - x2) + a * y1 + b * y2;
                x2 = x1; x1 = x; y2 = y1; y1 = y;
                return y;
            }
        }

        // ---------------------------------------------------------------- Throats

        /// How a throat is built and used.
        sealed class Voice
        {
            public float Size = 1; // resonances higher (small head) or lower (huge chest)
            public float Front; // 0: ah and oo, 1: ee
            public float Growl, GrowlRate = 30; // shakes its loudness
            public float Double; // every other pulse is weaker: a rough voice an octave lower
            public float Edge; // presses harder: more of the high overtones that hurt the ear
            public float Rough = 0.02f, Breath = 0.1f, Drive = 1.5f, Shiver, ShiverRate = 5.5f;
        }

        static readonly float[] closed = { 320, 780, 2250, 3200, 4200 }, open = { 860, 1320, 2700, 3650, 4800 }, front = { 330, 2350, 3050, 3750, 4900 },
            wide = { 85, 110, 170, 260, 380 }, share = { 1, 0.8f, 0.55f, 0.4f, 0.28f };
        readonly Band[] mouth = new Band[5];

        /// Air through vocal cords, then through a mouth that opens and closes.
        void Throat(float start, float lasts, float loud, Voice voice, Line pitch, Line opening, Line level)
        {
            if (!Span(start, lasts, out int from, out int to)) return;
            Array.Clear(mouth, 0, 5);
            float phase = 0, hz = 100, gain = 0, gainStep = 0, wobble = 0, wander = 0, pulse = 1, flowBefore = 0, growl = Dice(0, Tau), shiver = Dice(0, Tau), sound = 0, airBefore = 0;
            bool odd = false;
            for (int i = from; i < to; i++)
            {
                if ((i - from) % Step == 0)
                {
                    float t = (i - from) / (float)Rate;
                    wander += (Hiss() - wander) * 0.12f;
                    wobble = wander * voice.Rough * 2.5f;
                    shiver += Tau * voice.ShiverRate * (1 + wander * 0.5f) * Step / Rate;
                    hz = Math.Max(8, pitch.At(t) * (1 + wobble + voice.Shiver * Sin(shiver)));
                    float o = opening.At(t);
                    for (int f = 0; f < 5; f++)
                    {
                        float place = closed[f] + (open[f] - closed[f]) * o;
                        mouth[f].Tune((place + (front[f] - place) * voice.Front) * voice.Size, wide[f] * (0.7f + 0.3f * voice.Size), Rate);
                    }
                    gainStep = (level.At(t) - gain) / Step;
                    growl += Tau * voice.GrowlRate * (1 + wander * 0.9f) * Step / Rate;
                }
                gain += gainStep;
                phase += hz / Rate;
                if (phase >= 1)
                {
                    phase -= (int)phase;
                    odd = !odd;
                    pulse = (1 - voice.Rough * Dice(0, 2.2f)) * (odd ? 1 - voice.Double : 1);
                    phase += voice.Rough * Dice(0, 0.12f);
                }
                float flow = phase < 0.42f ? 0.5f - 0.5f * Sin((phase / 0.42f + 0.5f) * 3.1415927f) : phase < 0.58f ? Sin((0.58f - phase) / 0.16f * 1.5707963f) : 0;
                float air = (flow - flowBefore) * Math.Min(60, Rate / hz) * 0.32f * pulse + Hiss() * voice.Breath * (0.35f + flow);
                flowBefore = flow;
                float press = voice.Edge * 5 * (air - airBefore);
                airBefore = air;
                air += press;
                sound = 0;
                for (int f = 0; f < 5; f++) sound += mouth[f].Pass(air) * share[f];
                float shake = voice.Growl > 0 ? 1 - voice.Growl * (0.5f + 0.5f * Sin(growl)) : 1;
                Out[i] += Soft(sound * voice.Drive * (1.2f + 2.4f * gain)) * gain * shake * loud;
            }
        }

        // ---------------------------------------------------------------- Air, leaves, wood and metal

        /// Moving air: noise around a pitch that wanders. Flutter makes it uneven.
        void Air(float start, float lasts, float loud, Line middle, float sharp, Line level, float flutter = 0, float flutterRate = 9)
        {
            if (!Span(start, lasts, out int from, out int to)) return;
            Band one = default, two = default;
            float gain = 0, gainStep = 0, uneven = 0, wish = 0;
            int hold = Math.Max(Step, (int)(Rate / (flutterRate * Step)) * Step);
            for (int i = from; i < to; i++)
            {
                if ((i - from) % Step == 0)
                {
                    float t = (i - from) / (float)Rate, hz = middle.At(t);
                    if ((i - from) % hold == 0) wish = Dice(0, 1);
                    uneven += (wish - uneven) * 0.05f * Math.Max(1, flutterRate / 9);
                    one.Tune(hz, hz / sharp, Rate);
                    two.Tune(hz * 1.12f, hz / sharp * 1.3f, Rate);
                    gainStep = (level.At(t) * (1 - flutter * uneven) - gain) / Step;
                }
                gain += gainStep;
                Out[i] += two.Pass(one.Pass(Hiss())) * gain * loud * 5 * (float)Math.Sqrt(sharp);
            }
        }

        /// One short tick: a leaf, a splinter, a spark, a tooth.
        void Tick(float start, float loud, float hz, float fade, float hiss = 0.5f)
        {
            if (!Span(start, fade * 7, out int from, out int to)) return;
            float phase = Dice(0, Tau), turn = Tau * hz / Rate, gain = loud, less = Exp(-1 / (fade * Rate)), noise = 0;
            for (int i = from; i < to; i++)
            {
                phase += turn;
                noise += (Hiss() - noise) * 0.6f;
                Out[i] += (Sin(phase) * (1 - hiss) + noise * hiss * 1.5f) * gain * Math.Min(1, (i - from) / 6f);
                gain *= less;
            }
        }

        /// Many ticks at random, so many in a second.
        void Ticks(float start, float lasts, float loud, Line often, float low, float high, float fade, float hiss = 0.5f)
        {
            for (float t = 0; t < lasts;)
            {
                float rate = Math.Max(0.5f, often.At(t));
                t += -(float)Math.Log(Dice(0.001f, 1)) / rate;
                if (t >= lasts) break;
                float size = Dice(0, 1);
                Tick(start + t, loud * (0.15f + size * size * size), low * (float)Math.Pow(high / low, Dice(0, 1)), fade * Dice(0.5f, 1.6f), hiss);
            }
        }

        /// Something struck that rings: every tone fades at its own pace.
        void Ring(float start, float loud, float hz, float fade, float[] tones, float dull, float uneven = 0.01f)
        {
            for (int k = 0; k < tones.Length; k++)
            {
                float tone = hz * tones[k] * (1 + Dice(-uneven, uneven)), last = fade / (1 + dull * k), part = 1 / (1 + 0.45f * k) * Dice(0.55f, 1);
                if (tone > Rate * 0.45f || !Span(start, last * 6, out int from, out int to)) continue;
                // A swinging pair of numbers is the cheapest sine there is.
                float turn = 2 * (float)Math.Cos(Tau * tone / Rate), less = Exp(-1 / (last * Rate)), a = 0, b = -Sin(Tau * tone / Rate), gain = loud * part;
                for (int i = from; i < to; i++)
                {
                    float now = turn * a - b;
                    b = a; a = now;
                    Out[i] += now * gain;
                    gain *= less;
                }
            }
        }

        static readonly float[] steel = { 1, 1.47f, 2.09f, 2.56f, 3.39f, 4.08f, 5.2f, 6.55f }, wood = { 1, 1.58f, 2.24f, 2.92f, 4.1f }, bell = { 0.5f, 1, 1.19f, 1.5f, 2, 2.51f, 3.01f, 4.1f };

        /// A dull blow: its pitch falls while it dies away.
        void Thud(float start, float loud, float high, float low, float fade, float snap = 0.3f)
        {
            if (!Span(start, fade * 6, out int from, out int to)) return;
            float phase = 0, gain = loud, less = Exp(-1 / (fade * Rate)), hiss = 0, fall = 1, fallLess = Exp(-1 / (0.028f * Rate)), click = snap, clickLess = Exp(-1 / (0.007f * Rate));
            for (int i = from; i < to; i++)
            {
                phase += Tau * (low + (high - low) * fall) / Rate;
                hiss += (Hiss() - hiss) * 0.35f;
                Out[i] += (Soft(Sin(phase) * 1.7f) + hiss * click * 2) * gain * Math.Min(1, (i - from) / 20f);
                gain *= less; fall *= fallLess; click *= clickLess;
            }
        }

        readonly Band[] trunk = new Band[6];
        static readonly float[] grain = { 175, 410, 720, 1130, 1750, 2900 };

        /// Wood under strain: it sticks and slips, ever so many times a second, and the whole trunk sounds.
        void Creak(float start, float lasts, float loud, Line slips, float size, Line level)
        {
            if (!Span(start, lasts, out int from, out int to)) return;
            Array.Clear(trunk, 0, 6);
            float until = 0, push = 0, gain = 0, gainStep = 0, rate = 20;
            for (int i = from; i < to; i++)
            {
                if ((i - from) % Step == 0)
                {
                    float t = (i - from) / (float)Rate;
                    rate = slips.At(t);
                    for (int f = 0; f < 6; f++) { float hz = grain[f] * size * (1 + rate * 0.0016f); trunk[f].Tune(hz, hz / 13, Rate); }
                    gainStep = (level.At(t) - gain) / Step;
                }
                gain += gainStep;
                if (--until <= 0) { until = Rate / Math.Max(2, rate) * Dice(0.7f, 1.35f); push = Dice(0.35f, 1); }
                float x = push + Hiss() * push * 0.5f;
                push *= 0.86f;
                float sound = 0;
                for (int f = 0; f < 6; f++) sound += trunk[f].Pass(x) * (1 - f * 0.1f);
                Out[i] += Soft(sound * 5) * gain * loud;
            }
        }

        void Crack(float start, float loud, float hz)
        {
            Tick(start, loud, hz * 2.4f, 0.004f, 0.8f);
            Ring(start, loud * 0.8f, hz, 0.012f, wood, 0.3f, 0.12f);
            Tick(start, loud * 0.5f, hz, 0.012f, 1);
            for (int i = 0; i < 3; i++) Tick(start + Dice(0.004f, 0.05f), loud * Dice(0.2f, 0.6f), hz * Dice(1.5f, 4), 0.003f, 0.7f);
        }

        // ---------------------------------------------------------------- Strings and horns

        /// A bowed or blown tone out of three slightly different ones. Bright: how high its colours reach, over time.
        void Tone(float start, float lasts, float hz, float loud, float attack, float release, float bright, float detune = 0.004f, float tremble = 0, float trembleRate = 0, float slide = 0)
        {
            if (!Span(start, lasts + release, out int from, out int to)) return;
            float a = Dice(0, 1), b = Dice(0, 1), c = Dice(0, 1), low = 0, low2 = 0, k = 0.1f, gain = 0, step = 0, shake = Dice(0, Tau), wave = Dice(0, Tau), now = hz;
            float middle = 0;
            for (int i = from; i < to; i++)
            {
                if ((i - from) % Step == 0)
                {
                    float t = (i - from) / (float)Rate, grow = Math.Min(1, t / attack), left = t < lasts ? 1 : 1 - (t - lasts) / release;
                    shake += Tau * trembleRate * Step / Rate;
                    wave += Tau * 5.1f * Step / Rate;
                    float level = grow * grow * (3 - 2 * grow) * left * left * (1 - tremble * (0.5f + 0.5f * Sin(shake)));
                    now = hz * (1 + 0.0035f * Sin(wave) * grow + slide * t / lasts);
                    k = 1 - Exp(-Tau * Math.Min(bright * (0.25f + 0.75f * level), Rate * 0.4f) / Rate);
                    step = (level - gain) / Step;
                }
                gain += step;
                float d = now / Rate;
                a += d; if (a >= 1) a--;
                b += d * (1 + detune); if (b >= 1) b--;
                c += d * (1 - detune * 0.8f); if (c >= 1) c--;
                float saw = Saw(a, d) + Saw(b, d) + Saw(c, d);
                low += (saw - low) * k;
                low2 += (low - low2) * k;
                middle += (low2 - middle) * 0.002f;
                Out[i] += (low2 - middle) * gain * loud * 0.4f;
            }
        }

        /// A saw with its corner rounded off, which would whistle otherwise.
        static float Saw(float p, float d)
        {
            float y = 2 * p - 1;
            if (p < d) { float x = p / d; y -= x + x - x * x - 1; }
            else if (p > 1 - d) { float x = (p - 1) / d; y -= x * x + x + x + 1; }
            return y;
        }

        /// A clean tone like an owl or a flute.
        void Flute(float start, float lasts, float loud, Line pitch, Line level, float breath, float shiver = 0)
        {
            if (!Span(start, lasts, out int from, out int to)) return;
            float phase = 0, gain = 0, step = 0, hz = 400, wave = 0;
            Band air = default;
            for (int i = from; i < to; i++)
            {
                if ((i - from) % Step == 0)
                {
                    float t = (i - from) / (float)Rate;
                    wave += Tau * 5.6f * Step / Rate;
                    hz = pitch.At(t) * (1 + shiver * Sin(wave));
                    air.Tune(hz, hz * 0.3f, Rate);
                    step = (level.At(t) - gain) / Step;
                }
                gain += step;
                phase += Tau * hz / Rate;
                if (phase > Tau) phase -= Tau;
                Out[i] += (Sin(phase) + 0.16f * Sin(phase * 2) + 0.07f * Sin(phase * 3) + air.Pass(Hiss()) * breath * 5) * gain * loud;
            }
        }

        // ---------------------------------------------------------------- Finishing

        readonly float[][] halls = { new float[2600], new float[2600], new float[2600], new float[2600], new float[1200], new float[1200] };
        static readonly float[] hallTimes = { 0.0297f, 0.0371f, 0.0411f, 0.0437f, 0.0127f, 0.0051f };

        /// The dark forest around a sound. Makes it longer by the tail.
        void Forest(float wet, float tail, float dull = 0.35f, float size = 1)
        {
            int end = Math.Min(Most, Count + (int)(tail * Rate));
            float a = 0, b = 0, c = 0, d = 0;
            var at = new int[6];
            var length = new int[6];
            for (int h = 0; h < 6; h++) { Array.Clear(halls[h], 0, halls[h].Length); length[h] = Math.Min(halls[h].Length, (int)(hallTimes[h] * size * Rate)); }
            float back = Exp(-6.9f * 0.038f * size / Math.Max(0.1f, tail));
            for (int i = 0; i < end; i++)
            {
                float x = Out[i] * 0.3f, sum = 0;
                for (int h = 0; h < 4; h++)
                {
                    float y = halls[h][at[h]];
                    ref float low = ref (h == 0 ? ref a : ref h == 1 ? ref b : ref h == 2 ? ref c : ref d);
                    low += (y - low) * dull;
                    halls[h][at[h]] = x + low * back;
                    if (++at[h] >= length[h]) at[h] = 0;
                    sum += y;
                }
                for (int h = 4; h < 6; h++)
                {
                    float y = halls[h][at[h]], into = sum + y * 0.6f;
                    halls[h][at[h]] = into;
                    if (++at[h] >= length[h]) at[h] = 0;
                    sum = y - 0.6f * into;
                }
                Out[i] = Out[i] * (1 - wet * 0.5f) + sum * wet;
            }
            Count = end;
        }

        /// Takes away the highs, as distance does.
        void Dull(float hz)
        {
            float k = 1 - Exp(-Tau * hz / Rate), a = 0, b = 0;
            for (int i = 0; i < Count; i++) { a += (Out[i] - a) * k; b += (a - b) * k; Out[i] = b; }
        }

        /// Lays the end over the beginning, so that the clip runs round without a seam. Even: for noise, whose loudness must not sink in the middle.
        void Round(float seconds, bool even = true)
        {
            int length = Math.Min(Count, (int)(seconds * Rate)), over = Count - length;
            for (int i = 0; i < over && i < length; i++)
            {
                float p = i / (float)over;
                if (even) Out[i] = Out[i] * (float)Math.Sqrt(p) + Out[length + i] * (float)Math.Sqrt(1 - p);
                else Out[i] += Out[length + i];
            }
            Count = length;
        }

        /// Brings the clip to its loudness: the strongest tenth of a second counts, peaks are bent and not cut.
        void Finish(float loudness, bool loops = false)
        {
            float low = 0, keep = 1 - Tau * 22 / Rate;
            // Nothing below what one can hear. A loop runs through twice, so that both ends fit together.
            float before = 0;
            for (int turn = 0; turn < (loops ? 2 : 1); turn++)
            {
                if (turn == 0 && loops) { float lowTry = 0, last = 0; for (int i = 0; i < Count; i++) { lowTry = keep * (lowTry + Out[i] - last); last = Out[i]; } low = lowTry; before = last; continue; }
                for (int i = 0; i < Count; i++) { float x = Out[i]; low = keep * (low + x - before); before = x; Out[i] = low; }
            }
            int window = Rate / 10;
            double sum = 0, best = 1e-12;
            for (int i = 0; i < Count; i++)
            {
                sum += Out[i] * (double)Out[i];
                if (i >= window) sum -= Out[i - window] * (double)Out[i - window];
                if (sum > best) best = sum;
            }
            float gain = loudness / (float)Math.Sqrt(best / Math.Min(window, Math.Max(1, Count)));
            int fadeIn = loops ? 0 : Rate / 700, fadeOut = loops ? 0 : Math.Min(Count / 4, Rate / 25);
            for (int i = 0; i < Count; i++)
            {
                float x = Out[i] * gain, size = Math.Abs(x);
                if (size > 0.55f) x = Math.Sign(x) * (0.55f + 0.4f * Soft((size - 0.55f) / 0.4f));
                if (i < fadeIn) x *= i / (float)fadeIn;
                if (i >= Count - fadeOut) x *= (Count - 1 - i) / (float)fadeOut;
                Out[i] = x;
            }
        }

        /// Cuts off the end that nobody hears.
        void Trim()
        {
            int last = Count - 1;
            while (last > Rate / 20 && Math.Abs(Out[last]) < 0.003f) last--;
            Count = Math.Min(Count, last + Rate / 40);
        }
    }
}
