namespace ProtectTheKing
{
    /// The voices of the men: one hears that somebody speaks and from where, the words are on the screen.
    public sealed partial class SoundForge
    {
        /// One syllable. opening: 0.1 "oo" to 0.9 "ah"; front: 0 "o" to 0.7 "ee".
        void Syllable(float start, float l, float loud, float from, float to, float opening, float front, float strain) =>
            Throat(start, l, loud, new Voice { Size = 1, Front = front, Rough = 0.02f + strain * 0.05f, Breath = 0.1f + strain * 0.12f, Drive = 1.4f + strain * 1.4f, Double = strain * 0.15f },
                new Line(0, from, l * 0.4f, (from + to) * 0.52f, l, to), new Line(0, opening * 0.35f, l * 0.35f, opening, l, opening * 0.45f), new Line(0, 0, l * 0.16f, 1, l * 0.6f, 0.8f, l, 0));

        /// A few low words.
        void ManTalk(float v, int version)
        {
            int many = 3 + version % 3;
            float t = 0, hz = Dice(104, 126) * v;
            for (int i = 0; i < many; i++)
            {
                float l = Dice(0.11f, 0.19f) * (i == many - 1 ? 1.5f : 1), next = hz * Dice(0.9f, 1.09f);
                if (Dice(0, 1) < 0.5f) Air(t, 0.05f, 0.16f, new Line(0, Dice(2200, 4200)), 1.4f, new Line(0, 0, 0.02f, 1, 0.05f, 0)); // a consonant before it
                Syllable(t + 0.02f, l, Dice(0.65f, 1), hz, i == many - 1 ? hz * 0.8f : next, Dice(0.25f, 0.85f), Dice(0, 0.6f), 0.1f);
                hz = next;
                t += l + Dice(0, 0.035f);
            }
            Finish(0.24f);
        }

        /// He shouts a warning: short, high and hard.
        void ManShout(float v, int version)
        {
            float hz = Dice(185, 215) * v, l = Dice(0.13f, 0.17f), t = 0;
            Air(0, 0.05f, 0.25f, new Line(0, 2600), 1.2f, new Line(0, 0, 0.02f, 1, 0.05f, 0));
            if (version != 1) { Syllable(0.02f, l, 0.85f, hz * 0.88f, hz, 0.55f, 0.45f, 0.45f); t = l + 0.03f; }
            Syllable(t + 0.02f, Dice(0.26f, 0.36f), 1, hz * 1.12f, hz * 0.8f, version == 2 ? 0.6f : 0.9f, version == 2 ? 0.55f : 0.1f, 0.6f);
            Finish(0.34f);
        }
    }
}
