using UnityEngine;

namespace ProtectTheKing
{
    /// Tall and starved, in matted fur, with the skull of a stag for a head. Walks with long, wrong steps, freezes, and charges on all fours.
    sealed class StalkerRig : BeastRig
    {
        const int Tilt = 0, Listen = 1, Feel = 2, None = -1; // habits

        Spring tilt, sway, mane, maneSide, rag, click;
        float habitAt, habitTime, habitLength, four, crouch, coil, clickAt, tiltTo, clawing;
        int habit = None;
        bool charging;

        public StalkerRig() : base(new Measures
        {
            hips = 1.13f, low = 0.16f, high = 0.19f, upper = 0.4f, fore = 0.45f, palm = 0.1f, thigh = 0.41f, shin = 0.41f, sole = 0.25f,
            shoulder = new Vector3(0.18f, 0.16f, 0), leg = new Vector3(0.09f, -0.02f, 0),
            neck = new Vector3(0, 0.2f, 0.01f), nape = new Vector3(0, 0.09f, 0.03f), head = new Vector3(0, 0.08f, 0.04f), jaw = new Vector3(0, -0.012f, 0.03f),
            hair = new Vector3(0, 0.13f, -0.1f), hairOn = Chest
        }) { }

        public override Bounds Reach => new Bounds(new Vector3(0, 1.1f, 0.15f), new Vector3(3, 3, 3.6f));
        public override float Size(int variant) => variant % 3 == 1 ? 1.45f : variant % 3 == 2 ? 1.3f : 1.37f;
        public override void Eyes(int variant, out int bone, out Vector3[] places, out float size, out Color colour)
        {
            bone = Head;
            places = new[] { V(-0.056f, 0.045f, 0.086f), V(0.056f, 0.045f, 0.086f) };
            size = 0.0115f;
            colour = new Color(1, 0.13f, 0.04f);
        }

        // ---------------------------------------------------------------- Shape

        System.Random dice;
        float R(float from, float to) => from + (to - from) * (float)dice.NextDouble();

        public override void Draw(Shape s, int variant)
        {
            variant %= 3;
            dice = new System.Random(11 + variant);
            Ink fur = variant == 1 ? Ink.MattedFur : Ink.DarkHide, hide = variant == 1 ? Ink.DarkHide : Ink.MattedFur;
            Body(s, fur, hide, variant);
            for (int limb = 0; limb < 4; limb++) LimbShape(s, limb, fur, hide, variant);
            Skull(s, variant);
            Antlers(s, variant);
            Coat(s, fur, hide, variant);
        }

        void Body(Shape s, Ink fur, Ink hide, int variant)
        {
            s.Group = 1;
            s.Bones = Trunk;
            float belly = Place(Hips).y, ribs = Place(Chest).y - 0.08f, neck = Place(Neck).y;
            var rings = new Ring[20];
            int n = 0;
            rings[n++] = new Ring(belly - 0.1f, 0.03f, 0.04f, 0.04f, -0.01f, -0.2f);
            rings[n++] = new Ring(belly - 0.05f, 0.1f, 0.065f, 0.08f, 0, -0.1f);
            rings[n++] = new Ring(belly + 0.03f, 0.125f, 0.06f, 0.085f);
            rings[n++] = new Ring(belly + 0.09f, 0.095f, 0.036f, 0.07f, 0, -0.12f);
            rings[n++] = new Ring(belly + 0.17f, 0.07f, 0.028f, 0.062f, 0, -0.15f);
            rings[n++] = new Ring(belly + 0.23f, 0.08f, 0.045f, 0.068f, 0, -0.1f);
            for (int i = 0; i < 11; i++)
            {
                float t = i / 10f, wide = Mathf.Lerp(0.11f, 0.165f, Mathf.Sin(t * 2.1f)), rib = i % 2 == 1 ? 1.05f : 0.93f;
                rings[n++] = new Ring(Mathf.Lerp(ribs, neck - 0.045f, t), wide * rib, 0.135f * rib * (1 - 0.32f * t * t), 0.1f * rib, 0, i % 2 == 1 ? 0.1f : -0.32f);
            }
            rings[n++] = new Ring(neck - 0.01f, 0.12f, 0.08f, 0.09f, 0, -0.05f);
            rings[n++] = new Ring(neck + 0.025f, 0.06f, 0.06f, 0.07f, 0, -0.1f);
            rings[n++] = new Ring(neck + 0.035f, 0.01f, 0.01f, 0.01f, 0, -0.1f);
            s.Loft(14, hide, rings, false, 0, 2.2f, p =>
            {
                float k = Part(ribs - 0.03f, ribs + 0.03f, p.y) * Part(neck, neck - 0.06f, p.y);
                return new Vector4(0, -0.4f * p.z * k, 0, 0);
            });
            // A breastbone and bare ribs show through the hide in front.
            int bare = s.Fine ? 5 : 2;
            for (int side = -1; side <= 1; side += 2)
                for (int i = 0; i < bare; i++)
                {
                    float y = Mathf.Lerp(ribs + 0.03f, neck - 0.1f, i / (bare - 1f)), wide = Mathf.Lerp(0.1f, 0.145f, i / (bare - 1f));
                    Vector3 a = V(side * wide * 1.06f, y - 0.005f, 0.045f), b = V(side * wide * 0.72f, y - 0.035f, 0.108f), c = V(side * 0.012f, y - 0.035f, 0.128f - 0.004f * i);
                    Ink bone = variant == 2 || i % 2 == 0 ? Ink.OldBone : hide;
                    s.Rod(a, b, 0.007f, 0.012f, bone, 5, 0.05f);
                    s.Rod(b, c, 0.012f, 0.009f, bone, 5, 0.05f);
                }
            s.Rod(V(0, ribs, 0.128f), V(0, neck - 0.05f, 0.095f), 0.012f, 0.015f, Ink.OldBone, 5);
            if (variant == 2) s.Ball(V(0.03f, belly + 0.17f, 0.022f), V(0.045f, 0.075f, 0.028f), Ink.Gore, -90, 8, 5, -0.1f);
            // The spine, highest between the shoulders.
            int thorns = s.Fine ? 11 : 4;
            for (int i = 0; i < thorns; i++)
            {
                float t = i / (thorns - 1f), y = Mathf.Lerp(belly - 0.02f, neck + 0.05f, t);
                Spike(s, V(0, y, -0.055f - 0.03f * t), V(0, y - 0.012f, -0.115f - 0.07f * t * (0.8f + 0.3f * Mathf.Sin(i * 2.1f))), 0.022f, i % 3 == 0 ? Ink.OldBone : hide, 0.05f, 4);
            }
            s.Loft(9, fur, new[] { new Ring(neck - 0.03f, 0.085f, 0.07f, 0.085f, 0.005f, -0.1f), new Ring(neck + 0.05f, 0.058f, 0.05f, 0.065f, 0.018f, -0.15f), new Ring(neck + 0.11f, 0.05f, 0.045f, 0.06f, 0.045f, -0.15f), new Ring(neck + 0.17f, 0.05f, 0.04f, 0.06f, 0.075f, -0.1f), new Ring(neck + 0.2f, 0.03f, 0.03f, 0.04f, 0.09f, -0.1f) });
        }

        void LimbShape(Shape s, int limb, Ink fur, Ink hide, int variant)
        {
            bool arm = limb < 2;
            int first = First(limb), side = Side(limb);
            Vector3 top = Place(first);
            float t = top.y, j = Place(first + 1).y, w = Place(first + 2).y, k = Place(first + 3).y;
            s.Group = 2 + limb;
            s.At(V(top.x, 0, top.z));
            s.Bones = Along(limb);
            Ring O(float y, float r, float shade = 0, float front = 1, float back = 1) => new Ring(y, r, r * front, r * back, 0, shade);
            if (arm)
            {
                s.Loft(8, fur, Upward(O(t + 0.05f, 0.012f), O(t + 0.038f, 0.04f), O(t, 0.056f), O(t - 0.07f, 0.046f, -0.06f), O(t - 0.18f, 0.034f), O(j + 0.05f, 0.03f, -0.06f), O(j, 0.036f, 0.08f, 0.9f, 1.25f), O(j - 0.04f, 0.031f)));
                s.Loft(8, hide, Upward(O(j - 0.03f, 0.031f), O(j - 0.12f, 0.034f, 0.03f, 1.1f, 1), O(j - 0.27f, 0.024f, -0.08f), O(w + 0.04f, 0.021f), O(w - 0.01f, 0.022f, 0.05f)));
            }
            else
            {
                s.Loft(9, fur, Upward(O(t + 0.06f, 0.02f), O(t + 0.045f, 0.055f), O(t - 0.02f, 0.078f, 0, 1.1f, 1.15f), O(t - 0.12f, 0.066f, -0.05f, 1.15f, 1.1f), O(t - 0.27f, 0.044f), O(j + 0.05f, 0.037f, -0.06f), O(j, 0.042f, 0.08f, 1.25f, 0.9f), O(j - 0.05f, 0.036f)));
                s.Loft(8, hide, Upward(O(j - 0.04f, 0.036f), O(j - 0.11f, 0.038f, 0, 0.8f, 1.35f), O(j - 0.25f, 0.025f, -0.08f), O(w + 0.03f, 0.022f, 0, 1, 1.3f), O(w, 0.026f, 0.08f, 0.9f, 1.7f), O(w - 0.03f, 0.022f)));
                s.On(first + 2);
                s.Loft(7, hide, new[] { new Ring(k - 0.018f, 0.0005f, 0.0005f, 0.0005f), new Ring(k - 0.01f, 0.036f, 0.022f, 0.02f), new Ring(k + 0.03f, 0.031f, 0.024f, 0.02f), new Ring(k + 0.12f, 0.02f, 0.02f, 0.02f, 0, -0.08f), new Ring(w - 0.01f, 0.022f, 0.021f, 0.026f) });
            }
            Claws(s, w, k, first, side, arm, hide);
            // Fur hangs from the back of the upper parts.
            s.Bones = Along(limb);
            int locks = s.Fine ? 18 : 3;
            for (int i = 0; i < locks; i++)
            {
                float u = i / (locks - 1f), a = i * 2.4f + R(-0.3f, 0.3f), y = Mathf.Lerp(t + 0.01f, arm ? j - 0.2f : j - 0.02f, u), r = arm ? Mathf.Lerp(0.052f, 0.025f, u) : Mathf.Lerp(0.078f, 0.036f, u);
                Vector3 way = V(Mathf.Sin(a), 0, Mathf.Cos(a)), root = V(0, y, 0) + way * (r * 0.85f);
                Spike(s, root, root + way * R(0.012f, 0.035f) + V(0, -R(0.07f, 0.14f), 0), s.Fine ? 0.018f : 0.03f, i % 3 == 0 ? hide : fur, R(-0.12f, 0.08f));
            }
            s.AtFeet();
        }

        /// Hands like rakes; feet like the talons of a bird.
        static void Claws(Shape s, float wrist, float knuckles, int first, int side, bool arm, Ink hide)
        {
            if (arm)
            {
                s.On(first + 2);
                s.Loft(7, hide, new[] { new Ring(knuckles - 0.016f, 0.0005f, 0.0005f, 0.0005f), new Ring(knuckles - 0.008f, 0.036f, 0.013f, 0.013f), new Ring(knuckles + 0.01f, 0.043f, 0.019f, 0.016f, 0, 0.06f), new Ring(knuckles + 0.055f, 0.032f, 0.019f, 0.017f), new Ring(wrist + 0.01f, 0.022f, 0.021f, 0.021f) }, false, 0, 2.6f);
            }
            s.On(first + 3);
            int fingers = arm ? 4 : 3;
            for (int i = 0; i < fingers; i++)
            {
                float u = i / (fingers - 1f) * 2 - 1, spread = u * (arm ? 0.3f : 0.5f), longer = (arm ? 1.12f : 0.66f) * (1 - 0.12f * u * u);
                Vector3 way = V(Mathf.Sin(spread), -Mathf.Cos(spread), 0), root = V(u * 0.034f, knuckles, 0);
                Vector3 knee = root + way * (0.07f * longer) + V(0, 0, 0.024f), tip = root + way * (0.125f * longer) + V(0, 0, 0.01f), point = tip + way * (0.105f * longer) + V(0, 0, -0.034f);
                s.Rod(root, knee, 0.0125f, 0.011f, hide, 5, 0.03f);
                s.Rod(knee, tip, 0.011f, 0.009f, hide, 5, -0.03f);
                if (s.Fine) { Vector3 bent = Vector3.Lerp(tip, point, 0.5f) + V(0, 0, 0.012f); s.Rod(tip - way * 0.008f, bent, 0.0105f, 0.0075f, Ink.Claw, 4, 0.12f); Spike(s, bent, point, 0.0075f, Ink.Claw, 0.2f, 4); }
                else Spike(s, tip, point, 0.012f, Ink.Claw, 0.1f, 4);
            }
            // The thumb, or the toe behind.
            Vector3 from = arm ? V(-side * 0.032f, knuckles + 0.05f, 0) : V(0, knuckles + 0.01f, -0.012f), to = from + (arm ? V(-side * 0.045f, -0.045f, 0.008f) : V(0, 0.035f, -0.05f)), end = to + (arm ? V(-side * 0.008f, -0.085f, -0.028f) : V(0, 0.01f, -0.055f));
            if (arm) s.On(first + 2);
            s.Rod(from, to, 0.012f, 0.01f, hide, 4);
            Spike(s, to, end, 0.01f, Ink.Claw, 0.12f, 4);
        }

        /// The skull of a stag that has the teeth of something else.
        void Skull(Shape s, int variant)
        {
            Vector3 at = Place(Head);
            s.Group = 8;
            s.On(Head);
            // Along z; the front of an outline is its underside.
            s.At(at + V(0, 0.032f, 0), Quaternion.Euler(90, 0, 0));
            s.Loft(12, Ink.OldBone, new[] { new Ring(-0.052f, 0.012f, 0.012f, 0.012f, 0, -0.2f), new Ring(-0.044f, 0.042f, 0.03f, 0.035f, 0, -0.12f), new Ring(-0.01f, 0.06f, 0.04f, 0.054f), new Ring(0.035f, 0.063f, 0.036f, 0.056f, 0, 0.06f), new Ring(0.07f, 0.07f, 0.034f, 0.046f, 0, 0.05f), new Ring(0.105f, 0.054f, 0.034f, 0.034f, 0, -0.05f),
                new Ring(0.15f, 0.039f, 0.032f, 0.026f), new Ring(0.2f, 0.032f, 0.03f, 0.021f, 0, 0.04f), new Ring(0.25f, 0.031f, 0.026f, 0.014f, 0, 0.02f), new Ring(0.285f, 0.026f, 0.02f, 0.006f), new Ring(0.3f, 0.0005f, 0.0005f, 0.0005f, 0.006f, -0.1f) }, false, 0, 2.4f);
            s.At(at);
            for (int side = -1; side <= 1; side += 2)
            {
                // Deep eye holes under a ridge, an arch of bone below them.
                s.Ball(V(side * 0.053f, 0.044f, 0.07f), V(0.02f, 0.021f, 0.024f), Ink.Maw, -90, 8, 5, -0.4f, Quaternion.Euler(0, side * 25, 0));
                s.Rod(V(side * 0.044f, 0.072f, 0.1f), V(side * 0.075f, 0.064f, 0.045f), 0.008f, 0.01f, Ink.OldBone, 5, 0.12f);
                s.Rod(V(side * 0.06f, 0.012f, 0.1f), V(side * 0.066f, 0.02f, 0.005f), 0.009f, 0.007f, Ink.OldBone, 5, 0.04f);
                s.Ball(V(side * 0.012f, 0.044f, 0.258f), V(0.009f, 0.007f, 0.03f), Ink.Maw, -90, 6, 4, -0.4f, Quaternion.Euler(8, 0, 0)); // nose
                // Ears, or what is left of them.
                if (variant != side) Shred(s, V(side * 0.05f, 0.06f, -0.03f), V(side * 0.052f, 0.035f, -0.035f), V(side * 0.17f, 0.045f, -0.075f), Ink.MattedFur, -0.05f, V(0, 0.3f, 1));
                for (int i = 0; i < (s.Fine ? 9 : 4); i++)
                {
                    float u = i / (s.Fine ? 8f : 3f), z = Mathf.Lerp(0.08f, 0.285f, u), x = Mathf.Lerp(0.04f, 0.018f, u), longer = i == (s.Fine ? 7 : 3) ? 0.052f : 0.018f + 0.012f * Mathf.Abs(Mathf.Sin(i * 4.1f));
                    Spike(s, V(side * x, 0.008f, z), V(side * (x + 0.004f), 0.006f - longer, z + 0.004f), s.Fine ? 0.0075f : 0.011f, Ink.OldBone, 0.18f);
                }
            }
            s.Ball(V(0, 0.004f, 0.13f), V(0.03f, 0.008f, 0.12f), Ink.Maw, -90, 8, 4, -0.4f);
            // Rotten hide still sticks to the back of the skull.
            s.Ball(V(0, 0.034f, -0.022f), V(0.062f, 0.056f, 0.046f), Ink.DarkHide, -90, 9, 5, -0.05f, Quaternion.Euler(20, 0, 0));

            s.On(Jaw);
            s.At(Place(Jaw), Quaternion.Euler(90, 0, 0));
            s.Loft(8, Ink.OldBone, new[] { new Ring(-0.02f, 0.012f, 0.012f, 0.012f, -0.006f, -0.1f), new Ring(0, 0.05f, 0.026f, 0.014f), new Ring(0.06f, 0.044f, 0.024f, 0.004f, 0, -0.05f), new Ring(0.13f, 0.029f, 0.021f, 0.003f), new Ring(0.2f, 0.021f, 0.018f, 0.004f, 0, 0.04f), new Ring(0.235f, 0.02f, 0.014f, 0.006f), new Ring(0.25f, 0.0005f, 0.0005f, 0.0005f, 0.004f) }, false, 0, 2.4f);
            s.At(Place(Jaw));
            s.Ball(V(0, 0.003f, 0.09f), V(0.03f, 0.005f, 0.1f), Ink.Gore, 0, 7, 3, -0.15f);
            for (int side = -1; side <= 1; side += 2)
                for (int i = 0; i < (s.Fine ? 8 : 3); i++)
                {
                    float u = i / (s.Fine ? 7f : 2f), z = Mathf.Lerp(0.06f, 0.238f, u), x = Mathf.Lerp(0.036f, 0.014f, u), longer = i == (s.Fine ? 6 : 2) ? 0.044f : 0.016f + 0.01f * Mathf.Abs(Mathf.Sin(i * 3.3f));
                    Spike(s, V(side * x, 0, z), V(side * (x + 0.003f), longer, z + 0.003f), s.Fine ? 0.007f : 0.01f, Ink.OldBone, 0.18f);
                }
            s.AtFeet();
        }

        void Antlers(Shape s, int variant)
        {
            s.Group = 9;
            s.On(Head);
            s.At(Place(Head));
            for (int side = -1; side <= 1; side += 2)
            {
                bool broken = variant == 1 && side > 0;
                float wide = variant == 2 ? 1.35f : 1, high = variant == 2 ? 0.8f : 1.06f, own = side > 0 ? 1 : 0.93f;
                var beam = new[] { V(0.035f, 0.075f, 0), V(0.085f, 0.15f, -0.045f), V(0.18f, 0.235f, -0.085f), V(0.255f, 0.36f, -0.06f), V(0.265f, 0.48f, 0.01f), V(0.215f, 0.57f, 0.075f) };
                for (int i = 0; i < beam.Length; i++) beam[i] = V(side * beam[i].x * wide * own, 0.075f + (beam[i].y - 0.075f) * high / own, beam[i].z);
                int parts = broken ? 2 : 5;
                for (int i = 0; i < parts; i++)
                {
                    float r = 0.019f - i * 0.0027f;
                    if (i < parts - 1 || broken) s.Rod(beam[i], beam[i + 1], r, r - 0.0027f, Ink.Antler, 5, i * 0.05f - 0.05f);
                    else Spike(s, beam[i], beam[i + 1], r, Ink.Antler, 0.15f, 5);
                }
                s.Ball(beam[0], V(0.026f, 0.016f, 0.026f), Ink.Antler, -90, 7, 3, -0.05f);
                void Tine(int from, float along, Vector3 way, float thick = 0.0125f)
                {
                    if (broken && from > 1) return;
                    Vector3 a = Vector3.Lerp(beam[from], beam[from + 1], along), b = a + V(side * way.x, way.y, way.z) * 0.55f + V(side * way.x * 0.12f, -way.magnitude * 0.06f, 0), c = a + V(side * way.x, way.y, way.z);
                    s.Rod(a, b, thick, thick * 0.72f, Ink.Antler, 4, 0.05f);
                    Spike(s, b, c, thick * 0.72f, Ink.Antler, 0.2f, 4);
                }
                Tine(0, 0.35f, V(0.03f, 0.05f, 0.14f));
                Tine(1, 0.3f, V(0.05f, 0.12f, 0.1f));
                Tine(2, 0.2f, V(-0.03f, 0.19f, 0.03f));
                Tine(3, 0.1f, V(0.13f, 0.13f, -0.03f));
                if (s.Fine && (variant != 1 || side < 0)) { Tine(3, 0.8f, V(0.1f, 0.15f, 0.02f), 0.01f); Tine(4, 0.3f, V(-0.1f, 0.11f, 0.02f), 0.009f); }
                if (broken) for (int i = 0; i < 3; i++) Spike(s, beam[2] - V(side * 0.006f, 0.004f, 0) * i, beam[2] + V(side * (0.03f - 0.012f * i), 0.035f - 0.006f * i, 0.012f * (i - 1)), 0.008f, Ink.OldBone, 0.1f);
                // Moss and old rags hang from them.
                for (int i = 0; i < (broken ? 1 : s.Fine ? 5 : 2); i++)
                {
                    var from = Vector3.Lerp(beam[1 + i % 4], beam[2 + i % 4], 0.45f);
                    float length = 0.09f + 0.13f * Mathf.Abs(Mathf.Sin(i * 2.7f + side + variant));
                    Shred(s, from - V(0.017f, 0, 0), from + V(0.017f, 0, 0), from + V(0.004f, -length, -0.012f), variant == 1 ? Ink.Lichen : i % 2 == 0 ? Ink.DarkRag : Ink.DeepMoss, -0.05f, V(0, 0, 1));
                }
            }
            s.AtFeet();
        }

        /// Matted fur: a mane over neck and shoulders, a long hide down the back, rags of skin round the hips.
        void Coat(Shape s, Ink fur, Ink hide, int variant)
        {
            s.Group = 10;
            float neck = Place(Neck).y, belly = Place(Hips).y, top = Place(Hair).y;
            s.Bones = p => (Chest, p.x > 0 ? First(ArmR) : First(ArmL), Part(0.13f, 0.24f, Mathf.Abs(p.x)) * 0.6f);
            int locks = s.Fine ? 56 : 9;
            for (int i = 0; i < locks; i++)
            {
                float a = i * 2.39996f, u = Mathf.Sqrt((i + 0.5f) / locks), sin = Mathf.Sin(a), cos = Mathf.Cos(a);
                if (cos > 0.55f && u > 0.55f) continue; // the ribs stay bare
                Vector3 root = V(sin * Mathf.Lerp(0.06f, 0.215f, u), neck + 0.06f - 0.12f * u * u, Mathf.Lerp(0.015f, -0.01f, u) + cos * Mathf.Lerp(0.055f, cos > 0 ? 0.08f : 0.105f, u));
                Spike(s, root, root + V(sin * R(0.02f, 0.06f), -R(0.09f, 0.2f), cos * R(0.02f, 0.05f) - 0.01f), s.Fine ? 0.025f : 0.042f, i % 4 == 0 ? hide : fur, R(-0.14f, 0.1f));
            }
            // Fur on the neck.
            s.Bones = Trunk;
            locks = s.Fine ? 26 : 3;
            for (int i = 0; i < locks; i++)
            {
                float a = i * 2.39996f, u = (i + 0.5f) / locks, sin = Mathf.Sin(a), cos = Mathf.Cos(a);
                Vector3 root = V(sin * 0.05f, neck + 0.04f + 0.14f * u, 0.018f + 0.07f * u + cos * 0.055f);
                Spike(s, root, root + V(sin * R(0.03f, 0.06f), -R(0.08f, 0.15f), cos * R(0.02f, 0.05f) - 0.012f), s.Fine ? 0.021f : 0.036f, i % 3 == 0 ? hide : fur, R(-0.14f, 0.08f));
            }
            // The hide down its back.
            s.Bones = p => (Chest, Hair, Part(top + 0.01f, top - 0.12f, p.y));
            locks = s.Fine ? 23 : 6;
            for (int i = 0; i < locks; i++)
            {
                float u = (i + 0.5f) / locks * 2 - 1, x = u * 0.17f, back = -0.105f + 0.05f * u * u, length = R(0.3f, 0.52f) * (1 - 0.35f * Mathf.Abs(u)), y = top + R(-0.05f, 0.03f);
                Vector3 half = V(s.Fine ? 0.019f : 0.034f, 0, 0), root = V(x, y, back);
                Shred(s, root - half, root + half, V(x * 1.15f + R(-0.02f, 0.02f), y - length, back - 0.035f - R(0, 0.03f)), i % 3 == 0 ? hide : fur, R(-0.12f, 0.06f), V(u * 0.5f, 0, -1));
            }
            // Round the hips.
            float belt = belly + 0.06f;
            s.Bones = p => (Hips, Rag, Part(belt - 0.02f, belt - 0.16f, p.y));
            locks = s.Fine ? 18 : 6;
            for (int i = 0; i < locks; i++)
            {
                float a = i * Mathf.PI * 2 / locks, sin = Mathf.Sin(a), cos = Mathf.Cos(a), length = R(0.16f, 0.34f) * (cos > 0.7f || cos < -0.7f ? 1.25f : 0.7f), wide = s.Fine ? 0.026f : 0.05f;
                Vector3 root = V(sin * 0.108f, belt + R(-0.02f, 0.01f), cos * (cos > 0 ? 0.055f : 0.082f)), half = V(cos, 0, -sin) * wide;
                Shred(s, root - half, root + half, root + V(sin * 0.055f, -length, cos * 0.04f), variant == 2 && i % 4 == 0 ? Ink.DarkRag : i % 3 == 0 ? hide : fur, R(-0.12f, 0.05f), V(sin, 0.2f, cos));
            }
        }

        // ---------------------------------------------------------------- Movement

        protected override float Span => 0.86f;
        protected override float RiseTime => 1.4f;
        protected override void Stance(ref Pose p, float k)
        {
            p.hips = Vector3.Lerp(p.hips, V(0, 0.9f, -0.08f), k); p.hipTurn = Vector3.Lerp(p.hipTurn, V(14, 0, 0), k); p.chestTurn = Vector3.Lerp(p.chestTurn, V(26, 0, 0), k);
        }

        public override float Impact(CreatureMove move)
        {
            if (move > CreatureMove.Down) return NewImpact(move);
            switch (move)
            {
                case CreatureMove.Attack: return 0.52f;
                case CreatureMove.Heavy: return 1;
                case CreatureMove.Scream: return 0.6f;
                case CreatureMove.Emerge: return 1.1f;
                default: return 0.12f;
            }
        }

        public override float Length(CreatureMove move)
        {
            if (move > CreatureMove.Down) return NewLength(move);
            switch (move)
            {
                case CreatureMove.Attack: return 1.2f;
                case CreatureMove.Heavy: return 1.9f;
                case CreatureMove.Scream: return 2.2f;
                case CreatureMove.Emerge: return 1.9f;
                case CreatureMove.Hit: return 0.65f;
                case CreatureMove.Down: return 2.6f;
                default: return 2.5f;
            }
        }

        public override void Step(float dt, in CreatureNow now)
        {
            if (dt <= 0) return;
            if (Sense(dt, now)) { habit = None; if (now.move == CreatureMove.Die) { trips = reel.part >= BodyPart.LegL && Next() < 0.75f || Next() < 0.15f; backwards = !trips && reel.way.z < -0.3f && (reel.weapon == Weapon.Gun || Next() < 0.35f); } }
            bool hunting = now.mood == CreatureMood.Hunt, busy = now.time >= 0 || now.hidden > 0 || now.mannered > 0.1f;
            charging = speed > (charging ? 1.7f : hunting ? 2.1f : 3) && now.dead <= 0;
            four = Mathf.MoveTowards(four, charging ? 1 : 0, dt * 3.4f);
            coil = Mathf.Lerp(coil, hunting && !busy ? 1 : 0, Follow(2.6f, dt));
            crouch = Mathf.Lerp(crouch, !hunting && !busy && now.looks && speed < 0.9f ? 1 : 0, Follow(1.1f, dt));
            sway.Pull(Vector3.Dot(slow - velocity, Vector3.forward), 60, 9, dt);
            Habits(dt, busy, hunting);

            float all = Ease(0, 1, four), run = all * Mathf.InverseLerp(2, 5, speed);
            var p = Usual(dt, all, run);
            if (habit != None) Habit(ref p);
            if (now.mannered > 0) Behave(ref p, now.manner, now.mannered);
            if (now.hidden > 0) Hide(ref p, now.hidden);
            if (now.time >= 0) Perform(ref p, now.move, now.time);

            float beat = Mathf.Lerp(Mathf.Max(0.5f, speed / (1.02f + 0.3f * speed)), 1.1f + 0.32f * speed, all);
            Gait(dt, p, 0, Mathf.Lerp(0.55f, Mathf.Lerp(0.48f, 0.28f, run), all), beat, Mathf.Lerp(0.2f, 0.2f, all), 1 - all);
            Gaze(dt, now.looks && now.dead <= 0, new Vector2(26 * Mathf.Sin(clock * 0.37f), 6), busy || hunting ? 9 : 4.5f, 100);
            Show(dt, ref p, Mathf.Max(all, Mathf.Max(now.hidden, Ease(0.3f, 0.8f, now.dead)), 0.25f), 34, 48);
            Hang(dt, all, now.dead, (p.hipTurn.x - p.chestTurn.x) * 0.4f);
        }

        /// Upright it is bent and its arms nearly touch the ground; on all fours it bounds.
        Pose Usual(float dt, float all, float run)
        {
            float round = phase * Mathf.PI * 2, upright = moving * (1 - all), still = 1 - moving, breath = Mathf.Sin(clock * 1.15f) * still;
            float forth = Mathf.Cos(round) * upright, over = Mathf.Cos(round - 1.9f) * upright, dip = Mathf.Max(0, Mathf.Sin(round + 0.4f)) * upright; // it gives way on one leg only
            float bound = Mathf.Sin(round + 0.5f) * run, up = Mathf.Cos(round + 0.5f) * run, stalk = moving * all * (1 - run) * Mathf.Sin(round);
            // The left leg comes too late: the walk limps.
            paws[ArmL].offset = 0; paws[ArmR].offset = Mathf.Lerp(0.5f, 0.13f, run); paws[LegL].offset = Mathf.Lerp(0.56f, 0.5f, Mathf.Max(run, upright)); paws[LegR].offset = Mathf.Lerp(Mathf.Lerp(0.06f, 0.07f, upright), 0.62f, run);
            for (int i = 0; i < 4; i++) paws[i].home = i < 2 ? V(Side(i) * 0.24f, 0, Mathf.Lerp(0.36f, 0.28f, run)) : V(Side(i) * Mathf.Lerp(0.12f + 0.05f * coil * still, 0.17f, all), 0, Mathf.Lerp(0.05f - Side(i) * 0.05f * still, -0.2f, all));

            float push = Mathf.Clamp(sway.at, -2, 2), low = 0.14f * crouch + 0.1f * coil * still;
            var p = new Pose
            {
                gaze = 1,
                hips = Vector3.Lerp(V(-0.06f * over, 0.92f - 0.03f * upright - 0.05f * dip - low + 0.006f * breath, -0.07f - 0.06f * crouch - 0.02f * push), V(0, 0.8f + 0.08f * up - 0.07f * run, -0.24f), all),
                hipTurn = Vector3.Lerp(V(20 + 12 * crouch + 8 * coil + 3 * push, 9 * forth, 5 * over), V(74 + 14 * bound, -7 * stalk, 0), all),
                chestTurn = Vector3.Lerp(V(41 + 16 * crouch + 13 * coil + 6 * dip + 1.6f * breath + 5 * push, -10 * forth, -8 * over), V(80 + 5 * run - 17 * bound, 7 * stalk, 0), all),
                head = V(4 * bound + 3 * Mathf.Sin(clock * 0.9f) * (1 - run), 7 * Mathf.Sin(clock * 0.63f + 1) * (1 - run) + click.at * 6, tilt.at + (8 * over + 5 * Mathf.Sin(clock * 0.51f)) * (1 - all)),
                jaw = 3 + 2 * breath + 14 * coil + 13 * run + click.at * 7,
            };
            float hang = Mathf.Sin(clock * 0.8f) * 0.012f;
            p.armL = new Limb(-0.25f, -0.5f + hang + 0.03f * dip, 0.13f - 0.1f * forth, -0.7f, 0.1f, -0.85f, 12, 22 + click.at * 24);
            p.armR = new Limb(0.27f, -0.46f - hang, 0.17f + 0.13f * forth, 0.7f, 0.1f, -0.85f, 18, 30 - click.at * 18);
            float open = coil * (1 - all);
            p.armL.To(new Limb(-0.46f, -0.24f + hang, 0.36f, -0.9f, 0.3f, -0.5f, 24, 4 + click.at * 30), open);
            p.armR.To(new Limb(0.42f, -0.31f - hang, 0.42f, 0.9f, 0.3f, -0.5f, 30, 10 - click.at * 26), open);
            p.armL.free = p.armR.free = 1 - all;
            Vector3 elbow = V(0.8f, 0.25f - 0.5f * run, -0.8f);
            p.armL.bend = Vector3.Lerp(p.armL.bend, V(-elbow.x, elbow.y, elbow.z), all); p.armR.bend = Vector3.Lerp(p.armR.bend, elbow, all);
            p.legL.bend = V(-0.32f - 0.15f * crouch, 0.1f, 1); p.legR.bend = V(0.32f + 0.15f * crouch, 0.1f, 1);
            return p;
        }

        // ---------------------------------------------------------------- Habits

        void Habits(float dt, bool busy, bool hunting)
        {
            // It stands completely still; only its claws click now and then.
            if (clock > clickAt) { clickAt = clock + (Next() < 0.4f ? Next(0.1f, 0.25f) : Next(1.2f, 5)); click.speed += Next(9, 17) * (Next() < 0.5f ? -1 : 1); }
            click.Pull(0, 300, 20, dt);
            if (busy) { habit = None; tiltTo = 0; }
            else if (habit != None)
            {
                habitTime += dt;
                if (habitTime > habitLength || habit != Tilt && speed > 0.8f) { habit = None; tiltTo = 0; habitAt = clock + (hunting ? Next(1, 3) : Next(2.5f, 8)); }
            }
            else if (clock > habitAt)
            {
                float r = Next();
                habitTime = 0;
                if (r < 0.55f || speed > 0.5f) { habit = Tilt; habitLength = Next(1.6f, 4.2f); tiltTo = Next(28, speed > 1.7f ? 30 : 74) * (Next() < 0.5f ? -1 : 1); }
                else if (r < 0.8f) { habit = Listen; habitLength = Next(2, 3.4f); }
                else { habit = Feel; habitLength = Next(2.2f, 3.2f); clawing = Next() < 0.5f ? -1 : 1; }
            }
            // Slowly, as if it were counting.
            tilt.Pull(tiltTo, 26, 8.5f, dt);
        }

        void Habit(ref Pose p)
        {
            float t = habitTime, l = habitLength, k;
            if (habit == Listen)
            {
                // Rises to its full height and looks over the bushes.
                k = Bump(0, 0.8f, l - 0.9f, l, t);
                p.hips.y += 0.1f * k;
                p.hipTurn.x = Mathf.Lerp(p.hipTurn.x, 6, k); p.chestTurn.x = Mathf.Lerp(p.chestTurn.x, 14, k);
                p.head.y += 34 * Mathf.Sin(t * 1.7f) * k;
            }
            else if (habit == Feel)
            {
                // One hand feels its way through the air.
                k = Bump(0, 0.9f, l - 0.8f, l, t);
                var hand = new Limb(clawing * 0.2f, -0.02f + 0.05f * Mathf.Sin(t * 2.3f), 0.62f, clawing, -0.6f, -0.3f, -20 + 14 * Mathf.Sin(t * 3.1f), 14 + 24 * Mathf.Sin(t * 5.3f));
                if (clawing < 0) p.armL.To(hand, k); else p.armR.To(hand, k);
                p.chestTurn.y -= clawing * 14 * k;
            }
        }

        /// Folded up low, the skull between its knees: in the dark a heap of earth with dead twigs.
        void Hide(ref Pose p, float hidden)
        {
            float trunk = Ease(0, 0.85f, hidden), first = Ease(0.35f, 1, hidden), breath = Mathf.Sin(clock * 0.9f);
            for (int i = LegL; i <= LegR; i++) paws[i].home = Vector3.Lerp(paws[i].home, V(Side(i) * 0.19f, 0, 0.02f), trunk);
            p.hips = Vector3.Lerp(p.hips, V(0, 0.36f, -0.16f), trunk);
            p.hipTurn = Vector3.Lerp(p.hipTurn, V(48, 0, 0), trunk);
            p.chestTurn = Vector3.Lerp(p.chestTurn, V(86 + 1.5f * breath, 0, 0), trunk);
            p.gaze = Mathf.Lerp(p.gaze, 0.25f, first);
            p.head = Vector3.Lerp(p.head, V(34, 0, 0), first);
            p.jaw = Mathf.Lerp(p.jaw, 0, first);
            p.armL.To(new Limb(-0.24f, -0.42f, 0.12f, -1, 0.7f, -0.4f, 62, 30), trunk);
            p.armR.To(new Limb(0.21f, -0.42f, 0.17f, 1, 0.7f, -0.4f, 62, 30), trunk);
            p.legL.bend = Vector3.Lerp(p.legL.bend, V(-0.55f, 0.5f, 1), trunk); p.legR.bend = Vector3.Lerp(p.legR.bend, V(0.55f, 0.5f, 1), trunk);
        }

        // ---------------------------------------------------------------- Moves

        void Perform(ref Pose p, CreatureMove move, float t)
        {
            switch (move)
            {
                case CreatureMove.Emerge: Emerge(ref p, t); break;
                case CreatureMove.Attack: Rake(ref p, t); break;
                case CreatureMove.Heavy: Slam(ref p, t); break;
                case CreatureMove.Scream: Scream(ref p, t); break;
                case CreatureMove.Hit: Hit(ref p, t); break;
                case CreatureMove.Down: float over = t / Length(move); Die(ref p, 0.47f * Ease(0, 0.3f, over) * (1 - Ease(0.62f, 0.98f, over))); break; // on its knees, one hand on the ground
                case CreatureMove.Die: if (trips) Trip(ref p, t / Length(CreatureMove.Die)); else if (backwards) Topple(ref p, t / Length(CreatureMove.Die)); else Die(ref p, t / Length(CreatureMove.Die)); break;
                default: Blow(ref p, move, t); break;
            }
        }
        bool backwards, trips;

        /// What it does when nobody is near.
        void Behave(ref Pose p, Manner manner, float k)
        {
            float t = clock, s, pull;
            switch (manner)
            {
                case Manner.Sleep:
                    Hide(ref p, k);
                    break;
                case Manner.Sit:
                case Manner.Squat:
                    // Crouches with its hands between its feet, only the skull goes from side to side.
                    Hide(ref p, 0.68f * k);
                    p.gaze = Mathf.Lerp(p.gaze, 1, k);
                    p.head += V(-16, 40 * Mathf.Sin(t * 0.37f), 16 * Mathf.Sin(t * 0.23f + 1)) * k;
                    break;
                case Manner.Feed:
                    pull = Mathf.Clamp01(Mathf.Sin(t * 1.3f) * 2.2f); s = Mathf.Sin(t * 13) * pull;
                    p.gaze *= 1 - 0.9f * k;
                    p.hips = Vector3.Lerp(p.hips, V(0, 0.62f, -0.22f), k);
                    p.hipTurn = Vector3.Lerp(p.hipTurn, V(50, 0, 0), k);
                    p.chestTurn = Vector3.Lerp(p.chestTurn, V(102 - 17 * pull, 7 * s, 0), k);
                    p.head = Vector3.Lerp(p.head, V(26 - 22 * pull, 10 * s, 16 * s), k);
                    p.jaw = Mathf.Lerp(p.jaw, Mathf.Lerp(18 + 20 * Mathf.Abs(Mathf.Sin(t * 5)), 6, pull), k);
                    p.armL.To(new Limb(-0.18f, -0.46f, 0.24f - 0.05f * pull, -1, 0.5f, -0.5f, 40, 50), k); p.armR.To(new Limb(0.2f, -0.46f, 0.3f, 1, 0.5f, -0.5f, 40, 50), k);
                    break;
                case Manner.Scratch:
                case Manner.Lean:
                    // Draws its claws down a trunk, slowly, one hand after the other.
                    p.hips.y += 0.08f * k;
                    p.hipTurn.x = Mathf.Lerp(p.hipTurn.x, 8, k); p.chestTurn = Vector3.Lerp(p.chestTurn, V(16, 7 * Mathf.Sin(t * 1.1f), 0), k);
                    p.head += V(-14, 0, 14 * Mathf.Sin(t * 0.5f)) * k;
                    for (int i = 0; i < 2; i++)
                    {
                        float a = Mathf.Repeat(t * 0.32f + i * 0.5f, 1), down = Ease(0.1f, 0.75f, a) * (1 - Ease(0.8f, 1, a)), x = Side(i);
                        var claw = new Limb(x * 0.19f, 0.52f - 0.55f * down, 0.5f + (a > 0.78f ? -0.1f : 0), x, -0.4f, -0.3f, -8, 30);
                        if (i == 0) p.armL.To(claw, k); else p.armR.To(claw, k);
                    }
                    break;
                case Manner.Dig:
                    p.gaze *= 1 - 0.7f * k;
                    p.hips = Vector3.Lerp(p.hips, V(0, 0.58f, -0.2f), k);
                    p.hipTurn = Vector3.Lerp(p.hipTurn, V(46, 0, 0), k); p.chestTurn = Vector3.Lerp(p.chestTurn, V(88, 9 * Mathf.Sin(t * 5), 0), k);
                    for (int i = 0; i < 2; i++)
                    {
                        float a = t * 5 + i * Mathf.PI, x = Side(i);
                        var claw = new Limb(x * 0.12f, -0.5f + 0.13f * Mathf.Sin(a), 0.3f + 0.2f * Mathf.Cos(a), x, 0.6f, -0.4f, 24, 40);
                        if (i == 0) p.armL.To(claw, k); else p.armR.To(claw, k);
                    }
                    break;
                default:
                    // Upright and still, with its head on one side.
                    p.hips.y += 0.07f * k;
                    p.hipTurn.x = Mathf.Lerp(p.hipTurn.x, 9, k); p.chestTurn.x = Mathf.Lerp(p.chestTurn.x, 22, k);
                    p.head += V(0, 30 * Mathf.Sin(t * 0.31f), 24 * Mathf.Sin(t * 0.17f)) * k;
                    break;
            }
        }

        /// Thrown off its feet onto its back; the long arms fall wide, one knee stays up for a while.
        void Topple(ref Pose p, float f)
        {
            float x = side, reel = Bump(0, 0.08f, 0.12f, 0.3f, f), sit = Ease(0.05f, 0.3f, f), lies = Ease(0.24f, 0.46f, f), jolt = Bump(0.42f, 0.47f, 0.47f, 0.58f, f), end = Bump(0.64f, 0.72f, 0.78f, 0.92f, f), knee = 1 - Ease(0.6f, 0.95f, f);
            p.gaze *= 1 - sit;
            p.hips = Vector3.Lerp(p.hips + V(0, 0.1f, -0.12f) * reel, V(0.04f * x, 0.4f, -0.42f), sit);
            p.hips = Vector3.Lerp(p.hips, V(0.05f * x, 0.13f + 0.03f * jolt, -0.5f), lies);
            p.hipTurn = Vector3.Lerp(Vector3.Lerp(p.hipTurn, V(-40, 9 * x, 6 * x), sit), V(-85, 5 * x, 0), lies);
            p.chestTurn = Vector3.Lerp(Vector3.Lerp(p.chestTurn + V(-40, 24 * x, 0) * reel, V(-30, 18 * x, 10 * x), sit), V(-87 + 9 * jolt + 10 * end, -9 * x, 0), lies);
            p.head = Vector3.Lerp(p.head + V(-20, 0, 0) * reel, V(10 - 18 * jolt + 12 * end, 32 * x, 12 * x), lies); p.loose = lies;
            p.jaw = Mathf.Lerp(p.jaw, 40 + 14 * end, Ease(0, 0.12f, f));
            float gone = Ease(0.12f, 0.4f, f);
            p.legL.To(new Limb(-0.18f, -0.04f, x > 0 ? 0.74f : 0.74f - 0.34f * knee, -0.4f, 1, 0.3f, 46, 0), gone);
            p.legR.To(new Limb(0.2f, -0.04f, x > 0 ? 0.74f - 0.34f * knee : 0.74f, 0.4f, 1, 0.3f, 46, 0), gone);
            for (int i = 0; i < 2; i++)
            {
                float s = Side(i);
                var arm = new Limb(s * 0.5f, 0.3f, 0.34f, s, -0.2f, -0.4f, -20, -10);
                arm.To(s == x ? new Limb(s * 0.66f, -0.06f, -0.16f, s, 0.3f, 0.3f, 0, 20 + 40 * end) : new Limb(s * 0.5f, -0.06f, -0.42f, s, 0.3f, 0.2f, 0, 26), lies);
                float k = Ease(0, 0.14f, f);
                if (i == 0) p.armL.To(arm, k); else p.armR.To(arm, k);
            }
        }

        /// The skull lifts and looks before the body unfolds, taller than anyone expects; then it bends down to them.
        void Emerge(ref Pose p, float t)
        {
            float look = Bump(0, 0.3f, 0.7f, 1.1f, t), tall = Bump(0.75f, 1.2f, 1.35f, 1.88f, t), shake = Bump(1.15f, 1.25f, 1.4f, 1.7f, t) * Mathf.Sin(t * 31);
            p.head += V(-8, 0, 34 * side) * look;
            p.hips.y += 0.09f * tall;
            p.hipTurn.x -= 16 * tall; p.chestTurn.x -= 36 * tall;
            p.head += V(-12 * tall, 0, 9 * shake); p.jaw += 44 * tall;
            p.armL.To(new Limb(-0.5f, -0.16f, 0.1f, -0.8f, 0.2f, -0.7f, -10, -6), tall);
            p.armR.To(new Limb(0.5f, -0.16f, 0.1f, 0.8f, 0.2f, -0.7f, -10, -6), tall);
        }

        /// Where the claws strike, as seen from the chest.
        Vector3 Mark(float across, float reach, float highest)
        {
            Vector3 d = target - chest;
            d.y = Mathf.Clamp(d.y, -0.6f, highest);
            d.x = Mathf.Clamp(d.x, -0.5f, 0.5f);
            d.z = Mathf.Max(d.z, 0.4f);
            d = d.normalized * reach;
            d.x += across;
            return d;
        }

        /// Draws one arm far back and rakes it across its victim with the whole body behind it.
        void Rake(ref Pose p, float t)
        {
            float x = side, load = Bump(0, 0.32f, 0.36f, 0.52f, t), swing = Ease(0.36f, 0.56f, t), k = Bump(0, 0.24f, 0.78f, 1.16f, t), through = Ease(0.5f, 0.72f, t);
            p.hips = Vector3.Lerp(p.hips, V(0.05f * x * (load - swing), 0.88f - 0.08f * swing, -0.12f - 0.1f * load + 0.24f * swing), k);
            p.hipTurn = Vector3.Lerp(p.hipTurn, V(16 + 16 * swing, x * (22 * load - 18 * swing), 0), k);
            p.chestTurn = Vector3.Lerp(p.chestTurn, V(24 + 24 * swing, x * (52 * load - 46 * swing), x * (-14 * load + 12 * swing)), k);
            p.head.x += (-14 * load + 12 * swing) * k;
            p.head.z += 16 * x * swing * k;
            p.jaw = Mathf.Lerp(p.jaw, 48 - 24 * through, k);
            var claw = new Limb(x * 0.5f, 0.42f, -0.14f, x, 0.1f, -0.7f, -34, -14);
            claw.To(new Limb(x * 0.62f, 0.3f, 0.36f, x, 0.3f, -0.6f, -20, -10), Ease(0.36f, 0.45f, t));
            claw.To(new Limb(0, 0, 0, x, 0.6f, -0.3f, 26, 20) { at = Mark(x * 0.05f, 0.86f, 0.2f) }, Ease(0.42f, 0.52f, t));
            claw.To(new Limb(-x * 0.42f, -0.46f, 0.34f, x * 0.9f, 0.5f, 0.4f, 44, 44), through);
            var other = new Limb(-x * 0.44f, -0.16f, 0.3f - 0.34f * swing, -x, 0.1f, -0.6f, 20, 12);
            if (x < 0) { p.armL.To(claw, k); p.armR.To(other, k); } else { p.armR.To(claw, k); p.armL.To(other, k); }
        }

        /// Stands up to its full height, both hands above its antlers, and comes down with all its weight.
        void Slam(ref Pose p, float t)
        {
            float up = Bump(0, 0.5f, 0.82f, 0.99f, t), down = Bump(0.82f, 1, 1.3f, 1.85f, t), jolt = Bump(0.97f, 1.02f, 1.02f, 1.2f, t), shiver = Bump(0.4f, 0.55f, 0.75f, 0.85f, t) * Mathf.Sin(t * 41);
            p.hips = Vector3.Lerp(p.hips, V(0, 1, -0.1f), up);
            p.hipTurn = Vector3.Lerp(p.hipTurn, V(2, 0, 0), up);
            p.chestTurn = Vector3.Lerp(p.chestTurn, V(-10 + 1.5f * shiver, 0, 0), up);
            p.hips = Vector3.Lerp(p.hips, V(0, 0.68f - 0.05f * jolt, 0.02f), down);
            p.hipTurn = Vector3.Lerp(p.hipTurn, V(46, 0, 0), down);
            p.chestTurn = Vector3.Lerp(p.chestTurn, V(77 + 7 * jolt, 7 * side, 0), down);
            p.head += V(-16 * up + 9 * jolt, 0, 4 * shiver + 14 * side * down);
            p.jaw = Mathf.Lerp(p.jaw, 62, up); p.jaw = Mathf.Lerp(p.jaw, 34, down);
            float k = Bump(0.05f, 0.42f, 1.35f, 1.86f, t);
            for (int i = 0; i < 2; i++)
            {
                float x = Side(i);
                var claw = new Limb(x * 0.5f, 0.66f, 0.06f, x, -0.2f, -0.5f, 30, 6);
                claw.To(new Limb(x * 0.36f, 0.5f, 0.6f, x, 0.1f, -0.3f, 14, 4), Ease(0.8f, 0.91f, t));
                claw.To(new Limb(0, 0, 0, x, 0.8f, -0.2f, 30, 24) { at = Mark(x * 0.14f, 0.84f, -0.3f) }, Ease(0.88f, 1, t));
                claw.To(new Limb(x * 0.2f, -0.42f, 0.4f, x, 0.7f, -0.4f, 42, 40), Ease(1.05f, 1.3f, t));
                if (i == 0) p.armL.To(claw, k); else p.armR.To(claw, k);
            }
        }

        /// Breathes in bent low, then opens its arms and its jaws and throws its skull forward.
        void Scream(ref Pose p, float t)
        {
            float draw = Bump(0, 0.38f, 0.42f, 0.62f, t), k = Bump(0.42f, 0.64f, 1.6f, 2.15f, t), s = Mathf.Sin(t * 33) * k;
            p.hips += V(0, -0.1f * draw + 0.05f * k, -0.05f * draw + 0.05f * k);
            p.hipTurn.x = Mathf.Lerp(p.hipTurn.x + 14 * draw, 6, k);
            p.chestTurn = Vector3.Lerp(p.chestTurn + V(24 * draw, 0, 0), V(8 + 1.5f * s, 0, 0), k);
            p.head += V(26 * draw - 22 * k + 2 * s, 11 * Mathf.Sin(t * 5) * k, 3 * s);
            p.jaw = Mathf.Lerp(p.jaw, 64 + 5 * s, k);
            float x = 0.02f * s;
            var inL = new Limb(-0.12f, -0.22f, 0.26f, -1, 0, -0.4f, 50, 60); var inR = new Limb(0.12f, -0.22f, 0.26f, 1, 0, -0.4f, 50, 60);
            p.armL.To(inL, draw); p.armR.To(inR, draw);
            p.armL.To(new Limb(-0.66f, 0.02f + x, 0.14f, -0.6f, -0.3f, -0.9f, -38, -12 + 10 * s), k);
            p.armR.To(new Limb(0.64f, 0.08f - x, 0.1f, 0.6f, -0.3f, -0.9f, -38, -12 - 10 * s), k);
        }

        void Hit(ref Pose p, float t)
        {
            float k = 0.45f * Bump(0, 0.09f, 0.16f, 0.64f, t), late = 0.45f * Bump(0.03f, 0.14f, 0.24f, 0.65f, t);
            p.hips += V(0.05f * side, -0.07f, -0.12f) * k;
            p.hipTurn += V(-9, 9 * side, 0) * k;
            p.chestTurn += V(-24, 30 * side, 12 * side) * k;
            p.head += V(-18, -30 * side, 38 * side) * late;
            p.jaw += 34 * k;
            var held = new Limb(side * 0.16f, -0.06f, 0.34f, side, -0.3f, -0.4f, 40, 62);
            if (side < 0) p.armL.To(held, late); else p.armR.To(held, late);
        }

        /// Sways, falls on its knees, catches itself on one hand, and goes down on its chest with one arm stretched out.
        void Die(ref Pose p, float f)
        {
            float x = side, reel = Bump(0, 0.12f, 0.2f, 0.36f, f), knees = Ease(0.14f, 0.36f, f), hold = Bump(0.3f, 0.4f, 0.5f, 0.6f, f), flat = Ease(0.48f, 0.72f, f), jolt = Bump(0.69f, 0.73f, 0.73f, 0.82f, f), end = Bump(0.78f, 0.84f, 0.88f, 0.97f, f);
            p.hips = Vector3.Lerp(p.hips + V(-0.06f * x, 0.02f, -0.1f) * reel, V(-0.03f * x, 0.4f, -0.12f), knees);
            p.hips = Vector3.Lerp(p.hips, V(-0.05f * x, 0.13f + 0.015f * jolt, -0.3f), flat);
            p.hipTurn = Vector3.Lerp(p.hipTurn + V(-16, 12 * x, 0) * reel, V(26, 0, -4 * x), knees);
            p.hipTurn = Vector3.Lerp(p.hipTurn, V(87, 6 * x, 0), flat);
            p.chestTurn = Vector3.Lerp(p.chestTurn + V(-34, 24 * x, 10 * x) * reel, V(48 + 8 * hold, 0, 8 * x), knees);
            p.chestTurn = Vector3.Lerp(p.chestTurn, V(90 - 5 * jolt, -9 * x, 0), flat);
            p.hipSpin = Mathf.Lerp(p.hipSpin, -14 * x, flat);
            p.gaze = 1 - knees;
            p.head = Vector3.Lerp(p.head + V(-30, 0, 20 * x) * reel, V(38 * (1 - hold), 0, 22 * x), knees);
            p.head = Vector3.Lerp(p.head, V(6 - 13 * jolt - 9 * end, -24 * x, 17 * x), flat);
            p.jaw = Mathf.Lerp(p.jaw, Mathf.Lerp(46, 16, flat) + 16 * end, Ease(0, 0.1f, f));

            // The legs slide out behind.
            float gone = Ease(0.42f, 0.7f, f);
            p.legL.bend = Vector3.Lerp(p.legL.bend, V(-0.7f, 0.15f, 1), knees); p.legR.bend = Vector3.Lerp(p.legR.bend, V(0.7f, 0.15f, 1), knees);
            p.legL.To(new Limb(-0.2f, -0.05f, x > 0 ? -0.72f : -0.34f, -1, 0.1f, 0.3f, 40, 30), gone);
            p.legR.To(new Limb(0.2f, -0.05f, x > 0 ? -0.34f : -0.72f, 1, 0.1f, 0.3f, 40, 30), gone);
            for (int i = 0; i < 2; i++)
            {
                bool catches = Side(i) == side;
                float s = Side(i);
                var limb = new Limb(s * 0.34f, -0.3f, 0.2f, s, 0, -0.7f, 30, 40);
                if (catches) limb.To(new Limb(s * 0.2f, -0.48f, 0.42f, s, 0.3f, -0.4f, -52, 6), Ease(0.24f, 0.36f, f));
                else limb.To(new Limb(s * 0.12f, -0.26f, 0.2f, s, 0, -0.5f, 40, 60), Ease(0.24f, 0.36f, f));
                limb.To(catches ? new Limb(s * 0.24f, -0.06f, 0.78f, s, 0.5f, -0.2f, -6, 6 + 30 * end) : new Limb(s * 0.44f, -0.06f, -0.12f, s, 0.5f, 0.5f, 10, 26), flat);
                float k = Ease(0, 0.16f, f);
                if (i == 0) p.armL.To(limb, k); else p.armR.To(limb, k);
            }
        }

        /// The hide on its back follows the bow of the spine and lifts when it runs or drops; the rags hang straight down.
        void Hang(float dt, float all, float dead, float bow)
        {
            float alive = 1 - Ease(0.3f, 0.7f, dead);
            mane.Pull(Mathf.Clamp(slow.z * 3 * all + (velocity.z - slow.z) * 9 + 9 * Mathf.Sin(phase * 6.283f - 1) * moving * all, -4, 42) + 4, 50, 6, dt);
            maneSide.Pull(Mathf.Clamp(velocity.x * 6 - turning * 0.1f, -26, 26), 40, 5, dt);
            rag.Pull(Mathf.Clamp(slow.z * 7, -20, 50) + 6 * Mathf.Sin(phase * 12.566f) * moving, 60, 5, dt);
            bones[Hair].localRotation = Quaternion.Euler(bow + mane.at * alive, 0, maneSide.at * alive);
            bones[Rag].localRotation = Quaternion.SlerpUnclamped(Quaternion.identity, Quaternion.Inverse(hipsTurn) * Quaternion.Euler(rag.at, 0, maneSide.at * 0.4f), alive);
        }
    }
}
