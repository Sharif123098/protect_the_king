using UnityEngine;

namespace ProtectTheKing
{
    /// Draws a horse: a heavy war horse with saddle and cloth, or a cart horse in harness. It stands with its feet on the ground, looking along z.
    static class HorseBody
    {
        public const int Trunk = 0, Fore = 1, Croup = 2, Neck = 3, Head = 4, Tail = 5, TailEnd = 6, EarL = 7, EarR = 8, Legs = 9, Count = 21; // four legs of three bones: upper, lower, hoof
        public const float Saddle = 1.52f, Upper = 0.5f, Cannon = 0.43f, Hoof = 0.12f;
        public const int Coats = 4;

        static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
        static float Part(float from, float to, float t) => Mathf.SmoothStep(0, 1, Mathf.InverseLerp(from, to, t));

        /// Legs in the order front left, front right, hind left, hind right.
        public static Vector3 Joint(int leg) => V((leg & 1) * 0.32f - 0.16f, Upper + Cannon + Hoof, leg < 2 ? 0.5f : -0.6f);
        public static int Parent(int bone) => bone == Trunk ? -1 : bone <= Croup ? Trunk : bone == Neck ? Fore : bone == Head ? Neck : bone == Tail ? Croup : bone == TailEnd ? Tail : bone < Legs ? Head : (bone - Legs) % 3 == 0 ? (bone - Legs < 6 ? Fore : Croup) : bone - 1;

        public static Vector3 Rest(int bone)
        {
            switch (bone)
            {
                case Trunk: return V(0, 1.15f, 0);
                case Fore: return V(0, 1.2f, 0.38f);
                case Croup: return V(0, 1.2f, -0.42f);
                case Neck: return V(0, 1.36f, 0.6f);
                case Head: return V(0, 1.97f, 1.0f);
                case Tail: return V(0, 1.36f, -0.84f);
                case TailEnd: return V(0, 0.98f, -0.98f);
                case EarL: case EarR: return Rest(Head) + Face * Ear(bone == EarL ? -1 : 1);
            }
            int leg = (bone - Legs) / 3, part = (bone - Legs) % 3;
            return Joint(leg) - V(0, part == 0 ? 0 : part == 1 ? Upper : Upper + Cannon, 0);
        }

        /// The head hangs forward and down from the poll: y towards the nose, z to the brow.
        static readonly Vector3 nose = new Vector3(0, -0.36f, 0.42f);
        static Quaternion Face => Quaternion.LookRotation(V(0, nose.z, -nose.y), nose);
        static Vector3 Ear(int side) => V(side * 0.055f, -0.06f, 0.05f);

        /// The back bends: shoulders and hindquarters go their own way, the barrel lies between them.
        static (int, int, float) Back(Vector3 p) => p.z > 0 ? (Trunk, Fore, Part(0.05f, 0.42f, p.z)) : (Trunk, Croup, Part(-0.1f, -0.48f, p.z));

        /// coat: its colours. war: saddle, cloth and a steel plate on the head. Otherwise collar and harness.
        public static Mesh Draw(string name, int coat, bool war, bool fine)
        {
            var s = new Shape(fine) { Living = true };
            Ink skin = coat == 0 ? Ink.Hide : coat == 1 ? Ink.Boot : coat == 2 ? Ink.Grey : Ink.Umber, mane = coat == 2 ? Ink.Mail : coat == 0 ? Ink.Night : coat == 1 ? Ink.Night : Ink.Blond, sock = coat == 1 ? Ink.Night : coat == 3 ? Ink.Fur : mane;
            Barrel(s, skin);
            NeckAndHead(s, skin, mane, coat == 1 || coat == 3);
            for (int leg = 0; leg < 4; leg++) Leg(s, leg, skin, sock);
            TailHair(s, mane);
            if (war) Barding(s, coat); else Harness(s);
            var bind = new Matrix4x4[Count];
            for (int i = 0; i < Count; i++) bind[i] = Matrix4x4.Translate(-Rest(i));
            return s.Finish(name, bind);
        }

        /// What is drawn upwards comes to lie along z: front is below, back is above.
        static readonly Quaternion along = Quaternion.Euler(90, 0, 0);

        static void Barrel(Shape s, Ink skin)
        {
            s.Group = 1;
            // The hide of the trunk goes over into neck and thighs.
            s.Bones = p => p.z > 0.45f && p.y > 1.12f ? (Fore, Neck, Part(0.5f, 0.9f, p.z + (p.y - 1.12f) * 0.4f) * 0.6f) : Back(p);
            s.At(V(0, 1.15f, 0), along);
            s.Loft(14, skin, new[]
            {
                new Ring(-0.9f, 0.03f, 0.03f, 0.06f, 0, -0.1f), new Ring(-0.86f, 0.15f, 0.1f, 0.2f), new Ring(-0.74f, 0.25f, 0.2f, 0.3f), new Ring(-0.56f, 0.3f, 0.25f, 0.33f, 0, 0.05f), new Ring(-0.32f, 0.285f, 0.24f, 0.29f),
                new Ring(-0.05f, 0.3f, 0.31f, 0.26f, 0, 0.02f), new Ring(0.2f, 0.295f, 0.33f, 0.28f), new Ring(0.42f, 0.28f, 0.31f, 0.33f, 0, 0.04f), new Ring(0.6f, 0.25f, 0.27f, 0.32f), new Ring(0.74f, 0.17f, 0.18f, 0.26f), new Ring(0.8f, 0.03f, 0.04f, 0.1f, -0.05f)
            }, false, 0, 2.25f);
            s.AtFeet();
        }

        static void NeckAndHead(Shape s, Ink skin, Ink mane, bool blaze)
        {
            Vector3 low = V(0, 1.3f, 0.56f), top = Rest(Head), way = top - low;
            var up = Quaternion.FromToRotation(Vector3.up, way);
            float length = way.magnitude;
            s.Group = 2;
            s.Bones = p => p.y < 1.75f ? (Fore, Neck, Part(1.12f, 1.5f, p.y)) : (Neck, Head, Part(1.88f, 2.06f, p.y));
            s.At(low, up);
            s.Loft(12, skin, new[] { new Ring(-0.12f, 0.16f, 0.26f, 0.2f), new Ring(0.08f, 0.15f, 0.235f, 0.21f, 0, 0.03f), new Ring(0.3f, 0.12f, 0.18f, 0.175f), new Ring(0.52f, 0.095f, 0.13f, 0.14f), new Ring(length, 0.085f, 0.105f, 0.11f), new Ring(length + 0.08f, 0.05f, 0.05f, 0.05f) });
            // The mane falls to the right in locks.
            int locks = s.Fine ? 12 : 6;
            for (int i = 0; i < locks; i++)
            {
                float t = i / (locks - 1f), y = Mathf.Lerp(0.05f, length + 0.06f, t), back = -Mathf.Lerp(0.2f, 0.1f, t);
                Vector3 root = V(0, y, back), end = V(0.13f - 0.03f * t, y - 0.17f - 0.05f * Mathf.Sin(i * 2.3f), back * 0.55f);
                s.Rod(root + V(0, 0, -0.012f), Vector3.Lerp(root, end, 0.5f) + V(0.025f, 0.02f, 0), 0.032f, 0.036f, mane, 5, i % 2 * 0.05f);
                s.Rod(Vector3.Lerp(root, end, 0.5f) + V(0.025f, 0.02f, 0), end, 0.036f, 0.004f, mane, 5, i % 2 * 0.05f - 0.05f);
            }

            s.Group = 3;
            s.On(Head);
            s.At(top, Face);
            float l = nose.magnitude;
            s.Loft(12, skin, new[] { new Ring(-0.09f, 0.03f, 0.04f, 0.05f), new Ring(-0.05f, 0.08f, 0.085f, 0.1f), new Ring(0.05f, 0.1f, 0.1f, 0.145f, 0, 0.03f), new Ring(0.17f, 0.092f, 0.09f, 0.15f), new Ring(0.3f, 0.068f, 0.075f, 0.1f, 0, -0.05f), new Ring(0.43f, 0.06f, 0.07f, 0.075f), new Ring(l - 0.02f, 0.066f, 0.065f, 0.08f, 0, -0.1f), new Ring(l + 0.05f, 0.05f, 0.05f, 0.06f, 0, -0.2f), new Ring(l + 0.07f, 0.004f, 0.004f, 0.004f) }, false, 0, 2.3f);
            if (blaze) s.Facet(Vector3.forward, Ink.Fur, 0, V(-0.02f, 0.02f, 0.103f), V(0.02f, 0.02f, 0.103f), V(0.026f, 0.4f, 0.078f), V(-0.026f, 0.4f, 0.078f));
            for (int side = -1; side <= 1; side += 2)
            {
                s.Ball(V(side * 0.088f, 0.1f, 0.05f), V(0.018f, 0.024f, 0.022f), Ink.Night, -90, 7, 4, 0.1f);
                s.Ball(V(side * 0.093f, 0.085f, 0.058f), V(0.01f, 0.026f, 0.02f), skin, -90, 6, 3, -0.05f);
                s.Ball(V(side * 0.046f, l + 0.015f, 0.036f), V(0.013f, 0.02f, 0.014f), Ink.Night, -90, 6, 3, -0.2f);
                Vector3 ear = Ear(side);
                s.On(side < 0 ? EarL : EarR);
                s.Rod(ear, ear + V(side * 0.022f, -0.07f, 0.03f), 0.026f, 0.03f, skin, 5);
                s.Rod(ear + V(side * 0.022f, -0.07f, 0.03f), ear + V(side * 0.03f, -0.16f, 0.055f), 0.03f, 0.002f, skin, 5, -0.05f);
                s.On(Head);
            }
            for (int i = 0; i < 3; i++) s.Rod(V((i - 1) * 0.025f, -0.07f, 0.07f), V((i - 1) * 0.035f, 0.08f + i % 2 * 0.03f, 0.115f), 0.026f, 0.003f, mane, 4, i * 0.04f);
            // Bridle.
            foreach (float y in new[] { 0.02f, 0.33f }) s.Loft(10, Ink.Leather, new[] { new Ring(y, y < 0.1f ? 0.1f : 0.07f, y < 0.1f ? 0.1f : 0.08f, y < 0.1f ? 0.135f : 0.098f, 0, 0.05f), new Ring(y + 0.026f, y < 0.1f ? 0.105f : 0.07f, y < 0.1f ? 0.105f : 0.081f, y < 0.1f ? 0.142f : 0.096f) }, true);
            for (int side = -1; side <= 1; side += 2) { s.Rod(V(side * 0.103f, 0.03f, -0.01f), V(side * 0.071f, 0.34f, 0), 0.009f, 0.009f, Ink.Leather, 4); s.Ball(V(side * 0.075f, 0.345f, 0), V(0.012f, 0.02f, 0.02f), Ink.Gold, -90, 6, 3); }
            s.AtFeet();
        }

        static void Leg(Shape s, int leg, Ink skin, Ink sock)
        {
            int first = Legs + leg * 3;
            bool hind = leg > 1;
            Vector3 joint = Joint(leg);
            float knee = Hoof + Cannon, side = (leg & 1) * 2 - 1;
            s.Group = 10 + leg;
            s.At(V(joint.x, 0, joint.z));
            // Shoulder or thigh, bound to the trunk above.
            s.Bones = p => p.y > joint.y - 0.06f ? (hind ? Croup : Fore, first, Part(joint.y + 0.26f, joint.y - 0.08f, p.y)) : (first, first + 1, Part(knee + 0.05f, knee - 0.05f, p.y));
            float k = hind ? 1.25f : 1;
            s.Loft(9, skin, new[] { new Ring(knee - 0.02f, 0.046f, 0.05f, 0.055f, 0, 0.03f), new Ring(knee + 0.04f, 0.052f, 0.058f, 0.062f), new Ring(knee + 0.12f, 0.055f, 0.06f * k, 0.066f * k), new Ring(knee + 0.27f, 0.08f, 0.09f * k, 0.105f * k), new Ring(joint.y - 0.08f, 0.1f, 0.125f * k, 0.14f * k, 0, 0.03f), new Ring(joint.y + 0.08f, 0.095f, 0.13f * k, 0.14f * k, 0, 0, 0, 0, side * 0.03f), new Ring(joint.y + 0.24f, 0.03f, 0.06f, 0.07f, 0, 0, 0, 0, side * 0.04f) });
            s.Bones = p => (first + 1, first + 2, Part(Hoof + 0.05f, Hoof - 0.03f, p.y));
            s.Loft(8, skin, new[] { new Ring(Hoof + 0.13f, 0.034f, 0.036f, 0.044f), new Ring(knee - 0.1f, 0.036f, 0.038f, 0.044f), new Ring(knee + 0.01f, 0.05f, 0.054f, 0.056f, 0, 0.05f) });
            s.Loft(8, sock, new[] { new Ring(0.075f, 0.05f, 0.056f, 0.066f, 0, -0.1f), new Ring(Hoof + 0.03f, 0.048f, 0.05f, 0.062f, 0, 0.05f, 0.05f), new Ring(Hoof + 0.15f, 0.037f, 0.039f, 0.047f) }, false, s.Fine ? 5 : 0);
            s.On(first + 2);
            s.Loft(9, Ink.Night, new[] { new Ring(0, 0.068f, 0.084f, 0.056f, 0, 0.1f), new Ring(0.02f, 0.067f, 0.082f, 0.056f, 0, 0.12f), new Ring(0.09f, 0.05f, 0.055f, 0.05f, 0, 0.05f) });
            s.AtFeet();
        }

        static void TailHair(Shape s, Ink mane)
        {
            s.Group = 5;
            s.Bones = p => p.y > 1.15f ? (Croup, Tail, Part(1.42f, 1.3f, p.y)) : (Tail, TailEnd, Part(1.08f, 0.88f, p.y));
            s.Loft(8, mane, new[] { new Ring(0.5f, 0.012f, 0.012f, 0.012f, -1.04f, -0.15f), new Ring(0.66f, 0.06f, 0.05f, 0.05f, -1.03f, -0.05f, 0.1f), new Ring(0.95f, 0.075f, 0.06f, 0.06f, -0.99f, 0, 0.1f), new Ring(1.2f, 0.055f, 0.05f, 0.05f, -0.93f, 0.02f, 0.06f), new Ring(1.37f, 0.035f, 0.04f, 0.035f, -0.85f) }, false, 6);
        }

        /// A saddle over a long cloth in the escort's colours.
        static void Barding(Shape s, int coat)
        {
            Ink cloth = coat % 2 == 0 ? Ink.DeepBlue : Ink.DeepRed, trim = coat % 2 == 0 ? Ink.Pale : Ink.Gold;
            s.Group = 1;
            s.Bones = Back;
            // The cloth hangs over croup and flanks, open below.
            s.At(V(0, 1.15f, 0), along);
            Ring Over(float z, float x, float up, float open, float shade = 0) => new Ring(z, x, 0.42f, up, 0, shade, 0.03f, open);
            s.Loft(18, cloth, new[] { Over(-0.9f, 0.29f, 0.27f, 46, -0.05f), Over(-0.72f, 0.33f, 0.33f, 42), Over(-0.5f, 0.345f, 0.35f, 40, 0.04f), Over(-0.24f, 0.33f, 0.31f, 44), Over(0.06f, 0.335f, 0.285f, 48, -0.03f) }, true, 7, 2.2f, null, Ink.Night);
            s.Loft(18, trim, new[] { Over(-0.915f, 0.295f, 0.275f, 45), Over(-0.86f, 0.302f, 0.29f, 45, 0.05f) }, true, 7, 2.2f);
            s.AtFeet();
            // Saddle.
            s.On(Trunk);
            s.Ball(V(0, 1.4f, -0.02f), V(0.2f, 0.1f, 0.27f), Ink.Leather, 0, 12, 4);
            s.Box(V(0, 1.53f, 0.22f), V(0.2f, 0.14f, 0.05f), Ink.Leather, Quaternion.Euler(-16, 0, 0), 0.05f, 0.7f);
            s.Box(V(0, 1.55f, -0.27f), V(0.3f, 0.17f, 0.05f), Ink.Leather, Quaternion.Euler(18, 0, 0), 0.05f, 0.8f);
            for (int side = -1; side <= 1; side += 2)
            {
                s.Box(V(side * 0.32f, 1.16f, 0.06f), V(0.016f, 0.36f, 0.24f), Ink.Leather, Quaternion.Euler(0, 0, side * 5), -0.05f);
                s.Rod(V(side * 0.34f, 1.1f, 0.12f), V(side * 0.37f, 0.86f, 0.14f), 0.008f, 0.008f, Ink.Boot, 4);
                s.Box(V(side * 0.37f, 0.84f, 0.14f), V(0.1f, 0.014f, 0.06f), Ink.Iron);
                s.Bones = Back;
                s.Rod(V(side * 0.3f, 1.22f, -0.42f), V(side * 0.34f, 0.98f, -0.4f), 0.075f, 0.085f, Ink.Sack, 7);
                s.On(Trunk);
            }
            s.Bones = Back;
            // Breast strap with bosses, and a steel plate before the brow.
            for (int i = -3; i < 3; i++) s.Rod(Breast(i), Breast(i + 1), 0.02f, 0.02f, Ink.Leather, 5);
            for (int i = -2; i <= 2; i++) s.Ball(Breast(i) + V(0, 0, 0.015f), V(0.026f, 0.026f, 0.018f), Ink.Gold, -90, 6, 3);
            s.On(Head);
            s.Group = 3;
            s.At(Rest(Head), Face);
            s.Loft(9, Ink.Steel, new[] { new Ring(-0.02f, 0.07f, 0.108f, 0.01f, 0, 0, 0, 100), new Ring(0.1f, 0.085f, 0.118f, 0.01f, 0, 0.05f, 0, 96), new Ring(0.28f, 0.06f, 0.092f, 0.01f, 0, 0, 0, 100), new Ring(0.4f, 0.03f, 0.082f, 0.01f, 0, 0, 0, 110) }, true);
            s.Rod(V(0, 0.05f, 0.12f), V(0, 0.02f, 0.21f), 0.016f, 0.001f, Ink.Gold, 6);
            s.AtFeet();

            Vector3 Breast(int i) { float a = i * 24 * Mathf.Deg2Rad; return V(Mathf.Sin(a) * 0.3f, 1.2f + Mathf.Abs(i) * 0.04f, 0.42f + Mathf.Cos(a) * 0.4f - (i == 0 ? 0.0f : 0.02f)); }
        }

        /// Collar, straps and a small saddle that carries the shafts of the cart.
        static void Harness(Shape s)
        {
            s.Group = 1;
            s.Bones = _ => (Fore, Neck, 0.35f);
            s.At(V(0, 1.27f, 0.62f), Quaternion.Euler(62, 0, 0));
            s.Loft(14, Ink.Leather, new[] { new Ring(-0.05f, 0.2f, 0.34f, 0.25f), new Ring(-0.02f, 0.25f, 0.39f, 0.3f, 0, 0.05f), new Ring(0.03f, 0.25f, 0.39f, 0.3f), new Ring(0.06f, 0.19f, 0.33f, 0.25f, 0, -0.05f) }, true);
            s.Loft(14, Ink.Gold, new[] { new Ring(-0.012f, 0.258f, 0.398f, 0.308f), new Ring(0.018f, 0.258f, 0.398f, 0.308f, 0, 0.08f) }, true);
            s.Bones = Back;
            s.At(V(0, 1.15f, 0), along);
            foreach (float z in new[] { 0.12f, -0.62f }) s.Loft(14, Ink.Leather, new[] { new Ring(z - 0.03f, 0.312f, 0.34f, 0.345f, 0, -0.05f), new Ring(z + 0.03f, 0.312f, 0.34f, 0.345f) }, true, 0, 2.25f);
            s.AtFeet();
            s.Ball(V(0, 1.42f, 0.12f), V(0.16f, 0.09f, 0.1f), Ink.DeepRed, 0, 9, 3);
            s.Rod(V(0, 1.49f, 0.12f), V(0, 1.68f, 0.12f), 0.012f, 0.008f, Ink.Gold, 6);
            for (int side = -1; side <= 1; side += 2)
            {
                s.Rod(V(side * 0.33f, 1.16f, 0.5f), V(side * 0.35f, 1.1f, -0.9f), 0.02f, 0.02f, Ink.Leather, 5);
                s.Rod(V(side * 0.03f, 1.485f, -0.6f), V(side * 0.03f, 1.445f, -0.3f), 0.014f, 0.014f, Ink.Leather, 4);
                s.Rod(V(side * 0.03f, 1.445f, -0.3f), V(side * 0.05f, 1.49f, 0.12f), 0.014f, 0.014f, Ink.Leather, 4);
            }
            // A red plume for the king's horse.
            s.On(Head);
            Vector3 poll = Rest(Head) + V(0, 0.08f, 0.02f);
            for (int i = 0; i < 4; i++) s.Rod(poll + V(0, i * 0.055f, -i * 0.01f), poll + V(0, (i + 1) * 0.055f, -(i + 1) * (i + 1) * 0.01f), i == 0 ? 0.012f : 0.03f, i == 3 ? 0.003f : 0.034f, Ink.Crimson, 6, i % 2 * 0.08f);
        }
    }
}
