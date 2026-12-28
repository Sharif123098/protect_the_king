using UnityEngine;

namespace ProtectTheKing
{
    /// What people do at a table and at quiet work: they eat with a spoon, bite and chew, play cards, read, write, knit, knead, quarrel and wrestle with their arms.
    /// The mouth is where the hand has to go, and what they hold is long enough to reach it.
    sealed partial class FigureMotion
    {
        static readonly Vector3 Lips = new Vector3(0, 0.375f, 0.165f);

        static Arm Free(Vector3 hand, Vector3 elbow, Vector3 aim) => new Arm(hand.x, hand.y, hand.z, elbow.x, elbow.y, elbow.z, aim.x, aim.y, aim.z);
        static Arm Table(float side, float x, float z) => new Arm(side * x, -0.075f, z, side, -0.5f, -0.35f, -side * 0.55f, 0.05f, 0.8f);

        void Chew(ref Pose p, float much)
        {
            if (much <= 0) return;
            float bite = Mathf.Sin(clock * 11.5f + seed);
            p.neck.x += (1.1f * bite + 0.8f) * much; p.neck.z += 0.9f * Mathf.Sin(clock * 5.75f) * much;
        }

        /// c: 0 to 1 through one mouthful. Dips, lifts, tastes, lowers; the head comes to meet the spoon.
        void Spoon(ref Pose p, float c, float k, float arms)
        {
            float dip = Ease(0, 0.1f, c) * (1 - Ease(0.2f, 0.28f, c)), up = Ease(0.24f, 0.42f, c) * (1 - Ease(0.5f, 0.66f, c)), stir = Mathf.Sin(clock * 5) * dip;
            Vector3 low = new Vector3(-0.35f, -0.62f, 0.7f).normalized, high = new Vector3(-0.8f, 0.1f, -0.42f).normalized;
            var rests = Free(new Vector3(0.15f, -0.04f, 0.29f), new Vector3(1, -0.5f, -0.3f), low);
            rests.To(Free(new Vector3(0.1f + 0.02f * stir, -0.02f - 0.035f * dip, 0.31f + 0.02f * Mathf.Cos(clock * 5) * dip), new Vector3(1, -0.5f, -0.3f), low), dip);
            rests.To(Free(Lips - high * 0.17f + new Vector3(0, -0.02f, 0.02f), new Vector3(1, -0.35f, 0.1f), high), up);
            p.right.To(rests, arms);
            p.left.To(Table(-1, 0.17f, 0.29f), arms);
            p.spine.x += (6 + 7 * up) * k; p.neck.x += (7 - 7 * up) * k; p.touching *= 1 - arms;
            Chew(ref p, Ease(0.55f, 0.62f, c) * (1 - Ease(0.93f, 1, c)) * k);
            float eyes = Mathf.Max(up, dip);
            p.look = Vector2.Lerp(p.look, new Vector2(0, 14 - 10 * up), eyes * k); p.looking = Mathf.Max(p.looking, eyes * 0.9f * k);
        }

        void Tabling(ref Pose p, float k, float arms, float dt)
        {
            float t = clock + seed * 7.3f, e = revelEffort;
            switch (reveling)
            {
                case Revel.Meal: // three spoonfuls, then he looks up at the others
                {
                    float c = t * 0.23f + seed, part = c - Mathf.Floor(c);
                    if (((Mathf.FloorToInt(c) % 4) + 4) % 4 == 3) part = 0.7f + part * 0.25f;
                    Spoon(ref p, part, k, arms);
                    break;
                }
                case Revel.Bread: // tears off a bite with the teeth and chews on it for a while
                {
                    float c = Mathf.Repeat(t * 0.135f + seed, 1), up = Ease(0.02f, 0.14f, c) * (1 - Ease(0.24f, 0.36f, c)), tug = Ease(0.19f, 0.23f, c) * (1 - Ease(0.24f, 0.3f, c));
                    var hand = new Arm(0.13f, -0.01f, 0.3f, 1, -0.5f, -0.3f, -0.4f, 0.45f, 0.75f);
                    hand.To(Free(Lips + new Vector3(0.055f + 0.03f * tug, -0.045f, 0.035f + 0.02f * tug), new Vector3(1, -0.45f, 0.1f), new Vector3(-0.8f, 0.5f, 0.1f)), up);
                    p.right.To(hand, arms);
                    if (sits) p.left.To(Table(-1, 0.18f, 0.28f), arms);
                    p.neck.x += (5 * up - 9 * tug) * k; p.neck.z -= 8 * tug * k; p.spine.x += 4 * k; p.touching *= 1 - arms;
                    Chew(ref p, Ease(0.3f, 0.36f, c) * (1 - Ease(0.86f, 0.92f, c)) * k);
                    p.look = Vector2.Lerp(p.look, new Vector2(0, 6), up * k); p.looking = Mathf.Max(p.looking, up * k);
                    break;
                }
                case Revel.Feast: // the mug goes round: laughs, beats the table, drinks to the others
                {
                    float c = Mathf.Repeat(t * 0.085f, 1), laugh = Ease(0.02f, 0.08f, c) * (1 - Ease(0.34f, 0.42f, c)), toast_ = Ease(0.46f, 0.52f, c) * (1 - Ease(0.6f, 0.65f, c)), sip = Ease(0.62f, 0.69f, c) * (1 - Ease(0.8f, 0.87f, c)), shake = Mathf.Sin(clock * 25) * laugh, thump = Mathf.Abs(Mathf.Sin(clock * 7.5f)) * laugh;
                    var mug = new Arm(0.17f, 0.02f, 0.31f, 0.8f, -1, -0.3f, 0.02f, 1, 0.08f);
                    mug.To(new Arm(0.2f, 0.42f, 0.36f, 0.9f, -0.5f, 0, 0.05f, 1, 0.1f), toast_);
                    mug.To(new Arm(0.045f, 0.27f, 0.27f, 1, -0.5f, 0.1f, -0.03f, 0.72f, -0.7f), sip);
                    p.right.To(mug, arms);
                    p.left.To(new Arm(-0.2f, -0.06f + 0.17f * thump, 0.29f, -1, -0.4f, -0.3f, 0.3f, -0.2f, 0.9f), arms);
                    p.spine.x += (shake * 1.2f + Mathf.Lerp(-7, 13, 0.5f + 0.5f * Mathf.Sin(t * 1.3f)) * laugh - 4 * sip) * k; p.neck.x -= (11 * laugh + 15 * sip) * k; p.shrug += (0.01f + 0.01f * shake) * laugh * k; p.spine.z += 3 * Mathf.Sin(t * 0.9f) * k; p.touching *= 1 - arms;
                    p.look = Vector2.Lerp(p.look, Vector2.zero, sip * k); p.looking = Mathf.Max(p.looking, sip * k);
                    break;
                }
                case Revel.Cards: // a fan in the left, now and then one falls on the table
                {
                    float c = Mathf.Repeat(t * 0.11f, 1), draws = Ease(0.55f, 0.63f, c) * (1 - Ease(0.68f, 0.74f, c)), throws = Ease(0.7f, 0.77f, c) * (1 - Ease(0.84f, 0.94f, c));
                    p.left.To(new Arm(-0.09f, 0.08f, 0.31f, -1, -0.6f, -0.2f, 0.25f, 0.95f, 0.1f), arms);
                    var hand = Table(1, 0.17f, 0.29f);
                    hand.To(new Arm(-0.01f, 0.13f, 0.31f, 1, -0.5f, 0, -0.7f, 0.5f, 0.3f), draws);
                    hand.To(new Arm(0.09f, -0.04f, 0.5f, 1, -0.3f, 0, -0.2f, -0.2f, 1), throws);
                    p.right.To(hand, arms);
                    p.spine.x += (5 + 6 * throws) * k; p.neck.x += 4 * k;
                    float peers = 1 - Ease(0.2f, 0.26f, c) * (1 - Ease(0.42f, 0.5f, c));
                    p.look = Vector2.Lerp(p.look, new Vector2(-6, 20), peers * k); p.looking = Mathf.Max(p.looking, 0.9f * peers * k);
                    break;
                }
                case Revel.Read: // the book on the palms, a page every now and then
                {
                    float c = Mathf.Repeat(t * 0.1f, 1), leaf = Ease(0.82f, 0.87f, c) * (1 - Ease(0.95f, 1, c)), line = Mathf.Repeat(t * 0.45f, 1);
                    p.left.To(new Arm(-0.1f, 0.0f, 0.31f, -1, -0.7f, -0.2f, 0.1f, 0.55f, 0.8f), arms);
                    var hand = new Arm(0.13f, 0.0f, 0.31f, 1, -0.7f, -0.2f, -0.25f, 0.5f, 0.8f);
                    hand.To(new Arm(-0.03f + 0.12f * Mathf.Cos(c * 60), 0.1f, 0.37f, 1, -0.5f, 0, -0.6f, 0.3f, 0.7f), leaf);
                    p.right.To(hand, arms);
                    p.spine.x += 6 * k; p.neck.x += 5 * k; p.touching *= 1 - arms;
                    p.look = Vector2.Lerp(p.look, new Vector2(-7 + 14 * line, 27), k); p.looking = Mathf.Max(p.looking, 0.92f * k);
                    break;
                }
                case Revel.Write: // a line, the pen into the ink, a thought
                {
                    float c = Mathf.Repeat(t * 0.12f, 1), dips = Ease(0.62f, 0.68f, c) * (1 - Ease(0.76f, 0.82f, c)), thinks = Ease(0.84f, 0.88f, c) * (1 - Ease(0.96f, 1, c)), x = -0.05f + 0.17f * Mathf.Repeat(c * 5, 1);
                    var hand = new Arm(x, -0.05f + 0.006f * Mathf.Sin(clock * 17), 0.36f + 0.006f * Mathf.Cos(clock * 13), 1, -0.5f, -0.3f, -0.45f, -0.35f, 0.7f);
                    hand.To(new Arm(0.24f, 0.0f, 0.42f, 1, -0.4f, 0, -0.1f, -0.9f, 0.3f), dips);
                    hand.To(new Arm(0.09f, 0.27f, 0.24f, 1, -0.6f, 0, -0.4f, 0.8f, 0), thinks);
                    p.right.To(hand, arms); p.left.To(Table(-1, 0.16f, 0.31f), arms);
                    p.spine.x += (12 - 8 * thinks) * k; p.neck.x += (10 - 16 * thinks) * k; p.touching *= 1 - arms;
                    p.look = Vector2.Lerp(p.look, new Vector2(thinks * 14, 22 - 30 * thinks), k); p.looking = Mathf.Max(p.looking, 0.8f * k);
                    break;
                }
                case Revel.Knit:
                {
                    float a = clock * 7.5f, tug = Mathf.Pow(Mathf.Max(0, Mathf.Sin(t * 0.8f)), 12);
                    p.right.To(new Arm(0.075f + 0.02f * Mathf.Sin(a) + 0.1f * tug, -0.09f + 0.015f * Mathf.Cos(a), 0.27f, 1, -0.7f, -0.2f, -0.8f, 0.3f, 0.45f), arms);
                    p.left.To(new Arm(-0.075f - 0.015f * Mathf.Sin(a + 1), -0.09f + 0.012f * Mathf.Cos(a + 1), 0.27f, -1, -0.7f, -0.2f, 0.8f, 0.3f, 0.45f), arms);
                    p.spine.x += 5 * k; p.neck.x += 4 * k; p.touching *= 1 - arms;
                    p.look = Vector2.Lerp(p.look, new Vector2(0, 26), k * 0.8f); p.looking = Mathf.Max(p.looking, 0.7f * k);
                    break;
                }
                case Revel.Knead: // stands; the weight goes into the dough, first with one hand and then with the other
                {
                    float a = t * 3.1f, r = 0.5f + 0.5f * Mathf.Sin(a), l = 0.5f + 0.5f * Mathf.Sin(a + 2.6f), push = Mathf.Max(r, l);
                    p.right.To(new Arm(0.08f, -0.32f + 0.05f * (1 - r), 0.33f + 0.13f * r, 1, -0.2f, -0.4f, -0.2f, -0.6f, 0.75f), arms);
                    p.left.To(new Arm(-0.08f, -0.32f + 0.05f * (1 - l), 0.33f + 0.13f * l, -1, -0.2f, -0.4f, 0.2f, -0.6f, 0.75f), arms);
                    p.spine.x += (12 + 9 * push) * k; p.neck.x += 3 * k; p.drop += 0.02f * push * k; p.touching *= 1 - arms;
                    p.look = Vector2.Lerp(p.look, new Vector2(0, 22), k * 0.7f); p.looking = Mathf.Max(p.looking, 0.6f * k);
                    break;
                }
                case Revel.Argue: // by turns: big arms and a shaking head, then arms at the sides and offence
                {
                    float c = Mathf.Repeat(revelBeat * 0.16f + (e > 1.5f ? 0.5f : 0), 1), mine = Ease(0.02f, 0.08f, c) * (1 - Ease(0.46f, 0.52f, c)), a = clock * 5.2f;
                    var right = new Arm(0.25f, -0.27f, 0.04f, 1, 0.1f, -0.7f, -0.5f, -0.2f, 0.8f); var left = new Arm(-0.25f, -0.27f, 0.04f, -1, 0.1f, -0.7f, 0.5f, -0.2f, 0.8f);
                    right.To(new Arm(0.17f, 0.1f + 0.13f * Mathf.Sin(a), 0.36f + 0.05f * Mathf.Cos(a), 1, -0.4f, 0, -0.1f, 0.35f + 0.4f * Mathf.Sin(a), 0.9f), mine);
                    left.To(new Arm(-0.29f - 0.05f * Mathf.Sin(a * 0.5f), 0.02f + 0.08f * Mathf.Sin(a * 0.5f), 0.22f, -1, -0.4f, -0.2f, -0.5f, 0.6f, 0.4f), mine);
                    p.right.To(right, arms); p.left.To(left, arms);
                    p.spine.x += Mathf.Lerp(-5, 9 + 2 * Mathf.Sin(a), mine) * k; p.neck.y += 7 * Mathf.Sin(clock * 6.5f) * (1 - mine) * Ease(0.6f, 0.7f, c) * k; p.neck.x += Mathf.Lerp(4, -5, mine) * k; p.touching *= 1 - arms;
                    break;
                }
                case Revel.Wrestle: // hands locked on the table (Join), it goes a little one way and a little the other
                {
                    float w = Mathf.Sin(clock * 0.9f) * 0.6f + 0.4f * Mathf.Sin(clock * 2.3f), shiver = Mathf.Sin(clock * 31) * 0.5f;
                    p.left.To(Table(-1, 0.2f, 0.3f), arms);
                    p.spine.x += (15 + shiver) * k; p.spine.z += 6 * w * e * k; p.neck.x += (6 + shiver) * k; p.shrug += 0.02f * k; p.touching *= 1 - arms;
                    break;
                }
                case Revel.Paint: // short strokes, a step back with the head, the brush on the palette
                {
                    float c = Mathf.Repeat(t * 0.09f, 1), dab = Ease(0.7f, 0.76f, c) * (1 - Ease(0.84f, 0.9f, c)), a = clock * 2.6f;
                    p.left.To(new Arm(-0.2f, -0.12f, 0.27f, -1, -0.5f, -0.4f, 0.3f, 0.5f, 0.7f), arms);
                    var hand = new Arm(0.08f + 0.09f * Mathf.Sin(a) + 0.08f * Mathf.Sin(t * 0.5f), 0.17f + 0.05f * Mathf.Cos(a * 1.3f) + 0.08f * Mathf.Sin(t * 0.37f), 0.42f, 1, -0.6f, -0.1f, -0.15f, 0.25f, 0.95f);
                    hand.To(new Arm(-0.08f + 0.02f * Mathf.Sin(clock * 9), -0.03f, 0.31f, 1, -0.4f, 0, -0.5f, -0.5f, 0.5f), dab);
                    p.right.To(hand, arms);
                    p.neck.z += 9 * Mathf.Sin(t * 0.7f) * k; p.spine.x -= 2 * k; p.touching *= 1 - arms;
                    break;
                }
                case Revel.Juggle: // the balls are thrown by HouseLife with the same clock, e counts it
                {
                    float a = revelBeat * Mathf.PI * 2, r = Mathf.Sin(a), l = Mathf.Sin(a + Mathf.PI);
                    p.right.To(new Arm(0.16f + 0.05f * Mathf.Cos(a), -0.08f + 0.07f * r, 0.29f, 1, -0.6f, -0.4f, -0.1f, 0.5f, 0.8f), arms);
                    p.left.To(new Arm(-0.16f - 0.05f * Mathf.Cos(a + Mathf.PI), -0.08f + 0.07f * l, 0.29f, -1, -0.6f, -0.4f, 0.1f, 0.5f, 0.8f), arms);
                    p.look = Vector2.Lerp(p.look, new Vector2(0, -13), k); p.looking = Mathf.Max(p.looking, 0.9f * k); p.drop += 0.015f * Mathf.Abs(r) * k; p.touching *= 1 - arms;
                    break;
                }
                case Revel.Rock: // a hand on the cradle, back and forth
                {
                    float a = Mathf.Sin(clock * 1.7f);
                    p.right.To(new Arm(0.12f + 0.05f * a, -0.17f, 0.42f, 1, -0.4f, -0.2f, -0.2f, -0.1f, 0.9f), arms); p.left.To(new Arm(-0.1f, -0.25f, 0.26f, -1, -0.4f, -0.3f, 0.6f, 0.1f, 0.6f), arms);
                    p.spine.x += 8 * k; p.spine.z += 2 * a * k; p.neck.z += 7 * k; p.touching *= 1 - arms;
                    p.look = Vector2.Lerp(p.look, new Vector2(4, 24), k); p.looking = Mathf.Max(p.looking, 0.8f * k);
                    break;
                }
                case Revel.Shine: // rubs what lies in his lap or before him
                {
                    float a = clock * 6.2f, holds_ = Ease(0.8f, 0.85f, Mathf.Repeat(t * 0.13f, 1)) * (1 - Ease(0.95f, 1, Mathf.Repeat(t * 0.13f, 1)));
                    p.left.To(new Arm(-0.12f, -0.08f + 0.12f * holds_, 0.29f, -1, -0.5f, -0.3f, 0.6f, 0.2f + 0.5f * holds_, 0.6f), arms);
                    p.right.To(new Arm(0.05f + 0.1f * Mathf.Sin(a) * (1 - holds_), -0.05f, 0.33f + 0.03f * Mathf.Cos(a), 1, -0.4f, -0.2f, -0.6f, -0.3f, 0.7f), arms);
                    p.spine.x += (8 - 5 * holds_) * k; p.neck.x += 5 * (1 - holds_) * k; p.touching *= 1 - arms;
                    p.look = Vector2.Lerp(p.look, new Vector2(-6, 22 - 14 * holds_), k); p.looking = Mathf.Max(p.looking, 0.8f * k);
                    break;
                }
                case Revel.Grumble: // chin in the hand
                {
                    p.right.To(new Arm(0.06f, 0.255f, 0.17f, 0.7f, -1, 0.5f, -0.3f, 0.9f, 0.1f), arms); p.left.To(Table(-1, 0.1f, 0.3f), arms);
                    p.spine.x += (15 + Mathf.Sin(t * 0.7f)) * k; p.neck.z += 8 * k; p.neck.x -= 5 * k; p.touching *= 1 - arms;
                    break;
                }
            }
        }
    }
}
