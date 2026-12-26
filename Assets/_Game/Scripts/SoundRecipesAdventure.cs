namespace ProtectTheKing
{
    /// What is heard from the adventures beside the road: a bell in the fog, somebody singing or crying, old wood, steps that are too heavy.
    public sealed partial class SoundForge
    {
        void MakeAdventure(Noise noise, float v, int version)
        {
            switch (noise)
            {
                case Noise.Bell: FarBell(v, version); break;
                case Noise.Song: Song(version); break;
                case Noise.Sob: Sob(v); break;
                case Noise.Choir: Choir(version); break;
                case Noise.ChestOpen: ChestOpen(v); break;
                case Noise.TreeFall: TreeFall(v); break;
                case Noise.HugeStep: HugeStep(v); break;
                case Noise.Chime: Chime(version); break;
                case Noise.FireUp: FireUp(v); break;
            }
        }

        void FarBell(float v, int version)
        {
            for (int i = 0; i < (version == 1 ? 1 : 2); i++) Ring(i * Dice(0.7f, 1), 0.9f - i * 0.3f, 466 * v, 1.3f, bell, 0.25f, 0.004f);
            Forest(0.45f, 1.6f, 0.3f);
            Finish(0.24f);
        }

        /// Without words. Whoever hears it wants to know who sings.
        void Song(int version)
        {
            var notes = version == 0 ? new[] { (330f, 0.9f), (392f, 0.45f), (370f, 0.45f), (330f, 0.9f), (247f, 1.1f), (262f, 0.6f), (330f, 0.6f), (294f, 1.5f) }
                : version == 1 ? new[] { (440f, 0.7f), (415f, 0.7f), (440f, 0.35f), (523f, 1.1f), (494f, 0.5f), (440f, 0.5f), (349f, 0.7f), (330f, 1.6f) }
                : new[] { (294f, 1.1f), (349f, 0.55f), (440f, 1.2f), (415f, 0.4f), (349f, 0.6f), (330f, 0.6f), (294f, 1.7f) };
            float t = 0, before = notes[0].Item1;
            foreach (var (hz, l) in notes)
            {
                Flute(t, l * 1.12f, 0.5f, new Line(0, before, 0.09f, hz, l, hz * 0.995f), new Line(0, 0, 0.09f, 0.9f, l * 0.7f, 0.75f, l * 1.12f, 0), 0.05f, 0.011f);
                Throat(t, l * 1.08f, 0.3f, new Voice { Size = 1.25f, Rough = 0.01f, Breath = 0.35f, Drive = 1.1f, Shiver = 0.012f }, new Line(0, before, 0.09f, hz), new Line(0, 0.15f, l * 0.5f, 0.35f, l, 0.1f), new Line(0, 0, 0.1f, 0.9f, l * 0.7f, 0.7f, l * 1.08f, 0));
                before = hz;
                t += l;
            }
            Forest(0.55f, 1.8f, 0.35f, 1.2f);
            Finish(0.17f);
        }

        void Sob(float v)
        {
            float t = 0;
            for (int i = 0; i < 4; i++)
            {
                float l = Dice(0.16f, 0.3f), hz = Dice(430, 520) * v;
                Throat(t, l, 0.8f, new Voice { Size = 1.35f, Front = 0.15f, Rough = 0.06f, Breath = 0.9f, Drive = 1.2f, Shiver = 0.03f, ShiverRate = 8 }, new Line(0, hz, l * 0.3f, hz * 1.12f, l, hz * 0.78f), new Line(0, 0.2f, l * 0.3f, 0.6f, l, 0.2f), new Line(0, 0, l * 0.2f, 1, l, 0));
                t += l + Dice(0.05f, 0.12f);
                if (i == 1 || i == 3) { Air(t, 0.34f, 0.35f, new Line(0, 1300, 0.34f, 2300), 1.6f, new Line(0, 0, 0.2f, 1, 0.34f, 0), 0.6f, 16); t += Dice(0.4f, 0.55f); }
            }
            Forest(0.4f, 1, 0.4f);
            Finish(0.2f);
        }

        void Choir(int version)
        {
            float low = version == 0 ? 146.8f : version == 1 ? 130.8f : 164.8f;
            foreach (float n in new[] { 1, 1.5f, 2, 2.52f })
            {
                Tone(0, 2.6f, low * n, 0.3f, 1.1f, 1.6f, 900, 0.006f);
                Throat(0, 4, 0.22f, new Voice { Size = 1.05f, Rough = 0.01f, Breath = 0.5f, Drive = 1.1f, Shiver = 0.01f }, new Line(0, low * n), new Line(0, 0.4f, 2, 0.7f, 4, 0.3f), new Line(0, 0, 1.4f, 1, 2.6f, 0.9f, 4, 0));
            }
            Forest(0.55f, 1.8f, 0.3f, 1.2f);
            Finish(0.17f);
        }

        void ChestOpen(float v)
        {
            Tick(0, 0.8f, 1700 * v, 0.008f, 0.4f); Tick(0.06f, 0.6f, 1100 * v, 0.01f, 0.4f);
            Creak(0.14f, 0.62f, 0.9f, new Line(0, 22 * v, 0.35f, 52 * v, 0.62f, 30), 1.5f * v, new Line(0, 0, 0.1f, 1, 0.5f, 0.8f, 0.62f, 0));
            Thud(0.8f, 0.8f, 170, 80, 0.06f, 0.6f);
            for (int i = 0; i < 6; i++) Ring(0.86f + i * Dice(0.03f, 0.07f), 0.13f, Dice(2100, 3600), 0.09f, steel, 0.4f, 0.03f);
            Forest(0.25f, 0.6f, 0.3f);
            Finish(0.27f);
        }

        /// It cracks, leans, and comes down.
        void TreeFall(float v)
        {
            Crack(0, 1, 420 * v); Crack(0.22f, 0.7f, 520 * v); Crack(0.55f, 1, 350 * v); Crack(0.72f, 0.8f, 610 * v);
            Creak(0.3f, 1.7f, 0.9f, new Line(0, 9, 0.9f, 26, 1.7f, 75), 0.55f * v, new Line(0, 0, 0.4f, 0.8f, 1.5f, 1, 1.7f, 0));
            Air(1, 1, 0.8f, new Line(0, 500, 0.9f, 1500), 0.8f, new Line(0, 0, 0.8f, 1, 1, 0), 0.4f, 20);
            Thud(1.95f, 1.8f, 90, 30, 0.3f, 0.7f); Thud(2.13f, 0.8f, 110, 42, 0.16f, 0.5f);
            Ticks(1.9f, 1.5f, 0.6f, new Line(0, 220, 0.4f, 90, 1.5f, 8), 500, 3200, 0.006f, 0.7f);
            Forest(0.4f, 1.6f, 0.4f, 1.2f);
            Finish(0.33f);
        }

        void HugeStep(float v)
        {
            Thud(0, 1.4f, 70 * v, 27, 0.24f, 0.25f);
            Thud(0.05f, 0.5f, 130 * v, 50, 0.08f, 0.4f);
            Ticks(0.03f, 0.5f, 0.35f, new Line(0, 130, 0.5f, 10), 350, 1900, 0.007f, 0.7f);
            if (Dice(0, 1) < 0.5f) Crack(0.09f, 0.4f, 480 * v);
            Forest(0.35f, 1.2f, 0.5f, 1.2f);
            Finish(0.3f);
        }

        void Chime(int version)
        {
            float low = version == 0 ? 587.3f : version == 1 ? 523.3f : 659.3f, t = 0;
            foreach (float n in new[] { 1, 1.26f, 1.5f, 2 }) { Ring(t, 0.5f, low * n, 0.6f, bell, 0.5f, 0.002f); t += 0.085f; }
            Forest(0.45f, 1.4f, 0.25f);
            Finish(0.2f);
        }

        void FireUp(float v)
        {
            Air(0, 1.6f, 1, new Line(0, 260 * v, 0.35f, 900 * v, 1.6f, 380), 0.6f, new Line(0, 0, 0.18f, 1, 0.6f, 0.6f, 1.6f, 0), 0.6f, 14);
            Thud(0.05f, 0.9f, 100, 42, 0.16f, 0.2f);
            Ticks(0.15f, 1.7f, 0.5f, new Line(0, 60, 1.7f, 14), 700, 3600, 0.004f, 0.8f);
            Forest(0.3f, 0.8f, 0.4f);
            Finish(0.3f);
        }
    }
}
