using System;
using UnityEngine;

namespace ProtectTheKing
{
    /// Further colours of the figures' palette, for the people of castle and village.
    static class Dye
    {
        public const Ink Silk = (Ink)58, Emerald = (Ink)59, Chestnut = (Ink)60, Rose = (Ink)61, Fair = (Ink)62, Wan = (Ink)63;
    }

    /// Draws the people of castle and village: gowns, aprons, hats, hair and beards.
    sealed partial class FigureBody
    {
        Ink flesh; // of the neck
        bool gowned; // long skirts hide the legs
        int face; // which face and hair of the men, see Head

        static Ink HairOf(int man) => new[] { Ink.Hair, Ink.Red, Ink.Black, Ink.Blond, Ink.Hair, Ink.Grey, Ink.Black, Ink.Red, Ink.Blond, Ink.Hair, Ink.Black }[man % 11];

        /// How many different ones there are of each kind.
        public static int Kinds(Role role) => role == Role.Worker || role == Role.Peasant ? 6 : role == Role.Villager ? 5 : role == Role.Child ? 4 : role == Role.Lady || role == Role.Elder || role == Role.Patient ? 2 : 1;
        public static bool Woman(Role role, int man) => role == Role.Queen || role == Role.Lady || role == Role.Peasant || role == Role.Healer || role == Role.Patient || role == Role.Child && man % 2 == 1;

        /// Size of the body. Children differ much, others a little.
        public static float Tall(Role role, int variant)
        {
            float some = variant * 5 % 7 / 6f;
            switch (role)
            {
                case Role.Queen: return 0.99f;
                case Role.Child: return 0.62f + 0.13f * some;
                case Role.Patient: return 0.68f;
                case Role.Elder: return 0.95f;
                default: return Woman(role, variant) ? 0.91f + 0.05f * some : 0.96f + 0.07f * some;
            }
        }

        void Folk()
        {
            gowned = Woman(role, man) && role != Role.Patient || role == Role.Elder;
            if (man >= Own) { Special(); s.AtFeet(); return; }
            switch (role)
            {
                case Role.Queen: Queen(); break;
                case Role.Lady: Lady(); break;
                case Role.Peasant: PeasantWoman(); break;
                case Role.Healer: Healer(); break;
                case Role.Child: Child(); break;
                case Role.Patient: Patient(); break;
                case Role.Elder: Elder(); break;
                case Role.Villager: Villager(); break;
                default: Worker(); break;
            }
            s.AtFeet();
        }

        // ---------------------------------------------------------------- Parts

        /// Long skirts: the thighs carry them, a train stays with the hips.
        static (int, int, float) Gowned(Vector3 p) =>
            (Bone.Hips, p.x > 0 ? Bone.ThighR : Bone.ThighL, Part(1, 0.62f, p.y) * Mathf.Lerp(0.36f, 0.72f, Part(0, 0.1f, Mathf.Abs(p.x))) * Part(-0.42f, -0.2f, p.z));

        /// Long hair: at the head, over the shoulders, and below along with the cloak.
        static (int, int, float) Falling(Vector3 p) => p.y > 1.42f ? (Bone.Chest, Bone.Head, Part(1.44f, 1.6f, p.y)) : (Bone.Chest, Bone.Cloak, p.z < -0.03f ? Part(1.42f, 1.24f, p.y) : 0);

        /// How wide a skirt is at a height: narrow at the waist, a bell below.
        static float Bell(float y, float hem, float wide, float waist) => Mathf.Lerp(waist, wide, Mathf.Pow(Mathf.InverseLerp(1.06f, hem, y), 0.72f));

        void Skirts(Ink ink, Ink trim, float hem, float wide, float waist = 0.122f, float fold = 0.05f, float train = 0, int folds = 10)
        {
            s.Group = 10;
            s.Bones = Gowned;
            Ring At(float y, float grow, float shade, float more = 1)
            {
                float r = Bell(y, hem, wide, waist) + grow, back = train * Mathf.Pow(Mathf.InverseLerp(0.62f, hem, y), 1.7f);
                return new Ring(y, r, r * 0.95f, r + back, 0, shade, fold * more * Mathf.InverseLerp(1.08f, 0.7f, y));
            }
            float[] steps = { 0, 0.07f, 0.24f, 0.46f, 0.68f, 0.86f, 1 };
            var rings = new Ring[steps.Length];
            for (int i = 0; i < rings.Length; i++) rings[i] = At(Mathf.Lerp(hem, 1.06f, steps[i]), 0, -0.04f + 0.05f * steps[i]);
            s.Loft(20, ink, rings, true, folds);
            s.Loft(20, trim, new[] { At(hem - 0.006f, 0.005f, -0.02f), At(hem + 0.035f, 0.005f, 0.05f) }, true, folds);
        }

        /// A panel before the skirt. Drawn turned round, because an open form is open in front.
        void Apron(Ink ink, float low, float hem, float wide, float open = 122, bool bib = false)
        {
            s.Group = 10;
            s.Bones = Gowned;
            s.At(Vector3.zero, Quaternion.Euler(0, 180, 0));
            Ring At(float y, float shade) { float r = Bell(y, hem, wide, 0.122f) + 0.02f; return new Ring(y, r, r, r * 0.95f + 0.004f, 0, shade, 0.025f * Mathf.InverseLerp(1.08f, 0.7f, y), open + 14 * Mathf.InverseLerp(low, 1.06f, y)); }
            s.Loft(16, ink, new[] { At(low, -0.05f), At(Mathf.Lerp(low, 1.06f, 0.3f), 0), At(Mathf.Lerp(low, 1.06f, 0.65f), 0), At(1.07f, -0.03f) }, true, 6);
            if (bib)
            {
                s.Bones = Trunk;
                s.Loft(12, ink, new[] { new Ring(1.05f, 0.14f, 0.1f, 0.128f, 0, -0.04f, 0, 128), new Ring(1.2f, 0.15f, 0.1f, 0.142f, 0, 0, 0, 132), new Ring(1.36f, 0.15f, 0.1f, 0.146f, 0, 0.04f, 0, 138) }, true);
            }
            s.AtFeet();
            Sash(ink, 0.128f, 0.05f);
        }

        /// A band around the waist.
        void Sash(Ink ink, float x, float shade = 0, float high = 0.036f)
        {
            s.Bones = Trunk;
            s.Loft(14, ink, new[] { new Ring(1.045f, x, x * 0.9f, x * 0.86f, 0, shade - 0.06f), new Ring(1.045f + high * 0.5f, x + 0.007f, x * 0.9f + 0.007f, x * 0.86f + 0.007f, 0, shade), new Ring(1.045f + high, x - 0.001f, x * 0.9f, x * 0.86f, 0, shade - 0.04f) }, true);
        }

        /// The upper body of a woman. Neck: how low the dress is cut.
        void Bodice(Ink ink, Ink skin, float low, float stout = 1, float full = 1)
        {
            s.Group = 10;
            s.Bones = Trunk;
            Vector4 Form(Vector3 p)
            {
                float bust = p.z > 0 ? Part(0.09f, 0.0f, Mathf.Abs(p.y - 1.305f)) * Part(0.075f, 0.01f, Mathf.Abs(Mathf.Abs(p.x) - 0.062f)) : 0;
                return new Vector4(0, 0, 0.03f * bust * full, 0.05f * bust - 0.14f * Part(0.1f, 0.14f, Mathf.Abs(p.x)) * Part(1.42f, 1.36f, p.y) - (p.z > 0 ? 0.08f * Part(0.03f, 0, Mathf.Abs(p.y - 1.225f)) * full : 0));
            }
            s.Loft(16, ink, new[] { new Ring(0.9f, 0.09f, 0.08f, 0.085f), new Ring(0.98f, 0.118f * stout, 0.098f, 0.11f), new Ring(1.03f, 0.119f * stout, 0.098f * stout, 0.098f), new Ring(1.075f, 0.112f * stout, 0.092f * stout, 0.086f, 0, -0.05f), new Ring(1.15f, 0.118f * stout, 0.096f * stout, 0.088f), new Ring(1.23f, 0.13f * stout, 0.104f, 0.096f),
                new Ring(1.3f, 0.14f, 0.112f, 0.104f, 0, 0.03f), new Ring(1.36f, 0.147f, 0.104f, 0.106f, 0, 0.03f), new Ring(low, 0.143f, 0.09f, 0.1f, 0, 0.02f), new Ring(low + 0.004f, 0.1f, 0.06f, 0.08f, 0, -0.1f) }, false, 0, 2.2f, Form);
            // Shoulders and neck.
            s.Loft(12, skin, new[] { new Ring(low - 0.03f, 0.138f, 0.083f, 0.096f), new Ring(1.43f, 0.132f, 0.074f, 0.09f), new Ring(1.455f, 0.095f, 0.06f, 0.074f), new Ring(1.475f, 0.06f, 0.05f, 0.058f, 0, -0.03f), new Ring(1.51f, 0.046f, 0.045f, 0.049f, 0, -0.08f), new Ring(1.6f, 0.044f, 0.043f, 0.05f, 0, -0.1f) });
        }

        /// One arm. Bare: how much of the forearm shows. Flare: a sleeve that opens towards the hand.
        void Sleeve(int side, Ink sleeve, Ink cuff, Ink skin, float thick, bool bare, float flare = 0, float puff = 0)
        {
            int arm = side < 0 ? Bone.ArmL : Bone.ArmR, fore = arm + 1;
            s.Group = 6 + side;
            s.At(V(side * Bone.ShoulderX, 0, 0));
            s.Bones = Joint(arm, fore, 1.13f, 0.045f);
            Ring O(float y, float x, float front, float back, float shade = 0) => new Ring(y, x * thick, front * thick, back * thick, 0, shade);
            s.Loft(8, bare ? skin : sleeve, new[] { O(0.855f, 0.026f, 0.026f, 0.026f), O(0.95f, 0.037f, 0.036f, 0.036f), O(1.05f, 0.045f, 0.045f, 0.043f), O(1.1f, 0.045f, 0.043f, 0.047f, -0.06f), O(1.13f, 0.045f, 0.042f, 0.051f), O(1.17f, 0.048f, 0.045f, 0.049f, -0.04f) });
            s.Loft(8, sleeve, new[] { O(1.13f, 0.047f, 0.045f, 0.053f, -0.06f), O(1.17f, 0.05f, 0.047f, 0.051f, -0.03f), O(1.27f, 0.056f + puff * 0.5f, 0.058f + puff * 0.5f, 0.055f + puff * 0.5f), O(1.37f, 0.062f + puff, 0.063f + puff, 0.063f + puff, 0.03f), O(1.43f, 0.058f + puff * 0.7f, 0.06f + puff * 0.7f, 0.06f + puff * 0.7f), O(1.465f, 0.036f, 0.04f, 0.04f), O(1.478f, 0.008f, 0.008f, 0.008f) });
            if (bare) s.Loft(9, sleeve, new[] { O(1.115f, 0.052f, 0.052f, 0.057f, -0.05f), O(1.135f, 0.058f, 0.057f, 0.064f, 0.04f), O(1.165f, 0.056f, 0.054f, 0.059f, 0.03f) }, true);
            else if (flare > 0)
            {
                s.On(fore);
                s.Loft(12, sleeve, new[] { new Ring(0.86f - flare * 0.7f, 0.042f + flare * 0.5f, 0.042f + flare * 0.3f, 0.045f + flare, -flare * 0.25f, -0.06f), new Ring(0.98f, 0.044f, 0.044f, 0.05f + flare * 0.3f), new Ring(1.11f, 0.042f, 0.04f, 0.046f) }, true, 0, 2, null, cuff);
                s.Loft(12, cuff, new[] { new Ring(0.853f - flare * 0.7f, 0.045f + flare * 0.5f, 0.045f + flare * 0.3f, 0.048f + flare, -flare * 0.25f), new Ring(0.88f - flare * 0.7f, 0.044f + flare * 0.48f, 0.044f + flare * 0.29f, 0.047f + flare * 0.93f, -flare * 0.24f, 0.05f) }, true);
            }
            else { s.On(fore); s.Loft(8, cuff, new[] { O(0.87f, 0.034f, 0.034f, 0.034f), O(0.9f, 0.038f, 0.038f, 0.038f, 0.05f), O(0.93f, 0.037f, 0.037f, 0.037f) }, true); }
            Hand(side, skin);
            s.AtFeet();
        }

        void Shoes(Ink stocking, Ink shoe) { for (int side = -1; side <= 1; side += 2) Leg(side, stocking, shoe, false); }

        // ---------------------------------------------------------------- Faces of women and children

        /// young: 0 a woman, 1 a child. closed: she sleeps.
        void SoftHead(Ink skin, Ink hair, Ink lips, Ink eyes, float young, bool closed = false, float age = 0)
        {
            s.Group = 12;
            s.On(Bone.Head);
            s.At(V(0, 1.56f, 0.012f));
            Vector4 Form(Vector3 p)
            {
                if (p.z < 0.03f) return Vector4.zero;
                float x = Mathf.Abs(p.x);
                float socket = Part(0.028f, 0, Mathf.Abs(p.y - 0.116f)) * Part(0.026f, 0, Mathf.Abs(x - 0.031f)), cheek = Part(0.035f, 0, Mathf.Abs(p.y - 0.078f)) * Part(0.026f, 0, Mathf.Abs(x - 0.042f));
                return new Vector4(0, 0, -0.007f * socket + 0.005f * cheek, -0.12f * socket + 0.06f * cheek - age * 0.12f * Part(0.02f, 0, Mathf.Abs(p.y - 0.06f)) * Part(0.02f, 0, Mathf.Abs(x - 0.036f)));
            }
            float w = Mathf.Lerp(1, 1.07f, young);
            s.Loft(16, skin, new[] { new Ring(-0.008f, 0.012f, 0.052f, 0.02f, 0, -0.12f), new Ring(0.004f, 0.031f * w, 0.08f, 0.042f, 0, -0.04f), new Ring(0.024f, 0.045f * w, 0.0875f, 0.058f), new Ring(0.054f, 0.058f * w, 0.0905f, 0.075f), new Ring(0.085f, 0.067f * w, 0.091f, 0.088f), new Ring(0.118f, 0.071f, 0.0905f, 0.098f),
                new Ring(0.152f, 0.0725f, 0.094f, 0.102f, 0, 0.04f), new Ring(0.19f, 0.069f, 0.084f, 0.096f), new Ring(0.222f, 0.048f, 0.054f, 0.065f), new Ring(0.236f, 0.008f, 0.008f, 0.008f) }, false, 0, 2.12f, Form);
            float tipZ = Mathf.Lerp(0.113f, 0.105f, young) + age * 0.006f, tipY = Mathf.Lerp(0.079f, 0.085f, young);
            Vector3 bridge = V(0, 0.121f, 0.0905f), tip = V(0, tipY, tipZ), under = V(0, tipY - 0.008f, 0.092f), l = V(-0.0105f, tipY - 0.003f, 0.0925f), r = V(0.0105f, tipY - 0.003f, 0.0925f);
            s.Facet(V(-1, 0.3f, 0.6f), skin, 0.03f, V(-0.006f, 0.118f, 0.088f), bridge, tip, l);
            s.Facet(V(1, 0.3f, 0.6f), skin, 0.03f, V(0.006f, 0.118f, 0.088f), bridge, tip, r);
            s.Facet(V(0, -1, 0.4f), skin, -0.18f, l, tip, r, under);
            float big = Mathf.Lerp(1, 1.18f, young);
            for (int side = -1; side <= 1; side += 2)
            {
                if (!closed)
                {
                    s.Ball(V(side * 0.031f, 0.115f, 0.0805f), V(0.0155f * big, 0.0098f * big, 0.0085f), Ink.White, -90, 8, 4, 0);
                    s.Rod(V(side * 0.0305f, 0.1145f, 0.086f), V(side * 0.0305f, 0.1145f, 0.0905f), 0.0078f * big, 0.0072f * big, eyes, 8, 0.05f);
                    s.Rod(V(side * 0.0305f, 0.1145f, 0.0905f), V(side * 0.0305f, 0.1145f, 0.0915f), 0.0042f * big, 0.0038f * big, Ink.Night, 6);
                    if (s.Fine) s.Box(V(side * 0.0305f + 0.003f, 0.118f, 0.0915f), V(0.0028f, 0.0028f, 0.002f), Ink.White, null, 0.3f);
                }
                // The upper lid with its lashes, drawn out a little towards the temple.
                float lid = closed ? 0.1105f : 0.1145f + 0.0088f * big;
                s.Rod(V(side * 0.0165f, lid - 0.003f, 0.0885f), V(side * 0.032f, lid + (closed ? -0.003f : 0.0015f), 0.0905f), 0.0014f, 0.0028f, Ink.Night, 4);
                s.Rod(V(side * 0.032f, lid + (closed ? -0.003f : 0.0015f), 0.0905f), V(side * 0.049f, lid - (young > 0 || age > 0 ? 0.002f : -0.002f), 0.0815f), 0.0028f, 0.0012f, Ink.Night, 4);
                // Brows: a thin bow.
                s.Rod(V(side * 0.014f, 0.1365f, 0.0935f), V(side * 0.034f, 0.143f, 0.0935f), 0.0024f, 0.003f, hair, 4);
                s.Rod(V(side * 0.034f, 0.143f, 0.0935f), V(side * 0.053f, 0.137f, 0.081f), 0.003f, 0.0014f, hair, 4);
                s.Ball(V(side * 0.072f, 0.105f, -0.004f), V(0.008f, 0.022f, 0.014f), skin, -90, 5, 3, -0.05f);
            }
            // Lips: a bow above, a fuller one below.
            float mouth = Mathf.Lerp(0.0175f, 0.014f, young);
            for (int side = -1; side <= 1; side += 2)
            {
                s.Rod(V(0, 0.0508f, 0.0925f), V(side * mouth, 0.0485f, 0.087f), 0.0042f, 0.0014f, lips, 5, -0.05f);
                s.Rod(V(0, 0.0445f, 0.0925f), V(side * mouth, 0.0482f, 0.087f), 0.005f, 0.0014f, lips, 5, 0.08f);
            }
        }

        /// Hair close around the skull, parted, with the forehead free.
        void HairCap(Ink hair, float low, float open = 62, float grow = 0)
        {
            s.Group = 13;
            s.On(Bone.Head);
            s.At(V(0, 1.56f, 0.012f));
            s.Loft(14, hair, new[] { new Ring(low, 0.074f + grow, 0.045f, 0.098f + grow, -0.012f, -0.06f, 0.04f, open + 22), new Ring(0.08f, 0.079f + grow, 0.07f, 0.11f + grow, -0.004f, 0, 0.03f, open + 8), new Ring(0.14f, 0.081f + grow, 0.09f, 0.114f + grow, 0, 0.03f, 0.03f, open - 8), new Ring(0.178f, 0.08f + grow, 0.1f, 0.11f + grow, 0, 0.05f, 0.02f, open - 32), new Ring(0.205f, 0.073f + grow, 0.092f + grow, 0.1f + grow, 0, 0.05f, 0.01f), new Ring(0.238f + grow, 0.05f, 0.058f, 0.066f, 0, 0.06f), new Ring(0.254f + grow, 0.004f, 0.004f, 0.004f) }, true, 7);
        }

        /// A plait of three strands from one place to another.
        void Plait(Ink hair, Vector3 from, Vector3 to, Vector3 bulge, float thick, Func<Vector3, (int, int, float)> bones, Ink ribbon)
        {
            s.Bones = bones;
            int parts = s.Fine ? 8 : 4;
            Vector3 On(float t) => Vector3.Lerp(from, to, t) + bulge * (4 * t * (1 - t));
            for (int i = 0; i < parts; i++)
            {
                float t = (i + 0.5f) / parts, r = thick * (1 - 0.45f * t);
                s.Ball(On(t), V(r * 1.15f, Vector3.Distance(from, to) / parts * 0.72f, r), hair, -90, 6, 4, i % 2 * 0.09f - 0.03f, Quaternion.FromToRotation(Vector3.up, On(t + 0.05f) - On(t - 0.05f)) * Quaternion.Euler(0, 0, i % 2 * 44 - 22));
            }
            s.Ball(to, V(thick * 0.75f, thick * 0.6f, thick * 0.75f), ribbon, -90, 6, 3);
            s.Rod(to, to + (to - On(0.9f)).normalized * 0.06f, thick * 0.6f, 0.004f, hair, 5);
        }

        /// A cloth around the head, tied in the neck, or under the chin.
        void Kerchief(Ink ink, bool chin)
        {
            s.Group = 14;
            s.On(Bone.Head);
            s.At(V(0, 1.56f, 0.012f));
            s.Loft(14, ink, new[] { new Ring(chin ? -0.03f : 0.02f, 0.083f, chin ? 0.075f : 0.05f, 0.112f, -0.01f, -0.05f, 0.03f, chin ? 42 : 86), new Ring(0.09f, 0.089f, 0.095f, 0.122f, 0, 0, 0.02f, 62), new Ring(0.155f, 0.089f, 0.105f, 0.124f, 0, 0.03f, 0, 44), new Ring(0.186f, 0.085f, 0.104f, 0.118f, 0, 0.05f, 0, 20), new Ring(0.21f, 0.078f, 0.097f, 0.107f, 0, 0.05f), new Ring(0.248f, 0.05f, 0.06f, 0.068f, 0, 0.05f), new Ring(0.262f, 0.004f, 0.004f, 0.004f) }, true, 7);
            if (chin) { s.Ball(V(0, -0.028f, 0.07f), V(0.02f, 0.016f, 0.016f), ink, -90, 6, 3); for (int side = -1; side <= 1; side += 2) s.Rod(V(side * 0.01f, -0.03f, 0.07f), V(side * 0.035f, -0.09f, 0.085f), 0.012f, 0.016f, ink, 5); return; }
            s.Ball(V(0, 0.05f, -0.13f), V(0.03f, 0.022f, 0.022f), ink, -90, 7, 3);
            for (int side = -1; side <= 1; side += 2) s.Rod(V(side * 0.012f, 0.05f, -0.135f), V(side * 0.05f, -0.05f, -0.15f), 0.014f, 0.024f, ink, 5, -0.04f);
        }

        /// A short shawl or cape over the shoulders.
        void Shawl(Ink ink, float low, float wide = 0.284f, Ink? lining = null)
        {
            s.Group = 13;
            s.Bones = Mantle;
            float k = wide / 0.302f;
            s.Loft(18, ink, new[] { new Ring(low, 0.305f * k, 0.178f, 0.19f, 0, -0.05f, 0.05f, 7), new Ring(Mathf.Lerp(low, 1.42f, 0.5f), 0.302f * k, 0.168f, 0.182f, 0, 0, 0.035f, 5), new Ring(1.425f, 0.298f * k, 0.15f, 0.165f, 0, 0.03f, 0.02f, 4), new Ring(1.485f, 0.232f * k, 0.12f, 0.132f, 0, 0.05f, 0.01f, 3), new Ring(1.512f, 0.09f, 0.078f, 0.09f, 0, -0.08f, 0, 2) }, true, 8, 2, null, lining);
        }

        // ---------------------------------------------------------------- Women

        /// The queen: ivory silk with a train, gold and green velvet, long chestnut hair under a slender crown.
        void Queen()
        {
            for (int side = -1; side <= 1; side += 2) { Leg(side, Ink.Fur, Ink.Fur, false); Sleeve(side, Dye.Silk, Ink.Gold, Dye.Fair, 0.8f, false, 0.13f); }
            Bodice(Dye.Silk, Dye.Fair, 1.4f, 0.96f);
            Skirts(Dye.Silk, Ink.Gold, 0.02f, 0.3f, 0.114f, 0.05f, 0.27f, 12);
            // An overskirt of green velvet, open in front, with a golden edge.
            s.Bones = Gowned;
            Ring Over(float y, float grow, float open, float shade)
            {
                float r = Bell(y, 0.02f, 0.3f, 0.114f) + 0.024f + grow, back = 0.27f * Mathf.Pow(Mathf.InverseLerp(0.62f, 0.02f, y), 1.7f);
                return new Ring(y, r, r * 0.95f, r + back, 0, shade, 0.05f * Mathf.InverseLerp(1.08f, 0.7f, y), open);
            }
            s.Loft(20, Dye.Emerald, new[] { Over(0.1f, 0, 52, -0.05f), Over(0.3f, 0, 47, 0), Over(0.55f, 0, 40, 0.02f), Over(0.8f, 0, 32, 0.02f), Over(1.06f, 0, 20, -0.03f) }, true, 12, 2, null, Ink.Gold);
            s.Loft(20, Ink.Gold, new[] { Over(0.09f, 0.005f, 51, 0), Over(0.125f, 0.005f, 50.5f, 0.05f) }, true, 12);
            // Girdle with a long end, bands of the bodice.
            s.Bones = Trunk;
            s.Loft(14, Ink.Gold, new[] { new Ring(1.03f, 0.126f, 0.112f, 0.106f), new Ring(1.045f, 0.13f, 0.117f, 0.11f, 0, 0.08f), new Ring(1.06f, 0.124f, 0.108f, 0.103f) }, false);
            s.Bones = Gowned;
            for (int i = 0; i < (s.Fine ? 10 : 4); i++) { float y = 1.03f - i * (s.Fine ? 0.045f : 0.11f); s.Ball(V(0, y, Bell(y, 0.02f, 0.3f, 0.114f) * 0.95f + 0.017f), V(0.012f, 0.02f, 0.008f), i % 3 == 2 ? Dye.Emerald : Ink.Gold, -90, 6, 3, 0.1f); }
            s.Bones = Trunk;
            for (int side = -1; side <= 1; side += 2) { s.Rod(V(side * 0.012f, 1.07f, 0.1f), V(side * 0.062f, 1.24f, 0.118f), 0.005f, 0.006f, Ink.Gold, 4, 0.05f); s.Rod(V(side * 0.062f, 1.24f, 0.118f), V(side * 0.112f, 1.395f, 0.075f), 0.006f, 0.006f, Ink.Gold, 4, 0.05f); }
            s.Loft(16, Ink.Gold, new[] { new Ring(1.388f, 0.148f, 0.097f, 0.107f), new Ring(1.4f, 0.15f, 0.099f, 0.109f, 0, 0.08f), new Ring(1.41f, 0.145f, 0.093f, 0.103f) }, true);
            // Necklace.
            s.On(Bone.Chest);
            if (s.Fine) for (int i = 0; i <= 10; i++) { float a = i / 5f - 1; s.Ball(V(a * 0.062f, 1.402f + 0.062f * a * a, 0.093f - 0.035f * a * a), V(0.0052f, 0.0052f, 0.0052f), Ink.White, -90, 5, 3, 0.1f); }
            s.Ball(V(0, 1.386f, 0.103f), V(0.01f, 0.014f, 0.007f), Ink.Gold, -90, 6, 3, 0.05f);
            s.Ball(V(0, 1.386f, 0.108f), V(0.006f, 0.0095f, 0.005f), Ink.Ruby, -90, 6, 3, 0.2f);
            // The cloak hangs from the shoulders far open.
            s.Group = 14;
            s.Bones = Hanging;
            s.Loft(18, Dye.Emerald, new[] { new Ring(0.03f, 0.39f, 0.25f, 0.63f, -0.05f, -0.06f, 0.05f, 108), new Ring(0.3f, 0.345f, 0.22f, 0.37f, -0.05f, 0, 0.05f, 107), new Ring(0.65f, 0.295f, 0.19f, 0.235f, -0.04f, 0.02f, 0.05f, 105), new Ring(1.1f, 0.255f, 0.16f, 0.19f, -0.025f, 0.03f, 0.04f, 100),
                new Ring(1.41f, 0.236f, 0.14f, 0.155f, -0.008f, 0.05f, 0.02f, 92), new Ring(1.465f, 0.14f, 0.11f, 0.118f, 0, 0, 0, 82), new Ring(1.495f, 0.095f, 0.095f, 0.1f, 0, -0.08f, 0, 79) }, true, 7, 2, null, Ink.Fur);
            s.Loft(18, Ink.Gold, new[] { new Ring(0.018f, 0.398f, 0.25f, 0.64f, -0.05f, -0.03f, 0.05f, 107.5f), new Ring(0.07f, 0.39f, 0.25f, 0.595f, -0.05f, 0.05f, 0.05f, 107.5f) }, true, 7);
            s.Bones = Mantle;
            s.Loft(16, Ink.Fur, new[] { new Ring(1.385f, 0.236f, 0.12f, 0.17f, -0.012f, -0.08f, 0.05f, 74), new Ring(1.425f, 0.232f, 0.118f, 0.166f, -0.012f, 0.05f, 0.04f, 74), new Ring(1.46f, 0.17f, 0.1f, 0.14f, -0.01f, 0.06f, 0.03f, 74), new Ring(1.475f, 0.12f, 0.08f, 0.115f, -0.01f, -0.05f, 0, 76) }, true, 8);

            SoftHead(Dye.Fair, Dye.Chestnut, Ink.Crimson, Dye.Emerald, 0);
            HairCap(Dye.Chestnut, -0.03f, 56, 0.004f);
            LongHair(Dye.Chestnut, 1.02f, 0.125f, true);
            // Crown: a slender ring with leaves and stones, highest in front.
            s.Group = 15;
            s.On(Bone.Head);
            s.At(V(0, 1.575f, 0.008f), Quaternion.Euler(-7, 0, 0));
            s.Loft(16, Ink.Gold, new[] { new Ring(0.186f, 0.086f, 0.105f, 0.113f, 0, -0.05f), new Ring(0.196f, 0.089f, 0.108f, 0.116f, 0, 0.1f), new Ring(0.207f, 0.086f, 0.105f, 0.113f) }, true);
            for (int i = 0; i < 12; i++)
            {
                float a = i * Mathf.PI / 6, front = Mathf.Max(0, Mathf.Cos(a)), high = 0.026f + 0.044f * front * front + (i % 2 == 0 ? 0.012f : 0);
                Vector3 way = V(Mathf.Sin(a), 0, Mathf.Cos(a)), foot = V(way.x * 0.087f, 0.2f, way.z * (way.z > 0 ? 0.106f : 0.114f)), across = V(way.z, 0, -way.x) * 0.014f, tip = foot + V(0, high, 0) + way * 0.006f, belly = foot + V(0, high * 0.45f, 0) + way * 0.006f;
                s.Facet(way, Ink.Gold, 0.1f, foot, belly - across, tip, belly + across);
                s.Facet(-way, Ink.Gold, -0.1f, foot, belly - across, tip, belly + across);
                if (s.Fine) s.Ball(tip, V(0.0055f, 0.0055f, 0.0055f), Ink.White, -90, 5, 3, 0.1f);
                if (s.Fine && i % 2 == 0) s.Ball(foot + way * 0.003f, V(0.0065f, 0.0065f, 0.004f), i == 0 ? Ink.Ruby : Dye.Emerald, -90, 5, 3, 0.2f);
            }
            s.AtFeet();
            s.On(Bone.Head);
            for (int side = -1; side <= 1; side += 2) { s.Ball(V(side * 0.077f, 1.632f, 0.012f), V(0.005f, 0.009f, 0.005f), Ink.Gold, -90, 5, 3, 0.1f); s.Ball(V(side * 0.077f, 1.617f, 0.012f), V(0.006f, 0.008f, 0.006f), Ink.White, -90, 5, 3, 0.1f); }
        }

        /// Hair down the back, and a lock before each shoulder.
        void LongHair(Ink hair, float low, float wide, bool locks)
        {
            s.AtFeet();
            s.Group = 13;
            s.Bones = Falling;
            s.At(Vector3.zero, Quaternion.Euler(0, 180, 0)); // open towards the neck
            float back = locks ? 0.03f : 0;
            s.Loft(14, hair, new[] { new Ring(low, 0.03f, 0.02f, 0.02f, 0.155f + back, -0.08f), new Ring(low + 0.07f, wide * 0.78f, 0.03f, 0.03f, 0.15f + back, -0.03f, 0.08f), new Ring(1.25f, wide, 0.036f, 0.036f, 0.145f + back, 0.02f, 0.08f), new Ring(1.42f, wide * 1.02f, 0.04f, 0.045f, 0.13f + back * 0.7f, 0, 0.07f), new Ring(1.52f, wide * 0.78f, 0.045f, 0.06f, 0.09f, 0.02f, 0.06f), new Ring(1.64f, 0.076f, 0.05f, 0.08f, 0.05f, 0.03f, 0.04f), new Ring(1.71f, 0.05f, 0.03f, 0.05f, 0.05f) }, false, 8);
            s.AtFeet();
            if (!locks) return;
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3[] way = { V(side * 0.072f, 1.7f, 0.035f), V(side * 0.09f, 1.6f, 0.035f), V(side * 0.098f, 1.5f, 0.06f), V(side * 0.112f, 1.41f, 0.108f), V(side * 0.105f, 1.31f, 0.142f), V(side * 0.088f, 1.22f, 0.137f), V(side * 0.096f, 1.14f, 0.122f) };
                float[] r = { 0.02f, 0.027f, 0.03f, 0.031f, 0.028f, 0.021f, 0.005f };
                for (int i = 1; i < way.Length; i++) { s.Rod(way[i - 1], way[i], r[i - 1], r[i], hair, 7, i % 2 * 0.05f); s.Rod(way[i - 1] + V(side * -0.016f, 0, 0.012f), way[i] + V(side * -0.016f, 0, 0.012f), r[i - 1] * 0.6f, r[i] * 0.6f, hair, 5, 0.07f); }
            }
        }

        /// The queen's maids: a plain good dress, white apron and cap.
        void Lady()
        {
            Ink dress = man == 0 ? Ink.DeepBlue : Dye.Rose, hair = man == 0 ? Ink.Blond : Ink.Hair;
            Shoes(Ink.Fur, Ink.Boot);
            for (int side = -1; side <= 1; side += 2) Sleeve(side, dress, Ink.White, Dye.Fair, 0.8f, false, 0, 0.012f);
            Bodice(dress, Dye.Fair, 1.42f);
            Skirts(dress, man == 0 ? Ink.Pale : Ink.Fur, 0.05f, 0.29f);
            Apron(Ink.White, 0.2f, 0.05f, 0.29f, 120, true);
            s.Bones = Trunk;
            s.Loft(14, Ink.White, new[] { new Ring(1.41f, 0.13f, 0.1f, 0.105f, 0, -0.05f, 0.04f), new Ring(1.45f, 0.105f, 0.08f, 0.09f, 0, 0.05f, 0.03f), new Ring(1.485f, 0.06f, 0.058f, 0.064f) }, true, 8);
            SoftHead(Dye.Fair, hair, Dye.Rose, man == 0 ? Ink.Blue : Ink.Umber, 0);
            HairCap(hair, 0.01f);
            s.On(Bone.Head);
            s.At(V(0, 1.56f, 0.012f));
            s.Ball(V(0, 0.13f, -0.13f), V(0.045f, 0.045f, 0.04f), hair, -90, 8, 5);
            s.Loft(14, Ink.White, new[] { new Ring(0.12f, 0.086f, 0.08f, 0.122f, 0, -0.03f, 0.05f, 74), new Ring(0.185f, 0.088f, 0.085f, 0.122f, 0, 0.04f, 0.04f, 52), new Ring(0.225f, 0.07f, 0.06f, 0.1f, 0, 0.05f, 0.02f, 30), new Ring(0.26f, 0.035f, 0.02f, 0.055f, -0.01f, 0.05f), new Ring(0.268f, 0.003f, 0.003f, 0.003f, -0.015f) }, true, 7);
            if (man == 1) { s.AtFeet(); Shawl(Ink.Cloth, 1.26f); }
        }

        /// Women of the village. The fifth is the mother of the sick girl.
        void PeasantWoman()
        {
            var (dress, blouse, apron, hair) = new[]
            {
                (Ink.Rust, Ink.Fur, Ink.Sack, Ink.Hair), (Ink.Moss, Ink.Bone, Ink.Fur, Ink.Red), (Ink.DeepBlue, Ink.Sack, Ink.Straw, Ink.Blond),
                (Ink.Umber, Ink.Fur, Ink.Rust, Ink.Black), (Ink.DeepRed, Ink.Bone, Ink.Cloth, Ink.Red), (Ink.Cloth, Ink.Rust, Ink.Bone, Ink.Grey)
            }[man];
            Ink skin = man == 3 ? Ink.Brown : man % 2 == 1 ? Ink.Tan : Ink.Skin;
            float stout = man == 1 || man == 5 ? 1.2f : man == 4 ? 0.98f : 1.06f;
            Shoes(Ink.Sack, Ink.Leather);
            for (int side = -1; side <= 1; side += 2) Sleeve(side, blouse, blouse, skin, man == 1 ? 0.92f : 0.82f, man != 4 && man != 5, 0, 0.008f);
            Bodice(blouse, skin, 1.415f, stout * 0.97f);
            // A laced vest over the blouse.
            s.Bones = Trunk;
            if (man != 5) s.Loft(16, dress, new[] { new Ring(1.02f, 0.13f * stout, 0.108f * stout, 0.106f, 0, -0.05f, 0, 9), new Ring(1.1f, 0.122f * stout, 0.104f * stout, 0.097f, 0, 0, 0, 10), new Ring(1.22f, 0.137f * stout, 0.121f, 0.105f, 0, 0.02f, 0, 14), new Ring(1.3f, 0.149f, 0.142f, 0.114f, 0, 0.03f, 0, 20), new Ring(1.38f, 0.153f, 0.118f, 0.115f, 0, 0.03f, 0, 34) }, true, 0, 2.2f);
            if (s.Fine && man != 5) for (int i = 0; i < 4; i++) s.Rod(V(-0.025f, 1.08f + i * 0.05f, 0.107f * stout + i * 0.004f), V(0.025f, 1.1f + i * 0.05f, 0.107f * stout + i * 0.004f), 0.004f, 0.004f, Ink.Rope, 4);
            Skirts(dress, man % 2 == 0 ? Ink.Umber : dress, man == 2 ? 0.17f : 0.09f, 0.26f + 0.02f * (stout - 1), 0.122f * stout, 0.06f);
            if (man != 4) Apron(apron, 0.3f, man == 2 ? 0.17f : 0.09f, 0.26f, 118 + man * 3, man == 1); else Sash(Ink.Cloth, 0.13f);
            SoftHead(skin, hair, Dye.Rose, man % 3 == 0 ? Ink.Umber : man % 3 == 1 ? Ink.DeepMoss : Ink.Blue, 0, false, man == 5 ? 1 : man == 1 || man == 4 ? 0.5f : 0);
            HairCap(hair, 0.0f);
            s.AtFeet();
            switch (man)
            {
                case 0: Kerchief(Ink.Bone, false); break;
                case 1: s.Bones = Falling; s.At(Vector3.zero); s.On(Bone.Head); s.Ball(V(0, 1.7f, -0.13f), V(0.05f, 0.048f, 0.045f), hair, -90, 8, 5); break;
                case 2: for (int side = -1; side <= 1; side += 2) Plait(hair, V(side * 0.075f, 1.6f, 0), V(side * 0.115f, 1.2f, 0.135f), V(side * 0.03f, 0, 0.055f), 0.025f, Falling, Ink.DeepRed); break;
                case 3: Kerchief(Ink.Crimson, false); s.AtFeet(); Shawl(Ink.Sack, 1.28f); break;
                case 4: Plait(hair, V(0, 1.6f, -0.11f), V(0.03f, 1.12f, -0.2f), V(0, 0, -0.06f), 0.034f, Falling, Ink.Cloth); s.AtFeet(); Shawl(Ink.Mail, 1.19f, 0.288f); break;
                default: Kerchief(Ink.Umber, true); s.AtFeet(); Shawl(Ink.Umber, 1.16f, 0.29f); break;
            }
        }

        /// The healer: a sage green robe, a white veil, pouches and herbs at the belt.
        void Healer()
        {
            Shoes(Ink.Cloth, Ink.Leather);
            for (int side = -1; side <= 1; side += 2) Sleeve(side, Ink.DeepMoss, Ink.Bone, Ink.Skin, 0.84f, false, 0.06f);
            Bodice(Ink.DeepMoss, Ink.Skin, 1.43f, 1.02f, 0.8f);
            Skirts(Ink.DeepMoss, Ink.Bone, 0.05f, 0.27f, 0.124f, 0.055f);
            Apron(Ink.Bone, 0.26f, 0.05f, 0.27f, 128, true);
            Sash(Ink.Leather, 0.134f);
            s.On(Bone.Hips);
            foreach (float a in new[] { 62f, -58, 104 }) s.Box(Quaternion.Euler(0, a, 0) * V(0, 0.985f, 0.15f), V(0.075f, 0.085f, 0.045f), a > 90 ? Ink.Hide : Ink.Leather, Quaternion.Euler(0, a, 0), 0, 0.85f);
            if (s.Fine) for (int i = 0; i < 6; i++) s.Rod(V(-0.13f + i * 0.004f, 1.03f, 0.075f), V(-0.17f + i * 0.012f, 0.9f - i % 3 * 0.015f, 0.105f + i % 2 * 0.015f), 0.004f, 0.012f, i % 2 == 0 ? Ink.Moss : Ink.Lichen, 4, i % 3 * 0.05f);
            SoftHead(Ink.Skin, Ink.Grey, Dye.Rose, Ink.DeepMoss, 0, false, 0.7f);
            HairCap(Ink.Grey, 0.03f);
            // A veil that falls on the shoulders.
            s.AtFeet();
            s.Group = 14;
            s.Bones = Falling;
            s.Loft(16, Ink.White, new[] { new Ring(1.3f, 0.185f, 0.12f, 0.19f, 0, -0.05f, 0.07f, 74), new Ring(1.42f, 0.185f, 0.12f, 0.175f, 0, 0, 0.05f, 70), new Ring(1.52f, 0.118f, 0.1f, 0.145f, 0, -0.02f, 0.04f, 62), new Ring(1.64f, 0.098f, 0.11f, 0.13f, 0.006f, 0.02f, 0.02f, 56), new Ring(1.735f, 0.095f, 0.118f, 0.128f, 0.01f, 0.04f, 0.01f, 38), new Ring(1.775f, 0.085f, 0.11f, 0.115f, 0.01f, 0.05f), new Ring(1.815f, 0.05f, 0.06f, 0.07f, 0.005f, 0.05f), new Ring(1.828f, 0.004f, 0.004f, 0.004f) }, true, 8);
            s.On(Bone.Head);
            s.Loft(14, Ink.DeepMoss, new[] { new Ring(1.738f, 0.097f, 0.121f, 0.13f, 0.01f, 0, 0, 34), new Ring(1.758f, 0.093f, 0.118f, 0.126f, 0.01f, 0.06f, 0, 20) }, true);
        }

        // ---------------------------------------------------------------- Children

        void Child()
        {
            bool girl = man % 2 == 1;
            Ink cloth = new[] { Ink.Moss, Dye.Rose, Ink.Rust, Ink.Blue }[man], hair = new[] { Ink.Blond, Ink.Hair, Ink.Red, Ink.Blond }[man], skin = man == 2 ? Ink.Tan : Dye.Fair;
            Shoes(girl ? Ink.Fur : Ink.Umber, Ink.Leather);
            for (int side = -1; side <= 1; side += 2) Sleeve(side, girl ? Ink.Fur : cloth, cloth, skin, 0.86f, !girl, 0, girl ? 0.012f : 0);
            Bodice(cloth, skin, 1.43f, 1.12f, 0);
            if (girl)
            {
                Skirts(cloth, Ink.Fur, 0.33f, 0.25f, 0.135f, 0.07f, 0, 8);
                Apron(Ink.Fur, 0.45f, 0.33f, 0.25f, 124, true);
            }
            else { Tunic(cloth, man == 0 ? Ink.DeepMoss : Ink.Umber, 0.7f, 0.2f, 1, 7, 0.06f); Belt(0.94f, Ink.Leather, Ink.Iron, man == 2); }
            SoftHead(skin, hair, Dye.Rose, man % 2 == 0 ? Ink.Umber : Ink.Blue, 1);
            if (girl)
            {
                HairCap(hair, 0.02f, 58, 0.003f);
                if (man == 1) for (int side = -1; side <= 1; side += 2) { s.AtFeet(); Plait(hair, V(side * 0.08f, 1.62f, -0.03f), V(side * 0.12f, 1.36f, 0.09f), V(side * 0.035f, 0, 0), 0.024f, _ => (Bone.Head, Bone.Head, 0), Ink.Crimson); }
                else { s.On(Bone.Head); s.At(V(0, 1.56f, 0.012f)); for (int i = 0; i < 4; i++) s.Ball(V(0, 0.17f - i * 0.045f, -0.13f - i % 2 * 0.012f - i * 0.008f), V(0.034f - i * 0.006f, 0.034f, 0.03f - i * 0.004f), hair, -90, 7, 4, i % 2 * 0.06f); s.Box(V(0, 0.185f, -0.115f), V(0.08f, 0.03f, 0.02f), Ink.Crimson); }
            }
            else
            {
                HairCap(hair, 0.045f, 60, 0.005f);
                s.On(Bone.Head);
                s.At(V(0, 1.56f, 0.012f));
                // Tousled.
                for (int i = 0; i < 9; i++) { float a = i * 2.4f, r = 0.03f + i % 3 * 0.02f; Vector3 root = V(Mathf.Sin(a) * r, 0.235f - r * 0.25f, Mathf.Cos(a) * r); s.Rod(root, root + V(Mathf.Sin(a) * 0.035f, 0.02f + i % 2 * 0.012f, Mathf.Cos(a) * 0.035f + 0.012f), 0.022f, 0.002f, hair, 4, i % 3 * 0.05f); }
                if (man == 2) Cap(Ink.Umber, Ink.Hide);
            }
        }

        /// Elin in her bed, drawn standing like all others: a blue nightgown, hair spread on the pillow, and the blanket that goes with her. The first is ill, the second well.
        void Patient()
        {
            bool ill = man == 0;
            Ink skin = ill ? Dye.Wan : Dye.Fair, hair = Ink.Blond;
            for (int side = -1; side <= 1; side += 2) { Leg(side, Ink.Fur, Ink.Fur, false); Sleeve(side, Ink.Blue, Ink.Fur, skin, 0.82f, false); }
            Bodice(Ink.Blue, skin, 1.452f, 1.05f, 0);
            SoftHead(skin, hair, ill ? Dye.Wan : Dye.Rose, Ink.Blue, 1, ill);
            HairCap(hair, 0.02f, 58, 0.004f);
            s.AtFeet();
            s.Bones = p => (Bone.Chest, Bone.Head, Part(1.45f, 1.6f, p.y));
            for (int i = 0; i < 11; i++)
            {
                float a = Mathf.Lerp(-150, 150, i / 10f) * Mathf.Deg2Rad, l = 0.11f + 0.05f * Mathf.Abs(Mathf.Sin(i * 2.1f));
                Vector3 root = V(Mathf.Sin(a) * 0.07f, 1.7f + Mathf.Cos(a) * 0.05f, -0.07f), end = root + V(Mathf.Sin(a) * l, -0.05f - Mathf.Abs(Mathf.Sin(a)) * 0.1f, -0.028f);
                s.Rod(root, Vector3.Lerp(root, end, 0.5f) + V(0, 0.01f, 0), 0.03f, 0.027f, hair, 5, i % 2 * 0.06f);
                s.Rod(Vector3.Lerp(root, end, 0.5f) + V(0, 0.01f, 0), end, 0.027f, 0.005f, hair, 5, i % 2 * 0.06f - 0.03f);
            }
            // The blanket: over her body, down to the mattress beside it, and over the edges of the bed.
            s.Group = 40;
            s.Bones = p => p.y < 0.97f ? (Bone.Hips, Bone.Hips, 0) : Trunk(p);
            float Cover(float u, float v)
            {
                float x = Mathf.Abs(u - 0.5f) * 1.3f, y = 1.24f - v * 1.42f;
                float body = y > 0.9f ? 0.15f : Mathf.Lerp(0.2f, 0.135f, Part(0.08f, 0.3f, y)), leg = y < 0.85f ? 0.03f * Part(0.09f, 0.02f, x) : 0;
                float round = Mathf.Lerp(body, -0.1f, Part(0.12f, 0.34f, x)) - leg + 0.012f * Mathf.Sin(u * 17 + v * 9) * Part(0.1f, 0.3f, x);
                return (y < 0 ? Mathf.Lerp(round, -0.1f, -y / 0.12f) : round) - 0.2f * Part(0.58f, 0.64f, x);
            }
            s.Cloth(V(0, 1.24f, 0), 1.3f, 1.42f, 20, 16, (u, v) => new Vector2(0, Cover(u, v)), (u, v) => (v < 0.09f ? Ink.Fur : (int)(u * 9) % 2 == 0 ? Ink.DeepRed : Ink.Rust, 0.02f + 0.05f * Mathf.Sin(u * 21 + v * 13)));
        }

        // ---------------------------------------------------------------- Men

        /// A flat cloth cap.
        void Cap(Ink ink, Ink band)
        {
            s.Group = 14;
            s.On(Bone.Head);
            s.At(V(0, 1.56f, 0.012f), Quaternion.Euler(-4, 0, 3));
            s.Loft(14, band, new[] { new Ring(0.165f, 0.088f, 0.104f, 0.118f), new Ring(0.195f, 0.089f, 0.106f, 0.119f, 0, 0.05f) }, true);
            s.Loft(14, ink, new[] { new Ring(0.19f, 0.092f, 0.108f, 0.122f, 0, -0.08f), new Ring(0.215f, 0.115f, 0.12f, 0.145f, -0.008f, 0, 0.03f), new Ring(0.245f, 0.1f, 0.1f, 0.125f, -0.012f, 0.04f, 0.03f), new Ring(0.262f, 0.05f, 0.05f, 0.06f, -0.012f, 0.06f), new Ring(0.266f, 0.004f, 0.004f, 0.004f, -0.012f) }, false, 7);
        }

        void StrawHat(float wide)
        {
            s.Group = 14;
            s.On(Bone.Head);
            s.At(V(0, 1.56f, 0.012f), Quaternion.Euler(-5, 0, 2));
            s.Loft(16, Ink.Straw, new[] { new Ring(0.166f, wide, wide * 1.03f, wide * 1.03f, 0, -0.1f, 0.03f), new Ring(0.176f, wide * 0.99f, wide * 1.02f, wide * 1.02f, 0, 0.08f, 0.03f), new Ring(0.196f, 0.1f, 0.118f, 0.124f, 0, -0.06f), new Ring(0.255f, 0.088f, 0.104f, 0.11f), new Ring(0.29f, 0.06f, 0.072f, 0.076f, 0, 0.05f), new Ring(0.3f, 0.004f, 0.004f, 0.004f) }, true, 6);
            s.Loft(14, Ink.Rust, new[] { new Ring(0.2f, 0.103f, 0.121f, 0.127f), new Ring(0.225f, 0.098f, 0.115f, 0.121f, 0, 0.05f) }, true);
        }

        /// A linen coif, tied under the chin.
        void Coif(Ink ink)
        {
            s.Group = 14;
            s.On(Bone.Head);
            s.At(V(0, 1.56f, 0.012f));
            s.Loft(14, ink, new[] { new Ring(0.045f, 0.084f, 0.05f, 0.108f, 0, -0.05f, 0, 76), new Ring(0.12f, 0.086f, 0.08f, 0.117f, 0, 0, 0, 60), new Ring(0.18f, 0.084f, 0.1f, 0.113f, 0, 0.04f, 0, 38), new Ring(0.205f, 0.076f, 0.094f, 0.103f, 0, 0.05f), new Ring(0.245f, 0.048f, 0.058f, 0.064f, 0, 0.05f), new Ring(0.256f, 0.004f, 0.004f, 0.004f) }, true);
            for (int side = -1; side <= 1; side += 2) s.Rod(V(side * 0.079f, 0.06f, 0.01f), V(side * 0.012f, -0.018f, 0.055f), 0.006f, 0.006f, ink, 4);
        }

        /// Men who work in the castle: 0 the smith, 1 with a sack cloth, 2 a groom, 3 a mason, 4 a cook, 5 a carpenter.
        void Worker()
        {
            face = new[] { 0, 8, 7, 10, 2, 4 }[man];
            Ink skin = face % 5 == 3 ? Ink.Brown : face % 3 == 1 ? Ink.Tan : Ink.Skin, hair = HairOf(face);
            Ink shirt = new[] { Ink.Cloth, Ink.Sack, Ink.Moss, Ink.Bone, Ink.White, Ink.Straw }[man], trousers = new[] { Ink.Umber, Ink.Cloth, Ink.Hide, Ink.Rag, Ink.Mail, Ink.Umber }[man];
            float stout = man == 0 ? 1.12f : man == 4 ? 1.24f : man == 2 ? 0.92f : 1;
            for (int side = -1; side <= 1; side += 2) { Leg(side, trousers, Ink.Boot, false); Sleeve(side, shirt, shirt, skin, man == 0 ? 1.2f : man == 4 ? 1.1f : 1, true); }
            flesh = skin;
            Torso(shirt, stout);
            Tunic(shirt, shirt, 0.79f, 0.2f * Mathf.Max(1, stout * 0.95f), stout, 7, 0.05f);
            s.Group = 10;
            if (man == 0 || man == 5) LeatherApron(man == 0 ? Ink.Hide : Ink.Leather, stout, 0.52f);
            else if (man == 4) LeatherApron(Ink.White, stout, 0.44f);
            else
            {
                Belt(stout, Ink.Leather, Ink.Iron, man != 1);
                if (man != 1) // a sleeveless jerkin
                {
                    s.Bones = Trunk;
                    s.Loft(14, man == 2 ? Ink.Hide : Ink.Rust, new[] { new Ring(1.08f, 0.148f * stout, 0.118f, 0.11f, 0, -0.06f, 0, 10), new Ring(1.18f, 0.158f * stout, 0.128f, 0.114f, 0, 0, 0, 11), new Ring(1.3f, 0.182f * stout, 0.141f, 0.13f, 0, 0.04f, 0, 13), new Ring(1.4f, 0.188f, 0.124f, 0.133f, 0, 0.04f, 0, 17), new Ring(1.46f, 0.13f, 0.092f, 0.104f, 0, 0, 0, 26) }, true, 0, 2.3f, null, Ink.Sack);
                }
            }
            Head();
            s.On(Bone.Head);
            s.At(V(0, 1.56f, 0.012f));
            Hair(hair);
            switch (man)
            {
                case 1: Coif(Ink.Bone); break;
                case 2: Cap(Ink.DeepMoss, Ink.Umber); break;
                case 3: Coif(Ink.Cloth); s.AtFeet(); Shawl(Ink.Rag, 1.33f, 0.325f); break;
                case 4: // the cook's cap
                    s.Group = 14; s.On(Bone.Head); s.At(V(0, 1.56f, 0.012f));
                    s.Loft(14, Ink.White, new[] { new Ring(0.16f, 0.089f, 0.106f, 0.118f), new Ring(0.21f, 0.09f, 0.107f, 0.119f, 0, 0.04f), new Ring(0.24f, 0.115f, 0.125f, 0.14f, 0, 0.03f, 0.05f), new Ring(0.28f, 0.11f, 0.12f, 0.135f, 0, 0.06f, 0.05f), new Ring(0.31f, 0.05f, 0.05f, 0.06f, 0, 0.06f), new Ring(0.314f, 0.004f, 0.004f, 0.004f) }, false, 8);
                    break;
                case 5: Cap(Ink.Straw, Ink.Hide); break;
            }
        }

        void LeatherApron(Ink ink, float stout, float low)
        {
            s.Bones = Skirt;
            s.At(Vector3.zero, Quaternion.Euler(0, 180, 0));
            s.Loft(14, ink, new[] { new Ring(low, 0.23f * stout, 0.2f, 0.222f * stout, 0, -0.05f, 0.02f, 112), new Ring(0.8f, 0.212f * stout, 0.18f, 0.205f * stout, 0, 0, 0.02f, 114), new Ring(1.05f, 0.166f * stout, 0.13f, 0.142f * stout, 0, 0, 0, 118) }, true, 5);
            s.Bones = Trunk;
            s.Loft(12, ink, new[] { new Ring(1.04f, 0.162f * stout, 0.12f, 0.137f * stout, 0, -0.03f, 0, 124), new Ring(1.2f, 0.17f * stout, 0.12f, 0.138f * stout, 0, 0.02f, 0, 130), new Ring(1.37f, 0.18f, 0.12f, 0.137f, 0, 0.05f, 0, 140) }, true);
            s.AtFeet();
            Belt(stout * 1.04f, Ink.Leather, Ink.Iron, false, 0.012f);
            s.Bones = Trunk;
            for (int side = -1; side <= 1; side += 2) s.Rod(V(side * 0.085f, 1.36f, 0.13f), V(side * 0.075f, 1.485f, 0.035f), 0.008f, 0.008f, Ink.Leather, 4);
        }

        /// Men of the village: long shirts, hoods, hats and capes.
        void Villager()
        {
            face = new[] { 6, 3, 9, 1, 5 }[man];
            Ink skin = face % 5 == 3 ? Ink.Brown : face % 3 == 1 ? Ink.Tan : Ink.Skin, hair = HairOf(face);
            Ink coat = new[] { Ink.Rust, Ink.DeepMoss, Ink.Cloth, Ink.Umber, Ink.Hide }[man];
            float stout = man == 3 ? 1.2f : man == 1 ? 0.92f : 1.02f, hem = new[] { 0.62f, 0.7f, 0.5f, 0.6f, 0.42f }[man];
            for (int side = -1; side <= 1; side += 2) { Leg(side, man % 2 == 0 ? Ink.Umber : Ink.Rag, man == 1 ? Ink.Leather : Ink.Boot, false); Sleeve(side, man == 3 ? Ink.Bone : coat, Ink.Leather, skin, man == 1 ? 0.92f : 1, man == 3); }
            flesh = skin;
            Torso(man == 3 ? Ink.Bone : coat, stout);
            Tunic(coat, man == 2 ? Ink.DeepRed : Ink.Umber, hem, 0.215f * Mathf.Max(1, stout * 0.93f), stout, 8, 0.07f);
            Belt(stout, man == 0 ? Ink.Rope : Ink.Leather, Ink.Iron, man != 3);
            if (man == 3)
            {
                s.Bones = Trunk;
                s.Loft(14, coat, new[] { new Ring(1.05f, 0.155f * stout, 0.126f, 0.115f, 0, -0.06f, 0, 12), new Ring(1.18f, 0.16f * stout, 0.132f, 0.116f, 0, 0, 0, 15), new Ring(1.3f, 0.182f * stout, 0.143f, 0.13f, 0, 0.04f, 0, 18), new Ring(1.4f, 0.188f, 0.125f, 0.133f, 0, 0.04f, 0, 24), new Ring(1.46f, 0.13f, 0.092f, 0.104f, 0, 0, 0, 34) }, true, 0, 2.3f, null, Ink.Umber);
            }
            Head();
            s.On(Bone.Head);
            s.At(V(0, 1.56f, 0.012f));
            Hair(hair);
            s.AtFeet();
            switch (man)
            {
                case 0: StrawHat(0.2f); break;
                case 1: Hood(Ink.Umber, 0.006f, true); break;
                case 2: Shawl(Ink.DeepRed, 1.24f, 0.325f); Cap(Ink.Rag, Ink.Umber); break;
                case 4: Hood(Ink.Cloth, 0.01f, false); break;
            }
        }

        /// The old man of the village, and an old steward in the castle.
        void Elder()
        {
            face = 5;
            Ink robe = man == 0 ? Ink.Umber : Ink.DeepBlue, trim = man == 0 ? Ink.Sack : Ink.Gold;
            for (int side = -1; side <= 1; side += 2) { Leg(side, Ink.Rag, Ink.Boot, false); Sleeve(side, robe, trim, Ink.Skin, 0.96f, false, 0.07f); }
            flesh = Ink.Skin;
            Torso(robe, 0.96f);
            Skirts(robe, trim, 0.1f, 0.24f, 0.148f, 0.06f, 0, 9);
            Belt(1, man == 0 ? Ink.Rope : Ink.Leather, man == 0 ? Ink.Rope : Ink.Gold);
            Shawl(man == 0 ? Ink.Cloth : Ink.Fur, man == 0 ? 1.18f : 1.3f, 0.325f);
            Head();
            s.On(Bone.Head);
            s.At(V(0, 1.56f, 0.012f));
            if (man == 0) { Hair(Ink.Grey, -0.03f); return; }
            Hair(Ink.Grey, 0.0f);
            s.Loft(14, Ink.DeepBlue, new[] { new Ring(0.17f, 0.09f, 0.108f, 0.119f), new Ring(0.21f, 0.092f, 0.11f, 0.121f, 0, 0.04f), new Ring(0.27f, 0.09f, 0.105f, 0.115f), new Ring(0.285f, 0.05f, 0.06f, 0.06f, 0, 0.05f), new Ring(0.29f, 0.004f, 0.004f, 0.004f) });
        }
    }
}
