namespace ProtectTheKing
{
    /// Music to dance to, laughter and clapping hands.
    public sealed partial class SoundForge
    {
        /// Seconds of a beat of the two tunes, and how many beats each has.
        public const float ReelBeat = 60 / 116f, AirBeat = 60 / 84f;
        public const int ReelBeats = 32, AirBeats = 24;

        static float Tune(int step) => 293.66f * (float)System.Math.Pow(2, step / 12.0); // above d'

        /// Fiddle, drum and plucked strings; the flute joins in the second half. Numbers are half tones above d', 99 holds the note before.
        void Reel()
        {
            Begin(Plain, 16);
            const float l = ReelBeat * ReelBeats, half = ReelBeat / 2;
            int[] a = { 0, 3, 7, 12, 10, 7, 5, 7, 3, 5, 7, 3, 2, -2, 0, 99 }, a2 = { 0, 3, 7, 12, 10, 7, 5, 7, 3, 2, 0, 2, 3, -2, 0, 99 }, c = { 12, 14, 15, 14, 12, 10, 7, 10, 12, 10, 7, 5, 3, 5, 7, 99 }, d = { 12, 14, 15, 19, 17, 15, 14, 10, 7, 10, 7, 5, 3, 2, 0, 99 };
            var all = new[] { a, a2, c, d };
            int[] roots = { 0, 0, 5, -2, 0, 3, -2, 0, 0, 5, 3, -2, 3, -2, -2, 0 };
            for (int part = 0; part < 4; part++)
                for (int i = 0; i < 16; i++)
                {
                    int note = all[part][i];
                    if (note == 99) continue;
                    float t = (part * 16 + i) * half + Dice(0, 0.006f), lasts = half * (i < 15 && all[part][i + 1] == 99 ? 1.8f : 0.82f), hz = Tune(note);
                    Tone(t, lasts, hz, i % 4 == 0 ? 0.62f : 0.48f, 0.018f, 0.05f, 3000, 0.003f);
                    if (i % 4 == 0) Tone(t, lasts, hz * 0.667f, 0.2f, 0.02f, 0.05f, 2000, 0.003f); // the string beside it sounds too
                    if (part >= 2) Flute(t, lasts, 0.13f, new Line(0, hz * 2), new Line(0, 0, 0.03f, 1, lasts * 0.8f, 0.8f, lasts, 0), 0.05f, 0.004f);
                }
            for (int beat = 0; beat < ReelBeats; beat++)
            {
                float t = beat * ReelBeat, root = Tune(roots[beat / 2] - 12);
                Tone(t, 0.04f, root, 0.55f, 0.004f, 0.3f, 900);
                foreach (int up in new[] { 7, 12 }) Tone(t + half + up * 0.001f, 0.03f, root * (float)System.Math.Pow(2, up / 12.0), 0.3f, 0.004f, 0.16f, 1600);
                Thud(t, beat % 4 == 0 ? 0.85f : 0.55f, 170, 78, 0.12f, 0.3f);
                Thud(t + half, 0.2f, 260, 150, 0.05f, 0.4f);
                if (beat % 4 == 3) Thud(t + half * 1.5f, 0.25f, 260, 150, 0.05f, 0.4f);
                if (beat % 2 == 1) Tick(t, 0.12f, 1500, 0.02f, 0.8f); // hands
            }
            Forest(0.18f, 0.5f, 0.35f);
            Round(l, false);
            Finish(0.24f, true);
        }

        /// Quiet, for the time between two dances: lute, and a flute that takes its time.
        void EveningAir()
        {
            Begin(Low, 17);
            const float l = AirBeat * AirBeats;
            int[] chords = { 0, -4, 3, -2, 5, 0, -4, -2 }, song = { 7, 99, 10, 12, 99, 10, 7, 5, 3, 5, 99, 99, 12, 99, 10, 7, 99, 5, 3, 2, 3, 0, 99, 99 };
            for (int beat = 0; beat < AirBeats; beat++)
            {
                float t = beat * AirBeat, root = Tune(chords[beat / 3] - 12);
                bool minor = chords[beat / 3] == 0 || chords[beat / 3] == 5;
                int third = minor ? 3 : 4;
                float[] pick = beat % 3 == 0 ? new[] { 0f, 7 } : beat % 3 == 1 ? new[] { 12f, 7 } : new[] { 12f + third, 12 };
                for (int i = 0; i < 2; i++) Tone(t + i * AirBeat / 2, 0.05f, root * (float)System.Math.Pow(2, pick[i] / 12), i == 0 && beat % 3 == 0 ? 0.6f : 0.4f, 0.004f, 0.7f, 1300);
                if (song[beat] == 99) continue;
                int held = 1;
                while (beat + held < AirBeats && song[beat + held] == 99) held++;
                float lasts = held * AirBeat * 0.93f, hz = Tune(song[beat]);
                Flute(t, lasts, 0.34f, new Line(0, hz * 0.985f, 0.08f, hz), new Line(0, 0, 0.08f, 1, lasts * 0.7f, 0.75f, lasts, 0), 0.07f, 0.006f);
            }
            Forest(0.3f, 0.9f, 0.35f);
            Round(l, false);
            Finish(0.17f, true);
        }

        /// 0 and 1 women, 2 and 3 men, 4 a child.
        void Laugh(float v, int version)
        {
            float hz = (version < 2 ? Dice(270, 320) : version < 4 ? Dice(140, 165) : 430) * v, t = 0.04f;
            int many = 5 + version * 2 % 4;
            for (int i = 0; i < many; i++)
            {
                float l = version < 2 ? 0.1f : version < 4 ? 0.13f : 0.085f, tone = hz * (1.12f - 0.05f * i + (i == 0 ? 0.08f : 0));
                Air(t - 0.03f, 0.06f, 0.16f, new Line(0, 1900), 1.1f, new Line(0, 0, 0.025f, 1, 0.06f, 0));
                Syllable(t, l, 1 - 0.09f * i, tone, tone * 0.86f, version == 1 ? 0.5f : 0.85f, version == 1 ? 0.6f : 0.15f, 0.2f);
                t += l + 0.055f + 0.01f * i;
            }
            Finish(0.2f);
        }

        /// A few people, not quite together.
        void Claps(int version)
        {
            for (int i = 0; i < 6 + version; i++) { float t = Dice(0, 0.05f); Tick(t, Dice(0.4f, 1), Dice(900, 1900), 0.014f, 0.85f); Air(t, 0.05f, 0.25f, new Line(0, Dice(1100, 2300)), 1, new Line(0, 1, 0.05f, 0)); }
            Forest(0.15f, 0.3f, 0.4f);
            Finish(0.2f);
        }
    }
}
