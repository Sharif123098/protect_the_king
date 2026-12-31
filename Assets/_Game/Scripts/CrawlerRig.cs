using UnityEngine;

namespace ProtectTheKing
{
    /// A pale, starved thing that was human once. Creeps on all fours with knees and elbows above its back, stops dead, turns its head too far, and leaps.
    sealed class CrawlerRig : BeastRig
    {
        const int Tilt = 0, Rear = 1, Sniff = 2, Shudder = 3, None = -1; // habits
        const float Swing = 0.17f; // metres that the hands reach beyond their place

        Spring roll, twitch, sway, hairSide, hairBack, rag;
        float habitAt, habitTime, habitLength, run, coil, twitchAt, tiltTo, quiver;
        int habit = None;

        public CrawlerRig() : base(new Measures
        {
            hips = 1.15f, low = 0.16f, high = 0.2f, upper = 0.4f, fore = 0.43f, palm = 0.1f, thigh = 0.44f, shin = 0.46f, sole = 0.15f,
            shoulder = new Vector3(0.145f, 0.17f, -0.01f), leg = new Vector3(0.085f, -0.02f, 0),
            neck = new Vector3(0, 0.22f, -0.005f), nape = new Vector3(0, 0.075f, 0.005f), head = new Vector3(0, 0.075f, 0.01f), jaw = new Vector3(0, 0.014f, 0.004f),
            hair = new Vector3(0, 0.15f, -0.03f), hairOn = Head
        }) { }

        public override Bounds Reach => new Bounds(new Vector3(0, 0.75f, 0.1f), new Vector3(2.9f, 2.4f, 3.4f));
        public override float Size(int variant) => variant % 3 == 1 ? 1.14f : variant % 3 == 2 ? 0.95f : 1.03f;
        public override void Eyes(int variant, out int bone, out Vector3[] places, out float size, out Color colour)
        {
            bone = Head;
            places = new[] { V(-0.03f, 0.08f, 0.079f), V(0.03f, 0.08f, 0.079f) };
            size = 0.0054f;
            colour = new Color(1, 0.86f, 0.55f);
        }

        // ---------------------------------------------------------------- Shape

        public override void Draw(Shape s, int variant)
        {
            variant %= 3;
            bool hunched = variant == 1, torn = variant == 2;
            Ink skin = torn ? Ink.BruisedFlesh : Ink.PaleFlesh, dirt = torn ? Ink.DarkHide : Ink.BruisedFlesh;
            s.Tone = -0.1f;
            Body(s, skin, dirt, hunched, torn);
            for (int limb = 0; limb < 4; limb++) Arm(s, limb, skin, dirt, hunched && limb == ArmL, torn);
            Skull(s, skin, variant);
            Rags(s, variant);
        }

        /// Dirt and bruises, in patches.
        static float Stain(Vector3 p) => 0.75f * (Mathf.PerlinNoise(p.x * 17 + p.z * 11 + 40, p.y * 13 + p.z * 8 + 40) - 0.56f);

        void Body(Shape s, Ink skin, Ink dirt, bool hunched, bool torn)
        {
            s.Group = 1;
            s.Bones = Trunk;
            // Ribs run down to the front; between them the skin has fallen in.
            var rings = new Ring[23];
            int n = 0;
            rings[n++] = new Ring(1.05f, 0.03f, 0.03f, 0.03f, -0.01f, -0.2f);
            rings[n++] = new Ring(1.09f, 0.075f, 0.05f, 0.07f, -0.01f, -0.1f);
            rings[n++] = new Ring(1.15f, 0.098f, 0.055f, 0.078f);
            rings[n++] = new Ring(1.205f, 0.107f, 0.05f, 0.072f, 0, 0.1f);
            rings[n++] = new Ring(1.245f, 0.078f, 0.032f, 0.06f, 0, -0.15f);
            rings[n++] = new Ring(1.31f, 0.058f, 0.024f, 0.055f, 0, -0.12f);
            rings[n++] = new Ring(1.37f, 0.066f, 0.032f, 0.06f, 0, -0.1f);
            for (int i = 0; i < 13; i++)
            {
                float t = i / 12f, y = Mathf.Lerp(1.405f, 1.665f, t), wide = Mathf.Lerp(0.088f, 0.128f, Mathf.Sin(t * 2.2f)), rib = i % 2 == 1 ? 1.05f : 0.94f;
                rings[n++] = new Ring(y, wide * rib, 0.088f * rib * (1 - 0.25f * t * t), 0.078f * rib, 0, i % 2 == 1 ? 0.1f : -0.34f);
            }
            rings[n++] = new Ring(1.7f, 0.1f, 0.055f, 0.068f, 0, -0.05f);
            rings[n++] = new Ring(1.73f, 0.052f, 0.042f, 0.052f, 0, -0.1f);
            rings[n++] = new Ring(1.745f, 0.01f, 0.01f, 0.01f, 0, -0.1f);
            s.Loft(14, skin, rings, false, 0, 2.15f, p =>
            {
                float ribs = Part(1.38f, 1.44f, p.y) * Part(1.72f, 1.64f, p.y);
                return new Vector4(0, -0.42f * p.z * ribs, 0, -0.25f * Part(0.02f, 0, Mathf.Abs(p.x)) * ribs * (p.z > 0 ? 1 : 0) + Stain(p));
            });
            // The spine stands out like thorns.
            int thorns = s.Fine ? 13 : 7;
            for (int i = 0; i < thorns; i++)
            {
                float y = Mathf.Lerp(1.13f, 1.76f, i / (thorns - 1f)), back = Mathf.Lerp(0.055f, 0.078f, Mathf.Abs(y - 1.33f) * 5), longer = torn ? 0.075f : 0.044f;
                Spike(s, V(0, y, -back + 0.012f), V(0, y - 0.02f, -back - longer * (0.8f + 0.4f * Mathf.Sin(i * 2.4f))), torn ? 0.018f : 0.021f, torn ? Ink.OldBone : skin, 0.12f, 4);
            }
            // Shoulder blades, collar bones, hip bones.
            for (int side = -1; side <= 1; side += 2)
            {
                int arm = side < 0 ? First(ArmL) : First(ArmR);
                s.Bones = _ => (Chest, arm, 0.3f);
                s.Ball(V(side * 0.082f, 1.63f, -0.082f), V(0.042f, 0.085f, 0.022f), skin, -90, 7, 4, 0.06f, Quaternion.Euler(-6, side * -16, side * 14));
                s.On(Chest);
                s.Rod(V(side * 0.012f, 1.695f, 0.05f), V(side * 0.14f, 1.7f, 0.012f), 0.012f, 0.014f, skin, 5, 0.08f);
                s.On(Hips);
                s.Ball(V(side * 0.088f, 1.2f, 0.032f), V(0.024f, 0.042f, 0.026f), skin, -90, 6, 4, 0.08f);
            }
            // A neck of tendons.
            s.Bones = Trunk;
            s.Loft(8, skin, new[] { new Ring(1.69f, 0.05f, 0.04f, 0.05f, -0.005f, -0.12f), new Ring(1.75f, 0.034f, 0.03f, 0.036f, -0.004f, -0.15f), new Ring(1.79f, 0.031f, 0.028f, 0.033f, 0, -0.18f), new Ring(1.84f, 0.032f, 0.03f, 0.034f, 0.002f, -0.15f), new Ring(1.9f, 0.04f, 0.04f, 0.045f, 0.004f, -0.1f) });
            for (int side = -1; side <= 1; side += 2) s.Rod(V(side * 0.02f, 1.7f, 0.045f), V(side * 0.038f, 1.88f, 0.012f), 0.009f, 0.008f, skin, 4, 0.06f);

            if (hunched)
            {
                // A growth on its back with fungus on it.
                s.Bones = _ => (Waist, Chest, 0.8f);
                s.Ball(V(0.05f, 1.56f, -0.09f), V(0.105f, 0.135f, 0.095f), dirt, -90, 11, 7);
                s.Ball(V(-0.05f, 1.45f, -0.075f), V(0.06f, 0.07f, 0.055f), dirt, -90, 8, 5);
                for (int i = 0; i < (s.Fine ? 9 : 4); i++)
                {
                    float a = i * 2.4f, r = 0.02f + i * 0.0075f;
                    var foot = V(0.05f + Mathf.Sin(a) * r, 1.57f + Mathf.Cos(a) * r * 1.2f, -0.18f + r * 0.5f);
                    float cap = 0.014f + i % 3 * 0.007f;
                    s.Rod(foot, foot + V(0, 0, -0.03f), 0.005f, 0.004f, Ink.OldBone, 4);
                    s.Ball(foot + V(0, 0, -0.028f), V(cap, cap * 0.6f, cap), Ink.Fungus, 0, 6, 3, 0.1f, Quaternion.Euler(-90 + i * 7, 0, 0));
                }
            }
            if (torn)
            {
                // The left side is open: ribs over dark flesh.
                s.Bones = Trunk;
                s.Ball(V(-0.072f, 1.53f, 0.022f), V(0.056f, 0.1f, 0.066f), Ink.Gore, -90, 9, 6, -0.1f);
                for (int i = 0; i < (s.Fine ? 5 : 3); i++)
                {
                    float y = 1.45f + i * (s.Fine ? 0.042f : 0.08f);
                    Vector3 a = V(-0.1f, y + 0.02f, -0.045f), b = V(-0.138f, y, 0.01f), c = V(-0.115f, y - 0.02f, 0.066f), d = V(-0.045f, y - 0.03f, 0.096f);
                    s.Rod(a, b, 0.009f, 0.01f, Ink.OldBone, 5, 0.1f); s.Rod(b, c, 0.01f, 0.009f, Ink.OldBone, 5, 0.1f);
                    if (i != 1) s.Rod(c, d, 0.009f, 0.005f, Ink.OldBone, 5, 0.1f);
                }
                Shred(s, V(-0.12f, 1.42f, 0.02f), V(-0.08f, 1.4f, 0.08f), V(-0.13f, 1.27f, 0.07f), skin, -0.05f, V(-1, 0, 1));
                Shred(s, V(-0.13f, 1.64f, -0.03f), V(-0.12f, 1.62f, 0.04f), V(-0.17f, 1.5f, 0.02f), skin, 0, V(-1, 0, 0));
            }
        }

        void Arm(Shape s, int limb, Ink skin, Ink dirt, bool stump, bool torn)
        {
            bool arm = limb < 2;
            int first = First(limb), side = Side(limb);
            Vector3 top = Place(first), joint = Place(first + 1), wrist = Place(first + 2), knuckles = Place(first + 3);
            s.Group = 2 + limb;
            s.At(V(top.x, 0, top.z));
            s.Bones = Along(limb);
            float t = top.y, j = joint.y, w = wrist.y, k = arm ? 1 : 1.24f;
            Ring O(float y, float r, float shade = 0, float front = 1, float back = 1) => new Ring(y, r * k, r * k * front, r * k * back, 0, shade);
            s.Loft(8, skin, Upward(O(t + 0.045f, 0.01f), O(t + 0.034f, 0.03f), O(t, 0.043f, 0.05f), O(t - 0.05f, 0.036f, -0.08f), O(t - 0.14f, 0.031f, 0, arm ? 1 : 1.2f, 1.15f), O(j + 0.09f, 0.024f, -0.1f), O(j + 0.035f, 0.029f),
                O(j, 0.036f, 0.1f, arm ? 0.85f : 1.15f, arm ? 1.25f : 0.85f), O(j - 0.035f, 0.029f, -0.05f)), false, 0, 2, p => new Vector4(0, 0, 0, Stain(p + top)));
            s.Loft(8, dirt, Upward(O(j - 0.03f, 0.029f, -0.02f), O(j - 0.1f, 0.03f, 0.04f, 0.9f, arm ? 1 : 1.35f), O(j - 0.2f, 0.024f, -0.05f), O(w + 0.08f, 0.018f, -0.12f), O(w + 0.02f, 0.021f), O(w - 0.01f, 0.018f, -0.1f)), false, 0, 2, p => new Vector4(0, 0, 0, Stain(p + top)));
            // Bare bone along the forearm.
            s.On(first + 1);
            if (s.Fine) s.Rod(V(0, j - 0.03f, (arm ? -1 : 1) * 0.022f * k), V(0, w + 0.03f, (arm ? -1 : 1) * 0.013f * k), 0.012f, 0.008f, torn ? Ink.OldBone : skin, 4, 0.12f);
            s.On(first + 2);
            if (stump)
            {
                // The hand is gone. It walks on the bones.
                s.Ball(V(0, w - 0.005f, 0), V(0.027f, 0.03f, 0.026f), Ink.Gore, -90, 7, 4);
                s.Rod(V(0.008f, w, 0.004f), V(0.012f, knuckles.y - 0.012f, 0), 0.011f, 0.006f, Ink.OldBone, 5, 0.1f);
                s.Rod(V(-0.01f, w, -0.004f), V(-0.02f, knuckles.y + 0.02f, 0.004f), 0.009f, 0.003f, Ink.OldBone, 5, 0.1f);
                for (int i = 0; i < 3; i++) Shred(s, V(-0.02f + i * 0.014f, w + 0.02f, 0.02f), V(0.0f + i * 0.014f, w + 0.02f, 0.02f), V(-0.02f + i * 0.02f, w - 0.055f - i * 0.012f, 0.026f), dirt, 0, V(0, 0, 1));
                s.AtFeet();
                return;
            }
            Hand(s, w, knuckles.y, arm ? 1 : 0.8f, arm ? 4 : 3, side, arm, dirt, first);
            s.AtFeet();
        }

        /// Long fingers that stand like spider legs, with claws.
        static void Hand(Shape s, float wrist, float knuckles, float size, int fingers, int side, bool thumb, Ink skin, int first)
        {
            float wide = 0.036f * size;
            s.Loft(7, skin, new[] { new Ring(knuckles - 0.016f, 0.0005f, 0.0005f, 0.0005f), new Ring(knuckles - 0.008f, wide * 0.8f, 0.01f, 0.01f), new Ring(knuckles + 0.008f, wide, 0.015f, 0.013f, 0, 0.05f), new Ring(Mathf.Lerp(knuckles, wrist, 0.55f), wide * 0.72f, 0.015f, 0.014f, 0, -0.04f), new Ring(wrist + 0.008f, 0.02f, 0.018f, 0.018f) }, false, 0, 2.6f);
            s.On(first + 3);
            if (!s.Fine) fingers--;
            for (int i = 0; i < fingers; i++)
            {
                float u = fingers > 1 ? i / (fingers - 1f) * 2 - 1 : 0, spread = u * 0.42f, longer = size * (1 - 0.16f * u * u) * (thumb ? 1 : 0.72f);
                Vector3 way = V(Mathf.Sin(spread), -Mathf.Cos(spread), 0), root = V(u * wide * 0.85f, knuckles, 0);
                Vector3 knee = root + way * (0.075f * longer) + V(0, 0, 0.028f), tip = root + way * (0.145f * longer) + V(0, 0, 0.004f);
                s.Rod(root, knee, 0.0095f, 0.0085f, skin, 5, 0.04f);
                s.Rod(knee, tip, 0.0085f, 0.006f, skin, 4, -0.02f);
                Spike(s, tip - way * 0.004f + V(0, 0, 0.002f), tip + way * (0.045f * size) - V(0, 0, 0.016f), 0.0075f, Ink.Claw, 0.1f, 4);
            }
            if (!thumb) return;
            Vector3 from = V(-side * wide * 0.8f, Mathf.Lerp(knuckles, wrist, 0.4f), 0), bent = from + V(-side * 0.04f, -0.035f, 0.012f), end = bent + V(-side * 0.012f, -0.04f, -0.012f);
            s.Rod(from, bent, 0.0095f, 0.008f, skin, 4);
            Spike(s, bent, end, 0.008f, Ink.Claw, 0.1f, 4);
        }

        void Skull(Shape s, Ink skin, int variant)
        {
            Vector3 at = Place(Head);
            s.Group = 8;
            s.On(Head);
            s.At(at);
            // A long skull with hollow cheeks. The eyes are two holes.
            s.Loft(14, skin, new[] { new Ring(-0.004f, 0.026f, 0.07f, 0.03f, 0, -0.35f), new Ring(0.008f, 0.043f, 0.086f, 0.055f, 0, -0.05f), new Ring(0.03f, 0.047f, 0.087f, 0.075f, 0, -0.05f), new Ring(0.052f, 0.06f, 0.085f, 0.09f, 0, 0.08f), new Ring(0.08f, 0.056f, 0.074f, 0.104f, 0, -0.1f),
                new Ring(0.107f, 0.064f, 0.09f, 0.116f, 0, 0.12f), new Ring(0.14f, 0.065f, 0.082f, 0.126f), new Ring(0.18f, 0.056f, 0.062f, 0.108f), new Ring(0.21f, 0.035f, 0.036f, 0.07f), new Ring(0.222f, 0.0005f, 0.0005f, 0.0005f, -0.018f) }, false, 0, 2.3f, p =>
            {
                float x = Mathf.Abs(p.x), hollow = p.z > 0 ? Part(0.026f, 0.004f, Mathf.Abs(p.y - 0.08f)) * Part(0.026f, 0.004f, Mathf.Abs(x - 0.03f)) : 0, cheek = p.z > 0 ? Part(0.02f, 0, Mathf.Abs(p.y - 0.028f)) * Part(0.02f, 0.045f, x) : 0;
                return new Vector4(-Mathf.Sign(p.x) * 0.008f * cheek, 0, -0.02f * hollow, -0.45f * hollow - 0.25f * cheek + 0.55f * Stain(p));
            });
            for (int side = -1; side <= 1; side += 2)
            {
                s.Ball(V(side * 0.03f, 0.08f, 0.061f), V(0.02f, 0.021f, 0.017f), Ink.Maw, -90, 8, 5, -0.3f);
                s.Box(V(side * 0.0075f, 0.045f, 0.0865f), V(0.007f, 0.022f, 0.008f), Ink.Maw, Quaternion.Euler(0, 0, side * 14), -0.3f);
                // The corners of the mouth are torn back to the ears.
                int corner = side;
                s.Bones = p => p.y > at.y ? (Head, Head, 0) : (Jaw, Jaw, 0);
                foreach (int face in new[] { 1, -1 })
                {
                    s.Facet(V(corner * face, 0, 0), Ink.Gore, face < 0 ? -0.3f : 0, V(side * 0.043f, 0.014f, 0.055f), V(side * 0.045f, -0.016f, 0.05f), V(side * 0.047f, -0.016f, 0.02f), V(side * 0.046f, 0.016f, 0.022f));
                    s.Facet(V(corner * face, 0, 0), Ink.Gore, face < 0 ? -0.3f : -0.1f, V(side * 0.046f, 0.016f, 0.012f), V(side * 0.047f, -0.014f, 0.012f), V(side * 0.046f, -0.012f, -0.012f), V(side * 0.045f, 0.018f, -0.014f));
                }
                s.On(Head);
            }
            s.Ball(V(0, 0.002f, 0.03f), V(0.037f, 0.014f, 0.045f), Ink.Maw, -90, 8, 4, -0.3f); // the roof of the mouth
            if (variant == 1)
            {
                // Its skull is cracked open.
                s.Ball(V(0.03f, 0.185f, 0.02f), V(0.032f, 0.026f, 0.036f), Ink.Gore, -90, 7, 4, -0.15f);
                for (int i = 0; i < (s.Fine ? 6 : 3); i++) { float a = i * 1.05f; Spike(s, V(0.03f + Mathf.Sin(a) * 0.03f, 0.186f, 0.02f + Mathf.Cos(a) * 0.034f), V(0.03f + Mathf.Sin(a) * 0.026f, 0.225f + i % 2 * 0.012f, 0.02f + Mathf.Cos(a) * 0.03f), 0.013f, Ink.OldBone, 0.05f, 4); }
            }
            Teeth(s, V(0, 0.004f, 0.016f), 0.037f, 0.066f, -1, s.Fine ? 13 : 5);

            s.On(Jaw);
            s.Loft(10, skin, new[] { new Ring(-0.062f, 0.0005f, 0.0005f, 0.0005f, 0.062f, -0.2f), new Ring(-0.05f, 0.027f, 0.086f, 0.0f, 0, -0.1f), new Ring(-0.032f, 0.04f, 0.09f, 0.012f), new Ring(-0.018f, 0.043f, 0.085f, 0.022f, 0, 0.04f), new Ring(-0.013f, 0.03f, 0.06f, 0.012f, 0, -0.4f) }, false, 0, 2.2f);
            s.Ball(V(0, -0.016f, 0.036f), V(0.034f, 0.008f, 0.042f), Ink.Maw, 0, 8, 3, -0.2f);
            s.Ball(V(0, -0.013f, 0.04f), V(0.013f, 0.01f, 0.034f), Ink.Gore, 0, 6, 3); // tongue
            Teeth(s, V(0, -0.017f, 0.014f), 0.035f, 0.062f, 1, s.Fine ? 11 : 4);
            s.AtFeet();
        }

        static void Teeth(Shape s, Vector3 middle, float wide, float ahead, int up, int count)
        {
            for (int i = 0; i < count; i++)
            {
                float a = Mathf.Lerp(-1.75f, 1.75f, i / (count - 1f)), sin = Mathf.Sin(a), cos = Mathf.Cos(a), high = 0.017f + 0.016f * Mathf.Abs(Mathf.Sin(i * 5.1f + up));
                var root = middle + V(sin * wide, 0, cos * ahead);
                Spike(s, root, root + V(sin * 0.004f, up * high, cos * 0.004f), s.Fine ? 0.0056f : 0.009f, Ink.OldBone, 0.15f);
            }
        }

        void Rags(Shape s, int variant)
        {
            Vector3 head = Place(Head);
            s.Group = 9;
            if (variant != 1)
            {
                // Sparse, long, wet hair.
                float top = Place(Hair).y;
                s.Bones = p => (Head, Hair, Part(top + 0.01f, top - 0.1f, p.y) * 0.9f);
                int strands = s.Fine ? variant == 0 ? 24 : 13 : variant == 0 ? 9 : 5;
                for (int i = 0; i < strands; i++)
                {
                    float a = 0.75f + (Mathf.PI * 2 - 1.5f) * i / (strands - 1f), sin = Mathf.Sin(a), cos = Mathf.Cos(a), length = 0.2f + 0.17f * Mathf.Abs(Mathf.Sin(i * 3.7f));
                    if (variant == 0 && (i == 1 || i == strands - 3)) length = 0.34f;
                    Vector3 root = head + V(sin * 0.034f, 0.188f, cos * 0.044f - 0.024f), side = V(cos, 0, -sin) * 0.013f, over = head + V(sin * 0.07f, 0.125f, cos * 0.095f - 0.022f), end = over + V(sin * 0.02f, -length, cos * 0.015f);
                    foreach (int face in new[] { 1, -1 }) s.Facet(V(sin, 0.4f, cos) * face, Ink.Black, -0.1f, root - side * 0.4f, root + side * 0.4f, over + side, over - side);
                    Shred(s, over - side, over + side, end, Ink.Black, -0.12f, V(sin, 0, cos));
                }
            }
            // What is left of its clothes.
            float belt = Place(Hips).y + 0.045f;
            s.Bones = p => (Hips, Rag, Part(belt - 0.03f, belt - 0.14f, p.y));
            s.Loft(12, Ink.Rope, new[] { new Ring(belt - 0.012f, 0.11f, 0.058f, 0.08f), new Ring(belt, 0.117f, 0.065f, 0.087f), new Ring(belt + 0.012f, 0.11f, 0.058f, 0.08f) });
            int strips = s.Fine ? 11 : 6;
            for (int i = 0; i < strips; i++)
            {
                float a = i * Mathf.PI * 2 / strips + 0.2f, sin = Mathf.Sin(a), cos = Mathf.Cos(a), length = 0.17f + 0.2f * Mathf.Abs(Mathf.Sin(i * 2.3f + variant)), wide = 0.034f;
                Vector3 root = V(sin * 0.113f, belt, cos * (cos > 0 ? 0.062f : 0.085f)), side = V(cos, 0, -sin) * wide;
                Shred(s, root - side, root + side, root + V(sin * 0.05f, -length, cos * 0.05f), variant == 2 ? Ink.DarkRag : Ink.Rag, i % 2 * -0.08f, V(sin, 0, cos));
            }
        }

        // ---------------------------------------------------------------- Movement

        protected override float Span => 0.78f;
        protected override float RiseTime => 0.95f;
        protected override bool Creeps => true;
        protected override void Stance(ref Pose p, float k) { Raise(ref p, k); p.hips.y += 0.2f * k; }

        public override float Impact(CreatureMove move)
        {
            if (move > CreatureMove.Down) return NewImpact(move);
            switch (move)
            {
                case CreatureMove.Attack: return 0.42f;
                case CreatureMove.Heavy: return 0.82f;
                case CreatureMove.Scream: return 0.4f;
                case CreatureMove.Emerge: return 0.75f;
                default: return 0.1f;
            }
        }

        public override float Length(CreatureMove move)
        {
            if (move > CreatureMove.Down) return NewLength(move);
            switch (move)
            {
                case CreatureMove.Attack: return 1;
                case CreatureMove.Heavy: return 1.6f;
                case CreatureMove.Scream: return 1.5f;
                case CreatureMove.Emerge: return 1.2f;
                case CreatureMove.Hit: return 0.55f;
                case CreatureMove.Down: return 1.9f;
                default: return 1.7f;
            }
        }

        public override void Step(float dt, in CreatureNow now)
        {
            if (dt <= 0) return;
            if (Sense(dt, now)) { habit = None; if (now.move == CreatureMove.Die) flat = reel.way.y < -0.35f || (reel.force < 1.2f && Next() < 0.4f); }
            bool hunting = now.mood == CreatureMood.Hunt, busy = now.time >= 0 || now.hidden > 0 || now.mannered > 0.1f;
            run = Mathf.Lerp(run, Mathf.InverseLerp(2.2f, 5.5f, speed), Follow(9, dt));
            coil = Mathf.Lerp(coil, hunting && !busy ? 1 : 0, Follow(4, dt));
            sway.Pull(Vector3.Dot(slow - velocity, Vector3.forward), 90, 13, dt);
            Habits(dt, busy, hunting);

            var p = Usual(dt);
            if (habit != None) Habit(ref p);
            if (now.mannered > 0) Behave(ref p, now.manner, now.mannered);
            if (now.hidden > 0) Hide(ref p, now.hidden);
            if (now.time >= 0) Perform(ref p, now.move, now.time);

            Gait(dt, p, 0, Mathf.Lerp(0.62f, 0.33f, run), 1.45f + 0.28f * speed, Mathf.Lerp(0.09f, 0.17f, run));
            var ahead = new Vector2(0, 4 + 8 * Mathf.Sin(clock * 0.7f));
            Gaze(dt, now.looks && now.dead <= 0, ahead, busy || hunting ? 15 : 10, 105);
            Show(dt, ref p, 1, 52, 48);
            Hang(dt, now.dead);
        }

        /// Creeps, runs or stands. Everything is measured from the ground below its middle.
        Pose Usual(float dt)
        {
            float round = phase * Mathf.PI * 2, creep = moving * (1 - run), still = 1 - moving, breath = Mathf.Sin(clock * 3.1f) * still;
            float snake = Mathf.Sin(round) * creep, bound = Mathf.Sin(round + 0.6f) * run, up = Mathf.Cos(round + 0.6f) * run;
            // Legs in a creeping cross, then hands together and feet together in a bound.
            paws[ArmL].offset = 0; paws[ArmR].offset = Mathf.Lerp(0.5f, 0.12f, run); paws[LegL].offset = Mathf.Lerp(0.54f, 0.5f, run); paws[LegR].offset = Mathf.Lerp(0.04f, 0.63f, run);
            float wide = 0.36f - 0.12f * run - 0.03f * creep;
            for (int i = 0; i < 4; i++) paws[i].home = i < 2 ? V(Side(i) * wide, 0, 0.36f + Swing * run) : V(Side(i) * (wide - 0.02f), 0, -0.27f - 0.06f * run);

            float push = Mathf.Clamp(sway.at, -2.5f, 2.5f);
            var p = new Pose
            {
                gaze = 1,
                hips = V(0.025f * snake, 0.4f + 0.05f * creep + 0.13f * run + 0.05f * up - 0.05f * coil * still + 0.004f * breath, -0.27f - 0.02f * push),
                hipTurn = V(89 + 15 * bound + 5 * coil * still + 3 * push, -13 * snake, 0),
                chestTurn = V(83 - 17 * bound + 1.5f * breath + 9 * coil * still + 4 * push, 13 * snake + 9 * twitch.at, 0),
                hipSpin = 9 * Mathf.Cos(round) * creep, chestSpin = -10 * Mathf.Cos(round) * creep + twitch.at * 10,
                head = V(-4 * run + 5 * bound + 2 * breath, twitch.at * 26, roll.at),
                jaw = 5 + 2 * breath + 14 * coil + 12 * run + 5 * coil * Mathf.Sin(clock * 21),
            };
            p.armL.bend = V(-0.75f, 1, -0.55f); p.armR.bend = V(0.75f, 1, -0.55f);
            p.legL.bend = V(-0.8f, 1, -0.25f); p.legR.bend = V(0.8f, 1, -0.25f);
            // In a bound the joints work below the back.
            float under = 0.8f * run;
            p.armL.bend.y -= under; p.armR.bend.y -= under; p.legL.bend.y -= under; p.legR.bend.y -= under;
            p.legL.bend.z += 0.9f * run; p.legR.bend.z += 0.9f * run;
            return p;
        }

        // ---------------------------------------------------------------- Habits: what makes it look wrong

        void Habits(float dt, bool busy, bool hunting)
        {
            // Twitches run through it at any time.
            if (clock > twitchAt)
            {
                twitchAt = clock + (Next() < 0.35f ? Next(0.09f, 0.2f) : Next(0.7f, hunting ? 1.8f : 3.4f));
                twitch.speed += Next(9, 20) * (Next() < 0.5f ? -1 : 1);
            }
            twitch.Pull(0, 420, 19, dt);
            quiver = Mathf.Max(0, quiver - dt * 2.5f);

            if (busy) { habit = None; tiltTo = 0; }
            else if (habit != None)
            {
                habitTime += dt;
                if (habitTime > habitLength || habit != Tilt && speed > 0.5f) { habit = None; tiltTo = 0; habitAt = clock + (hunting ? Next(0.6f, 2) : Next(1, 4.5f)); }
            }
            else if (clock > habitAt)
            {
                float r = Next();
                habitTime = 0;
                if (r < 0.5f || speed > 0.5f)
                {
                    habit = Tilt;
                    habitLength = Next(0.5f, 1.9f);
                    tiltTo = Next(55, speed > 2 ? 60 : 118) * (Next() < 0.5f ? -1 : 1);
                }
                else if (r < 0.7f) { habit = Rear; habitLength = Next(1.5f, 2.9f); }
                else if (r < 0.88f) { habit = Sniff; habitLength = Next(1.4f, 2.6f); }
                else { habit = Shudder; habitLength = 0.7f; quiver = 1.4f; }
            }
            // The head turns in jerks: it stops on the way.
            float to = habit == Tilt && habitTime < 0.22f && habitLength > 1 ? tiltTo * 0.45f : tiltTo;
            roll.Pull(to, 330, 21, dt);
        }

        void Habit(ref Pose p)
        {
            float t = habitTime, l = habitLength, k, s;
            switch (habit)
            {
                case Rear:
                    k = Bump(0, 0.42f, l - 0.4f, l, t);
                    Raise(ref p, k);
                    p.head.y += 38 * k * Mathf.Sin(Mathf.Floor(t * 2.6f) * 2.1f);
                    break;
                case Sniff:
                    k = Bump(0, 0.35f, l - 0.35f, l, t); s = Mathf.Sin(t * 4.4f);
                    p.gaze = 1 - k;
                    p.head += V(38, 30 * s, 24 * s) * k;
                    p.chestTurn += V(12, 10 * s, 0) * k;
                    p.hips.y += 0.05f * k;
                    break;
                case Shudder:
                    s = Mathf.Sin(t * 47) * Mathf.Min(1, quiver);
                    p.chestSpin += 7 * s; p.head.y += 13 * s; p.head.z += 16 * s; p.hips.y -= 0.02f * quiver;
                    break;
            }
        }

        /// On its hind legs, hands hanging before its chest.
        void Raise(ref Pose p, float k)
        {
            float w = Mathf.Sin(clock * 1.9f);
            p.hips = Vector3.Lerp(p.hips, V(0.02f * w, 0.38f, -0.2f), k);
            p.hipTurn = Vector3.Lerp(p.hipTurn, V(30, 0, 3 * w), k);
            p.chestTurn = Vector3.Lerp(p.chestTurn, V(6 + 3 * w, 0, -4 * w), k);
            p.head.x -= 6 * k;
            float up = Ease(0.15f, 0.9f, k);
            p.armL.To(new Limb(-0.17f, -0.06f + 0.02f * w, 0.33f, -1, -0.1f, -0.5f, 78, 32), up);
            p.armR.To(new Limb(0.2f, -0.12f - 0.02f * w, 0.29f, 1, -0.1f, -0.5f, 66, 45), up);
        }

        /// Pressed flat to the ground, the chin in the dirt, elbows and knees out to the sides.
        void Hide(ref Pose p, float hidden)
        {
            float trunk = Ease(0, 0.8f, hidden), low = Ease(0.25f, 1, hidden), breath = Mathf.Sin(clock * 1.3f);
            for (int i = 0; i < 4; i++) paws[i].home = Vector3.Lerp(paws[i].home, i < 2 ? V(Side(i) * 0.6f, 0, 0.5f) : V(Side(i) * 0.6f, 0, -0.58f), trunk);
            p.hips = Vector3.Lerp(p.hips, V(0, 0.135f, -0.3f), trunk);
            p.hipTurn = Vector3.Lerp(p.hipTurn, V(89, 0, 0), trunk);
            p.chestTurn = Vector3.Lerp(p.chestTurn, V(91 + breath, 0, 0), trunk);
            p.hipSpin *= 1 - trunk; p.chestSpin *= 1 - trunk;
            p.gaze = Mathf.Lerp(p.gaze, 0.35f, low);
            p.head = Vector3.Lerp(p.head, V(14, 0, 9), low);
            p.jaw = Mathf.Lerp(p.jaw, 2, low);
            p.armL.bend = Vector3.Lerp(p.armL.bend, V(-0.3f, 0.2f, -1), low); p.armR.bend = Vector3.Lerp(p.armR.bend, V(0.3f, 0.2f, -1), low);
            p.legL.bend = Vector3.Lerp(p.legL.bend, V(-0.3f, 0.2f, 1), low); p.legR.bend = Vector3.Lerp(p.legR.bend, V(0.3f, 0.2f, 1), low);
        }

        // ---------------------------------------------------------------- Moves

        void Perform(ref Pose p, CreatureMove move, float t)
        {
            switch (move)
            {
                case CreatureMove.Emerge: Emerge(ref p, t); break;
                case CreatureMove.Attack: Leap(ref p, t); break;
                case CreatureMove.Heavy: Pounce(ref p, t); break;
                case CreatureMove.Scream: Scream(ref p, t); break;
                case CreatureMove.Hit: Hit(ref p, t); break;
                case CreatureMove.Down: float over = t / Length(move); Die(ref p, 0.52f * Ease(0, 0.42f, over) * (1 - Ease(0.6f, 0.97f, over))); break;
                case CreatureMove.Die: if (flat) Drop(ref p, t / Length(CreatureMove.Die)); else Die(ref p, t / Length(CreatureMove.Die)); break;
                default: Blow(ref p, move, t); break;
            }
        }
        bool flat;

        /// What it does when nobody is near.
        void Behave(ref Pose p, Manner manner, float k)
        {
            float t = clock, s, pull;
            switch (manner)
            {
                case Manner.Sleep:
                    Hide(ref p, 0.93f * k);
                    p.head += V(0, 34 * side, 40 * side) * k;
                    p.hips.y += 0.02f * Mathf.Sin(t * 1.1f) * k;
                    break;
                case Manner.Sit:
                case Manner.Squat:
                case Manner.Lean:
                    Raise(ref p, k);
                    p.hips.y -= 0.07f * k;
                    p.head += V(12 * Mathf.Sin(t * 0.5f), 42 * Mathf.Sin(Mathf.Floor(t * 0.7f) * 2.1f), 0) * k;
                    break;
                case Manner.Scratch:
                    Raise(ref p, 0.9f * k);
                    s = Mathf.Sin(t * 21) * Mathf.Clamp01(Mathf.Sin(t * 1.4f) * 3);
                    p.head += V(14, -20 * side, 30 * side + 5 * s) * k;
                    var claw = new Limb(side * 0.14f, 0.2f + 0.04f * s, 0.14f, side, 0.6f, 0.1f, 40, 40 + 20 * s);
                    if (side < 0) p.armL.To(claw, k); else p.armR.To(claw, k);
                    break;
                case Manner.Feed:
                    // Bites, holds with one hand, and tears.
                    pull = Mathf.Clamp01(Mathf.Sin(t * 1.9f) * 2.5f); s = Mathf.Sin(t * 17) * pull;
                    p.gaze *= 1 - 0.9f * k;
                    p.hips.y += 0.05f * k;
                    p.chestTurn += V(17 - 11 * pull, 5 * s, 0) * k;
                    p.head += V(46 - 26 * pull, 13 * s, 22 * s) * k;
                    p.jaw = Mathf.Lerp(p.jaw, Mathf.Lerp(24 + 22 * Mathf.Abs(Mathf.Sin(t * 7)), 6, pull), k);
                    break;
                case Manner.Dig:
                    p.gaze *= 1 - 0.8f * k;
                    p.chestTurn.x += 13 * k;
                    p.head += V(34, 9 * Mathf.Sin(t * 2.3f), 0) * k;
                    for (int i = 0; i < 2; i++)
                    {
                        float a = t * 8.5f + i * Mathf.PI, x = Side(i);
                        var paw = new Limb(x * 0.11f, -0.36f + 0.11f * Mathf.Sin(a), 0.3f + 0.17f * Mathf.Cos(a), x, 0.7f, -0.4f, 20 + 26 * Mathf.Sin(a), 46);
                        if (i == 0) p.armL.To(paw, k); else p.armR.To(paw, k);
                    }
                    break;
                default:
                    p.hips.x += 0.04f * Mathf.Sin(t * 0.9f) * k;
                    p.chestTurn.x += 5 * Mathf.Sin(t * 0.7f) * k;
                    p.head.y += 24 * Mathf.Sin(t * 0.43f) * k;
                    break;
            }
        }

        /// Its limbs simply let go: it lies as it stood, all four stretched out, and one hand still opens and closes.
        void Drop(ref Pose p, float f)
        {
            float fall = Ease(0, 0.24f, f), jolt = Bump(0.2f, 0.26f, 0.26f, 0.36f, f), twitch = Bump(0.4f, 0.5f, 0.8f, 0.97f, f) * Mathf.Sin(f * 60);
            Hide(ref p, fall);
            p.hips.y += 0.05f * jolt;
            p.chestTurn += V(-7 * jolt, 16 * side * fall, 0);
            p.head = Vector3.Lerp(p.head, V(12, 64 * side, 8 * side), fall); p.loose = fall; p.gaze *= 1 - fall;
            p.head.y += 5 * twitch;
            p.jaw = Mathf.Lerp(p.jaw, 34, fall);
            var hand = new Limb(side * 0.3f, -0.1f, 0.62f, side, 0.4f, -0.2f, 0, 20 + 30 * twitch);
            if (side < 0) p.armL.To(hand, fall); else p.armR.To(hand, fall);
        }

        /// First only the head comes up and turns over, then it is on its hands and feet at once, too high, and shakes itself.
        void Emerge(ref Pose p, float t)
        {
            float head = Bump(0, 0.18f, 0.5f, 0.75f, t), over = Bump(0.5f, 0.75f, 0.8f, 1.15f, t), shake = Bump(0.7f, 0.8f, 0.95f, 1.2f, t) * Mathf.Sin(t * 44);
            p.head += V(-24, 0, 85 * side) * head;
            p.jaw += 26 * head + 40 * over;
            p.hips.y += 0.13f * over;
            p.chestTurn.x -= 16 * over;
            p.chestSpin += 8 * shake; p.head.z += 18 * shake;
        }

        /// Where a claw strikes, as seen from the chest.
        Vector3 Mark(float across, float reach, float highest)
        {
            Vector3 d = target - chest;
            d.y = Mathf.Clamp(d.y, -0.3f, highest);
            d.x = Mathf.Clamp(d.x, -0.6f, 0.6f);
            d.z = Mathf.Max(d.z, 0.35f);
            d = d.normalized * reach;
            d.x += across;
            return d;
        }

        /// Ducks, leaps up at its victim, claws down with both hands and bites.
        void Leap(ref Pose p, float t)
        {
            float duck = Ease(0, 0.2f, t) * (1 - Ease(0.22f, 0.32f, t)), leap = Bump(0.21f, 0.4f, 0.52f, 0.86f, t), land = Bump(0.62f, 0.76f, 0.8f, 1, t);
            p.hips += V(0, -0.15f * duck + 0.27f * leap - 0.05f * land, -0.13f * duck + 0.55f * leap);
            p.hipTurn = Vector3.Lerp(p.hipTurn + V(-5 * duck, 0, 0), V(50, 0, 0), leap);
            p.chestTurn = Vector3.Lerp(p.chestTurn + V(7 * duck + 8 * land, 0, 0), V(52 + 20 * Ease(0.4f, 0.55f, t), 12 * side, 0), leap);
            p.head.x += -14 * duck + 16 * Bump(0.36f, 0.45f, 0.5f, 0.7f, t);
            p.head.z += 24 * side * Bump(0.42f, 0.5f, 0.55f, 0.8f, t);
            p.jaw = Mathf.Lerp(p.jaw, 66, Ease(0.12f, 0.34f, t) * (1 - Ease(0.42f, 0.48f, t)));
            p.jaw *= 1 - 0.9f * Bump(0.43f, 0.48f, 0.55f, 0.75f, t);
            for (int i = 0; i < 2; i++)
            {
                float late = Side(i) == side ? 0 : 0.045f, x = Side(i);
                var claw = new Limb(x * 0.38f, 0.34f, 0.3f, x, -0.2f, -0.6f, 26, 6);
                var hit = new Limb(0, 0, 0, x, 0.5f, -0.4f, 22, 8) { at = Mark(x * 0.09f, 0.78f, 0.35f) };
                claw.To(hit, Ease(0.29f + late, 0.42f + late, t));
                claw.To(new Limb(-x * 0.06f, -0.45f, 0.42f, x, 0.6f, -0.4f, 40, 55), Ease(0.43f + late, 0.6f + late, t));
                float k = Ease(0.1f + late, 0.25f, t) * (1 - Ease(0.6f, 0.78f + late, t));
                if (i == 0) p.armL.To(claw, k); else p.armR.To(claw, k);
            }
        }

        /// Stands up, screams, throws itself down on its victim and tears at it.
        void Pounce(ref Pose p, float t)
        {
            float up = Bump(0, 0.34f, 0.62f, 0.8f, t), down = Bump(0.62f, 0.82f, 1.15f, 1.5f, t), tear = Bump(0.84f, 0.9f, 1.1f, 1.2f, t), s = Mathf.Sin(t * 27);
            Raise(ref p, up);
            p.hips += V(0, 0.36f, 0.06f) * up;
            p.chestTurn.x -= 14 * up;
            p.hips += V(0, -0.1f, 0.38f) * down;
            p.chestTurn = Vector3.Lerp(p.chestTurn, V(74, 9 * s * tear, 0), down);
            p.hipTurn = Vector3.Lerp(p.hipTurn, V(66, 0, 0), down);
            p.head += V(-12 * up + 20 * down, 22 * s * tear, 34 * s * tear);
            p.jaw = Mathf.Lerp(p.jaw, 74 * (1 - 0.85f * Ease(0.82f, 0.88f, t)) + 22 * tear * Mathf.Abs(s), Bump(0.1f, 0.3f, 1.2f, 1.5f, t));
            for (int i = 0; i < 2; i++)
            {
                float x = Side(i);
                var claw = new Limb(x * 0.46f, 0.4f, 0.24f, x, -0.4f, -0.5f, 38, 10);
                var hit = new Limb(0, 0, 0, x, 0.7f, -0.3f, 30, 22) { at = Mark(x * 0.12f, 0.8f, -0.12f) + V(0, -0.06f, 0.05f * s * x) * tear };
                claw.To(hit, Ease(0.64f, 0.82f, t));
                float k = Bump(0.05f, 0.3f, 1.15f, 1.42f, t);
                if (i == 0) p.armL.To(claw, k); else p.armR.To(claw, k);
            }
        }

        /// Pushes its chest up on straight arms, the jaw falls too far.
        void Scream(ref Pose p, float t)
        {
            float draw = Bump(0, 0.18f, 0.2f, 0.36f, t), k = Bump(0.2f, 0.4f, 1.1f, 1.45f, t), s = Mathf.Sin(t * 39) * k;
            p.hips += V(0, -0.06f * draw - 0.1f * k, 0);
            p.hipTurn.x += -16 * k;
            p.chestTurn += V(14 * draw - 40 * k, 0, 2 * s);
            p.gaze = 1 - 0.4f * k;
            p.head += V(24 * draw - 16 * k + 2 * s, 3 * s, 12 * side * k + 5 * s);
            p.jaw = Mathf.Lerp(p.jaw, 82 + 5 * s, k);
        }

        void Hit(ref Pose p, float t)
        {
            float k = 0.4f * Bump(0, 0.07f, 0.13f, 0.52f, t);
            p.hips += V(0.09f * side, -0.13f, -0.12f) * k;
            p.chestTurn += V(-10, 26 * side, 0) * k;
            p.chestSpin += 30 * side * k;
            p.head += V(-26, -44 * side, 48 * side) * (0.4f * Bump(0.02f, 0.11f, 0.2f, 0.55f, t));
            p.jaw += 42 * k;
            var held = new Limb(-0.2f * side, -0.1f, 0.4f, -side, 0.6f, -0.4f, 40, 60);
            if (side > 0) p.armL.To(held, k); else p.armR.To(held, k);
        }

        /// Is thrown up, falls on its back, kicks and curls up like a dead spider.
        void Die(ref Pose p, float f)
        {
            float rear = Bump(0, 0.16f, 0.22f, 0.45f, f), over = Ease(0.17f, 0.46f, f), curl = Ease(0.5f, 0.97f, f), kick = Bump(0.38f, 0.46f, 0.6f, 0.86f, f) * Mathf.Sin(f * 46), bounce = Bump(0.42f, 0.5f, 0.5f, 0.6f, f), spin = 168 * side * over;
            p.hips = Vector3.Lerp(p.hips, V(0.16f * side, 0.118f, -0.24f), over) + V(0, 0.3f * rear + 0.035f * bounce, 0);
            p.hipTurn = Vector3.Lerp(p.hipTurn, V(90 - 5 * curl, 12 * side, 0), Mathf.Max(over, rear)) - V(34 * rear, 0, 0);
            p.chestTurn = Vector3.Lerp(p.chestTurn, V(90 + 7 * curl, -9 * side, 0), Mathf.Max(over, rear)) - V(52 * rear, 0, 0);
            p.hipSpin = Mathf.Lerp(p.hipSpin, spin * 0.96f, over); p.chestSpin = Mathf.Lerp(p.chestSpin, spin, over);
            p.gaze = 1 - over; p.loose = over;
            p.head = Vector3.Lerp(p.head + V(-30 * rear, 0, 0), V(6 - 10 * bounce, 58 * side + 6 * kick, 0), over);
            p.jaw = Mathf.Lerp(p.jaw, Mathf.Lerp(70, 38, curl), Ease(0, 0.12f, f));

            var turn = Turn(p.chestTurn, p.chestSpin);
            float free = Ease(0.06f, 0.24f, f);
            for (int i = 0; i < 4; i++)
            {
                float x = Side(i), k = i % 3 == 0 ? kick : -kick, own = i * 0.07f;
                Vector3 thrown = i < 2 ? V(x * 0.4f, 0.32f, 0.42f) : V(x * 0.34f, -0.45f, 0.42f), end = i < 2 ? V(x * (0.05f + own), 0.05f + own, 0.27f) : V(x * (0.02f + own * 0.6f), 0.04f, 0.36f - own * 0.4f);
                var limb = new Limb { free = 1, at = turn * (Vector3.Lerp(thrown, end, curl) + V(0, 0.12f, 0.05f) * k), bend = turn * (i < 2 ? V(x, -0.7f, 0.35f) : V(x * 0.7f, 0.4f, 1)), wrist = Mathf.Lerp(-10, 72, curl), curl = Mathf.Lerp(-10, 85, curl) };
                if (i == ArmL) p.armL.To(limb, free); else if (i == ArmR) p.armR.To(limb, free); else if (i == LegL) p.legL.To(limb, free); else p.legR.To(limb, free);
            }
        }

        /// Hair and rags hang down, whatever the body does, and swing after it.
        void Hang(float dt, float dead)
        {
            hairSide.Pull(Mathf.Clamp(velocity.x * 5 - turning * 0.06f, -40, 40), 60, 6, dt);
            hairBack.Pull(Mathf.Clamp(slow.z * 9 + (velocity.z - slow.z) * 14, -30, 62), 70, 7, dt);
            rag.Pull(Mathf.Clamp(slow.z * 8, -20, 55) + 7 * Mathf.Sin(phase * 12.566f) * moving, 80, 6, dt);
            float falls = 1 - Ease(0.3f, 0.6f, dead);
            var down = Quaternion.Euler(hairBack.at, 0, hairSide.at);
            bones[Hair].localRotation = Quaternion.SlerpUnclamped(Quaternion.identity, Quaternion.Inverse(headTurn) * down, 0.75f * falls);
            bones[Rag].localRotation = Quaternion.SlerpUnclamped(Quaternion.identity, Quaternion.Inverse(hipsTurn) * Quaternion.Euler(rag.at, 0, hairSide.at * 0.5f), falls);
        }
    }
}
