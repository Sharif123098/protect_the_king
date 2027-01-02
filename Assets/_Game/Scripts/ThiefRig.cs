using UnityEngine;

namespace ProtectTheKing
{
    /// A man of the forest: a robber in rags, hooded, masked or bearded, with whatever he has found to strike with. He stands upright, walks and runs like a man, throws up his arm when he is hit, and drags the king away by the wrist.
    sealed class ThiefRig : UprightRig
    {
        enum Cover { Hood, Kerchief, Hat, Bald }
        enum Tool { Club, Knife, Hatchet, Cudgel, Staff }

        /// How one of the gang looks.
        readonly struct Look
        {
            public readonly Cover cover; public readonly Tool tool;
            public readonly Ink coat, legs, cloak, cloth, hair, skin; // cloth: hood, kerchief or hat
            public readonly bool cape, mask, beard, sack, rope;
            public readonly float wide, tall;
            public Look(Cover cover, Tool tool, Ink coat, Ink legs, Ink cloak, Ink cloth, Ink hair, Ink skin, bool cape, bool mask, bool beard, bool sack, bool rope, float wide, float tall)
            { this.cover = cover; this.tool = tool; this.coat = coat; this.legs = legs; this.cloak = cloak; this.cloth = cloth; this.hair = hair; this.skin = skin; this.cape = cape; this.mask = mask; this.beard = beard; this.sack = sack; this.rope = rope; this.wide = wide; this.tall = tall; }
        }

        static readonly Look[] looks =
        {
            new Look(Cover.Hood, Tool.Knife, Ink.Umber, Ink.DarkRag, Ink.DeepRed, Ink.DeepRed, Ink.Hair, Ink.Skin, true, true, false, false, true, 1, 1), // the one with the rope
            new Look(Cover.Kerchief, Tool.Club, Ink.Sack, Ink.Hide, Ink.Rag, Ink.Crimson, Ink.Red, Ink.Tan, false, false, true, false, false, 1.08f, 1.02f),
            new Look(Cover.Hood, Tool.Staff, Ink.DarkRag, Ink.Rag, Ink.Sack, Ink.Sack, Ink.Grey, Ink.Skin, true, false, true, false, false, 0.94f, 0.98f), // the beggar
            new Look(Cover.Hat, Tool.Hatchet, Ink.Rust, Ink.Umber, Ink.Leather, Ink.Leather, Ink.Black, Ink.Skin, false, true, false, false, true, 1, 1.05f),
            new Look(Cover.Bald, Tool.Cudgel, Ink.DeepRed, Ink.Hide, Ink.MattedFur, Ink.MattedFur, Ink.Black, Ink.Tan, true, false, true, false, false, 1.2f, 1.06f), // the strong one, a pelt over his shoulders
            new Look(Cover.Hood, Tool.Hatchet, Ink.Hide, Ink.Umber, Ink.Rust, Ink.Rust, Ink.Blond, Ink.Skin, true, false, false, true, false, 0.96f, 0.97f), // with the sack
            new Look(Cover.Kerchief, Tool.Knife, Ink.Sack, Ink.Umber, Ink.Rag, Ink.Crimson, Ink.Hair, Ink.Brown, false, true, false, false, true, 0.95f, 1.03f),
            new Look(Cover.Hat, Tool.Club, Ink.Hide, Ink.Rag, Ink.DeepRed, Ink.Straw, Ink.Grey, Ink.Skin, true, false, true, true, false, 1.04f, 1)
        };
        public static int Looks => looks.Length;

        float lean, aside, roll, stride, seed, run, eager, creep;
        Spring sway, cape, capeSide, skirt;

        public ThiefRig() : base(Chest, new Vector3(0, 0.2f, -0.09f)) => Fate(1); // the loose bone carries the cloak

        public override float Size(int variant) => looks[variant % looks.Length].tall;
        public override float Varies => 0.035f;
        /// A man's eyes do not glow.
        public override void Eyes(int variant, out int bone, out Vector3[] places, out float size, out Color colour) { bone = Head; places = System.Array.Empty<Vector3>(); size = 0.005f; colour = Color.black; }

        public override void Fate(uint dice)
        {
            Shuffle(dice);
            lean = Next(2, 9); aside = Next(-3, 3); roll = Next(0.6f, 1.4f); stride = Next(0.92f, 1.1f); seed = Next(0, 50);
            onBack = Next() < 0.5f; fell = Next() < 0.5f ? -1 : 1;
        }

        // ---------------------------------------------------------------- Shape

        System.Random lots;
        float R(float from, float to) => from + (to - from) * (float)lots.NextDouble();

        /// Mud and patches.
        static float Worn(Vector3 p) => 0.55f * (Mathf.PerlinNoise(p.x * 11 + p.z * 8 + 60, p.y * 9 + p.z * 6 + 60) - 0.5f);

        public override void Draw(Shape s, int variant)
        {
            ref readonly var look = ref looks[variant % looks.Length];
            lots = new System.Random(31 + variant);
            s.Tone = -0.06f;
            Body(s, look);
            for (int limb = 0; limb < 4; limb++) if (limb < 2) ArmShape(s, limb, look); else LegShape(s, limb, look);
            Face(s, look);
            Covers(s, look);
            Weapon(s, look.tool);
            if (look.cape) Cape(s, look);
            Bundle(s, look);
        }

        void Body(Shape s, in Look look)
        {
            float k = look.wide, deep = Mathf.Lerp(1, k, 0.8f);
            Ink coat = look.coat;
            s.Group = 1;
            s.Bones = Trunk;
            s.Loft(14, coat, new[]
            {
                new Ring(0.99f, 0.05f, 0.05f, 0.05f, 0, -0.2f), new Ring(1.03f, 0.137f * k, 0.098f * deep, 0.108f, 0, -0.08f), new Ring(1.12f, 0.138f * k, 0.1f * deep, 0.1f), new Ring(1.2f, 0.136f * k, 0.1f * deep, 0.088f, 0, -0.03f),
                new Ring(1.3f, 0.15f * k, 0.114f * deep, 0.096f), new Ring(1.4f, 0.166f * k, 0.12f * deep, 0.106f, 0, 0.03f), new Ring(1.49f, 0.177f * k, 0.114f * deep, 0.106f), new Ring(1.56f, 0.176f * k, 0.094f, 0.1f, 0, 0.03f),
                new Ring(1.605f, 0.13f * k, 0.072f, 0.086f), new Ring(1.635f, 0.074f, 0.056f, 0.066f, 0, 0.04f), new Ring(1.652f, 0.05f, 0.044f, 0.052f, 0, -0.2f), new Ring(1.657f, 0.01f, 0.01f, 0.01f, 0, -0.2f)
            }, false, 0, 2.3f, p => new Vector4(0, 0, 0, Worn(p) + 0.05f * Mathf.Sin(p.x * 48 + p.y * 17)));
            s.Loft(9, look.skin, new[] { new Ring(1.6f, 0.06f, 0.052f, 0.056f, 0, -0.1f), new Ring(1.66f, 0.052f, 0.048f, 0.052f, 0.002f, -0.1f), new Ring(1.71f, 0.05f, 0.046f, 0.05f, 0.01f, -0.14f), new Ring(1.765f, 0.052f, 0.05f, 0.056f, 0.018f, -0.12f) });
            // The coat is held by a belt, its skirts swing.
            s.Group = 9;
            s.On(Hips);
            s.Loft(12, Ink.Leather, new[] { new Ring(1.075f, 0.139f * k, 0.103f * deep, 0.108f), new Ring(1.085f, 0.147f * k, 0.111f * deep, 0.115f), new Ring(1.12f, 0.147f * k, 0.111f * deep, 0.112f), new Ring(1.13f, 0.139f * k, 0.103f * deep, 0.104f) });
            s.Box(V(0.012f, 1.102f, 0.112f * deep), V(0.045f, 0.045f, 0.012f), Ink.Iron);
            s.Bones = p => (Hips, Rag, Part(1.06f, 0.92f, p.y));
            float hem = 0.8f;
            s.Loft(14, coat, new[] { new Ring(hem, 0.19f * k, 0.155f, 0.165f, 0, -0.18f, 0.08f, 9), new Ring(0.92f, 0.172f * k, 0.136f, 0.145f, 0, -0.06f, 0.06f, 7), new Ring(1.03f, 0.15f * k, 0.115f * deep, 0.12f, 0, 0, 0.02f, 4), new Ring(1.09f, 0.14f * k, 0.104f * deep, 0.108f, 0, 0, 0, 3) }, true, 6, 2, p => new Vector4(0, 0, 0, Worn(p)), Ink.DarkRag);
            int strips = s.Fine ? 11 : 6;
            for (int i = 0; i < strips; i++)
            {
                float a = (0.4f + i * (Mathf.PI * 2 - 0.8f) / (strips - 1f)) + R(-0.12f, 0.12f), sin = Mathf.Sin(a), cos = Mathf.Cos(a);
                Vector3 root = V(sin * 0.186f * k, hem + 0.015f, cos * 0.157f), half = V(cos, 0, -sin) * 0.036f;
                Shred(s, root - half, root + half, root + V(sin * 0.02f, -R(0.05f, 0.14f), cos * 0.02f), coat, R(-0.25f, -0.08f), V(sin, 0, cos));
            }
            // Trousers close the gap between the legs.
            s.On(Hips);
            s.Loft(11, look.legs, new[] { new Ring(0.95f, 0.05f, 0.06f, 0.06f, 0, -0.2f), new Ring(1, 0.128f, 0.094f, 0.106f, 0, -0.08f), new Ring(1.06f, 0.134f, 0.096f, 0.104f) });
        }

        void ArmShape(Shape s, int limb, in Look look)
        {
            int first = First(limb), side = Side(limb);
            Vector3 top = Place(first), joint = Place(first + 1), wrist = Place(first + 2), knuckles = Place(first + 3);
            float t = top.y, j = joint.y, w = wrist.y, k = Mathf.Lerp(1, look.wide, 1.2f), palm = knuckles.y;
            s.Group = 2 + limb;
            s.At(V(top.x * Mathf.Lerp(1, look.wide, 0.6f), 0, top.z));
            s.Bones = Along(limb);
            Ring O(float y, float r, float shade = 0) => new Ring(y, r * k, r * k, r * k, 0, shade);
            s.Loft(9, look.coat, Upward(O(t + 0.036f, 0.012f), O(t + 0.024f, 0.046f), O(t - 0.03f, 0.062f, 0.04f), O(t - 0.12f, 0.055f), O(t - 0.22f, 0.05f, -0.05f), O(j + 0.01f, 0.05f, 0.02f), O(j - 0.08f, 0.047f), O(j - 0.17f, 0.041f, -0.03f), O(w + 0.035f, 0.04f, -0.04f), O(w + 0.03f, 0.025f, -0.35f)), false, 0, 2, p => new Vector4(0, 0, 0, Worn(p + top)));
            s.Bones = _ => (Chest, first, 0.5f);
            s.Ball(V(side * -0.012f, t - 0.004f, 0), V(0.066f, 0.054f, 0.064f) * k, look.coat, -90, 8, 5, -0.02f);
            // Rags are wound about his wrists.
            s.On(first + 1);
            for (int i = 0; i < (s.Fine ? 3 : 1); i++) s.Loft(8, i == 1 ? Ink.Sack : Ink.Bone, new[] { O(w + 0.012f + i * 0.022f, 0.036f, -0.15f), O(w + 0.022f + i * 0.022f, 0.042f, -0.1f), O(w + 0.034f + i * 0.022f, 0.037f, -0.15f) });
            s.On(first + 2);
            float broad = 0.038f * Mathf.Min(k, 1.1f);
            s.Loft(7, look.skin, new[] { new Ring(palm - 0.01f, 0.0005f, 0.0005f, 0.0005f), new Ring(palm - 0.004f, broad * 0.85f, 0.014f, 0.014f), new Ring(palm + 0.012f, broad, 0.018f, 0.017f), new Ring((palm + w) * 0.5f, broad * 0.86f, 0.019f, 0.018f), new Ring(w + 0.02f, 0.027f, 0.024f, 0.024f) }, false, 0, 2.6f);
            if (limb == ArmR)
            {
                // A fist about his weapon.
                for (int i = 0; i < (s.Fine ? 4 : 2); i++)
                {
                    float u = s.Fine ? i / 3f * 2 - 1 : i * 1.2f - 0.6f;
                    Vector3 root = V(u * broad * 0.8f, palm + 0.002f, 0.006f), over = root + V(0, -0.024f, 0.022f), under = root + V(0, -0.008f, 0.044f);
                    s.Rod(root, over, s.Fine ? 0.0125f : 0.02f, 0.012f, look.skin, 5, 0.03f); s.Rod(over, under, s.Fine ? 0.012f : 0.019f, 0.0105f, look.skin, 5, -0.02f);
                }
                s.Rod(V(-side * broad * 0.7f, palm + 0.04f, 0.008f), V(-side * 0.012f, palm + 0.005f, 0.048f), 0.0135f, 0.011f, look.skin, 5);
                s.AtFeet();
                return;
            }
            s.On(first + 3);
            int fingers = s.Fine ? 4 : 2;
            for (int i = 0; i < fingers; i++)
            {
                float u = s.Fine ? i / 3f * 2 - 1 : i * 1.2f - 0.6f, longer = 1 - 0.16f * u * u;
                Vector3 root = V(u * broad * 0.8f, palm, 0), bent = root + V(u * 0.004f, -0.042f * longer, 0.012f), tip = root + V(u * 0.005f, -0.076f * longer, 0.024f);
                s.Rod(root, bent, s.Fine ? 0.0115f : 0.02f, 0.01f, look.skin, 5, 0.02f); s.Rod(bent, tip, s.Fine ? 0.01f : 0.017f, 0.0085f, look.skin, 5, -0.03f);
            }
            Vector3 from = V(-side * broad * 0.8f, Mathf.Lerp(palm, w, 0.45f), 0.002f), knuckle = from + V(-side * 0.022f, -0.03f, 0.014f);
            s.Rod(from, knuckle, 0.0135f, 0.0115f, look.skin, 5); s.Rod(knuckle, knuckle + V(side * 0.002f, -0.028f, 0.007f), 0.0115f, 0.009f, look.skin, 5);
            s.AtFeet();
        }

        void LegShape(Shape s, int limb, in Look look)
        {
            int first = First(limb);
            Vector3 top = Place(first), joint = Place(first + 1), wrist = Place(first + 2), ball = Place(first + 3);
            float t = top.y, j = joint.y, w = wrist.y, b = ball.y, k = Mathf.Lerp(1, look.wide, 0.8f);
            s.Group = 2 + limb;
            s.At(V(top.x, 0, top.z));
            s.Bones = Along(limb);
            Ring O(float y, float r, float shade = 0, float front = 1, float back = 1) => new Ring(y, r * k, r * k * front, r * k * back, 0, shade);
            s.Loft(10, look.legs, Upward(O(t + 0.05f, 0.02f, -0.1f), O(t + 0.03f, 0.076f, -0.05f), O(t - 0.05f, 0.083f, 0, 1, 1.1f), O(t - 0.18f, 0.075f), O(j + 0.09f, 0.064f, -0.05f), O(j, 0.06f, 0.05f, 1.08f), O(j - 0.09f, 0.06f, -0.02f, 0.95f, 1.12f), O(j - 0.13f, 0.055f, -0.1f), O(j - 0.135f, 0.03f, -0.4f)), false, 0, 2, p => new Vector4(0, 0, 0, Worn(p + top) + 0.04f * Mathf.Sin(p.y * 55 + p.x * 20)));
            s.Loft(9, Ink.Boot, Upward(O(j - 0.09f, 0.055f, -0.1f), O(j - 0.1f, 0.066f, 0.06f), O(j - 0.13f, 0.064f, 0.03f), O(j - 0.2f, 0.055f, 0, 0.95f, 1.15f), O(j - 0.31f, 0.042f, -0.05f), O(w + 0.02f, 0.041f), O(w - 0.02f, 0.038f, -0.05f)));
            s.On(first + 1);
            for (int i = 0; i < (s.Fine ? 2 : 1); i++) s.Loft(8, Ink.Rope, new[] { O(j - 0.17f - i * 0.1f, 0.056f - i * 0.006f, -0.1f), O(j - 0.18f - i * 0.1f, 0.062f - i * 0.006f, 0.05f), O(j - 0.19f - i * 0.1f, 0.055f - i * 0.006f, -0.1f) });
            // The foot hangs straight down here: its heel points backwards, its sole too.
            s.On(first + 2);
            s.Loft(8, Ink.Boot, new[] { new Ring(b - 0.01f, 0.03f, 0.016f, 0.018f, 0, -0.1f), new Ring(b + 0.01f, 0.047f, 0.026f, 0.024f), new Ring(b + 0.06f, 0.044f, 0.038f, 0.032f, 0, 0.03f), new Ring(b + 0.11f, 0.04f, 0.044f, 0.058f), new Ring(w, 0.04f, 0.042f, 0.086f), new Ring(w + 0.025f, 0.036f, 0.036f, 0.074f, 0, -0.1f), new Ring(w + 0.035f, 0.01f, 0.01f, 0.02f) }, false, 0, 2.4f);
            s.On(first + 3);
            s.Ball(V(0, b - 0.012f, 0), V(0.045f, 0.058f, 0.026f), Ink.Boot, -90, 8, 5);
            s.AtFeet();
        }

        void Face(Shape s, Look look)
        {
            Vector3 at = Place(Head);
            Ink skin = look.skin;
            float k = Mathf.Lerp(1, look.wide, 0.3f);
            s.Group = 8;
            s.On(Head);
            s.At(at);
            Ring O(float y, float x, float front, float back, float shade = 0) => new Ring(y, x * k, front, back, 0, shade);
            s.Loft(14, skin, new[] { O(-0.012f, 0.03f, 0.05f, 0.036f, -0.25f), O(0.008f, 0.052f, 0.077f, 0.062f, -0.06f), O(0.034f, 0.061f, 0.084f, 0.086f), O(0.058f, 0.066f, 0.084f, 0.098f, 0.05f), O(0.081f, 0.066f, 0.077f, 0.106f, -0.03f), O(0.106f, 0.069f, 0.088f, 0.112f, 0.05f), O(0.14f, 0.07f, 0.082f, 0.114f), O(0.175f, 0.059f, 0.06f, 0.096f), O(0.2f, 0.036f, 0.034f, 0.062f), new Ring(0.209f, 0.0005f, 0.0005f, 0.0005f) }, false, 0, 2.15f, p =>
            {
                float front = p.z > 0 ? 1 : 0, socket = front * Part(0.02f, 0.004f, Mathf.Abs(p.y - 0.082f)) * Part(0.022f, 0.006f, Mathf.Abs(Mathf.Abs(p.x) - 0.029f));
                return new Vector4(0, 0, -0.008f * socket, -0.22f * socket + 0.12f * (Mathf.PerlinNoise(p.x * 60 + 9, p.y * 45 + 9) - 0.5f)); // dirt
            });
            for (int side = -1; side <= 1; side += 2)
            {
                s.Ball(V(side * 0.029f, 0.081f, 0.067f), V(0.0135f, 0.0095f, 0.0095f), Ink.Bone, -90, 7, 4, 0.05f);
                s.Ball(V(side * 0.029f, 0.081f, 0.0745f), V(0.006f, 0.0065f, 0.004f), Ink.Night, -90, 6, 3, -0.2f);
                s.Rod(V(side * 0.013f, 0.094f, 0.083f), V(side * 0.048f, 0.102f, 0.067f), 0.0065f, 0.004f, look.hair, 5, -0.1f); // brows drawn together
                if (look.cover != Cover.Hood) s.Ball(V(side * 0.069f * k, 0.066f, -0.01f), V(0.009f, 0.021f, 0.014f), skin, -90, 6, 4, -0.05f, Quaternion.Euler(0, side * 20, 0));
            }
            s.Rod(V(0, 0.088f, 0.077f), V(0.0015f, 0.05f, 0.1f), 0.0085f, 0.0145f, skin, 6, 0.03f);
            s.Box(V(0, 0.017f, 0.079f), V(0.036f, 0.005f, 0.008f), Ink.Maw, null, -0.1f);
            if (look.beard && !look.mask) s.Loft(10, look.hair, new[] { new Ring(0.018f, 0.05f * k, 0.084f, 0, 0, -0.1f, 0, 100), new Ring(0.034f, 0.058f * k, 0.088f, 0, 0, 0, 0, 100) }, true);
            s.On(Jaw);
            s.Loft(10, skin, new[] { new Ring(-0.05f, 0.0005f, 0.0005f, 0.0005f, 0.045f, -0.2f), new Ring(-0.042f, 0.03f * k, 0.078f, 0, 0, -0.1f), new Ring(-0.024f, 0.046f * k, 0.082f, 0.022f), new Ring(-0.008f, 0.052f * k, 0.079f, 0.032f, 0, 0.03f), new Ring(-0.004f, 0.036f, 0.056f, 0.014f, 0, -0.3f) }, false, 0, 2.2f);
            if (look.beard && !look.mask)
            {
                int locks = s.Fine ? 13 : 6;
                s.Loft(9, look.hair, new[] { new Ring(-0.075f, 0.012f, 0.066f, -0.03f, 0, -0.1f), new Ring(-0.052f, 0.038f, 0.086f, -0.01f), new Ring(-0.02f, 0.054f * k, 0.09f, 0.02f, 0, 0.03f), new Ring(-0.006f, 0.052f * k, 0.082f, 0.02f) });
                for (int i = 0; i < locks; i++)
                {
                    float a = Mathf.Lerp(-1.25f, 1.25f, i / (locks - 1f)), sin = Mathf.Sin(a), cos = Mathf.Cos(a);
                    Vector3 root = V(sin * 0.046f, -0.036f, cos * 0.078f), half = V(cos, 0, -sin) * 0.012f;
                    Shred(s, root - half, root + half, root + V(sin * 0.004f, -R(0.045f, 0.085f), 0.008f * cos), look.hair, R(-0.2f, 0), V(sin, 0, cos));
                }
            }
            if (look.mask)
            {
                // A cloth before mouth and nose, knotted behind.
                s.Bones = p => (Head, Jaw, 0.35f * Part(at.y + 0.02f, at.y - 0.03f, p.y));
                s.Loft(12, look.cover == Cover.Kerchief ? Ink.DarkRag : look.cloth, new[] { new Ring(-0.07f, 0.03f, 0.088f, 0.02f, 0, -0.2f), new Ring(-0.045f, 0.058f * k, 0.096f, 0.05f, 0, -0.08f), new Ring(-0.01f, 0.067f * k, 0.099f, 0.085f), new Ring(0.03f, 0.072f * k, 0.103f, 0.1f, 0, 0.04f), new Ring(0.056f, 0.072f * k, 0.101f, 0.108f, 0, -0.04f), new Ring(0.06f, 0.066f * k, 0.08f, 0.1f, 0, -0.3f) }, false, 0, 2.1f, p => new Vector4(0, 0, 0, 0.05f * Mathf.Sin(p.y * 170 + p.x * 40)));
            }
            s.AtFeet();
        }

        void Covers(Shape s, Look look)
        {
            Vector3 at = Place(Head);
            s.Group = 10;
            s.On(Head);
            s.At(at);
            if (look.cover == Cover.Hood)
            {
                // Open in front, it falls onto the shoulders; the peak hangs back.
                s.Bones = p => (Chest, Head, Part(at.y - 0.09f, at.y + 0.02f, p.y));
                s.Loft(14, look.cloth, new[]
                {
                    new Ring(-0.16f, 0.17f, 0.115f, 0.13f, -0.01f, -0.18f, 0.04f, 8), new Ring(-0.105f, 0.125f, 0.105f, 0.115f, -0.005f, -0.06f, 0.03f, 14), new Ring(-0.05f, 0.09f, 0.102f, 0.11f, 0, -0.1f, 0, 26), new Ring(0.03f, 0.092f, 0.112f, 0.13f, -0.004f, 0, 0, 40),
                    new Ring(0.11f, 0.093f, 0.118f, 0.142f, -0.004f, 0.03f, 0, 40), new Ring(0.175f, 0.081f, 0.112f, 0.138f, -0.006f, 0.02f, 0, 30), new Ring(0.215f, 0.052f, 0.078f, 0.12f, -0.018f, 0, 0, 14), new Ring(0.232f, 0.012f, 0.02f, 0.09f, -0.05f, -0.05f, 0, 2)
                }, true, 0, 2, p => new Vector4(0, 0, 0, Worn(p + at)), Ink.Night);
                s.On(Head);
                s.Rod(V(0, 0.185f, -0.13f), V(0, 0.09f, -0.2f), 0.045f, 0.008f, look.cloth, 6, -0.1f);
                return;
            }
            int strands = s.Fine ? 20 : 9;
            if (look.cover != Cover.Bald) for (int i = 0; i < strands; i++)
            {
                // Greasy hair looks out below.
                float a = 1.15f + (Mathf.PI * 2 - 2.3f) * i / (strands - 1f), sin = Mathf.Sin(a), cos = Mathf.Cos(a);
                Vector3 root = V(sin * 0.073f, 0.125f, cos * 0.105f - 0.008f), half = V(cos, 0, -sin) * (s.Fine ? 0.016f : 0.03f);
                Shred(s, root - half, root + half, root + V(sin * 0.018f, -R(0.1f, 0.19f), cos * 0.014f), look.hair, R(-0.2f, 0), V(sin, 0, cos));
            }
            else s.Ball(V(0, 0.118f, -0.006f), V(0.0735f, 0.093f, 0.117f), look.hair, 24, 12, 4, -0.18f); // shaven
            if (look.cover == Cover.Kerchief)
            {
                s.Loft(13, look.cloth, new[] { new Ring(0.098f, 0.074f, 0.092f, 0.117f, 0, -0.12f), new Ring(0.118f, 0.078f, 0.095f, 0.121f, 0, 0.04f), new Ring(0.16f, 0.073f, 0.083f, 0.115f), new Ring(0.198f, 0.05f, 0.05f, 0.08f, 0, 0.03f), new Ring(0.217f, 0.0005f, 0.0005f, 0.0005f) }, false, 0, 2, p => new Vector4(0, 0, 0, 0.07f * Mathf.Sin(p.x * 70 + p.z * 50)));
                s.Ball(V(0, 0.105f, -0.125f), V(0.02f, 0.018f, 0.018f), look.cloth, -90, 6, 4);
                for (int side = -1; side <= 1; side += 2) { var a = V(side * 0.008f, 0.1f, -0.13f); Shred(s, a - V(0.016f, 0, 0), a + V(0.016f, 0, 0), a + V(side * 0.045f, -0.12f, -0.03f), look.cloth, -0.05f, Vector3.back); }
            }
            else if (look.cover == Cover.Hat)
            {
                s.At(at, Quaternion.Euler(7, 0, -4)); // drawn into his face, with a crooked brim
                s.Loft(15, look.cloth, new[] { new Ring(0.114f, 0.185f, 0.18f, 0.2f, 0, -0.15f), new Ring(0.122f, 0.186f, 0.182f, 0.202f, 0, 0.05f), new Ring(0.128f, 0.09f, 0.108f, 0.128f, 0, -0.08f), new Ring(0.18f, 0.078f, 0.09f, 0.112f), new Ring(0.228f, 0.056f, 0.06f, 0.08f, 0, 0.04f), new Ring(0.236f, 0.0005f, 0.0005f, 0.0005f, 0, -0.1f) }, true, 0, 2, p => new Vector4(0, p.y < 0.125f ? 0.03f * Mathf.Sin(p.x * 13 + 1) * Mathf.InverseLerp(0.09f, 0.19f, Mathf.Abs(p.x)) - 0.02f * Mathf.InverseLerp(0.1f, 0.19f, p.z) : 0, 0, Worn(p + at)));
                s.Loft(13, Ink.DarkRag, new[] { new Ring(0.13f, 0.09f, 0.107f, 0.128f), new Ring(0.142f, 0.092f, 0.109f, 0.13f), new Ring(0.156f, 0.085f, 0.1f, 0.121f) });
            }
            s.AtFeet();
        }

        /// It points forward from his fist, and up when he raises his arm.
        void Weapon(Shape s, Tool tool)
        {
            int hand = First(ArmR) + 2;
            var grip = Place(First(ArmR) + 3) + V(0, -0.004f, 0.022f);
            s.Group = 12;
            s.On(hand);
            s.At(grip, Quaternion.Euler(90, 0, 0)); // up in here: ahead of him
            switch (tool)
            {
                case Tool.Knife:
                    s.Rod(V(0, -0.055f, 0), V(0, 0.055f, 0), 0.013f, 0.015f, Ink.Wood, 6);
                    s.Box(V(0, 0.06f, 0), V(0.018f, 0.012f, 0.06f), Ink.Iron);
                    s.Loft(4, Ink.Steel, new[] { new Ring(0.06f, 0.004f, 0.018f, 0.014f), new Ring(0.17f, 0.0035f, 0.02f, 0.013f), new Ring(0.25f, 0.002f, 0.004f, 0.012f), new Ring(0.285f, 0.0003f, 0.0005f, 0.0005f, -0.01f) }, false, 0, 2);
                    break;
                case Tool.Hatchet:
                    s.Rod(V(0, -0.1f, 0), V(0, 0.42f, 0), 0.015f, 0.017f, Ink.Wood, 6);
                    s.Box(V(0, 0.385f, -0.01f), V(0.036f, 0.062f, 0.075f), Ink.Iron);
                    s.Box(V(0, 0.38f, -0.09f), V(0.014f, 0.12f, 0.1f), Ink.Iron, null, 0.05f);
                    s.Box(V(0, 0.375f, -0.147f), V(0.005f, 0.15f, 0.018f), Ink.Steel, null, 0.1f);
                    break;
                case Tool.Staff:
                    s.Rod(V(0, -0.5f, 0.01f), V(0, 0.2f, 0), 0.017f, 0.02f, Ink.Wood, 6, -0.05f); s.Rod(V(0, 0.2f, 0), V(0.015f, 0.78f, 0.02f), 0.02f, 0.024f, Ink.Wood, 6, -0.05f);
                    s.Ball(V(0.018f, 0.81f, 0.022f), V(0.04f, 0.045f, 0.036f), Ink.Wood, -90, 7, 5, -0.1f);
                    break;
                default:
                    float thick = tool == Tool.Cudgel ? 1.25f : 1;
                    s.Rod(V(0, -0.09f, 0), V(0.008f, 0.3f, 0), 0.017f, 0.026f * thick, Ink.Wood, 7, -0.05f); s.Rod(V(0.008f, 0.3f, 0), V(0, 0.56f, 0.012f), 0.026f * thick, 0.044f * thick, Ink.Wood, 7, -0.1f);
                    s.Ball(V(0, 0.565f, 0.012f), V(0.045f, 0.036f, 0.045f) * thick, Ink.Wood, -90, 7, 5, -0.12f);
                    if (tool != Tool.Cudgel) break;
                    for (int i = 0; i < (s.Fine ? 9 : 4); i++)
                    {
                        float a = i * 2.4f, y = 0.42f + i % 3 * 0.055f; var way = V(Mathf.Sin(a), 0.1f, Mathf.Cos(a));
                        Spike(s, V(0, y, 0.008f) + way * 0.035f, V(0, y, 0.008f) + way * 0.09f, 0.0075f, Ink.Rust, 0.1f, 4);
                    }
                    break;
            }
            s.AtFeet();
        }

        /// Torn and too long: it hangs from the shoulders and flies behind him.
        void Cape(Shape s, Look look)
        {
            float k = look.wide, top = 1.6f;
            bool pelt = look.cloak == Ink.MattedFur;
            float hem = pelt ? 1.02f : 0.62f;
            s.Group = 11;
            s.Bones = p => (Chest, Hair, Part(top - 0.06f, top - 0.32f, p.y));
            s.Loft(14, look.cloak, new[] { new Ring(hem, 0.25f * k, 0.02f, 0.25f, -0.02f, -0.25f, 0.1f, 92), new Ring(Mathf.Lerp(hem, top, 0.35f), 0.235f * k, 0.02f, 0.215f, -0.02f, -0.1f, 0.08f, 90), new Ring(Mathf.Lerp(hem, top, 0.7f), 0.222f * k, 0.03f, 0.17f, -0.015f, 0, 0.05f, 84), new Ring(1.54f, 0.2f * k, 0.09f, 0.13f, -0.005f, 0.04f, 0.02f, 60), new Ring(top + 0.01f, 0.14f * k, 0.095f, 0.105f, 0, 0, 0, 30), new Ring(1.645f, 0.085f, 0.075f, 0.08f, 0, -0.08f, 0, 20) }, true, 7, 2, p => new Vector4(0, 0, 0, Worn(p)), pelt ? Ink.Hide : Ink.DarkRag);
            int strips = s.Fine ? 14 : 7;
            for (int i = 0; i < strips; i++)
            {
                float a = Mathf.Lerp(1.75f, Mathf.PI * 2 - 1.75f, (i + R(0.2f, 0.8f)) / strips), sin = Mathf.Sin(a), cos = Mathf.Cos(a);
                Vector3 root = V(sin * 0.246f * k, hem + 0.02f, cos * 0.245f - 0.02f), half = V(cos, 0, -sin) * (s.Fine ? 0.034f : 0.06f);
                Shred(s, root - half, root + half, root + V(sin * 0.02f, -R(0.06f, pelt ? 0.13f : 0.24f), cos * 0.03f), look.cloak, R(-0.3f, -0.12f), V(sin, 0, cos));
            }
        }

        /// What he carries off with: a coil of rope over his shoulder, a sack on his back, a purse.
        void Bundle(Shape s, in Look look)
        {
            s.Group = 13;
            float k = look.wide;
            if (look.rope)
            {
                s.Bones = Trunk;
                int parts = s.Fine ? 16 : 9;
                for (int turn = 0; turn < (s.Fine ? 3 : 1); turn++)
                    for (int i = 0; i < parts; i++)
                    {
                        // From one shoulder to the other hip.
                        Vector3 P(int n) { float a = n * Mathf.PI * 2 / parts, across = Mathf.Sin(a), up = Mathf.Cos(a); return V((across * 0.09f + up * 0.13f) * k + turn * 0.016f, 1.33f + up * 0.27f - turn * 0.012f, across > 0 ? 0.135f * across + 0.006f : 0.13f * across - 0.01f); }
                        s.Rod(P(i), P(i + 1), s.Fine ? 0.0115f : 0.022f, s.Fine ? 0.0115f : 0.022f, Ink.Rope, 5, i % 2 * 0.08f - 0.04f);
                    }
            }
            if (look.sack)
            {
                s.On(Chest);
                s.Ball(V(-0.03f, 1.32f, -0.24f), V(0.17f, 0.2f, 0.13f), Ink.Sack, -90, 10, 7, -0.05f);
                s.Rod(V(-0.03f, 1.48f, -0.22f), V(-0.06f, 1.56f, -0.17f), 0.06f, 0.035f, Ink.Sack, 7); s.Rod(V(-0.06f, 1.56f, -0.17f), V(-0.09f, 1.6f, -0.09f), 0.016f, 0.016f, Ink.Rope, 5);
                s.Rod(V(-0.09f, 1.62f, -0.07f), V(-0.08f, 1.45f, 0.125f), 0.014f, 0.014f, Ink.Rope, 5);
                s.Box(V(-0.08f, 1.3f, -0.365f), V(0.1f, 0.09f, 0.02f), Ink.DarkRag, Quaternion.Euler(-8, 12, 10));
            }
            s.On(Hips);
            s.Ball(V(0.115f * k, 1.04f, 0.085f), V(0.042f, 0.052f, 0.034f), Ink.Leather, -90, 7, 5, -0.05f);
            s.Rod(V(-0.13f * k, 1.1f, 0.05f), V(-0.155f * k, 0.93f, 0.02f), 0.02f, 0.011f, Ink.Hide, 5); // an empty sheath
        }

        // ---------------------------------------------------------------- Movement

        protected override float RiseTime => 1.5f;
        protected override void Stance(ref Pose p, float k)
        {
            p.hips = Vector3.Lerp(p.hips, V(0, 0.9f, -0.03f), k); p.hipTurn = Vector3.Lerp(p.hipTurn, V(5, 0, 0), k); p.chestTurn = Vector3.Lerp(p.chestTurn, V(12, 0, 0), k);
        }

        public override float Impact(CreatureMove move)
        {
            if (move > CreatureMove.Down) return NewImpact(move);
            switch (move)
            {
                case CreatureMove.Attack: return 0.6f;
                case CreatureMove.Heavy: return 1.02f;
                case CreatureMove.Scream: return 0.4f;
                case CreatureMove.Emerge: return 0.5f;
                default: return 0.12f;
            }
        }

        public override float Length(CreatureMove move)
        {
            if (move > CreatureMove.Down) return NewLength(move);
            switch (move)
            {
                case CreatureMove.Attack: return 1.2f;
                case CreatureMove.Heavy: return 1.75f;
                case CreatureMove.Scream: return 1.3f;
                case CreatureMove.Emerge: return 1;
                case CreatureMove.Return: return 2.2f;
                case CreatureMove.Hit: return 0.6f;
                case CreatureMove.Down: return 2.6f;
                default: return 1.8f;
            }
        }

        public override void Step(float dt, in CreatureNow now)
        {
            if (dt <= 0) return;
            if (Sense(dt, now) && (now.move == CreatureMove.Die || now.move == CreatureMove.Down)) Topples(now.move);
            bool hunting = now.mood == CreatureMood.Hunt, busy = now.time >= 0 || now.hidden > 0 || now.mannered > 0.1f;
            run = Mathf.Lerp(run, Mathf.InverseLerp(2, 3.8f, speed), Follow(7, dt));
            float close = now.looks ? Mathf.InverseLerp(9, 3, new Vector2(target.x, target.z).magnitude) : 0;
            eager = Mathf.Lerp(eager, hunting ? 0.4f + 0.6f * close : 0, Follow(4, dt));
            creep = Mathf.Lerp(creep, !hunting && !busy && now.looks ? 1 : 0, Follow(2, dt));
            sway.Pull(Vector3.Dot(slow - velocity, Vector3.forward), 55, 9, dt);

            var p = Usual();
            if (now.mannered > 0) Behave(ref p, now.manner, now.mannered);
            if (now.hidden > 0) Crouch(ref p, now.hidden);
            if (now.time >= 0) Perform(ref p, now.move, now.time);

            Gait(dt, p, LegL, Mathf.Lerp(0.61f, 0.37f, run), Mathf.Max(0.6f, speed / (0.72f + 0.42f * speed)) / stride, Mathf.Lerp(0.1f, 0.19f, run));
            Gaze(dt, now.looks && now.dead <= 0, new Vector2(34 * Mathf.Sin(clock * 0.6f + seed), 4), busy || hunting ? 10 : 6, 80);
            Show(dt, ref p, Mathf.Max(0.1f, Ease(0.4f, 0.8f, now.dead)), 57, 60);
            Hang(dt, now.dead);
        }

        /// Walks like a man who has slept outside; in a fight he goes in with his weapon up and his other hand before him.
        Pose Usual()
        {
            float round = phase * Mathf.PI * 2, walk = moving * (1 - run), still = 1 - moving, breath = Mathf.Sin(clock * 1.7f + seed);
            float forth = Mathf.Cos(round) * moving, over = Mathf.Cos(round - 1.7f) * moving * roll;
            paws[LegL].offset = 0; paws[LegR].offset = 0.5f;
            for (int i = LegL; i <= LegR; i++) { paws[i].home = V(Side(i) * (0.095f + 0.035f * eager * still), 0, (i == LegL ? 0.1f : -0.09f) * eager * still); paws[i].splay = 0; }
            float push = Mathf.Clamp(sway.at, -2, 2), low = 0.05f * eager * (1 - run) + 0.1f * creep, bent = lean + 7 * eager + 9 * run + 17 * creep;
            var p = new Pose
            {
                gaze = 1,
                hips = V(-0.022f * over + 0.014f * Mathf.Sin(clock * 0.7f + seed) * still, 0.985f - low - 0.022f * moving - 0.03f * run + (0.014f * walk + 0.036f * run) * Mathf.Cos(round * 2 + 0.7f) + 0.003f * breath, -0.02f - 0.0012f * bent - 0.015f * push),
                hipTurn = V(2 + 0.4f * bent + 2.5f * push, 9 * forth, 2.5f * over),
                chestTurn = V(bent + 1.2f * breath + 4 * push, -11 * forth - 10 * eager * still, aside - 3 * over),
                head = V(-0.25f * bent, 0, aside * -0.6f),
                jaw = 1 + 5 * eager * Mathf.Max(0, breath) + 7 * run,
            };
            p.legL.bend = V(-0.15f, 0.1f, 1); p.legR.bend = V(0.15f, 0.1f, 1);
            p.armL = new Limb(-0.225f, -0.34f + 0.006f * breath + 0.03f * run, 0.05f - 0.15f * forth, -0.5f, 0.1f, -0.9f, 8, 20);
            p.armR = new Limb(0.235f, -0.31f + 0.006f * breath, 0.08f + 0.12f * forth, 0.6f, 0.1f, -0.9f, 6, 0);
            float guard = eager * (1 - 0.55f * run);
            p.armL.To(new Limb(-0.17f, -0.02f + 0.02f * Mathf.Sin(clock * 2.3f), 0.36f, -0.9f, -0.5f, -0.3f, -14, 6), guard);
            p.armR.To(new Limb(0.3f, 0.05f + 0.02f * Mathf.Sin(clock * 1.9f + 2), 0.16f, 1, -0.5f, -0.5f, 12, 0), guard);
            if (run > 0)
            {
                p.armL.To(new Limb(-0.22f, -0.13f + 0.07f * forth, 0.1f - 0.3f * forth, -0.6f, -0.2f, -0.9f, 14, 40), run * 0.8f);
                p.armR.To(new Limb(0.26f, -0.1f - 0.05f * forth, 0.13f + 0.26f * forth, 0.7f, -0.2f, -0.9f, 10, 0), run * 0.7f);
            }
            return p;
        }

        /// Behind a trunk or a bush: on one knee, small, and quite still.
        void Crouch(ref Pose p, float k)
        {
            float breath = Mathf.Sin(clock * 1.1f + seed);
            for (int i = LegL; i <= LegR; i++) paws[i].home = Vector3.Lerp(paws[i].home, V(Side(i) * 0.13f, 0, i == LegL ? 0.17f : -0.12f), k);
            p.hips = Vector3.Lerp(p.hips, V(0, 0.52f, -0.09f), k);
            p.hipTurn = Vector3.Lerp(p.hipTurn, V(14, 0, 0), k);
            p.chestTurn = Vector3.Lerp(p.chestTurn, V(36 + breath, -8, 0), k);
            p.head = Vector3.Lerp(p.head, V(-6, 0, 0), k);
            p.armL.To(new Limb(-0.15f, -0.3f, 0.27f, -1, -0.1f, -0.6f, 16, 20), k); p.armR.To(new Limb(0.24f, -0.34f, 0.16f, 1, 0, -0.7f, 10, 0), k);
        }

        // ---------------------------------------------------------------- Moves

        void Perform(ref Pose p, CreatureMove move, float t)
        {
            switch (move)
            {
                case CreatureMove.Emerge: Crouch(ref p, 1 - Ease(0.05f, 0.75f, t)); break;
                case CreatureMove.Return: Rise(ref p, t / Length(move)); break;
                case CreatureMove.Attack: Strike(ref p, t); break;
                case CreatureMove.Heavy: Fell(ref p, t); break;
                case CreatureMove.Scream: Shout(ref p, t); break;
                case CreatureMove.Hit: Flinch(ref p, t); break;
                case CreatureMove.Down: float over = t / Length(move); if (over < 0.44f) Fall(ref p, Mathf.Clamp01(over / 0.3f)); else Rise(ref p, (over - 0.44f) / 0.56f); break;
                case CreatureMove.Die: if (trips) Trip(ref p, t / Length(move)); else Fall(ref p, t / Length(move)); break;
                default: Blow(ref p, move, t); break;
            }
        }

        /// Rolls onto his knees, and up.
        void Rise(ref Pose p, float f)
        {
            float up = Ease(0.15f, 0.9f, f), bow = Bump(0.3f, 0.5f, 0.7f, 0.95f, f);
            Fall(ref p, 1 - up);
            p.chestTurn.x += 18 * bow; p.head.x += 10 * bow;
        }

        /// Swings his weapon over his shoulder and down across.
        void Strike(ref Pose p, float t)
        {
            float load = Bump(0, 0.36f, 0.42f, 0.6f, t), swing = Ease(0.44f, 0.64f, t), k = Bump(0, 0.24f, 0.82f, 1.18f, t);
            p.hips += V(0, -0.04f * swing, -0.05f * load + 0.15f * swing) * k;
            p.hipTurn = Vector3.Lerp(p.hipTurn, V(5 + 8 * swing, 14 * load - 16 * swing, 0), k);
            p.chestTurn = Vector3.Lerp(p.chestTurn, V(4 + 18 * swing, 36 * load - 34 * swing, -7 * load + 8 * swing), k);
            p.jaw += 16 * k;
            var arm = new Limb(0.3f, 0.36f, -0.1f, 1, -0.1f, -0.3f, -8, 0);
            arm.To(new Limb(0.24f, 0.42f, 0.24f, 1, 0, -0.4f, 14, 0), Ease(0.42f, 0.53f, t));
            arm.To(new Limb(0, 0, 0, 1, 0.3f, -0.3f, 52, 0) { at = Mark(0, 0.52f, 0.2f) }, Ease(0.52f, 0.63f, t));
            arm.To(new Limb(-0.16f, -0.26f, 0.32f, 1, 0.5f, 0, 60, 0), Ease(0.63f, 0.84f, t));
            p.armR.To(arm, k);
            p.armL.To(new Limb(-0.3f, -0.12f, 0.12f - 0.22f * swing, -1, -0.1f, -0.7f, 0, 20), k * 0.8f);
        }

        /// Both hands on it, high above his head, and down with all his weight.
        void Fell(ref Pose p, float t)
        {
            float up = Bump(0, 0.5f, 0.82f, 0.98f, t), down = Bump(0.82f, 1.02f, 1.25f, 1.7f, t), k = Bump(0.05f, 0.4f, 1.3f, 1.72f, t);
            p.hips += V(0, 0.01f * up - 0.13f * down, -0.07f * up + 0.17f * down);
            p.hipTurn = Vector3.Lerp(Vector3.Lerp(p.hipTurn, V(-5, 0, 0), up), V(20, 0, 0), down);
            p.chestTurn = Vector3.Lerp(Vector3.Lerp(p.chestTurn, V(-13, 9, 0), up), V(42, -5, 0), down);
            p.head += V(-14 * down, 0, 0);
            p.jaw += 24 * Mathf.Max(up, down);
            var arm = new Limb(0.1f, 0.5f, -0.02f, 1, 0, -0.3f, -20, 0);
            arm.To(new Limb(0.07f, 0.4f, 0.36f, 1, 0.1f, -0.3f, 20, 0), Ease(0.82f, 0.92f, t));
            arm.To(new Limb(0, 0, 0, 1, 0.4f, -0.2f, 58, 0) { at = Mark(0.04f, 0.5f, -0.02f) }, Ease(0.9f, 1.02f, t));
            p.armR.To(arm, k);
            var other = arm; other.at += V(-0.05f, -0.03f, -0.02f); other.bend.x = -1; other.curl = 60;
            p.armL.To(other, k);
        }

        /// Throws up his weapon and calls the others.
        void Shout(ref Pose p, float t)
        {
            float k = Bump(0, 0.28f, 0.85f, 1.25f, t), shake = Mathf.Sin(t * 17) * k;
            p.chestTurn += V(-9 * k, 10 * k, 0);
            p.head += V(-12 * k, 0, 0);
            p.jaw = Mathf.Lerp(p.jaw, 30 + 6 * shake, k);
            p.armR.To(new Limb(0.25f, 0.56f + 0.03f * shake, 0.1f, 1, -0.1f, -0.3f, 6 + 9 * shake, 0), k);
            p.armL.To(new Limb(-0.42f, 0.02f, 0.26f, -1, -0.3f, -0.4f, -20, -8), k * 0.8f);
        }

        /// Ducks away and holds an arm before his face.
        void Flinch(ref Pose p, float t)
        {
            float k = Bump(0, 0.08f, 0.24f, 0.58f, t);
            p.hips += V(0.04f * side, -0.07f, -0.1f) * k;
            p.chestTurn += V(16, 26 * side, 9 * side) * k;
            p.head += V(12, 24 * side, 10 * side) * k;
            p.jaw += 20 * k;
            p.armL.To(new Limb(-0.05f, 0.22f, 0.27f, -1, -0.3f, 0, -30, 20), k * 0.9f);
        }

        // ---------------------------------------------------------------- What he does while he waits

        void Behave(ref Pose p, Manner manner, float k)
        {
            float t = clock, breath = Mathf.Sin(t * 0.9f + seed);
            void Sits(ref Pose p, float bow)
            {
                p.hips = Vector3.Lerp(p.hips, V(0, 0.13f, -0.12f), k);
                p.hipTurn = Vector3.Lerp(p.hipTurn, V(-5, 0, 0), k);
                p.chestTurn = Vector3.Lerp(p.chestTurn, V(bow + 2 * breath, 5 * Mathf.Sin(t * 0.4f), 0), k);
                p.legL.To(new Limb(-0.17f, -0.07f, 0.42f, -0.5f, 1, 0.2f, 60, 0), k); p.legR.To(new Limb(0.16f, -0.07f, 0.66f, 0.4f, 1, 0.1f, 46, 0), k);
            }
            switch (manner)
            {
                case Manner.Sleep: Fall(ref p, k); break;
                case Manner.Sit:
                case Manner.Feed:
                    // By the fire, hands to the warmth.
                    Sits(ref p, 24);
                    p.gaze *= 1 - 0.5f * k;
                    p.armL.To(new Limb(-0.14f, -0.12f, 0.4f, -1, -0.4f, -0.2f, -30 + 8 * Mathf.Sin(t * 1.3f), 0), k); p.armR.To(new Limb(0.17f, -0.3f, 0.32f, 1, 0, -0.5f, 10, 0), k);
                    break;
                case Manner.Weep:
                    // The beggar: on the ground with his hand held out, his head low.
                    Sits(ref p, 30);
                    p.gaze *= 1 - 0.45f * k;
                    p.head += V(12, 0, 5 * Mathf.Sin(t * 0.7f)) * k;
                    p.armL.To(new Limb(-0.08f, -0.06f + 0.025f * Mathf.Sin(t * 2.6f), 0.46f, -1, -0.5f, 0, -48, -4), k); p.armR.To(new Limb(0.22f, -0.38f, 0.14f, 1, 0, -0.5f, 0, 0), k);
                    break;
                case Manner.Squat: Crouch(ref p, k); break;
                case Manner.Lean:
                    p.hips.x += 0.1f * fell * k; p.hipTurn.z -= 6 * fell * k;
                    p.chestTurn += V(-2, 0, -11 * fell) * k; p.head.z += 8 * fell * k;
                    p.armL.To(new Limb(0.08f, -0.13f, 0.17f, -1, -0.3f, 0, 20, 30), k); p.armR.To(new Limb(-0.05f, -0.17f, 0.2f, 1, -0.3f, 0, 20, 0), k);
                    break;
                case Manner.Dig:
                case Manner.Scratch:
                    // Bends over something and searches it.
                    p.hips = Vector3.Lerp(p.hips, V(0, 0.6f, -0.16f), k);
                    p.hipTurn = Vector3.Lerp(p.hipTurn, V(30, 0, 0), k); p.chestTurn = Vector3.Lerp(p.chestTurn, V(62, 6 * Mathf.Sin(t * 2.1f), 0), k);
                    p.gaze *= 1 - 0.8f * k;
                    p.armL.To(new Limb(-0.1f + 0.06f * Mathf.Sin(t * 3), -0.42f, 0.24f, -1, 0.1f, -0.5f, 16, 34), k); p.armR.To(new Limb(0.13f, -0.4f, 0.2f + 0.05f * Mathf.Sin(t * 2.4f), 1, 0.1f, -0.5f, 14, 0), k);
                    break;
                case Manner.Tug:
                    // Leans into it; one arm stretches back to whom he drags.
                    p.hipTurn.x += 9 * k; p.chestTurn += V(17, -24, 0) * k; p.head.y += 14 * k;
                    p.armL.To(new Limb(-0.26f, -0.12f + 0.025f * Mathf.Sin(t * 5), -0.42f, -0.4f, 0.2f, 0.5f, 0, 60), k);
                    break;
                case Manner.Wrench:
                    // Both hands on a door that does not want to open.
                    float pull = Mathf.Max(0, Mathf.Sin(t * 4.6f));
                    p.hips += V(0, -0.07f * k, (-0.02f - 0.07f * pull) * k);
                    p.hipTurn.x += 6 * k; p.chestTurn += V(4 - 15 * pull, 0, 0) * k;
                    p.armL.To(new Limb(-0.12f, 0.06f, 0.46f + 0.05f * pull, -1, -0.4f, -0.2f, -20, 44), k); p.armR.To(new Limb(0.13f, -0.02f, 0.44f + 0.05f * pull, 1, -0.4f, -0.2f, -20, 0), k);
                    break;
                case Manner.Threaten:
                    // The weapon raised before the other one's face, the free hand at his collar.
                    float shakes = 0.012f * Mathf.Sin(t * 9) + 0.02f * Mathf.Sin(t * 2.3f);
                    p.hipTurn.x += 7 * k; p.chestTurn += V(13, 15, 0) * k; p.hips.z += 0.05f * k;
                    p.armR.To(new Limb(0.19f, -0.04f + shakes, 0.3f, 1, 0.1f, -0.4f, -40, -28), k); p.armL.To(new Limb(-0.06f, -0.16f, 0.4f + shakes, -1, -0.4f, 0, -10, 20), k);
                    break;
                default:
                    p.gaze *= 1 - 0.3f * k;
                    p.hips.x += 0.025f * Mathf.Sin(t * 0.5f + seed) * k;
                    break;
            }
        }

        /// Cloak and skirts trail behind and swing on.
        void Hang(float dt, float dead)
        {
            float step = Mathf.Sin(phase * 12.566f) * moving, falls = 1 - Ease(0.35f, 0.7f, dead);
            cape.Pull(Mathf.Clamp(slow.z * 9 + (velocity.z - slow.z) * 14 + 4 * step * (1 + run) + 1.5f * Mathf.Sin(clock * 0.8f + seed), -10, 58), 42, 6, dt);
            capeSide.Pull(Mathf.Clamp(velocity.x * 6 - turning * 0.07f, -28, 28), 40, 6, dt);
            skirt.Pull(Mathf.Clamp(slow.z * 6, -14, 34) + 5 * step, 60, 7, dt);
            bones[Hair].localRotation = Quaternion.SlerpUnclamped(Quaternion.identity, Quaternion.RotateTowards(Quaternion.identity, Quaternion.Inverse(chestTurn) * Quaternion.Euler(Mathf.Max(cape.at, chestTurn.eulerAngles.x < 90 ? 0.35f * chestTurn.eulerAngles.x : 0), 0, capeSide.at), 65), falls);
            bones[Rag].localRotation = Quaternion.SlerpUnclamped(Quaternion.identity, Quaternion.RotateTowards(Quaternion.identity, Quaternion.Inverse(hipsTurn) * Quaternion.Euler(skirt.at, 0, capeSide.at * 0.4f), 55), falls);
        }
    }
}
