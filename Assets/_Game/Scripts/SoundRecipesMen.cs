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

        // ---------------------------------------------------------------- Robbers: hoarse men who call each other through the wood

        /// Two fingers between the teeth, or a rough call.
        void ThiefCall(float v, int version)
        {
            if (version % 2 == 0)
            {
                float hz = Dice(1450, 1750) * v, l = Dice(0.2f, 0.28f);
                Flute(0, l, 0.7f, new Line(0, hz * 0.8f, l * 0.5f, hz, l, hz * 1.12f), new Line(0, 0, 0.03f, 1, l * 0.8f, 0.9f, l, 0), 0.3f);
                Flute(l + 0.07f, l * 1.5f, 0.8f, new Line(0, hz * 1.1f, l * 0.6f, hz * 1.22f, l * 1.5f, hz * 0.78f), new Line(0, 0, 0.03f, 1, l, 0.8f, l * 1.5f, 0), 0.3f);
                Finish(0.3f);
                return;
            }
            float low = Dice(128, 150) * v, t = 0.02f;
            for (int i = 0; i < 2 + version / 2; i++) { float l = Dice(0.15f, 0.26f); Syllable(t, l, 0.9f, low * Dice(0.95f, 1.15f), low * Dice(0.8f, 1), Dice(0.4f, 0.9f), Dice(0, 0.4f), 0.8f); t += l + Dice(0.02f, 0.06f); }
            Finish(0.32f);
        }

        /// He strikes, and shouts as he does.
        void ThiefAttack(float v)
        {
            float l = Dice(0.32f, 0.44f), hz = Dice(150, 178) * v;
            Air(0, 0.07f, 0.25f, new Line(0, 1900), 1.2f, new Line(0, 0, 0.03f, 1, 0.07f, 0));
            Syllable(0.04f, l, 1, hz * 1.15f, hz * 0.72f, 0.95f, 0.08f, 1);
            Finish(0.34f);
        }

        void ThiefHurt(float v)
        {
            float l = Dice(0.2f, 0.32f);
            Grunt(0, l, 1, Dice(170, 205) * v, 0.85f, 0.75f);
            Air(l * 0.7f, 0.2f, 0.2f, new Line(0, 1500, 0.2f, 900), 1.4f, new Line(0, 0, 0.05f, 1, 0.2f, 0));
            Finish(0.3f);
        }

        void ThiefDie(float v)
        {
            float hz = Dice(150, 175) * v;
            Grunt(0, 0.5f, 1, hz, 0.95f, 0.9f);
            Syllable(0.52f, 0.55f, 0.5f, hz * 0.62f, hz * 0.42f, 0.5f, 0.05f, 0.9f);
            Air(0.7f, 0.6f, 0.22f, new Line(0, 900, 0.6f, 450), 1.6f, new Line(0, 0, 0.1f, 1, 0.6f, 0));
            Finish(0.28f);
        }
    }
}
