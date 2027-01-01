namespace ProtectTheKing
{
    /// The steam engine: every beat of its pistons, its whistle, and the steam that it lets off.
    public sealed partial class SoundForge
    {
        /// A push of air up the chimney, with an iron blow in it. No two of them are quite alike, and the first of four is the strongest.
        void Chuff(float v, int version)
        {
            float l = Dice(0.2f, 0.25f), loud = version == 0 ? 1 : Dice(0.75f, 0.9f);
            Air(0, l, loud, new Line(0, 620 * v, 0.05f, 430 * v, l, 260), 0.9f, new Line(0, 0, 0.012f, 1, 0.07f, 0.55f, l, 0), 0.35f, 40);
            Air(0, l * 0.8f, 0.3f, new Line(0, 2300 * v, l, 1400), 0.7f, new Line(0, 0, 0.01f, 1, l * 0.8f, 0), 0.4f, 60);
            Thud(0, 0.5f, 130, 64, 0.045f, 0.3f);
            Ring(0.02f, 0.05f, 410 * v, 0.03f, steel, 0.4f, 0.05f);
            Forest(0.1f, 0.35f, 0.5f);
            Finish(0.2f);
        }

        /// Three pipes that do not quite agree, blown by steam. It slides up at the beginning and sinks at the end.
        void Whistle(int version)
        {
            float l = version == 0 ? 1.1f : version == 1 ? 0.75f : 1.5f;
            foreach (float hz in new[] { 587f, 739, 880 })
                Flute(0, l, 0.33f, new Line(0, hz * 0.9f, 0.09f, hz, l * 0.8f, hz * 1.004f, l, hz * 0.93f), new Line(0, 0, 0.06f, 1, l * 0.82f, 0.9f, l, 0), 0.05f, 0.005f);
            Air(0, l + 0.12f, 0.35f, new Line(0, 2600, l, 2100), 0.8f, new Line(0, 0, 0.03f, 1, l * 0.8f, 0.6f, l + 0.1f, 0), 0.3f, 30);
            Forest(0.3f, 1.3f, 0.4f, 1.3f);
            Finish(0.2f);
        }

        /// A valve opens, and it hisses away.
        void Steam(float v)
        {
            float l = Dice(0.9f, 1.5f);
            Air(0, l, 0.8f, new Line(0, 3600 * v, l * 0.3f, 3000 * v, l, 1700), 0.6f, new Line(0, 0, 0.03f, 1, l * 0.35f, 0.55f, l, 0), 0.3f, 45);
            Air(0, l, 0.3f, new Line(0, 900, l, 500), 0.8f, new Line(0, 0, 0.05f, 1, l, 0), 0.4f, 25);
            Dull(5200);
            Finish(0.17f);
        }
    }
}
