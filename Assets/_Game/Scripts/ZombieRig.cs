using UnityEngine;

namespace ProtectTheKing
{
    /// Somebody who was buried and did not stay there. Drags one leg, hangs over to one side, reaches for whoever is warm. No two walk alike: every time one wakes, its lean, its limp and its arms are drawn anew.
    sealed class ZombieRig : BeastRig
    {
        const int Peasant = 0, Soldier = 1, Bloated = 2, Drowned = 3, Torso = 4, Looks = 5;
        const float Deep = 2.25f, Shallow = 0.8f; // metres below the ground in its grave: whole ones, half ones

        // ---- Its own way of going
        float lean, aside, hunch, limp, droop, wide, stride, reach, seed;
        int lame, carriage; // the leg it drags; 0 both arms reach, 1 one arm, 2 both hang, 3 one is pressed to its body
        bool bites, onBack;
        float fell = 1; // the side it lies on

        Spring jerk, nod, sway, hairSide, hairBack, rag;
        float jerkAt, run, eager, depth;

        public ZombieRig() : base(new Measures
        {
            hips = 1.07f, low = 0.13f, high = 0.2f, upper = 0.29f, fore = 0.27f, palm = 0.085f, thigh = 0.42f, shin = 0.41f, sole = 0.15f,
            shoulder = new Vector3(0.158f, 0.18f, 0), leg = new Vector3(0.085f, -0.02f, 0),
            neck = new Vector3(0, 0.235f, 0), nape = new Vector3(0, 0.045f, 0.012f), head = new Vector3(0, 0.045f, 0.012f), jaw = new Vector3(0, 0.022f, 0.008f),
            hair = new Vector3(0, 0.14f, -0.05f), hairOn = Head
        }) => Fate(1);

        public override Bounds Reach => new Bounds(new Vector3(0, 0.9f, 0.1f), new Vector3(2.8f, 2.8f, 3.2f));
        public override float Size(int variant) => variant % Looks == Bloated ? 1.08f : variant % Looks == Drowned ? 0.95f : variant % Looks == Soldier ? 1.05f : 1;
        public override float Varies => 0.07f;
        public override void Eyes(int variant, out int bone, out Vector3[] places, out float size, out Color colour)
        {
            bone = Head;
            var right = V(0.029f, 0.081f, 0.076f);
            places = variant % 10 == 5 || variant % 10 == 7 ? new[] { right } : new[] { V(-0.029f, 0.081f, 0.076f), right };
            size = 0.0052f;
            colour = variant % Looks == Drowned ? new Color(0.55f, 0.95f, 1) : new Color(0.8f, 1, 0.55f);
        }

        /// Draws lots for its gait. The fast ones come from the brain, which simply moves them faster.
        public override void Fate(uint dice)
        {
            Shuffle(dice);
            lean = Next(6, 30); aside = Next(-11, 11); hunch = Next(-6, 16); limp = Next(0.35f, 1); droop = Next(-24, 24);
            wide = Next(0.09f, 0.14f); stride = Next(0.85f, 1.2f); reach = Next(0.6f, 1); seed = Next(0, 50);
            lame = Next() < 0.5f ? LegL : LegR; carriage = (int)Next(0, 3.99f);
            onBack = Next() < 0.5f; fell = Next() < 0.5f ? -1 : 1;
        }

        // ---------------------------------------------------------------- Shape

        System.Random lots;
        float R(float from, float to) => from + (to - from) * (float)lots.NextDouble();

        public override void Draw(Shape s, int variant)
        {
            int look = variant % Looks;
            bool other = variant / Looks % 2 == 1;
            lots = new System.Random(5 + variant);
            Ink skin = look == Bloated ? Ink.Lichen : look == Drowned ? Ink.Shroud : other ? Ink.BruisedFlesh : Ink.PaleFlesh, rot = look == Drowned || look == Bloated ? Ink.BruisedFlesh : Ink.DarkHide;
            Ink shirt = look == Soldier ? other ? Ink.DeepBlue : Ink.DeepRed : look == Drowned ? other ? Ink.DeepShroud : Ink.Bone : look == Bloated ? other ? Ink.Leather : Ink.Sack : other ? Ink.DeepMoss : Ink.Umber;
            Ink legs = look == Soldier ? Ink.Rag : look == Bloated ? Ink.DarkRag : other ? Ink.Rag : Ink.Hide;
            s.Tone = look == Soldier ? -0.2f : -0.12f;
            Body(s, look, other, skin, shirt, legs);
            for (int limb = 0; limb < (look == Torso ? 2 : 4); limb++)
                if (limb < 2) ArmShape(s, limb, look, look == Peasant && other && limb == ArmL, skin, rot, shirt); else LegShape(s, limb, look, skin, rot, look == Drowned ? shirt : legs);
            Skull(s, look, other, skin);
            if (look == Soldier) Armour(s, other);
            if (look == Torso) Remains(s);
        }

        /// Earth and rot in patches.
        static float Stain(Vector3 p) => 0.8f * (Mathf.PerlinNoise(p.x * 13 + p.z * 9 + 40, p.y * 11 + p.z * 7 + 40) - 0.52f);

        /// The belly of the bloated one.
        static Vector3 Swell(Vector3 p, bool fat)
        {
            if (!fat) return Vector3.zero;
            float d = (p.y - 1.2f) / 0.19f, k = Mathf.Exp(-d * d);
            return V(p.x * 0.75f * k, -0.03f * k, p.z * (p.z > 0 ? 1.75f : 0.35f) * k);
        }

        void Body(Shape s, int look, bool other, Ink skin, Ink shirt, Ink legs)
        {
            bool fat = look == Bloated, half = look == Torso;
            s.Group = 1;
            s.Bones = Trunk;
            var rings = new Ring[half ? 12 : 13];
            int n = 0;
            if (!half) { rings[n++] = new Ring(0.985f, 0.04f, 0.05f, 0.05f, 0, -0.2f); rings[n++] = new Ring(1.03f, 0.125f, 0.082f, 0.096f, 0, -0.1f); }
            else rings[n++] = new Ring(1.1f, 0.08f, 0.055f, 0.06f, 0, -0.3f);
            rings[n++] = new Ring(1.12f, 0.132f, 0.088f, 0.095f);
            rings[n++] = new Ring(1.19f, 0.118f, 0.078f, 0.076f, 0, -0.08f);
            rings[n++] = new Ring(1.25f, 0.118f, 0.08f, 0.076f, 0, -0.05f);
            rings[n++] = new Ring(1.32f, 0.132f, 0.1f, 0.086f);
            rings[n++] = new Ring(1.4f, 0.148f, 0.112f, 0.096f, 0, 0.03f);
            rings[n++] = new Ring(1.48f, 0.16f, 0.11f, 0.1f);
            rings[n++] = new Ring(1.55f, 0.173f, 0.092f, 0.096f, 0, 0.04f);
            rings[n++] = new Ring(1.6f, 0.158f, 0.07f, 0.084f);
            rings[n++] = new Ring(1.635f, 0.082f, 0.056f, 0.066f, 0, 0.05f);
            rings[n++] = new Ring(1.655f, 0.052f, 0.044f, 0.052f, 0, -0.2f);
            rings[n] = new Ring(1.66f, 0.01f, 0.01f, 0.01f, 0, -0.2f);
            s.Loft(14, shirt, rings, false, 0, 2.25f, p => { var w = Swell(p, fat); return new Vector4(w.x, w.y, w.z, Stain(p * 1.3f) + 0.06f * Mathf.Sin(p.x * 55 + p.y * 19)); });
            // A thin neck that no longer holds the head well.
            s.Loft(8, skin, new[] { new Ring(1.6f, 0.055f, 0.045f, 0.05f, 0, -0.1f), new Ring(1.66f, 0.042f, 0.038f, 0.044f, 0.002f, -0.12f), new Ring(1.71f, 0.038f, 0.036f, 0.041f, 0.01f, -0.16f), new Ring(1.765f, 0.045f, 0.045f, 0.052f, 0.02f, -0.12f) }, false, 0, 2, p => new Vector4(0, 0, 0, Stain(p)));
            for (int side = -1; side <= 1; side += 2) s.Rod(V(side * 0.022f, 1.63f, 0.046f), V(side * 0.042f, 1.76f, 0.022f), 0.009f, 0.009f, skin, 4, 0.05f);

            // The shirt has holes: what is below should not be seen.
            if (look != Drowned && look != Soldier)
            {
                float x = other ? 0.07f : -0.07f;
                s.Ball(V(x, 1.42f, 0.082f), V(0.062f, 0.085f, 0.04f), skin, -90, 9, 5, -0.12f);
                s.Ball(V(x * 1.05f, 1.405f, 0.1f), V(0.042f, 0.062f, 0.032f), Ink.Gore, -90, 8, 5, -0.2f);
                for (int i = 0; i < (s.Fine ? 4 : 2); i++) s.Rod(V(x - 0.056f, 1.445f - i * 0.032f, 0.108f), V(x + 0.05f, 1.46f - i * 0.036f, 0.126f), 0.0095f, 0.008f, Ink.OldBone, 5, 0.1f);
            }
            if (fat)
            {
                // It has burst, and holds together badly.
                s.Bones = Trunk;
                s.Ball(V(0.05f, 1.19f, 0.185f), V(0.105f, 0.12f, 0.055f), skin, -90, 11, 6, 0.02f);
                s.Ball(V(0.055f, 1.17f, 0.215f), V(0.05f, 0.085f, 0.04f), Ink.Gore, -90, 9, 5, -0.12f, Quaternion.Euler(0, 0, 18));
                s.Rod(V(0.045f, 1.13f, 0.245f), V(0.075f, 1.02f, 0.235f), 0.021f, 0.017f, Ink.Gore, 6, 0.12f);
                s.Rod(V(0.075f, 1.02f, 0.235f), V(0.03f, 0.95f, 0.215f), 0.017f, 0.011f, Ink.Gore, 6, 0.06f);
                for (int i = 0; i < (s.Fine ? 9 : 4); i++)
                {
                    float a = i * 2.4f, r = 0.024f + i % 3 * 0.009f;
                    s.Ball(V(0.04f + Mathf.Sin(a) * 0.115f, 1.23f + Mathf.Cos(a) * 0.12f, 0.17f - 0.02f * Mathf.Abs(Mathf.Sin(a))), V(r, r, r * 0.8f), i % 2 == 0 ? Ink.Fungus : skin, -90, 6, 4, 0.05f);
                }
            }
            if (look == Drowned) Dress(s, shirt, other); else if (!half) Hem(s, shirt, legs, fat);
        }

        /// The shirt hangs out in shreds; a rope holds the trousers.
        void Hem(Shape s, Ink shirt, Ink legs, bool fat)
        {
            float belt = 1.1f, more = fat ? 1.42f : 1;
            s.Group = 9;
            s.On(Hips);
            s.Loft(12, legs, new[] { new Ring(0.975f, 0.06f, 0.06f, 0.06f, 0, -0.2f), new Ring(1.02f, 0.137f, 0.096f, 0.108f, 0, -0.06f), new Ring(1.075f, 0.142f * Mathf.Sqrt(more), 0.1f * more, 0.106f) });
            s.Loft(12, Ink.Rope, new[] { new Ring(belt - 0.03f, 0.138f * Mathf.Sqrt(more), 0.098f * more, 0.104f), new Ring(belt - 0.018f, 0.147f * Mathf.Sqrt(more), 0.107f * more, 0.112f), new Ring(belt - 0.004f, 0.139f * Mathf.Sqrt(more), 0.098f * more, 0.104f) });
            s.Bones = p => (Hips, Rag, Part(belt - 0.02f, belt - 0.16f, p.y));
            int strips = s.Fine ? 13 : 7;
            for (int i = 0; i < strips; i++)
            {
                float a = (i + R(-0.3f, 0.3f)) * Mathf.PI * 2 / strips, sin = Mathf.Sin(a), cos = Mathf.Cos(a), length = R(0.09f, 0.26f);
                Vector3 root = V(sin * 0.142f * Mathf.Sqrt(more), belt + 0.02f, cos * (cos > 0 ? 0.104f * more : 0.11f)), side = V(cos, 0, -sin) * (s.Fine ? 0.036f : 0.06f);
                Shred(s, root - side, root + side, root + V(sin * 0.04f, -length, cos * 0.04f), shirt, R(-0.12f, 0.04f), V(sin, 0, cos));
            }
        }

        /// A long wet dress. It goes with the legs, and ends in weed and tatters.
        void Dress(Shape s, Ink cloth, bool other)
        {
            s.Group = 9;
            System.Func<Vector3, (int, int, float)> with = p => (p.x < 0 ? First(LegL) : First(LegR), Hips, Mathf.Clamp(Mathf.Max(Part(0.86f, 1.02f, p.y), 0.5f - Mathf.Abs(p.x) * 6), 0, 1));
            s.Bones = with;
            s.Loft(16, cloth, new[] { new Ring(0.68f, 0.185f, 0.15f, 0.17f, 0, -0.25f, 0.1f), new Ring(0.8f, 0.175f, 0.135f, 0.155f, 0, -0.1f, 0.08f), new Ring(0.92f, 0.16f, 0.115f, 0.132f, 0, -0.04f, 0.05f), new Ring(1.03f, 0.145f, 0.1f, 0.115f, 0, 0, 0.02f), new Ring(1.12f, 0.135f, 0.092f, 0.1f) }, true, 8, 2, p => new Vector4(0, 0, 0, Stain(p) - 0.5f * Part(0.9f, 0.65f, p.y)), Ink.DeepShroud);
            // The tatters below go with the shins.
            s.Bones = p => (First(p.x < 0 ? LegL : LegR), First(p.x < 0 ? LegL : LegR) + 1, Part(0.72f, 0.56f, p.y));
            int strips = s.Fine ? 17 : 8;
            for (int i = 0; i < strips; i++)
            {
                float a = (i + R(-0.3f, 0.3f)) * Mathf.PI * 2 / strips, sin = Mathf.Sin(a), cos = Mathf.Cos(a);
                Vector3 root = V(sin * 0.182f, 0.7f, cos * 0.155f), side = V(cos, 0, -sin) * (s.Fine ? 0.036f : 0.07f);
                Shred(s, root - side, root + side, root + V(sin * 0.03f, -R(0.18f, 0.46f), cos * 0.03f), i % 5 == 0 ? Ink.DeepMoss : cloth, R(-0.35f, -0.2f), V(sin, 0, cos));
            }
            // Water weed over one shoulder.
            s.Bones = Trunk;
            float x = other ? -1 : 1;
            for (int i = 0; i < (s.Fine ? 5 : 2); i++)
            {
                float y = 1.61f - i * 0.028f, u = x * (0.12f - i * 0.035f);
                Shred(s, V(u - 0.014f, y, 0.082f + i * 0.007f), V(u + 0.014f, y, 0.082f + i * 0.007f), V(u - x * 0.05f, y - R(0.22f, 0.38f), 0.135f), Ink.DeepMoss, R(-0.1f, 0.05f), V(0, 0, 1));
            }
        }

        /// What hangs out of a half one.
        void Remains(Shape s)
        {
            s.Group = 9;
            s.On(Hips);
            s.Ball(V(0, 1.085f, 0), V(0.115f, 0.05f, 0.08f), Ink.Gore, -90, 10, 5, -0.1f);
            Vector3 at = V(0, 1.08f, -0.03f);
            for (int i = 0; i < (s.Fine ? 7 : 4); i++) // its spine
            {
                var next = at + V(Mathf.Sin(i * 1.3f) * 0.012f, s.Fine ? -0.04f : -0.07f, 0.004f);
                s.Ball((at + next) * 0.5f, V(0.022f, 0.017f, 0.022f), Ink.OldBone, -90, 6, 4, 0.05f);
                Spike(s, next + V(0, 0.02f, -0.01f), next + V(0, 0.005f, -0.05f), 0.009f, Ink.OldBone, 0.05f);
                at = next;
            }
            for (int k = 0; k < 3; k++)
            {
                at = V(-0.06f + k * 0.055f, 1.07f, 0.03f);
                for (int i = 0; i < (s.Fine ? 5 : 2); i++) { var next = at + V(Mathf.Sin(i * 2 + k * 1.7f) * 0.05f, s.Fine ? -0.075f : -0.17f, Mathf.Cos(i * 1.7f + k) * 0.014f); s.Rod(at, next, 0.017f, 0.014f, Ink.Gore, 5, i % 2 * 0.1f); at = next; }
            }
            int strips = s.Fine ? 12 : 6;
            for (int i = 0; i < strips; i++)
            {
                float a = i * Mathf.PI * 2 / strips, sin = Mathf.Sin(a), cos = Mathf.Cos(a);
                Vector3 root = V(sin * 0.128f, 1.13f, cos * 0.09f), side = V(cos, 0, -sin) * (s.Fine ? 0.036f : 0.06f);
                Shred(s, root - side, root + side, root + V(sin * 0.03f, -R(0.1f, 0.34f), cos * 0.02f), i % 4 == 0 ? Ink.Gore : Ink.DarkRag, R(-0.12f, 0.04f), V(sin, 0, cos));
            }
        }

        void ArmShape(Shape s, int limb, int look, bool stump, Ink skin, Ink rot, Ink shirt)
        {
            int first = First(limb), side = Side(limb);
            Vector3 top = Place(first), joint = Place(first + 1), wrist = Place(first + 2), knuckles = Place(first + 3);
            float t = top.y, j = joint.y, w = wrist.y, k = look == Bloated ? 1.4f : look == Drowned ? 0.84f : 1;
            bool bare = look == Peasant && limb == ArmR || look == Torso && limb == ArmL;
            s.Group = 2 + limb;
            s.At(V(top.x, 0, top.z));
            s.Bones = Along(limb);
            Ring O(float y, float r, float shade = 0, float back = 1) => new Ring(y, r * k, r * k, r * k * back, 0, shade);
            s.Loft(9, bare ? skin : shirt, Upward(O(t + 0.034f, 0.012f), O(t + 0.022f, 0.044f), O(t - 0.03f, 0.057f, 0.04f), O(t - 0.11f, 0.05f), O(t - 0.2f, 0.044f, -0.05f), O(j + 0.02f, 0.042f), O(j - 0.03f, 0.043f, -0.04f), O(j - 0.05f, 0.03f, -0.3f)), false, 0, 2, p => new Vector4(0, 0, 0, Stain(p + top)));
            // Between arm and trunk, so that nothing gapes when it reaches out.
            s.Bones = _ => (Chest, first, 0.5f);
            s.Ball(V(side * -0.012f, t - 0.004f, 0), V(0.062f, 0.05f, 0.06f) * k, bare ? skin : shirt, -90, 8, 5, -0.02f);
            s.Bones = Along(limb);
            int tatters = s.Fine ? 6 : 3;
            for (int i = 0; i < tatters; i++)
            {
                float a = i * Mathf.PI * 2 / tatters + side, sin = Mathf.Sin(a), cos = Mathf.Cos(a);
                Vector3 root = V(sin * 0.041f * k, (bare ? t - 0.09f : j - 0.02f), cos * 0.041f * k), half = V(cos, 0, -sin) * 0.022f;
                Shred(s, root - half, root + half, root + V(sin * 0.022f, -R(0.06f, 0.15f), cos * 0.022f), shirt, R(-0.15f, 0), V(sin, 0, cos));
            }
            if (stump)
            {
                // The arm ends at the elbow.
                s.On(first + 1);
                s.Ball(V(0, j - 0.03f, 0), V(0.036f, 0.035f, 0.036f), Ink.Gore, -90, 7, 4, -0.05f);
                s.Rod(V(0.006f, j - 0.03f, 0), V(0.012f, j - 0.125f, 0.008f), 0.014f, 0.007f, Ink.OldBone, 5, 0.1f);
                s.Rod(V(-0.012f, j - 0.03f, 0), V(-0.018f, j - 0.09f, -0.004f), 0.01f, 0.003f, Ink.OldBone, 5, 0.1f);
                s.AtFeet();
                return;
            }
            s.Loft(8, skin, Upward(O(j + 0.03f, 0.03f), O(j - 0.02f, 0.036f), O(j - 0.08f, 0.037f, 0.03f), O(j - 0.17f, 0.029f, -0.06f), O(w + 0.02f, 0.023f, -0.1f), O(w - 0.012f, 0.02f, -0.1f)), false, 0, 2, p => new Vector4(0, 0, 0, Stain(p + top)));
            if (limb == ArmL && look != Bloated)
            {
                // Flesh is missing here down to the bone.
                s.On(first + 1);
                s.Ball(V(-0.012f, j - 0.12f, 0.014f), V(0.027f, 0.062f, 0.024f), Ink.Gore, -90, 7, 4, -0.1f);
                s.Rod(V(-0.018f, j - 0.075f, 0.032f), V(-0.012f, j - 0.17f, 0.032f), 0.009f, 0.008f, Ink.OldBone, 5, 0.12f);
            }
            s.On(first + 2);
            float palm = knuckles.y, broad = 0.036f * k;
            s.Loft(7, skin, new[] { new Ring(palm - 0.012f, 0.0005f, 0.0005f, 0.0005f), new Ring(palm - 0.006f, broad * 0.85f, 0.012f, 0.012f), new Ring(palm + 0.01f, broad, 0.016f, 0.015f), new Ring((palm + w) * 0.5f, broad * 0.82f, 0.017f, 0.016f), new Ring(w + 0.006f, 0.021f, 0.019f, 0.019f) }, false, 0, 2.6f);
            s.On(first + 3);
            int fingers = s.Fine ? 4 : 3;
            for (int i = 0; i < fingers; i++)
            {
                float u = i / (fingers - 1f) * 2 - 1, longer = 1 - 0.18f * u * u;
                Vector3 root = V(u * broad * 0.82f, palm, 0), way = V(Mathf.Sin(u * 0.3f), -Mathf.Cos(u * 0.3f), 0), bent = root + way * (0.045f * longer) + V(0, 0, 0.014f), tip = root + way * (0.085f * longer) + V(0, 0, 0.004f);
                s.Rod(root, bent, 0.0105f * k, 0.009f * k, skin, 5, 0.03f);
                s.Rod(bent, tip, 0.009f * k, 0.007f, i == 1 && limb == ArmR ? Ink.OldBone : skin, 4, -0.04f);
                Spike(s, tip, tip + way * 0.022f - V(0, 0, 0.007f), 0.0075f, Ink.Claw, 0.1f, 4);
            }
            Vector3 from = V(-side * broad * 0.8f, Mathf.Lerp(palm, w, 0.45f), 0), knee = from + V(-side * 0.026f, -0.03f, 0.014f);
            s.Rod(from, knee, 0.0115f, 0.0095f, skin, 4);
            Spike(s, knee, knee + V(-side * 0.004f, -0.045f, 0.004f), 0.0095f, skin, -0.05f, 4);
            s.AtFeet();
        }

        void LegShape(Shape s, int limb, int look, Ink skin, Ink rot, Ink cloth)
        {
            int first = First(limb), side = Side(limb);
            Vector3 top = Place(first), joint = Place(first + 1), wrist = Place(first + 2), ball = Place(first + 3);
            float t = top.y, j = joint.y, w = wrist.y, b = ball.y, k = look == Bloated ? 1.32f : look == Drowned ? 0.8f : 1;
            bool boot = look == Soldier && limb == LegR || look == Bloated;
            s.Group = 2 + limb;
            s.At(V(top.x, 0, top.z));
            s.Bones = Along(limb);
            Ring O(float y, float r, float shade = 0, float front = 1, float back = 1) => new Ring(y, r * k, r * k * front, r * k * back, 0, shade);
            if (look != Drowned)
            {
                float hem = limb == LegL ? j - 0.13f : j - 0.24f;
                s.Loft(10, cloth, Upward(O(t + 0.05f, 0.02f, -0.1f), O(t + 0.03f, 0.074f, -0.05f), O(t - 0.05f, 0.079f, 0, 1, 1.1f), O(t - 0.18f, 0.07f), O(j + 0.09f, 0.06f, -0.05f), O(j, 0.058f, 0.04f, 1.1f), O(j - 0.08f, 0.056f, -0.02f, 0.9f, 1.15f), O(hem, 0.053f, -0.1f), O(hem - 0.006f, 0.03f, -0.4f)), false, 0, 2, p => new Vector4(0, 0, 0, Stain(p + top) + 0.05f * Mathf.Sin(p.y * 60 + p.x * 20)));
                int tatters = s.Fine ? 7 : 3;
                for (int i = 0; i < tatters; i++)
                {
                    float a = i * Mathf.PI * 2 / tatters, sin = Mathf.Sin(a), cos = Mathf.Cos(a);
                    Vector3 root = V(sin * 0.052f * k, hem + 0.01f, cos * 0.052f * k), half = V(cos, 0, -sin) * 0.024f;
                    Shred(s, root - half, root + half, root + V(sin * 0.016f, -R(0.05f, 0.13f), cos * 0.016f), cloth, R(-0.2f, -0.05f), V(sin, 0, cos));
                }
                s.On(first);
                if (limb == LegL) { s.Ball(V(0.01f, t - 0.2f, 0.052f), V(0.034f, 0.05f, 0.03f), skin, -90, 7, 4, -0.1f); s.Ball(V(0.012f, t - 0.205f, 0.064f), V(0.02f, 0.032f, 0.022f), Ink.Gore, -90, 6, 4, -0.1f); }
                s.Bones = Along(limb);
            }
            else s.Loft(8, skin, Upward(O(t + 0.03f, 0.03f), O(t - 0.05f, 0.075f), O(t - 0.2f, 0.063f), O(j + 0.05f, 0.047f), O(j, 0.049f, 0.05f), O(j - 0.05f, 0.043f)), false, 0, 2, p => new Vector4(0, 0, 0, Stain(p + top)));
            Ink calf = boot ? Ink.Boot : skin;
            s.Loft(9, calf, Upward(O(j - 0.02f, 0.042f), O(j - 0.1f, 0.05f, 0, 0.85f, 1.2f), O(j - 0.2f, 0.043f, -0.03f, 0.9f, 1.15f), O(j - 0.31f, 0.032f, -0.06f), O(w + 0.03f, 0.031f), O(w - 0.02f, 0.03f, -0.05f)), false, 0, 2, p => new Vector4(0, 0, 0, boot ? 0 : Stain(p + top)));
            if (limb == LegL && !boot)
            {
                s.On(first + 1);
                s.Ball(V(0, j - 0.25f, 0.018f), V(0.028f, 0.055f, 0.025f), Ink.Gore, -90, 7, 4, -0.1f);
                s.Rod(V(0.003f, j - 0.19f, 0.041f), V(0, j - 0.31f, 0.036f), 0.01f, 0.009f, Ink.OldBone, 5, 0.12f);
            }
            // The foot hangs straight down here: its heel points backwards, its sole too.
            s.On(first + 2);
            s.Loft(8, calf, new[] { new Ring(b - 0.01f, 0.03f, 0.014f, 0.016f, 0, -0.1f), new Ring(b + 0.01f, 0.043f * k, 0.022f, 0.022f), new Ring(b + 0.06f, 0.039f * k, 0.033f, 0.03f, 0, 0.03f), new Ring(b + 0.11f, 0.034f * k, 0.04f, 0.055f), new Ring(w, 0.034f * k, 0.036f, 0.082f), new Ring(w + 0.025f, 0.03f * k, 0.03f, 0.07f, 0, -0.1f), new Ring(w + 0.035f, 0.01f, 0.01f, 0.02f) }, false, 0, 2.4f, p => new Vector4(0, 0, 0, boot ? 0 : Stain(p + top)));
            s.On(first + 3);
            if (boot) s.Ball(V(0, b - 0.012f, 0), V(0.041f, 0.055f, 0.022f), Ink.Boot, -90, 8, 5);
            else for (int i = 0; i < (s.Fine ? 5 : 2); i++)
            {
                float u = s.Fine ? i / 2f - 1 : i * 1.2f - 0.6f;
                Vector3 root = V(u * 0.032f * k, b + 0.004f, 0);
                s.Rod(root, root + V(u * 0.004f, -0.05f + 0.008f * side * u, 0.002f), s.Fine ? 0.0105f : 0.02f, 0.0085f, skin, 4, -0.04f);
            }
            s.AtFeet();
        }

        void Skull(Shape s, int look, bool other, Ink skin)
        {
            Vector3 at = Place(Head);
            bool bare = look == Soldier && other || look == Torso && !other; // little skin left on the skull
            Ink face = bare ? Ink.OldBone : skin;
            float k = look == Bloated ? 1.13f : 1;
            s.Group = 8;
            s.On(Head);
            s.At(at);
            Ring O(float y, float x, float front, float back, float shade = 0) => new Ring(y, x * k, front, back * (0.5f + 0.5f * k), 0, shade);
            s.Loft(14, face, new[] { O(-0.012f, 0.026f, 0.05f, 0.035f, -0.3f), O(0.008f, 0.044f, 0.074f, 0.06f, -0.1f), O(0.034f, 0.054f, 0.08f, 0.084f, -0.02f), O(0.058f, 0.064f, 0.081f, 0.096f, 0.08f), O(0.081f, 0.061f, 0.072f, 0.104f, -0.08f), O(0.106f, 0.067f, 0.088f, 0.11f, 0.1f), O(0.14f, 0.069f, 0.08f, 0.112f), O(0.175f, 0.058f, 0.058f, 0.094f), O(0.2f, 0.036f, 0.033f, 0.06f), new Ring(0.209f, 0.0005f, 0.0005f, 0.0005f, -0.015f) }, false, 0, 2.25f, p =>
            {
                float x = Mathf.Abs(p.x), front = p.z > 0 ? 1 : 0, socket = front * Part(0.024f, 0.004f, Mathf.Abs(p.y - 0.081f)) * Part(0.026f, 0.006f, Mathf.Abs(x - 0.029f)), cheek = front * Part(0.024f, 0, Mathf.Abs(p.y - 0.034f)) * Part(0.018f, 0.045f, x) * (look == Bloated ? -0.5f : 1);
                return new Vector4(-Mathf.Sign(p.x) * 0.01f * cheek, 0, -0.016f * socket, -0.4f * socket - 0.2f * Mathf.Max(0, cheek) + (bare ? 0.6f : 1.05f) * Stain((p + at) * 1.5f));
            });
            for (int side = -1; side <= 1; side += 2)
            {
                bool empty = side < 0 && (look == Peasant && other || look == Bloated && other);
                s.Ball(V(side * 0.029f, 0.081f, empty ? 0.066f : 0.06f), empty ? V(0.023f, 0.022f, 0.016f) : V(0.019f, 0.017f, 0.015f), empty ? Ink.Gore : Ink.Maw, -90, 8, 5, -0.25f);
                if (!bare) s.Ball(V(side * 0.067f * k, 0.066f, -0.012f), V(0.008f, 0.021f, 0.014f), face, -90, 5, 4, -0.08f, Quaternion.Euler(0, side * 20, 0));
            }
            // A nose that has rotted away, or nearly.
            if (bare || look == Peasant && !other) for (int side = -1; side <= 1; side += 2) s.Box(V(side * 0.0075f, 0.05f, 0.079f), V(0.009f, 0.022f, 0.01f), Ink.Maw, Quaternion.Euler(0, 0, side * 14), -0.3f);
            else { s.Rod(V(0, 0.077f, 0.074f), V(0.002f, 0.047f, 0.096f), 0.008f, 0.0125f, face, 5, 0.04f); s.Box(V(0, 0.043f, 0.088f), V(0.018f, 0.006f, 0.014f), Ink.Maw, null, -0.2f); }
            s.Ball(V(0, 0.002f, 0.03f), V(0.042f, 0.013f, 0.044f), Ink.Maw, -90, 8, 4, -0.3f);
            Teeth(s, V(0, 0.006f, 0.02f), 0.036f, 0.054f, -1, s.Fine ? 9 : 4);
            // One cheek is gone.
            float torn = other ? -1 : 1;
            s.Ball(V(torn * 0.047f * k, 0.018f, 0.038f), V(0.012f, 0.022f, 0.027f), Ink.Gore, -90, 7, 4, -0.12f);
            if (s.Fine) for (int i = 0; i < 4; i++) Spike(s, V(torn * 0.056f * k, 0.022f, 0.024f + i * 0.0095f), V(torn * 0.055f * k, 0.003f, 0.025f + i * 0.0095f), 0.0048f, Ink.OldBone, 0.12f);
            if (look == Peasant && !other)
            {
                // Somebody has already tried.
                s.Ball(V(-0.034f, 0.18f, 0.012f), V(0.033f, 0.028f, 0.045f), Ink.Gore, -90, 8, 4, -0.1f);
                for (int i = 0; i < (s.Fine ? 6 : 3); i++) { float a = i * 1.05f; Spike(s, V(-0.034f + Mathf.Sin(a) * 0.029f, 0.186f, 0.012f + Mathf.Cos(a) * 0.041f), V(-0.036f + Mathf.Sin(a) * 0.027f, 0.216f + i % 2 * 0.01f, 0.012f + Mathf.Cos(a) * 0.037f), 0.013f, Ink.OldBone, 0.05f, 4); }
            }
            s.On(Jaw);
            float slack = other ? 0.005f : -0.003f;
            s.Loft(10, face, new[] { new Ring(-0.052f, 0.0005f, 0.0005f, 0.0005f, 0.05f, -0.2f), new Ring(-0.043f, 0.025f * k, 0.074f, 0.0f, 0, -0.1f), new Ring(-0.026f, 0.041f * k, 0.079f, 0.02f), new Ring(-0.012f, 0.046f * k, 0.074f, 0.03f, 0, 0.04f), new Ring(-0.008f, 0.032f, 0.052f, 0.014f, 0, -0.4f) }, false, 0, 2.2f, p => new Vector4(slack, 0, 0, 0.5f * Stain(p + at)));
            s.Ball(V(slack, -0.011f, 0.032f), V(0.036f, 0.007f, 0.038f), Ink.Maw, 0, 8, 3, -0.2f);
            Teeth(s, V(slack, -0.012f, 0.016f), 0.035f, 0.052f, 1, s.Fine ? 8 : 3);
            s.AtFeet();
            Hairs(s, look, other, at);
        }

        static void Teeth(Shape s, Vector3 middle, float wide, float ahead, int up, int count)
        {
            for (int i = 0; i < count; i++)
            {
                if (count > 5 && i == (up > 0 ? 2 : 5)) continue; // some are missing
                float a = Mathf.Lerp(-1.4f, 1.4f, i / (count - 1f)), sin = Mathf.Sin(a), cos = Mathf.Cos(a);
                var root = middle + V(sin * wide, 0, cos * ahead);
                s.Rod(root, root + V(0, up * (0.012f + 0.005f * Mathf.Abs(Mathf.Sin(i * 5.1f))), 0), 0.0062f, 0.0045f, Ink.OldBone, 4, 0.12f);
            }
        }

        void Hairs(Shape s, int look, bool other, Vector3 head)
        {
            if (look == Soldier && !other || look == Bloated && !other || look == Torso && other) return; // a helmet, or bald
            bool woman = look == Drowned;
            Ink hair = woman ? other ? Ink.Umber : Ink.Black : look == Torso || look == Soldier ? Ink.Grey : Ink.Hair;
            float top = Place(Hair).y;
            s.Group = 10;
            s.Bones = p => (Head, Hair, Part(top - 0.01f, top - 0.16f, p.y) * 0.9f);
            if (woman) s.Ball(head + V(0, 0.115f, -0.018f), V(0.081f, 0.118f, 0.108f), hair, -12, 12, 6, -0.12f);
            int strands = woman ? s.Fine ? 30 : 12 : s.Fine ? 15 : 7;
            for (int i = 0; i < strands; i++)
            {
                float a = woman ? i * Mathf.PI * 2 / strands : 1 + (Mathf.PI * 2 - 2) * i / (strands - 1f), sin = Mathf.Sin(a), cos = Mathf.Cos(a);
                bool face = cos > 0.72f;
                if (woman && face && Mathf.Abs(sin) < 0.18f) continue; // one eye looks out between them
                float length = woman ? face ? R(0.16f, 0.3f) : R(0.36f, 0.56f) : R(0.05f, 0.15f), broad = woman ? s.Fine ? 0.017f : 0.036f : 0.014f;
                Vector3 root = head + V(sin * 0.042f, 0.197f, cos * 0.045f - 0.018f), half = V(cos, 0, -sin) * broad, over = head + V(sin * 0.081f, 0.115f, cos * (cos > 0 ? 0.099f : 0.112f) - 0.012f), end = over + V(sin * 0.02f, -length, cos * 0.012f);
                foreach (int seen in new[] { 1, -1 }) s.Facet(V(sin, 0.4f, cos) * seen, hair, -0.12f, root - half * 0.5f, root + half * 0.5f, over + half, over - half);
                Shred(s, over - half, over + half, end, hair, R(-0.18f, -0.04f), V(sin, 0, cos));
            }
        }

        /// What the king gave him once: a dented helmet, a broken breastplate, mail. And the arrow that he died of.
        void Armour(Shape s, bool other)
        {
            Vector3 head = Place(Head);
            s.Group = 11;
            if (!other)
            {
                s.On(Head);
                s.At(head + V(0.004f, 0, -0.004f), Quaternion.Euler(-4, 0, 7));
                s.Loft(12, Ink.Iron, new[] { new Ring(0.096f, 0.083f, 0.103f, 0.127f, 0, -0.1f), new Ring(0.115f, 0.085f, 0.104f, 0.129f, 0, 0.05f), new Ring(0.16f, 0.084f, 0.099f, 0.13f), new Ring(0.2f, 0.068f, 0.076f, 0.106f, 0, 0.05f), new Ring(0.226f, 0.034f, 0.038f, 0.052f, -0.008f), new Ring(0.236f, 0.0005f, 0.0005f, 0.0005f, -0.01f) }, true, 0, 2, p => new Vector4(0, 0, p.x > 0.02f && p.z < 0 ? 0.01f * Part(0.12f, 0.19f, p.y) : 0, 1.1f * Stain(p * 1.6f)), Ink.Rust);
                for (int side = -1; side <= 1; side += 2) // a crest, and what is left of the cheek pieces
                {
                    s.Rod(V(0, 0.238f, -0.015f), side < 0 ? V(0, 0.12f, 0.108f) : V(0, 0.12f, -0.133f), 0.011f, 0.009f, Ink.Rust, 5);
                    if (side < 0) s.Box(V(side * 0.077f, 0.052f, 0.03f), V(0.007f, 0.09f, 0.06f), Ink.Iron, Quaternion.Euler(0, side * -18, side * 6), -0.05f, 1.2f);
                }
                s.Loft(12, Ink.Rust, new[] { new Ring(0.092f, 0.087f, 0.107f, 0.131f), new Ring(0.104f, 0.092f, 0.112f, 0.136f, 0, 0.1f), new Ring(0.116f, 0.087f, 0.107f, 0.131f) });
                s.Box(V(0, 0.077f, 0.104f), V(0.016f, 0.064f, 0.008f), Ink.Iron, Quaternion.Euler(4, 0, -3)); // nose guard
                // Mail hangs down to the neck, torn on one side.
                s.Bones = p => (Head, Nape, Part(head.y + 0.06f, head.y - 0.05f, p.y));
                for (int i = 0; i < (s.Fine ? 11 : 5); i++)
                {
                    float a = 1.25f + i * (Mathf.PI * 2 - 2.5f) / (s.Fine ? 10f : 4f), sin = Mathf.Sin(a), cos = Mathf.Cos(a);
                    Vector3 root = V(sin * 0.083f, 0.105f, cos * 0.112f - 0.008f), half = V(cos, 0, -sin) * (s.Fine ? 0.029f : 0.06f);
                    Shred(s, root - half, root + half, root + V(sin * 0.025f, i < 3 ? -0.07f : -R(0.13f, 0.18f), cos * 0.02f), Ink.Mail, R(-0.1f, 0.05f), V(sin, 0, cos));
                }
                s.AtFeet();
            }
            // Half of the breastplate is left; mail below it.
            s.Bones = Trunk;
            s.Loft(14, Ink.Mail, new[] { new Ring(1.06f, 0.157f, 0.115f, 0.122f, 0, -0.25f, 0.03f), new Ring(1.13f, 0.15f, 0.108f, 0.114f, 0, -0.1f, 0.02f), new Ring(1.22f, 0.137f, 0.098f, 0.098f), new Ring(1.3f, 0.145f, 0.108f, 0.1f, 0, 0.05f) }, true, 0, 2.2f, p => new Vector4(0, -0.05f * Mathf.Abs(Mathf.Sin(p.x * 23 + p.z * 11)) * Part(1.12f, 1.05f, p.y), 0, 0.12f * Mathf.Sin(p.y * 190) + Stain(p)));
            float x = other ? -1 : 1;
            s.On(Chest);
            s.At(V(x * 0.012f, 0, 0), Quaternion.Euler(0, 180, x * 3)); // drawn as a back, worn in front
            s.Loft(12, Ink.Rust, new[] { new Ring(1.27f, 0.148f, 0.02f, 0.12f, 0, -0.1f, 0, 80), new Ring(1.35f, 0.161f, 0.02f, 0.138f, 0, 0.05f, 0, 80), new Ring(1.45f, 0.17f, 0.02f, 0.14f, 0, 0, 0, 82), new Ring(1.53f, 0.166f, 0.02f, 0.12f, 0, 0.05f, 0, 90), new Ring(1.58f, 0.12f, 0.02f, 0.09f, 0, -0.05f, 0, 105) }, true, 0, 2.2f, p => new Vector4(0, 0, 0, Stain(p * 1.7f) * 1.2f), Ink.Iron);
            s.AtFeet();
            // A shoulder plate on one side only.
            int arm = First(other ? ArmL : ArmR);
            s.On(arm);
            var shoulder = Place(arm);
            for (int i = 0; i < 2; i++) s.Ball(shoulder + V(x * 0.008f, -0.022f - i * 0.05f, 0), V(0.072f - i * 0.008f, 0.066f, 0.076f - i * 0.006f), i == 0 ? Ink.Rust : Ink.Iron, 12, 9, 3, 0, Quaternion.Euler(0, 0, x * -24));
            // The arrow.
            s.On(Chest);
            Vector3 wound = V(-x * 0.055f, 1.5f, 0.118f), way = V(-x * 0.32f, 0.3f, 1).normalized, end = wound + way * 0.3f;
            s.Rod(wound, end, 0.0065f, 0.0065f, Ink.Wood, 5, 0.1f);
            for (int i = 0; i < 3; i++) { var up = Quaternion.AngleAxis(i * 120, way) * Vector3.Cross(way, Vector3.right).normalized * 0.026f; foreach (int face in new[] { 1, -1 }) s.Facet(Vector3.Cross(up, way) * face, Ink.Bone, 0, end - way * 0.085f, end - way * 0.07f + up, end - way * 0.008f + up, end); }
            s.Ball(wound, V(0.026f, 0.028f, 0.016f), Ink.Gore, -90, 6, 4);
        }

        // ---------------------------------------------------------------- Movement

        bool Half => variant % Looks == Torso || crippled;
        /// Its legs no longer carry it: from now on it crawls.
        public override bool Crippled { get => crippled; set { if (value && !crippled) softly = true; crippled = value; } }
        bool crippled, trips;

        protected override float Span => 0.56f;
        protected override float RiseTime => Half ? 1.3f : 2.1f;
        protected override bool Creeps => Half;
        protected override void Stance(ref Pose p, float k)
        {
            if (Half) return;
            p.hips = Vector3.Lerp(p.hips, V(0, 0.9f, -0.04f), k); p.hipTurn = Vector3.Lerp(p.hipTurn, V(6, 0, 0), k); p.chestTurn = Vector3.Lerp(p.chestTurn, V(13, 0, aside * 0.4f), k);
        }

        public override float Impact(CreatureMove move)
        {
            if (move > CreatureMove.Down) return NewImpact(move);
            switch (move)
            {
                case CreatureMove.Attack: return 0.68f;
                case CreatureMove.Heavy: return 1.15f;
                case CreatureMove.Scream: return 0.5f;
                case CreatureMove.Emerge: return buried ? 0.35f : 0.9f;
                default: return 0.12f;
            }
        }

        public override float Length(CreatureMove move)
        {
            if (move > CreatureMove.Down) return NewLength(move);
            switch (move)
            {
                case CreatureMove.Attack: return 1.45f;
                case CreatureMove.Heavy: return 2.1f;
                case CreatureMove.Scream: return 1.7f;
                case CreatureMove.Emerge: return buried ? Half ? 1.8f : 3.2f : Half ? 0.9f : 2.5f;
                case CreatureMove.Return: return 2.8f;
                case CreatureMove.Hit: return 0.75f;
                case CreatureMove.Down: return Half ? 1.6f : 3.1f;
                default: return 1.9f;
            }
        }

        public override void Step(float dt, in CreatureNow now)
        {
            if (dt <= 0) return;
            if (Sense(dt, now))
            {
                bites = Next() < 0.6f;
                if (now.move == CreatureMove.Die || now.move == CreatureMove.Down)
                {
                    // Away from the blow; one whose legs give way, or who is only spent, sinks onto its knees.
                    fell = side;
                    onBack = Next() < Mathf.Clamp(0.5f - reel.way.z * 0.75f, 0.06f, 0.94f);
                    kneels = !Half && reel.force < 1.3f && Next() < (reel.part >= BodyPart.LegL ? 0.55f : now.move == CreatureMove.Down ? 0.15f : 0.28f);
                    trips = !Half && now.move == CreatureMove.Die && reel.part >= BodyPart.LegL && Next() < 0.7f;
                    thrown = onBack && !kneels ? Mathf.Clamp01(reel.force - 0.9f) : 0;
                }
            }
            bool hunting = now.mood == CreatureMood.Hunt, busy = now.time >= 0 || now.hidden > 0 || now.mannered > 0.1f;
            run = Mathf.Lerp(run, Mathf.InverseLerp(2.3f, 4, speed), Follow(6, dt));
            float close = now.looks ? Mathf.InverseLerp(7, 2.5f, new Vector2(target.x, target.z).magnitude) : 0;
            eager = Mathf.Lerp(eager, hunting && !busy ? 0.25f + 0.75f * close : 0, Follow(3, dt));
            sway.Pull(Vector3.Dot(slow - velocity, Vector3.forward), 50, 7, dt);
            // Something pulls at it now and then.
            if (clock > jerkAt) { jerkAt = clock + Next(0.5f, 2.8f); jerk.speed += Next(4, 9) * (Next() < 0.5f ? -1 : 1); nod.speed += Next(-60, 60); }
            jerk.Pull(0, 160, 10, dt);
            nod.Pull(0, 40, 4.5f, dt);

            var p = Half ? Dragging() : Usual();
            float down = 0;
            if (now.mannered > 0) Behave(ref p, now.manner, now.mannered);
            if (now.hidden > 0 && now.time < 0) { if (buried) down = Half ? Shallow : Deep; else Fall(ref p, 1); }
            if (now.time >= 0) Perform(ref p, now.move, now.time, ref down);
            if (down != depth || down > 0) { depth = down; bones[0].parent.localPosition = new Vector3(0, -down * bones[0].parent.localScale.y, 0); }

            float beat = Half ? Mathf.Max(0.5f, speed / 0.62f) : Mathf.Max(0.5f, speed / (0.6f + 0.3f * speed)) / stride;
            Gait(dt, p, Half ? 0 : LegL, Half ? 0.6f : Mathf.Lerp(0.63f, 0.38f, run), beat, Mathf.Lerp(0.09f, 0.17f, run));
            if (!Half) paws[lame].lift *= 1 - 0.85f * limp * (1 - run); // it scrapes over the ground
            Gaze(dt, now.looks && now.dead <= 0, new Vector2(20 * Mathf.Sin(clock * 0.4f), 12), busy || hunting ? 6 : 3, 75);
            Show(dt, ref p, Half ? 1 : Mathf.Max(0.1f, Ease(0.4f, 0.8f, now.dead)), 57, 60);
            Hang(dt, now.dead);
        }

        static void Arm(ref Pose p, int which, in Limb limb, float k) { if (which < 0) p.armL.To(limb, k); else p.armR.To(limb, k); }

        /// Stands crooked, falls from one leg onto the other, and catches itself every time.
        Pose Usual()
        {
            float round = phase * Mathf.PI * 2, walk = moving * (1 - run), still = 1 - moving, breath = Mathf.Sin(clock * 0.9f + seed);
            float forth = Mathf.Cos(round) * moving, over = Mathf.Cos(round - 1.95f) * moving, bad = lame == LegL ? -1 : 1, dip = Mathf.Max(0, -bad * over) * limp * walk;
            // over: 1 when it stands on its left leg. The bad leg comes late and turns outwards.
            paws[LegL].offset = lame == LegL ? 0.09f * limp * walk : 0; paws[LegR].offset = 0.5f + (lame == LegR ? 0.09f * limp * walk : 0);
            for (int i = LegL; i <= LegR; i++)
            {
                paws[i].home = V(Side(i) * wide, 0, i == lame ? -0.05f * still : 0.04f * still);
                paws[i].splay = i == lame ? Side(i) * 34 * limp * (1 - 0.6f * run) : 0;
            }
            dip = Mathf.Max(0, (lame == LegL ? over : -over)) * limp * walk;
            float push = Mathf.Clamp(sway.at, -2, 2), low = lean * (1 - 0.35f * run) + 15 * run + 9 * eager;
            var p = new Pose
            {
                gaze = 0.85f,
                hips = V(-0.045f * over + 0.012f * breath * still, 0.918f - 0.016f * moving - 0.06f * dip - 0.05f * run + 0.035f * Mathf.Cos(round * 2 + 0.8f) * run, -0.04f - 0.0013f * low - 0.02f * push),
                hipTurn = V(4 + 0.35f * low + 3 * push, 10 * forth + 7 * bad * dip, 4 * over - bad * 7 * dip),
                chestTurn = V(low + 9 * dip + 1.5f * breath + 6 * push + 3 * jerk.at, -12 * forth + 18 * jerk.at, aside * (1 - 0.5f * run) - 6 * over + bad * 9 * dip + 8 * jerk.at),
                head = V(hunch + 7 * dip + nod.at * 0.5f, 5 * Mathf.Sin(clock * 0.5f + seed), droop * (1 - 0.5f * run) + nod.at),
                jaw = 9 + 5 * breath + 13 * eager + 14 * run + 5 * dip,
            };
            p.legL.bend = V(-0.18f, 0.1f, 1); p.legR.bend = V(0.18f, 0.1f, 1);
            // Arms hang, one is raised, or both; the nearer its victim, the more they reach.
            float idle = 0.012f * breath;
            for (int x = -1; x <= 1; x += 2)
            {
                float swing = x * forth;
                var arm = new Limb(x * 0.215f, -0.33f + idle, 0.06f + 0.004f * low + 0.1f * swing * (1 + 2 * jerk.at), x, 0.1f, -0.8f, 10, 28);
                var up = new Limb(x * 0.15f, 0.06f + 0.05f * x * Mathf.Sin(clock * 1.3f + seed), 0.47f, x, -0.5f, -0.25f, 34 + 9 * Mathf.Sin(clock * 1.7f + x), 14 - 16 * eager);
                bool bearer = x * bad > 0;
                float raised = carriage == 0 ? 0.85f : carriage == 1 && bearer ? 0.9f : 0;
                arm.To(up, Mathf.Clamp01(Mathf.Max(raised * reach, eager * (carriage == 3 && !bearer ? 0.5f : 1))));
                if (carriage == 3 && !bearer) arm.To(new Limb(-x * 0.02f, -0.1f, 0.19f, x, -0.4f, -0.3f, 42, 50), 1 - eager);
                // Runners throw them about.
                if (run > 0) arm.To(new Limb(x * (0.24f + 0.1f * reach), -0.12f + 0.16f * swing, 0.12f + 0.36f * swing, x, -0.1f, -0.7f, 28, 10), run * (1 - 0.75f * eager));
                arm.at.y += 0.05f * dip * bad * x;
                if (x < 0) p.armL = arm; else p.armR = arm;
            }
            return p;
        }

        /// A half one: pulls itself on, hand over hand.
        Pose Dragging()
        {
            float round = phase * Mathf.PI * 2, pull = Mathf.Sin(round * 2 + 0.6f) * moving, cross = Mathf.Cos(round) * moving, breath = Mathf.Sin(clock * 0.9f + seed);
            paws[ArmL].offset = 0; paws[ArmR].offset = 0.5f;
            for (int i = 0; i < 4; i++) paws[i].home = i < 2 ? V(Side(i) * 0.27f, 0, 0.42f) : V(Side(i) * 0.1f, 0, -0.6f);
            float up = 0.14f * eager;
            var p = new Pose
            {
                gaze = 0.9f,
                hips = V(0.03f * cross, 0.14f, -0.36f + 0.03f * pull),
                hipTurn = V(84 - 12 * eager, -9 * cross, 0),
                chestTurn = V(66 - 24 * up / 0.14f - 7 * pull + 2 * breath, 12 * cross + 10 * jerk.at, aside * 0.5f),
                hipSpin = 10 * cross, chestSpin = -9 * cross,
                head = V(-6 + hunch * 0.3f, 5 * jerk.at, droop * 0.7f + nod.at),
                jaw = 12 + 5 * breath + 14 * eager,
            };
            p.armL.bend = V(-1, 0.7f, -0.4f); p.armR.bend = V(1, 0.7f, -0.4f);
            p.legL = new Limb(-0.1f, -0.02f, -0.7f, 0, 1, 0.1f, 0, 0); p.legR = new Limb(0.1f, -0.02f, -0.7f, 0, 1, 0.1f, 0, 0);
            return p;
        }

        // ---------------------------------------------------------------- Moves

        void Perform(ref Pose p, CreatureMove move, float t, ref float down)
        {
            switch (move)
            {
                case CreatureMove.Emerge:
                    if (!buried) { if (Half) Fall(ref p, 1 - Ease(0, 0.8f, t)); else Rise(ref p, t / Length(CreatureMove.Emerge)); }
                    else if (Half) { down = Shallow * (1 - Ease(0.1f, 1.3f, t)); p.chestTurn.x -= 34 * Bump(0.2f, 0.7f, 1.1f, 1.7f, t); p.jaw += 30 * Bump(0.5f, 0.9f, 1.2f, 1.7f, t); }
                    else Climb(ref p, t, ref down);
                    break;
                case CreatureMove.Return: if (Half) Fall(ref p, 1 - Ease(0.6f, 2, t)); else Rise(ref p, t / Length(CreatureMove.Return)); break;
                case CreatureMove.Attack: if (Half) Snatch(ref p, t, 1); else if (bites) Grab(ref p, t); else Swipe(ref p, t); break;
                case CreatureMove.Heavy: if (Half) Snatch(ref p, t * 0.59f, 1.3f); else Slam(ref p, t); break;
                case CreatureMove.Scream: Moan(ref p, t); break;
                case CreatureMove.Hit: Hit(ref p, t); break;
                case CreatureMove.Down: float over = t / Length(move); if (over < 0.34f) Fall(ref p, Mathf.Clamp01(over / 0.3f)); else if (over < 0.44f) Fall(ref p, 1); else if (Half) Fall(ref p, 1 - Ease(0.44f, 0.95f, over)); else Rise(ref p, (over - 0.44f) / 0.56f); break;
                case CreatureMove.Die: if (trips) Trip(ref p, t / Length(CreatureMove.Die)); else Fall(ref p, t / Length(CreatureMove.Die)); break;
                default: if (Half && move != CreatureMove.Up) Snatch(ref p, t, 1); else Blow(ref p, move, t); break;
            }
        }

        bool kneels;
        float thrown;

        public override int Loses(BodyPart part) => part == BodyPart.Head ? Head : part == BodyPart.ArmL ? First(ArmL) + 1 : part == BodyPart.ArmR ? First(ArmR) + 1 : -1;

        /// What it does when nobody is near. The dead have habits too.
        void Behave(ref Pose p, Manner manner, float k)
        {
            float t = clock, breath = Mathf.Sin(t * 0.9f + seed), pull = Mathf.Clamp01(Mathf.Sin(t * 1.6f + seed) * 2.4f), s = Mathf.Sin(t * 14) * pull;
            if (manner == Manner.Sleep) { Fall(ref p, k); return; }
            if (Half)
            {
                p.gaze *= 1 - 0.8f * k;
                p.head += V(manner == Manner.Feed ? 34 - 20 * pull : 16, 12 * s, 18 * s) * k;
                p.jaw = Mathf.Lerp(p.jaw, manner == Manner.Feed ? 14 + 20 * Mathf.Abs(Mathf.Sin(t * 6)) : 20, k);
                return;
            }
            void Kneel(ref Pose p, float lean, float bow)
            {
                p.hips = Vector3.Lerp(p.hips, V(0, 0.4f, -0.14f), k);
                p.hipTurn = Vector3.Lerp(p.hipTurn, V(16, 0, 0), k);
                p.chestTurn = Vector3.Lerp(p.chestTurn, V(lean + 2 * breath, 8 * s, aside * 0.5f), k);
                p.head = Vector3.Lerp(p.head, V(bow, 9 * s, droop * 0.4f + 12 * s), k);
                p.gaze *= 1 - 0.9f * k;
                p.legL.To(new Limb(-0.14f, -0.36f, -0.34f, -0.3f, -0.4f, 1, 50, 0), k); p.legR.To(new Limb(0.14f, -0.36f, -0.34f, 0.3f, -0.4f, 1, 50, 0), k);
            }
            switch (manner)
            {
                case Manner.Sit:
                case Manner.Weep:
                    // Sits on the ground as he did when he was a man, and looks into the ashes.
                    float x = lame == LegL ? -1 : 1;
                    p.hips = Vector3.Lerp(p.hips, V(0, 0.125f, -0.12f), k);
                    p.hipTurn = Vector3.Lerp(p.hipTurn, V(-6, 0, 3 * x), k);
                    p.chestTurn = Vector3.Lerp(p.chestTurn, V(26 + 3 * breath, 5 * Mathf.Sin(t * 0.4f), aside * 0.6f + 5 * Mathf.Sin(t * 0.55f + seed)), k);
                    p.gaze *= 1 - 0.65f * k;
                    p.head += V(14, 0, 0) * k;
                    p.legL.To(x < 0 ? new Limb(-0.15f, -0.07f, 0.72f, -0.5f, 1, 0.1f, 46, 0) : new Limb(-0.16f, -0.07f, 0.4f, -0.4f, 1, 0.3f, 60, 0), k);
                    p.legR.To(x > 0 ? new Limb(0.15f, -0.07f, 0.72f, 0.5f, 1, 0.1f, 46, 0) : new Limb(0.16f, -0.07f, 0.4f, 0.4f, 1, 0.3f, 60, 0), k);
                    p.armL.To(new Limb(-0.17f, -0.3f, 0.3f, -1, 0, -0.5f, 24, 30), k); p.armR.To(new Limb(0.2f, -0.34f, 0.22f, 1, 0, -0.5f, 24, 34), k);
                    break;
                case Manner.Feed:
                    Kneel(ref p, 70 - 14 * pull, 26 - 16 * pull);
                    p.jaw = Mathf.Lerp(p.jaw, Mathf.Lerp(12 + 22 * Mathf.Abs(Mathf.Sin(t * 6)), 8, pull), k);
                    for (int i = 0; i < 2; i++) Arm(ref p, i == 0 ? -1 : 1, new Limb(Side(i) * 0.1f, -0.3f + 0.16f * pull, 0.32f - 0.08f * pull, Side(i), 0.2f, -0.5f, 34, 48), k);
                    break;
                case Manner.Dig:
                    Kneel(ref p, 58, 24);
                    for (int i = 0; i < 2; i++) { float a = t * 3.6f + seed + i * 2.6f; Arm(ref p, i == 0 ? -1 : 1, new Limb(Side(i) * 0.12f, -0.4f + 0.13f * Mathf.Sin(a), 0.34f + 0.16f * Mathf.Cos(a), Side(i), 0.4f, -0.5f, 20 + 20 * Mathf.Sin(a), 40), k); }
                    break;
                case Manner.Lean:
                case Manner.Scratch:
                    // Shoulder against a trunk, or beats his forehead against it.
                    float knock = manner == Manner.Scratch ? Mathf.Pow(Mathf.Clamp01(Mathf.Sin(t * 1.9f)), 8) : 0, to = manner == Manner.Lean ? fell : 0;
                    p.hips.x += 0.09f * to * k; p.hipTurn.z -= 5 * to * k;
                    p.chestTurn += V(8 + 12 * knock, 0, -15 * to) * k;
                    p.head += V(18 + 16 * knock, 0, -16 * to) * k;
                    p.gaze *= 1 - 0.8f * k;
                    Arm(ref p, fell < 0 ? -1 : 1, new Limb(fell * 0.24f, 0.16f, 0.3f, fell, -0.5f, -0.3f, -46, 8), k * 0.9f);
                    break;
                default:
                    // Stands and sways, as if it had forgotten what it wanted.
                    p.gaze *= 1 - 0.75f * k;
                    p.chestTurn += V(5, 9 * Mathf.Sin(t * 0.5f + seed), 7 * Mathf.Sin(t * 0.8f + seed)) * k;
                    p.hips.x += 0.05f * Mathf.Sin(t * 0.8f + seed) * k;
                    p.head += V(22, 0, 10 * Mathf.Sin(t * 0.3f)) * k;
                    break;
            }
        }

        /// First the fingers come through the earth. They feel about, clutch it, and pull out all the rest.
        void Climb(ref Pose p, float t, ref float down)
        {
            down = Mathf.Lerp(Deep, 1.74f, Ease(0.02f, 0.4f, t));
            down = Mathf.Lerp(down, 1.12f, Ease(0.85f, 1.45f, t));
            down = Mathf.Lerp(down, 0.5f, Ease(1.55f, 2.25f, t));
            down = Mathf.Lerp(down, 0, Ease(2.3f, 2.95f, t));
            float bent = Bump(0.85f, 1.4f, 2.4f, 3.1f, t), heave = Bump(1.45f, 1.7f, 2.1f, 2.4f, t), look = Bump(1.2f, 1.45f, 1.6f, 2, t);
            p.hips += V(0, -0.03f * bent, -0.12f * bent);
            p.hipTurn = Vector3.Lerp(p.hipTurn, V(24, 0, 0), bent);
            p.chestTurn = Vector3.Lerp(p.chestTurn, V(46 - 14 * look, 11 * side * heave, 9 * side * heave), bent);
            p.head += V(-20 * look, 0, 26 * side * look);
            p.jaw += 34 * look;
            for (int i = 0; i < 2; i++)
            {
                float x = Side(i), late = x == side ? 0 : 0.17f, feel = Mathf.Sin(t * 13 + i * 2);
                var hand = new Limb(x * 0.13f, 0.72f, 0.07f + 0.03f * feel, x, -0.2f, 0.4f, 4 * feel, -8 + 44 * Ease(0.55f, 0.8f, t) + 14 * feel);
                // Down on the ground beside the hole.
                var press = new Limb(x * 0.36f, down + 0.05f - chest.y, 0.3f - 0.1f * heave, x, 0.6f, -0.5f, -58, 12);
                hand.To(press, Ease(0.72f + late, 1.05f + late, t));
                Arm(ref p, i == 0 ? -1 : 1, hand, 1 - Ease(2.25f, 2.95f, t));
            }
            // One knee over the edge.
            var knee = new Limb(side * 0.13f, -0.42f, 0.24f, side * 0.4f, 0.3f, 1, -20, 0);
            float over = Bump(1.75f, 2.2f, 2.3f, 2.75f, t);
            if (side < 0) p.legL.To(knee, over); else p.legR.To(knee, over);
        }

        /// Gets up from where it lay, in the wrong order: the hips first, the head last.
        void Rise(ref Pose p, float f)
        {
            float twitch = Bump(0, 0.05f, 0.18f, 0.26f, f) * Mathf.Sin(f * 105), up = Ease(0.24f, 0.86f, f), hang = Bump(0.3f, 0.5f, 0.74f, 0.98f, f);
            Fall(ref p, 1 - up);
            p.chestTurn += V(-5, 6, 0) * twitch; p.head += V(0, 14, 12) * twitch;
            p.chestTurn.x += 26 * hang; p.head.x += 26 * hang; p.head.z += 18 * fell * hang;
            p.jaw += 24 * Bump(0.8f, 0.9f, 0.94f, 1, f);
        }

        /// Where its hands go, as seen from the chest.
        Vector3 Mark(float across, float far, float highest)
        {
            Vector3 d = target - chest;
            d.y = Mathf.Clamp(d.y, -0.5f, highest);
            d.x = Mathf.Clamp(d.x, -0.4f, 0.4f);
            d.z = Mathf.Max(d.z, 0.35f);
            d = d.normalized * far;
            d.x += across;
            return d;
        }

        /// Stumbles forward, clutches with both hands, pulls its victim close and bites.
        void Grab(ref Pose p, float t)
        {
            float back = Bump(0, 0.24f, 0.32f, 0.5f, t), lunge = Bump(0.34f, 0.6f, 1.02f, 1.4f, t), bite = Bump(0.6f, 0.7f, 1, 1.15f, t), tear = bite * Mathf.Sin(t * 26);
            p.hips += V(0, -0.02f * back - 0.07f * lunge, -0.07f * back + 0.2f * lunge);
            p.hipTurn.x += -5 * back + 13 * lunge;
            p.chestTurn = Vector3.Lerp(p.chestTurn + V(-14 * back, 9 * side * back, 0), V(38 + 7 * bite, 9 * tear, 7 * side), lunge);
            p.head += V(-24 * back - 10 * lunge + 24 * bite, 12 * tear, 22 * side * bite + 13 * tear);
            p.jaw = Mathf.Lerp(p.jaw, 52 * (1 - 0.8f * Ease(0.64f, 0.7f, t)) + 15 * bite * Mathf.Abs(Mathf.Sin(t * 13)), Bump(0.1f, 0.4f, 1.05f, 1.4f, t));
            for (int i = 0; i < 2; i++)
            {
                float x = Side(i), late = x == side ? 0 : 0.07f;
                var hand = new Limb(x * 0.34f, 0.18f, 0.3f, x, -0.3f, -0.4f, -6, -12);
                hand.To(new Limb(0, 0, 0, x, 0.1f, -0.3f, 10, 12) { at = Mark(x * 0.11f, 0.56f, 0.3f) }, Ease(0.42f + late, 0.62f + late, t));
                hand.To(new Limb(x * 0.13f, 0.02f + 0.03f * tear * x, 0.34f, x, 0.3f, -0.4f, 44, 52), Ease(0.68f, 0.88f, t));
                Arm(ref p, i == 0 ? -1 : 1, hand, Bump(0.04f, 0.28f, 1.05f, 1.42f, t));
            }
        }

        /// Throws one arm at its victim like something that does not belong to it.
        void Swipe(ref Pose p, float t)
        {
            float x = side, load = Bump(0, 0.42f, 0.48f, 0.68f, t), swing = Ease(0.48f, 0.74f, t), k = Bump(0, 0.3f, 0.92f, 1.42f, t);
            p.hips += V(0.03f * x * load, -0.05f * swing, -0.06f * load + 0.17f * swing) * k;
            p.hipTurn = Vector3.Lerp(p.hipTurn, V(6 + 12 * swing, x * (18 * load - 20 * swing), 0), k);
            p.chestTurn = Vector3.Lerp(p.chestTurn, V(8 + 26 * swing, x * (46 * load - 50 * swing), x * (-15 * load + 17 * swing)), k);
            p.head += V(-9 * load + 9 * swing, 0, 20 * x * swing) * k;
            p.jaw = Mathf.Lerp(p.jaw, 34, k);
            var arm = new Limb(x * 0.38f, 0.34f, -0.2f, x, 0.1f, -0.6f, -26, 10);
            arm.To(new Limb(x * 0.42f, 0.24f, 0.34f, x, 0.2f, -0.5f, -14, 0), Ease(0.48f, 0.6f, t));
            arm.To(new Limb(0, 0, 0, x, 0.4f, -0.3f, 18, 18) { at = Mark(0, 0.56f, 0.24f) }, Ease(0.57f, 0.68f, t));
            arm.To(new Limb(-x * 0.3f, -0.3f, 0.26f, x, 0.4f, 0.2f, 30, 34), Ease(0.68f, 0.92f, t));
            Arm(ref p, side < 0 ? -1 : 1, arm, k);
        }

        /// Lifts both arms high above its head, sways backwards under them, and lets everything fall on its victim.
        void Slam(ref Pose p, float t)
        {
            float up = Bump(0, 0.62f, 0.94f, 1.13f, t), down = Bump(0.94f, 1.16f, 1.45f, 2.05f, t), jolt = Bump(1.12f, 1.17f, 1.17f, 1.36f, t), shiver = up * Mathf.Sin(t * 23);
            p.hips += V(0.02f * side * up, 0.02f * up - 0.17f * down, -0.09f * up + 0.17f * down);
            p.hipTurn = Vector3.Lerp(Vector3.Lerp(p.hipTurn, V(-8, 0, 0), up), V(30, 0, 0), down);
            p.chestTurn = Vector3.Lerp(Vector3.Lerp(p.chestTurn, V(-20 + shiver, 5 * side, 5 * side), up), V(64 + 7 * jolt, 0, 6 * side), down);
            p.head += V(-9 * up + 12 * jolt - 20 * down, 0, 3 * shiver);
            p.jaw = Mathf.Lerp(Mathf.Lerp(p.jaw, 56, up), 28, down);
            float k = Bump(0.05f, 0.5f, 1.5f, 2.05f, t);
            for (int i = 0; i < 2; i++)
            {
                float x = Side(i);
                var arm = new Limb(x * 0.17f, 0.7f, -0.05f, x, 0, -0.5f, 8, 40);
                arm.To(new Limb(x * 0.15f, 0.52f, 0.42f, x, 0.2f, -0.3f, 4, 40), Ease(0.93f, 1.05f, t));
                arm.To(new Limb(0, 0, 0, x, 0.6f, -0.2f, 10, 44) { at = Mark(x * 0.08f, 0.56f, -0.05f) }, Ease(1.02f, 1.15f, t));
                arm.To(new Limb(x * 0.16f, -0.36f, 0.24f, x, 0.4f, -0.5f, 14, 34), Ease(1.24f, 1.6f, t));
                Arm(ref p, i == 0 ? -1 : 1, arm, k);
            }
        }

        /// Throws itself up on one arm and snatches at a leg.
        void Snatch(ref Pose p, float t, float more)
        {
            float duck = Bump(0, 0.26f, 0.36f, 0.55f, t), leap = Bump(0.4f, 0.64f, 0.95f, 1.3f, t) * more, bite = Bump(0.64f, 0.7f, 0.95f, 1.1f, t), tear = bite * Mathf.Sin(t * 27);
            p.hips += V(0, 0.03f * leap, -0.05f * duck + 0.22f * leap);
            p.hipTurn.x -= 10 * leap;
            p.chestTurn += V(12 * duck - 32 * leap, 8 * tear, 9 * side * leap);
            p.head += V(18 * bite, 14 * tear, 22 * side * bite);
            p.jaw = Mathf.Lerp(p.jaw, 56 * (1 - 0.8f * Ease(0.64f, 0.7f, t)), Bump(0.15f, 0.4f, 1, 1.35f, t));
            var hand = new Limb(side * 0.3f, 0.2f, 0.26f, side, 0.1f, -0.5f, -10, -14);
            hand.To(new Limb(0, 0, 0, side, 0.3f, -0.3f, 14, 14) { at = Mark(0, 0.55f, 0.35f) }, Ease(0.46f, 0.66f, t));
            hand.To(new Limb(side * 0.12f, 0, 0.3f, side, 0.4f, -0.4f, 40, 55), Ease(0.72f, 0.95f, t));
            Arm(ref p, side < 0 ? -1 : 1, hand, Bump(0.1f, 0.36f, 1, 1.35f, t));
        }

        /// The head falls back and something that is not a voice comes out.
        void Moan(ref Pose p, float t)
        {
            float k = Bump(0.1f, 0.5f, 1.15f, 1.65f, t), s = Mathf.Sin(t * 29) * k;
            p.chestTurn += V(-16 * k, 0, 2 * s);
            p.gaze *= 1 - 0.7f * k;
            p.head += V(-34 * k + 2 * s, 5 * s, 20 * side * k);
            p.jaw = Mathf.Lerp(p.jaw, 60 + 4 * s, k);
            if (Half) return;
            p.armL.To(new Limb(-0.36f, -0.12f, 0.24f, -1, -0.2f, -0.6f, -20, -8), k * 0.8f);
            p.armR.To(new Limb(0.36f, -0.12f, 0.24f, 1, -0.2f, -0.6f, -20, -8), k * 0.8f);
        }

        /// The blow throws one shoulder back; it takes time to remember where it wanted to go.
        void Hit(ref Pose p, float t)
        {
            float k = 0.4f * Bump(0, 0.09f, 0.2f, 0.74f, t), late = 0.4f * Bump(0.04f, 0.17f, 0.3f, 0.75f, t);
            p.hips += V(0.05f * side, Half ? 0.02f : -0.06f, -0.13f) * k;
            p.hipTurn += V(-8, 12 * side, 0) * k * (Half ? 0.3f : 1);
            p.chestTurn += V(-22, 40 * side, 13 * side) * k * (Half ? 0.5f : 1);
            p.head += V(-24, -26 * side, 34 * side) * late;
            p.jaw += 26 * k;
            if (!Half) Arm(ref p, side < 0 ? -1 : 1, new Limb(side * 0.45f, 0.02f, -0.12f, side, 0.2f, -0.6f, -10, -10), late);
        }

        /// Falls, from standing (0) to lying (1): on its knees and its face, or straight onto its back. Backwards it is how it gets up again.
        void Fall(ref Pose p, float f)
        {
            float x = fell;
            if (Half)
            {
                float flat = Ease(0.1f, 0.6f, f), quake = Bump(0, 0.1f, 0.2f, 0.5f, f) * Mathf.Sin(f * 40);
                p.hips.y = Mathf.Lerp(p.hips.y, 0.11f, flat);
                p.hipTurn = Vector3.Lerp(p.hipTurn, V(89, 0, 0), flat);
                p.chestTurn = Vector3.Lerp(p.chestTurn + V(-30, 0, 8 * quake) * Bump(0, 0.1f, 0.15f, 0.4f, f), V(91, 8 * x, 0), flat);
                p.gaze *= 1 - flat;
                p.head = Vector3.Lerp(p.head, V(4, 50 * x, 0), flat); p.loose = flat;
                p.jaw = Mathf.Lerp(p.jaw, 22, flat);
                for (int i = 0; i < 2; i++) Arm(ref p, i == 0 ? -1 : 1, Side(i) == fell ? new Limb(Side(i) * 0.24f, -0.02f, 0.6f, Side(i), 0.5f, 0, 0, 14) : new Limb(Side(i) * 0.42f, -0.04f, 0.2f, Side(i), 0.05f, 0.4f, 6, 26), flat);
                return;
            }
            float reel = Bump(0, 0.14f, 0.2f, 0.38f, f), knees = Ease(0.14f, 0.42f, f), lies = Ease(0.42f, 0.74f, f), jolt = Bump(0.7f, 0.75f, 0.75f, 0.86f, f), gone = Ease(0.36f, 0.68f, f);
            p.gaze *= 1 - knees;
            p.jaw = Mathf.Lerp(p.jaw, 30, Ease(0, 0.2f, f));
            if (kneels)
            {
                float sag = Ease(0.4f, 0.9f, f), rock = Bump(0.36f, 0.46f, 0.5f, 0.7f, f);
                p.hips = Vector3.Lerp(p.hips + V(-0.05f * x, 0, -0.05f) * reel, V(-0.03f * x, 0.42f - 0.08f * sag, -0.14f - 0.05f * sag), knees);
                p.hipTurn = Vector3.Lerp(p.hipTurn, V(9, 0, -4 * x), knees);
                p.chestTurn = Vector3.Lerp(p.chestTurn + V(-20, 22 * x, 8 * x) * reel, V(24 + 40 * sag - 9 * rock, 6 * x, 13 * x), knees);
                p.head = Vector3.Lerp(p.head + V(-20, 0, 18 * x) * reel, V(38 + 6 * sag, 0, 22 * x), knees); p.loose = 0.6f * knees;
                p.legL.To(new Limb(-0.14f, -0.36f, -0.3f, -0.3f, -0.4f, 1, 50, 0), knees); p.legR.To(new Limb(0.14f, -0.36f, -0.3f, 0.3f, -0.4f, 1, 50, 0), knees);
                for (int i = 0; i < 2; i++) Arm(ref p, i == 0 ? -1 : 1, new Limb(Side(i) * 0.2f, -0.46f, 0.16f + 0.1f * sag, Side(i), 0, -0.7f, 0, 26), Ease(0.05f, 0.3f, f));
                return;
            }
            if (onBack)
            {
                p.hips.y += 0.24f * thrown * Bump(0.02f, 0.14f, 0.2f, 0.42f, f);
                p.hips = Vector3.Lerp(p.hips + V(0, 0, -0.08f) * reel, V(0.03f * x, 0.62f, -0.44f), knees);
                p.hips = Vector3.Lerp(p.hips, V(0.04f * x, 0.115f + 0.02f * jolt, -0.38f), lies);
                p.hipTurn = Vector3.Lerp(Vector3.Lerp(p.hipTurn, V(-46, 8 * x, 5 * x), knees), V(-86, 4 * x, 0), lies);
                p.chestTurn = Vector3.Lerp(Vector3.Lerp(p.chestTurn + V(-20, 20 * x, 0) * reel, V(-38, 16 * x, 9 * x), knees), V(-87 + 7 * jolt, -8 * x, 0), lies);
                p.head = Vector3.Lerp(p.head, V(8 - 14 * jolt, 38 * x, 10 * x), lies); p.loose = lies;
                p.legL.To(new Limb(-0.16f, -0.02f, x > 0 ? 0.42f : 0.76f, -0.5f, 1, 0.2f, 46, 0), gone);
                p.legR.To(new Limb(0.2f, -0.02f, x > 0 ? 0.76f : 0.5f, 0.6f, 1, 0.2f, 46, 0), gone);
                for (int i = 0; i < 2; i++)
                {
                    float s = Side(i);
                    var arm = new Limb(s * 0.42f, 0.12f, 0.3f, s, -0.2f, -0.4f, -10, 0);
                    arm.To(s == fell ? new Limb(s * 0.46f, -0.07f, -0.36f, s, 0.3f, 0.3f, 0, 20) : new Limb(s * 0.08f, 0.13f, 0.1f, s, 0.2f, 0.3f, 34, 40), lies);
                    Arm(ref p, i == 0 ? -1 : 1, arm, Ease(0, 0.25f, f));
                }
                return;
            }
            p.hips = Vector3.Lerp(p.hips + V(-0.05f * x, 0, -0.07f) * reel, V(-0.02f * x, 0.47f, -0.1f), knees);
            p.hips = Vector3.Lerp(p.hips, V(-0.04f * x, 0.12f + 0.015f * jolt, -0.22f), lies);
            p.hipTurn = Vector3.Lerp(Vector3.Lerp(p.hipTurn, V(14, 0, -5 * x), knees), V(87, 5 * x, 0), lies);
            p.chestTurn = Vector3.Lerp(Vector3.Lerp(p.chestTurn + V(-26, 22 * x, 8 * x) * reel, V(40, 0, 9 * x), knees), V(90 - 6 * jolt, -10 * x, 0), lies);
            p.head = Vector3.Lerp(p.head + V(-22, 0, 18 * x) * reel, V(34, 0, 20 * x), knees);
            p.head = Vector3.Lerp(p.head, V(2, -58 * x, 0), lies); p.loose = lies;
            p.legL.To(new Limb(-0.15f, -0.04f, x > 0 ? -0.78f : -0.5f, -0.8f, 0.1f, 0.3f, 40, 0), gone);
            p.legR.To(new Limb(0.17f, -0.04f, x > 0 ? -0.46f : -0.78f, 0.8f, 0.1f, 0.3f, 40, 0), gone);
            for (int i = 0; i < 2; i++)
            {
                float s = Side(i);
                var arm = new Limb(s * 0.25f, -0.28f, 0.1f, s, 0, -0.7f, 10, 30);
                arm.To(s == fell ? new Limb(s * 0.24f, -0.05f, 0.52f, s, 0.4f, -0.2f, 0, 12) : new Limb(s * 0.36f, -0.05f, -0.22f, s, 0.5f, 0.5f, 10, 26), lies);
                Arm(ref p, i == 0 ? -1 : 1, arm, Ease(0, 0.2f, f));
            }
        }

        /// Hair and rags hang down, whatever the body does.
        void Hang(float dt, float dead)
        {
            hairSide.Pull(Mathf.Clamp(velocity.x * 5 - turning * 0.06f, -30, 30), 45, 6, dt);
            hairBack.Pull(Mathf.Clamp(slow.z * 6 + (velocity.z - slow.z) * 12, -20, 50), 55, 7, dt);
            rag.Pull(Mathf.Clamp(slow.z * 8, -20, 45) + 7 * Mathf.Sin(phase * 12.566f) * moving, 60, 6, dt);
            float falls = 1 - Ease(0.4f, 0.7f, dead);
            var down = Quaternion.Euler(hairBack.at, 0, hairSide.at);
            bones[Hair].localRotation = Quaternion.SlerpUnclamped(Quaternion.identity, Quaternion.RotateTowards(Quaternion.identity, Quaternion.Inverse(headTurn) * down, 62), 0.8f * falls);
            bones[Rag].localRotation = Quaternion.SlerpUnclamped(Quaternion.identity, Quaternion.RotateTowards(Quaternion.identity, Quaternion.Inverse(hipsTurn) * Quaternion.Euler(rag.at, 0, hairSide.at * 0.5f), 70), falls);
        }
    }
}
