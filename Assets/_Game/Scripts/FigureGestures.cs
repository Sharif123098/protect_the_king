using UnityEngine;

namespace ProtectTheKing
{
    /// The gestures of the people in castle and village, how they carry themselves and what they hold. King and queen use the same ones.
    sealed partial class FigureMotion
    {
        bool folk, woman, child, queen, old;
        float shoulder = Bone.ShoulderX;
        int loop = None, idle, stroke, holding;
        float idleAt, idleK, both, tip;
        Transform held;

        public int Strokes { get; private set; }

        /// How each kind of person walks and stands.
        void Folk(Role role, int man)
        {
            folk = role >= Role.Queen;
            if (!folk) return;
            queen = role == Role.Queen; child = role == Role.Child; old = role == Role.Elder;
            woman = FigureBody.Woman(role, man) && !child;
            shoulder = woman ? 0.17f : child ? 0.172f : Bone.ShoulderX;
            idleAt = clock + Next(4, 16);
            idle = queen || role == Role.Lady || role == Role.Healer ? 1 : Pick();
            if (queen) { longer = 0.86f; rolling = 0.75f; armful = 0.55f; bounce = 0.6f; stoop = -3; toesOut = 4; return; }
            if (woman) { longer *= 0.9f; rolling *= 1.15f; armful *= 0.8f; stoop -= 1; toesOut *= 0.6f; }
            if (child) { bounce *= 1.35f; armful *= 1.3f; stoop = Next(-3, 1); }
            if (old) { longer *= 0.76f; armful *= 0.6f; stoop += 9; bounce *= 0.7f; }
        }

        /// What the hands do while nothing is asked of them: 0 they hang, 1 folded before the belt, 2 a thumb in the belt, 3 behind the back, 4 a fist on the hip.
        int Pick()
        {
            float r = Next();
            if (child) return r < 0.75f ? 0 : r < 0.9f ? 3 : 4;
            return woman ? r < 0.5f ? 1 : r < 0.75f ? 0 : 4 : r < 0.35f ? 0 : r < 0.65f ? 2 : r < 0.85f ? 3 : 4;
        }

        public void Loop(int what)
        {
            if (loop == what) return;
            if (loop != None && act == loop) actLength = Mathf.Min(actLength, actTime + 0.45f);
            loop = what;
            stroke = -1;
        }

        public void Hold(Transform thing, Held what) { held = thing; holding = (int)what; }

        /// Work begins anew after everything that came between, and has no end of its own.
        void Again()
        {
            both = 0;
            if (loop != None && act == None && fallen <= 0) Begin(loop, 5);
            if (loop != None && act == loop) actLength = actTime + 5;
        }

        /// Small habits of townspeople.
        void Pastime()
        {
            habitAt = clock + Next(4, 13);
            bool free = holding == 0;
            float r = Next();
            if (walking) { if (r < 0.35f) Begin(OverShoulder, 1.7f); else if (r < 0.5f && free && !queen) Begin(Headgear, 1.5f); return; }
            if (queen) { if (r < 0.4f) Begin(OverShoulder, 2.6f); else if (r < 0.7f) Begin(Listen, 2.6f); return; }
            if (r < 0.18f) Begin(OverShoulder, Next(2, 3));
            else if (r < 0.34f) Begin(Shoulders, 1.9f);
            else if (r < 0.48f) Begin(NeckRoll, 2.4f);
            else if (r < 0.6f) Begin(Listen, 2.6f);
            else if (!free) Begin(OverShoulder, 2);
            else if (r < 0.74f) Begin(Headgear, 1.8f);
            else if (r < 0.88f) Begin(Warm, 3);
            else if (child || !woman) Begin(Stamp, 1.6f);
            else Begin(Peer, 3);
        }

        /// Hands and back of townspeople: at rest, while walking, and with something in the right hand.
        void Manner(ref Pose p)
        {
            float still = 1 - moving, breath = Mathf.Sin(clock * 1.55f), wave = Mathf.Cos(phase * Mathf.PI * 2 - 0.38f) * moving;
            if (clock > idleAt) { idleAt = clock + Next(7, 26); idle = queen ? Next() < 0.75f ? 1 : 0 : Pick(); idleK = 0; }
            idleK = Mathf.Min(1, idleK + 0.025f);
            if (child) { p.spine.z += 2.5f * Mathf.Sin(clock * 1.9f) * still; p.drop += 0.012f * (1 + Mathf.Sin(clock * 3.1f)) * still; }
            if (old) { p.neck.x -= 5; p.drop += 0.045f; }

            // A woman's arms hang closer, and go wide around her skirt.
            if (woman) { p.right.hand.x -= 0.012f; p.left.hand.x += 0.012f; }
            float k = still * Ease(0, 1, idleK) * (run > 0 ? 0 : 1);
            bool rightFree = holding == 0;
            switch (idle)
            {
                case 1:
                    if (rightFree) p.right.To(new Arm(0.045f, -0.2f + breath * 0.004f, 0.215f, 0.9f, -0.5f, -0.7f, -0.35f, 0.75f, 0.4f), k);
                    p.left.To(new Arm(-0.045f, -0.215f + breath * 0.004f, 0.23f, -0.9f, -0.5f, -0.7f, 0.35f, 0.75f, 0.4f), k);
                    break;
                case 2: p.left.To(new Arm(-0.185f, -0.16f, 0.13f, -1, 0, -0.7f, 0.5f, 0.4f, 0.7f), k); break;
                case 3:
                    if (rightFree) p.right.To(new Arm(0.05f, -0.24f, -0.19f, 0.9f, -0.1f, -0.8f, 0, 0.5f, -0.6f), k);
                    p.left.To(new Arm(-0.05f, -0.22f, -0.2f, -0.9f, -0.1f, -0.8f, 0, 0.5f, -0.6f), k);
                    break;
                case 4: p.left.To(new Arm(-0.22f, -0.17f, 0.05f, -1, 0.2f, -0.5f, 0.2f, -0.2f, 0.9f), k); break;
            }
            if (queen) // even while walking one hand lies before her, the other keeps the cloak
            {
                p.right.To(new Arm(0.05f, -0.2f + 0.008f * wave, 0.22f, 0.9f, -0.5f, -0.7f, -0.35f, 0.75f, 0.4f), moving * 0.9f * (rightFree ? 1 : 0));
                p.left.To(new Arm(-0.24f, -0.33f, 0.08f - 0.05f * wave, -0.7f, 0, -0.8f, 0, 0.1f, 1), moving * 0.7f);
            }

            switch ((Held)holding)
            {
                case Held.Bucket:
                    p.right.To(new Arm(0.25f, -0.405f, 0.03f + wave * 0.05f, 0.4f, -0.1f, -1, 0, 0, 1), 1);
                    p.left.hand.x -= 0.09f; p.left.hand.y += 0.05f;
                    p.spine.z += 6 + 1.5f * wave; p.spine.x += 2;
                    break;
                case Held.Basket: p.right.To(new Arm(0.2f, -0.15f + breath * 0.004f, 0.2f + wave * 0.03f, 0.8f, -0.4f, -0.9f, -0.2f, 0, 1), 1); p.spine.z += 2; break;
                case Held.Sack:
                    p.right.To(new Arm(0.15f, 0.13f + 0.008f * wave, 0.17f, 0.9f, -1, 0.2f, -0.2f, 0.6f, 0.4f), 1);
                    p.spine += new Vector3(11, 0, 4 + 1.5f * wave); p.neck.x -= 6;
                    break;
                case Held.Bread: p.right.To(new Arm(0.16f, -0.13f, 0.2f, 0.8f, -0.6f, -0.8f, -0.3f, 0.2f, 1), 1); break;
                case Held.Lantern: p.right.To(new Arm(0.25f, -0.06f + breath * 0.008f, 0.28f + wave * 0.03f, 0.8f, -1, -0.3f, 0, 0.1f, 1), 1); break;
                case Held.Staff: p.right.To(new Arm(0.27f, -0.14f + 0.015f * wave, 0.24f + wave * 0.1f, 0.7f, -0.6f, -0.7f, 0.02f, 1, 0.05f + 0.13f * wave), 1); break;
                case Held.Rod: p.right.To(new Arm(0.2f, -0.12f + breath * 0.004f, 0.27f, 0.8f, -0.7f, -0.4f, -0.05f, 0.42f, 0.9f), 1); p.left.To(new Arm(-0.02f, -0.2f, 0.2f, -0.9f, -0.7f, -0.3f, 0, 0.3f, 1), 1); break;
                case Held.Broom: case Held.Pitchfork: case Held.Axe:
                    p.right.To(holding == (int)Held.Broom ? new Arm(0.25f, 0, 0.24f, 0.9f, -0.7f, -0.3f, 0.3f, -1, 0.66f) : new Arm(0.29f, -0.2f, 0.2f, 0.8f, -0.4f, -0.6f, 0.04f, holding == (int)Held.Pitchfork ? 1 : -1, 0.04f), still);
                    p.right.To(new Arm(0.16f, -0.02f + 0.01f * wave, 0.25f, 0.9f, -0.9f, -0.1f, 0.12f, 0.75f, -0.7f), moving);
                    break;
                case Held.Crate:
                    p.right.To(new Arm(0.2f, -0.16f, 0.32f, 0.9f, -0.7f, -0.6f, 0, 0.3f, 1), 1);
                    p.left.To(new Arm(-0.2f, -0.16f, 0.32f, -0.9f, -0.7f, -0.6f, 0, 0.3f, 1), 1);
                    p.spine.x -= 5;
                    break;
                case Held.Bottle: // carried like something that may not be spilled
                    p.right.To(new Arm(0.05f, -0.02f + breath * 0.005f, 0.27f, 0.9f, -0.8f, -0.3f, -0.4f, 0.3f, 0.8f), 1);
                    p.left.To(new Arm(-0.05f, -0.07f + breath * 0.005f, 0.27f, -0.9f, -0.8f, -0.3f, 0.4f, 0.3f, 0.8f), 0.9f);
                    break;
            }
        }

        /// One blow after another: gives how far through the present one he is, and counts it when it lands. Now and then he lets one out.
        float Round(float pace, float lands, float t, out float strong)
        {
            float at = t * pace * (0.94f + 0.12f * Mathf.PerlinNoise(t * 0.13f, seed)), part = at - Mathf.Floor(at);
            int which = (int)at;
            strong = Mathf.PerlinNoise(which * 0.37f + seed, 3.7f) < 0.3f ? 0 : 0.8f + 0.35f * Mathf.PerlinNoise(which * 0.71f, seed);
            if (part >= lands && stroke != which) { stroke = which; if (strong > 0) Strokes++; }
            return part;
        }

        /// All gestures of FigureGestures.
        void Trade(ref Pose p, float t, float l)
        {
            float k = Ease(0, 0.4f, t) * (1 - Ease(l - 0.45f, l, t)), s, c, q, still = 1 - moving;
            if (act != (int)Gesture.Feed && act != (int)Gesture.Eat) tip = 0;
            switch (act)
            {
                case (int)Gesture.Bow:
                    k = Ease(0, 0.7f, t) * (1 - Ease(l - 0.85f, l - 0.05f, t));
                    if (woman || child && idle != 0) // a curtsy, holding the skirt
                    {
                        p.drop += 0.14f * k * still; p.split += 0.2f * k * still; p.heel = 0.6f * k * still;
                        p.spine.x += 9 * k; p.neck.x += 15 * k;
                        if (holding == 0) p.right.To(new Arm(0.33f, -0.33f, 0.1f, 0.9f, 0.1f, -0.5f, 0.3f, -0.5f, 0.8f), k);
                        p.left.To(new Arm(-0.33f, -0.33f, 0.1f, -0.9f, 0.1f, -0.5f, -0.3f, -0.5f, 0.8f), k);
                        break;
                    }
                    p.spine.x += (king ? 24 : 36) * k; p.neck.x += 13 * k; p.split += 0.1f * k * still; p.shift.z -= 0.05f * k;
                    if (holding == 0) p.right.To(new Arm(-0.02f, 0.05f, 0.22f, 1, -0.5f, 0.1f, -0.2f, 0.9f, 0.2f), k);
                    p.left.To(new Arm(-0.24f, -0.36f, -0.1f, -0.6f, 0, -1), k * 0.8f);
                    break;

                case (int)Gesture.Give: // holds it out with both hands and waits until it is taken
                    s = Ease(0.35f, 1, t) * (1 - Ease(l - 0.8f, l - 0.2f, t));
                    p.right.To(new Arm(0.07f, Mathf.Lerp(-0.06f, 0.02f, s), Mathf.Lerp(0.24f, 0.5f, s), 0.9f, -1, -0.2f, 0.9f, 0.3f, 0.3f), k);
                    p.left.To(new Arm(-0.09f, Mathf.Lerp(-0.08f, -0.01f, s), Mathf.Lerp(0.24f, 0.49f, s), -0.9f, -1, -0.2f, -0.9f, 0.3f, 0.3f), k);
                    p.spine.x += 10 * s; p.neck.x += 7 * s; p.split += 0.06f * k * still;
                    break;

                case (int)Gesture.Take: // lifts the lid, reaches in, brings it out and looks at it
                    q = Ease(0.95f, 1.7f, t) * (1 - Ease(2, 2.65f, t));
                    c = Ease(0.45f, 0.95f, t) * (1 - Ease(3, 3.4f, t));
                    var reach = new Arm(0.15f, Mathf.Lerp(-0.22f, -0.06f, c), 0.42f, 0.9f, -0.6f, -0.4f, -0.4f, 0.3f, 0.9f);
                    reach.To(new Arm(0.07f, -0.4f, 0.4f, 0.9f, -0.2f, -0.6f, -0.3f, 0, 1), q);
                    reach.To(new Arm(0.05f, 0.03f, 0.3f, 0.9f, -0.9f, -0.2f, -0.4f, 0.3f, 0.8f), Ease(2, 2.7f, t));
                    p.right.To(reach, k);
                    p.left.To(new Arm(-0.18f, Mathf.Lerp(-0.22f, 0, c), 0.44f, -0.9f, -0.6f, -0.3f, 0.3f, 0.6f, 0.7f), k * (1 - Ease(l - 0.9f, l - 0.3f, t)));
                    p.spine.x += (14 + 20 * q) * k; p.drop += 0.06f * q; p.neck.x += 6 * k;
                    p.look = new Vector2(4, 30 - 8 * Ease(2.1f, 2.7f, t)); p.looking = k; p.split += 0.08f * k * still;
                    break;

                case (int)Gesture.Feed: // on his knee: lifts the head with one hand, holds the bottle to the lips with the other
                    k = Ease(0, 0.85f, t) * (1 - Ease(l - 0.85f, l, t));
                    Knee(ref p, k * still, t, l);
                    p.spine.x = Mathf.Lerp(p.spine.x, 22, k);
                    s = Ease(1, 2, t) * (1 - Ease(l - 1.35f, l - 0.75f, t));
                    p.left.To(new Arm(-0.13f, 0.02f + 0.05f * s, 0.41f, -0.9f, -0.9f, -0.2f, -0.6f, 0.4f, 0.7f), k);
                    p.right.To(new Arm(0.12f - 0.05f * s, 0.1f + 0.11f * s, 0.32f + 0.09f * s, 1, -0.6f, 0, -0.5f, 0.5f - 0.4f * s, 0.7f), k);
                    tip = 78 * s + 5 * Mathf.Sin(t * 5) * s;
                    p.look = new Vector2(0, 34); p.looking = k;
                    break;

                case (int)Gesture.Eat: // to the mouth, a bite with a small pull of the head, and down again while he chews
                {
                    s = Ease(0.1f, 0.72f, t) * (1 - Ease(1.05f, 1.55f, t));
                    c = Ease(0.8f, 0.92f, t) * (1 - Ease(0.95f, 1.12f, t)); // tears it off
                    q = Ease(1.1f, 1.3f, t) * (1 - Ease(l - 0.35f, l, t)) * Mathf.Sin(t * 11.5f); // chews
                    bool other = holding != 0 && holding != (int)Held.Bread; // that hand is busy
                    var food = new Arm(Mathf.Lerp(0.13f, 0.12f, s) + 0.02f * c, Mathf.Lerp(-0.02f, 0.27f, s) - 0.012f * c, Mathf.Lerp(0.27f, 0.28f, s) + 0.02f * c, 0.9f, -0.95f, -0.1f, -0.5f, 0.6f, 0.2f);
                    if (other) { food.hand.x = -food.hand.x; food.elbow.x = -food.elbow.x; food.aim.x = -food.aim.x; p.left.To(food, k); } else p.right.To(food, k);
                    p.neck += new Vector3(9 * s - 6 * c + 1.6f * q, (other ? -5 : 5) * s, 1.2f * q) * k;
                    p.spine.x += 4 * s * k;
                    p.look = new Vector2(0, 16 * s); p.looking = 0.6f * s * k;
                    tip = s * k;
                    break;
                }

                case (int)Gesture.Clap:
                    s = Mathf.Abs(Mathf.Sin(t * (9.2f + own)));
                    c = 0.1f * Mathf.PerlinNoise(t * 0.7f, seed);
                    p.right.To(new Arm(0.028f + 0.13f * s, 0.02f + c, 0.31f, 1, -0.9f, 0, 0, 0.9f, 0.4f), k);
                    p.left.To(new Arm(-0.028f - 0.13f * s, 0.01f + c, 0.31f, -1, -0.9f, 0, 0, 0.9f, 0.4f), k);
                    p.spine.x -= 3 * k; p.drop += 0.012f * (1 - s) * k; p.neck.x -= 5 * k;
                    if (stroke != (int)(t * 2.9f)) { stroke = (int)(t * 2.9f); Strokes++; }
                    break;

                case (int)Gesture.Talk when tone != Tone.Plain: Speaking(ref p, t, l, k, still); break;

                case (int)Gesture.Talk:
                {
                    // Speaks with the hands, sometimes with one, sometimes with both, and rests in between.
                    float a = Mathf.Clamp01(Mathf.PerlinNoise(t * 0.45f, seed) * 2.6f - 0.75f), b = Mathf.Clamp01(Mathf.PerlinNoise(seed, t * 0.4f) * 2.6f - 1);
                    float x = Mathf.PerlinNoise(t * 1.7f, seed + 5) - 0.5f, y = Mathf.PerlinNoise(seed + 9, t * 1.9f) - 0.5f;
                    if (holding == 0) p.right.To(new Arm(0.19f + 0.16f * x, -0.1f + 0.18f * y, 0.3f + 0.1f * x, 0.9f, -0.9f, -0.4f, 0.5f + x, 0.6f, 0.5f), k * a * still);
                    p.left.To(new Arm(-0.19f + 0.16f * y, -0.12f + 0.18f * x, 0.29f, -0.9f, -0.9f, -0.4f, -0.5f + y, 0.6f, 0.5f), k * b * still);
                    p.neck += new Vector3(5 * Mathf.Max(0, Mathf.Sin(t * 3.3f + 2 * x)), 8 * x, 9 * y) * k;
                    p.spine += new Vector3(3 * a, 7 * x, 3 * y) * k;
                    break;
                }

                case (int)Gesture.Hammer:
                    c = Round(0.92f * tempo, 0.8f, t, out q);
                    s = Ease(0.05f, 0.58f, c) * (1 - Ease(0.68f, 0.8f, c)) * q;
                    var blow = new Arm(0.09f, -0.2f, 0.44f, 0.9f, -0.6f, -0.4f, -0.1f, -0.12f, 1);
                    blow.To(new Arm(0.25f, 0.36f, 0.1f, 1, -0.2f, 0.1f, 0.05f, 0.9f, -0.35f), s);
                    p.right.To(blow, k);
                    p.left.To(new Arm(-0.1f, -0.25f, 0.4f, -0.9f, -0.5f, -0.5f, 0.35f, -0.05f, 1), k);
                    p.spine += new Vector3(19 - 13 * s, 12 - 26 * s, 0) * k;
                    p.drop += (0.06f - 0.03f * s) * k; p.split += 0.12f * k * still;
                    p.look = new Vector2(-4, 34); p.looking = 0.95f * k;
                    break;

                case (int)Gesture.Chop:
                    c = Round(0.46f * tempo, 0.74f, t, out q);
                    s = Ease(0.12f, 0.55f, c) * (1 - Ease(0.63f, 0.74f, c)) * Mathf.Min(1, q);
                    var axe = new Arm(0.06f, -0.3f, 0.46f, 0.9f, -0.5f, -0.4f, 0, -0.35f, 1);
                    axe.To(new Arm(0.1f, 0.5f, 0.02f, 1, 0, 0.3f, 0, 0.75f, -0.75f), s);
                    p.right.To(axe, k);
                    both = 0.24f * k;
                    p.spine += new Vector3(27 - 36 * s, 0, 0) * k;
                    p.drop += (0.13f - 0.1f * s) * k; p.split += 0.07f * k * still; p.shift.z -= 0.04f * (1 - s) * k;
                    p.look = new Vector2(0, 36); p.looking = 0.9f * k;
                    break;

                case (int)Gesture.Fork: // pushes the fork in, lifts and throws
                    c = Round(0.36f * tempo, 0.3f, t, out q);
                    s = Ease(0.35f, 0.65f, c) * (1 - Ease(0.75f, 1, c));
                    var fork = new Arm(0.2f, -0.12f, 0.12f + 0.12f * Ease(0.1f, 0.3f, c) * (1 - Ease(0.32f, 0.5f, c)), 0.9f, -0.2f, -0.9f, -0.12f, -0.62f, 1);
                    fork.To(new Arm(0.22f, 0.0f, 0.12f, 0.9f, -0.2f, -0.9f, -0.5f, 0.35f, 1), s);
                    p.right.To(fork, k);
                    both = 0.42f * k;
                    p.spine += new Vector3(20 - 17 * s, 22 * s, 0) * k; p.drop += (0.09f - 0.07f * s) * k; p.split += 0.1f * k * still;
                    p.look = new Vector2(-12 * s, 30 - 18 * s); p.looking = 0.8f * k;
                    break;

                case (int)Gesture.Sweep:
                    c = Round(0.62f * tempo, 0.45f, t, out q);
                    s = Mathf.Cos(c * Mathf.PI * 2) * Mathf.Max(0.35f, q);
                    p.right.To(new Arm(0.17f - 0.05f * s, 0.05f, 0.2f, 1, -0.5f, -0.2f, -0.18f + 0.42f * s, -1, 0.52f), k);
                    both = 0.4f * k;
                    p.spine += new Vector3(14, 15 * s, 0) * k; p.drop += 0.03f * k;
                    p.look = new Vector2(12 * s, 34); p.looking = 0.75f * k;
                    break;

                case (int)Gesture.Stir:
                    c = Round(0.42f * tempo, 0.5f, t, out _) * Mathf.PI * 2;
                    p.right.To(new Arm(0.1f + 0.08f * Mathf.Cos(c), -0.03f + 0.015f * Mathf.Sin(c), 0.38f + 0.07f * Mathf.Sin(c), 0.9f, -0.5f, -0.3f, -0.12f * Mathf.Cos(c), -1, 0.18f - 0.12f * Mathf.Sin(c)), k);
                    if (idle != 1) p.left.To(new Arm(-0.2f, -0.2f, 0.12f, -1, 0, -0.6f, 0.3f, 0, 0.8f), k * 0.8f);
                    p.spine += new Vector3(13, 4 * Mathf.Cos(c), 0) * k;
                    p.look = new Vector2(5 * Mathf.Cos(c), 32); p.looking = 0.8f * k;
                    break;

                case (int)Gesture.Carry: // both arms around a load before the belly
                    s = Mathf.Sin(phase * Mathf.PI * 4) * moving;
                    p.right.To(new Arm(0.19f, -0.15f + 0.008f * s, 0.32f, 0.9f, -0.7f, -0.6f, 0, 0.3f, 1), k);
                    p.left.To(new Arm(-0.19f, -0.15f + 0.008f * s, 0.32f, -0.9f, -0.7f, -0.6f, 0, 0.3f, 1), k);
                    p.spine.x -= 6 * k; p.drop += 0.02f * k;
                    break;

                case (int)Gesture.Weep: // hides the face; the sobs come in fits
                    s = Mathf.Clamp01(Mathf.PerlinNoise(t * 0.5f, seed) * 2.4f - 0.5f);
                    c = Mathf.Abs(Mathf.Sin(t * 7.3f)) * s;
                    p.right.To(new Arm(0.055f, 0.27f + 0.01f * c, 0.2f, 1, -1, 0.2f, -0.1f, 1, -0.3f), k * (holding == 0 ? 1 : 0));
                    p.left.To(new Arm(-0.05f, 0.26f + 0.01f * c, 0.2f, -1, -1, 0.2f, 0.1f, 1, -0.3f), k);
                    p.spine.x += (14 + 4 * c) * k; p.shrug += (0.012f + 0.016f * c) * k;
                    p.neck += new Vector3(3 * c, 0, 6 * flip * s) * k; p.look = new Vector2(0, 30); p.looking = k;
                    break;

                case (int)Gesture.Pray:
                    p.right.To(new Arm(0.022f, 0.0f, 0.25f, 0.9f, -0.9f, -0.2f, 0, 1, 0.3f), k);
                    p.left.To(new Arm(-0.022f, 0.0f, 0.25f, -0.9f, -0.9f, -0.2f, 0, 1, 0.3f), k);
                    p.spine.x += (6 + 1.5f * Mathf.Sin(t * 0.9f)) * k; p.look = new Vector2(0, 27); p.looking = k;
                    break;

                case (int)Gesture.Homage: // on one knee before the king, the head bowed
                    k = Ease(0, 0.75f, t) * (1 - Ease(l - 0.9f, l, t));
                    Knee(ref p, k * still, t, l);
                    p.spine.x = Mathf.Lerp(p.spine.x, 15, k);
                    if (holding == 0) p.right.To(new Arm(-0.03f, 0.08f, 0.2f, 1, -0.5f, 0.1f, -0.2f, 0.9f, 0.2f), k);
                    p.left.To(new Arm(-0.12f, -0.28f, 0.3f, -0.9f, -0.2f, -0.5f, 0.4f, 0.2f, 0.9f), k);
                    p.look = new Vector2(0, 38 - 26 * Ease(l - 1.5f, l - 0.9f, t)); p.looking = k;
                    break;

                case (int)Gesture.Tend: // kneels by a bed and strokes a hand or a brow
                    k = Ease(0, 0.85f, t) * (1 - Ease(l - 0.85f, l, t));
                    Knee(ref p, k * still, t, l);
                    p.spine.x = Mathf.Lerp(p.spine.x, 20 + 2 * Mathf.Sin(t * 0.8f), k);
                    s = Mathf.Sin(t * 1.15f) * Mathf.Clamp01(Mathf.PerlinNoise(t * 0.3f, seed) * 3 - 0.8f);
                    p.right.To(new Arm(0.08f + 0.05f * s, 0.1f + 0.02f * s, 0.4f, 1, -0.6f, 0, -0.5f, 0.1f, 0.9f), k);
                    p.left.To(new Arm(-0.12f, 0.02f, 0.38f, -0.9f, -0.7f, -0.2f, 0.6f, 0.1f, 0.8f), k);
                    p.look = new Vector2(4 * s, 30); p.looking = k; p.neck.z += 7 * flip * k;
                    break;

                case (int)Gesture.Cower:
                    s = Mathf.Sin(t * 23) * 0.004f + Mathf.Sin(t * 31) * 0.003f;
                    p.right.To(new Arm(0.095f + s, 0.5f, 0, 1, -0.1f, 0.5f, -0.6f, 0.7f, -0.6f), k);
                    p.left.To(new Arm(-0.095f + s, 0.47f, 0.04f, -1, -0.1f, 0.5f, 0.6f, 0.7f, -0.6f), k);
                    p.drop += (0.24f + 0.02f * Mathf.Sin(t * 1.3f)) * k * still; p.spine.x += 27 * k; p.spine.z += s * 200 * k; p.shrug += 0.03f * k;
                    p.look = new Vector2(25 * Mathf.Sin(t * 0.8f + flip), 42); p.looking = k; p.split += 0.08f * k * still;
                    break;

                case (int)Gesture.WarmHands:
                    s = Mathf.Clamp01(Mathf.PerlinNoise(t * 0.4f, seed) * 4 - 2); // now and then the hands are rubbed
                    c = Mathf.Sin(t * 8) * 0.03f * s;
                    q = 0.1f - 0.075f * s;
                    p.right.To(new Arm(q, -0.12f + 0.015f * Mathf.Sin(t * 0.9f), 0.4f - 0.08f * s + c, 0.9f, -0.8f, -0.4f, -0.9f, 0.5f, 0.2f), k * (holding == 0 ? 1 : 0));
                    p.left.To(new Arm(-q, -0.12f + 0.015f * Mathf.Sin(t * 1.1f), 0.4f - 0.08f * s - c, -0.9f, -0.8f, -0.4f, 0.9f, 0.5f, 0.2f), k);
                    p.spine.x += 8 * k; p.look = new Vector2(8 * Mathf.Sin(t * 0.5f), 16); p.looking = 0.5f * k; p.shrug += 0.012f * k;
                    break;

                case (int)Gesture.CrossArms:
                    p.right.To(new Arm(-0.1f, -0.035f, 0.2f, 0.9f, -0.7f, -0.1f, -0.3f, 0.8f, 0.3f), k * (holding == 0 ? 1 : 0));
                    p.left.To(new Arm(0.09f, -0.08f, 0.185f, -0.9f, -0.7f, -0.1f, 0.3f, 0.6f, 0.3f), k);
                    p.spine.x -= 3 * k; p.spine.z += 2.5f * weight * k * still;
                    break;

                case (int)Gesture.Sow: // throws grain from the left hand's basket
                    c = Round(0.75f, 0.5f, t, out _);
                    s = Ease(0.1f, 0.5f, c) * (1 - Ease(0.65f, 1, c));
                    var throws = new Arm(0.02f, -0.17f, 0.25f, 0.9f, -0.5f, -0.6f, -0.4f, 0.1f, 0.8f);
                    throws.To(new Arm(0.36f, -0.08f, 0.45f, 0.8f, -0.8f, -0.4f, 0.8f, -0.1f, 0.8f), s);
                    p.right.To(throws, k * (holding == 0 ? 1 : 0));
                    p.left.To(new Arm(-0.08f, -0.18f, 0.24f, -0.9f, -0.5f, -0.6f, 0.3f, 0, 1), k);
                    p.spine += new Vector3(9, 13 * s - 4, 0) * k; p.look = new Vector2(16 * s, 30); p.looking = 0.8f * k;
                    break;
            }
        }

        /// Down on the right knee.
        void Knee(ref Pose p, float k, float t, float l)
        {
            p.drop = Mathf.Lerp(p.drop, 0.43f, k);
            p.split = 0.34f * Mathf.Min(1, k * 4);
            p.heel = k;
        }

        /// The left hand on the shaft of what the right one holds.
        void Grasp(ref Vector3 handL, ref Vector3 aimL, ref Arm left, Vector3 handR, Vector3 aimR)
        {
            float k = Mathf.Clamp01(both * 5);
            handL = Vector3.Lerp(handL, handR + aimR.normalized * (act == (int)Gesture.Chop ? -0.24f : act == (int)Gesture.Fork ? 0.5f : 0.38f), k);
            aimL = Vector3.Lerp(aimL, aimR, k);
            left.elbow = Vector3.Lerp(left.elbow, new Vector3(-0.9f, -0.8f, -0.1f), k);
        }

        /// What hangs or must stay upright does not turn with the fist.
        void Dangle(Quaternion hand)
        {
            Quaternion want;
            switch ((Held)holding)
            {
                case Held.Bucket: case Held.Basket: case Held.Lantern: want = Quaternion.Euler(hangPitch.at * 0.7f, chestYaw, hangRoll.at * 0.7f); break;
                case Held.Bottle: want = Quaternion.Euler(tip, chestYaw, 0); break;
                case Held.Bread: want = act == (int)Gesture.Eat ? chestTurn * Quaternion.Slerp(Quaternion.identity, Quaternion.LookRotation(new Vector3(-0.14f, 0.09f, -0.1f)), tip) : chestTurn; break; // one end goes to the mouth
                case Held.Sack: case Held.Crate: want = chestTurn; break;
                case Held.Axe: held.localRotation = Quaternion.Euler(0, 0, 180); return; // the edge goes before
                default: held.localRotation = Quaternion.identity; return;
            }
            held.localRotation = Quaternion.Inverse(hand) * want;
        }
    }
}
