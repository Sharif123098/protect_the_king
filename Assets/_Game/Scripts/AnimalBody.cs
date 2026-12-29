using UnityEngine;

namespace ProtectTheKing
{
    public enum Beast { Dog, Cat, Hen, Sheep, Goat, Pig, Cow }

    /// The measures of a kind of animal, in metres. It stands with its feet on the ground, looking along z.
    sealed class BeastFrame
    {
        public float high, fore, hind, wide; // where the legs begin: height, places along the body, half the distance between them
        public float leg; // half thickness of a leg
        public float middle, front, rear, side, up, down; // the trunk
        public float throat, skull, muzzle, face, slope; // thickness of neck, head and nose, length of the face, how far it points down (degrees)
        public Vector3 neck, head, tail;
        public float pace, run, stride, reach; // m/s, metres of one round of all feet, how far the neck bends down for eating (degrees)
    }

    /// Draws the animals of castle and village.
    static class AnimalBody
    {
        public const int Trunk = 0, Neck = 1, Head = 2, Tail = 3, Legs = 4, Count = 12; // four legs of two bones; a hen has wings in place of the hind legs
        public const int WingL = 8, WingR = 10;
        public const int Coats = 3;

        static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
        static float Part(float from, float to, float t) => Mathf.SmoothStep(0, 1, Mathf.InverseLerp(from, to, t));

        static readonly BeastFrame[] frames =
        {
            new BeastFrame { high = 0.36f, fore = 0.2f, hind = -0.26f, wide = 0.075f, leg = 0.026f, middle = 0.42f, front = 0.29f, rear = -0.34f, side = 0.105f, up = 0.1f, down = 0.13f, throat = 0.066f, skull = 0.078f, muzzle = 0.04f, face = 0.158f, slope = 18, neck = V(0, 0.46f, 0.23f), head = V(0, 0.63f, 0.35f), tail = V(0, 0.48f, -0.33f), pace = 1.1f, run = 3.8f, stride = 0.72f, reach = 88 },
            new BeastFrame { high = 0.17f, fore = 0.1f, hind = -0.14f, wide = 0.036f, leg = 0.013f, middle = 0.2f, front = 0.145f, rear = -0.18f, side = 0.05f, up = 0.05f, down = 0.056f, throat = 0.033f, skull = 0.046f, muzzle = 0.022f, face = 0.066f, slope = 8, neck = V(0, 0.22f, 0.115f), head = V(0, 0.29f, 0.17f), tail = V(0, 0.225f, -0.175f), pace = 0.7f, run = 4.2f, stride = 0.36f, reach = 70 },
            new BeastFrame { high = 0.17f, fore = 0.0f, hind = 0, wide = 0.042f, leg = 0.008f, middle = 0.235f, front = 0.115f, rear = -0.13f, side = 0.08f, up = 0.075f, down = 0.085f, throat = 0.04f, skull = 0.03f, muzzle = 0.01f, face = 0.05f, slope = 14, neck = V(0, 0.265f, 0.075f), head = V(0, 0.385f, 0.12f), tail = V(0, 0.27f, -0.1f), pace = 0.5f, run = 2.4f, stride = 0.22f, reach = 112 },
            new BeastFrame { high = 0.4f, fore = 0.26f, hind = -0.29f, wide = 0.11f, leg = 0.026f, middle = 0.57f, front = 0.38f, rear = -0.42f, side = 0.225f, up = 0.2f, down = 0.22f, throat = 0.1f, skull = 0.075f, muzzle = 0.043f, face = 0.2f, slope = 42, neck = V(0, 0.66f, 0.3f), head = V(0, 0.84f, 0.46f), tail = V(0, 0.62f, -0.41f), pace = 0.8f, run = 2.6f, stride = 0.7f, reach = 96 },
            new BeastFrame { high = 0.46f, fore = 0.25f, hind = -0.29f, wide = 0.095f, leg = 0.024f, middle = 0.57f, front = 0.35f, rear = -0.38f, side = 0.15f, up = 0.13f, down = 0.17f, throat = 0.07f, skull = 0.068f, muzzle = 0.036f, face = 0.2f, slope = 40, neck = V(0, 0.65f, 0.29f), head = V(0, 0.91f, 0.44f), tail = V(0, 0.68f, -0.37f), pace = 0.95f, run = 3.1f, stride = 0.78f, reach = 100 },
            new BeastFrame { high = 0.31f, fore = 0.29f, hind = -0.34f, wide = 0.13f, leg = 0.037f, middle = 0.44f, front = 0.44f, rear = -0.5f, side = 0.205f, up = 0.195f, down = 0.205f, throat = 0.15f, skull = 0.125f, muzzle = 0.055f, face = 0.25f, slope = 28, neck = V(0, 0.47f, 0.36f), head = V(0, 0.52f, 0.5f), tail = V(0, 0.53f, -0.49f), pace = 0.7f, run = 2.8f, stride = 0.62f, reach = 34 },
            new BeastFrame { high = 0.78f, fore = 0.5f, hind = -0.6f, wide = 0.19f, leg = 0.052f, middle = 1.03f, front = 0.72f, rear = -0.84f, side = 0.33f, up = 0.27f, down = 0.36f, throat = 0.16f, skull = 0.125f, muzzle = 0.082f, face = 0.4f, slope = 48, neck = V(0, 1.13f, 0.6f), head = V(0, 1.31f, 0.98f), tail = V(0, 1.23f, -0.82f), pace = 0.85f, run = 2.6f, stride = 1.4f, reach = 80 }
        };

        public static BeastFrame Frame(Beast kind) => frames[(int)kind];

        public static int Parent(int bone) => bone == Trunk ? -1 : bone <= Neck || bone == Tail ? Trunk : bone == Head ? Neck : (bone - Legs) % 2 == 0 ? Trunk : bone - 1;

        /// Legs in the order front left, front right, hind left, hind right.
        public static Vector3 Joint(BeastFrame f, int leg) => V(((leg & 1) * 2 - 1) * f.wide, f.high, leg < 2 ? f.fore : f.hind);

        public static Vector3 Rest(Beast kind, int bone)
        {
            var f = Frame(kind);
            if (bone == Trunk) return V(0, f.middle, 0);
            if (bone == Neck) return f.neck;
            if (bone == Head) return f.head;
            if (bone == Tail) return f.tail;
            int leg = (bone - Legs) / 2;
            if (kind == Beast.Hen && leg > 1) return V((leg - 2.5f) * 2 * f.side * 0.86f, f.middle + 0.035f, 0.045f);
            return Joint(f, leg) - V(0, (bone - Legs) % 2 * f.high * 0.5f, 0);
        }

        static readonly Quaternion along = Quaternion.Euler(90, 0, 0); // what is drawn upwards lies along z: front is below, back is above

        public static Mesh Draw(string name, Beast kind, int coat, bool fine)
        {
            var s = new Shape(fine) { Living = true };
            var f = Frame(kind);
            var (skin, second, foot) = Colours(kind, coat);
            Body(s, f, kind, coat, skin, second);
            NeckOf(s, f, kind, skin, second);
            HeadOf(s, f, kind, coat, skin, second);
            for (int leg = 0; leg < (kind == Beast.Hen ? 2 : 4); leg++) LegOf(s, f, kind, leg, kind == Beast.Sheep ? second : skin, foot);
            TailOf(s, f, kind, skin, second);
            var bind = new Matrix4x4[Count];
            for (int i = 0; i < Count; i++) bind[i] = Matrix4x4.Translate(-Rest(kind, i));
            return s.Finish(name, bind);
        }

        static (Ink, Ink, Ink) Colours(Beast kind, int coat)
        {
            switch (kind)
            {
                case Beast.Dog: return coat == 0 ? (Ink.Tan, Ink.Fur, Ink.Fur) : coat == 1 ? (Ink.Black, Ink.White, Ink.Tan) : (Ink.Grey, Ink.Iron, Ink.Grey);
                case Beast.Cat: return coat == 0 ? (Ink.Rust, Ink.Fur, Ink.Fur) : coat == 1 ? (Ink.Black, Ink.Black, Ink.White) : (Ink.Grey, Ink.White, Ink.White);
                case Beast.Hen: return coat == 0 ? (Ink.Rust, Ink.Umber, Ink.Gold) : coat == 1 ? (Ink.White, Ink.Fur, Ink.Gold) : (Ink.Iron, Ink.Black, Ink.Straw);
                case Beast.Sheep: return coat == 0 ? (Ink.Fur, Ink.Boot, Ink.Night) : coat == 1 ? (Ink.White, Ink.Skin, Ink.Boot) : (Ink.Umber, Ink.Black, Ink.Night);
                case Beast.Goat: return coat == 0 ? (Ink.White, Ink.Fur, Ink.Boot) : coat == 1 ? (Ink.Hide, Ink.Night, Ink.Night) : (Ink.Grey, Ink.White, Ink.Boot);
                case Beast.Pig: return coat == 0 ? ((Ink)Dye.Fair, Ink.Skin, Ink.Boot) : coat == 1 ? (Ink.Skin, Ink.Boot, Ink.Night) : (Ink.Boot, (Ink)Dye.Fair, Ink.Night);
                default: return coat == 0 ? (Ink.White, Ink.Boot, Ink.Night) : coat == 1 ? (Ink.Leather, Ink.Fur, Ink.Night) : (Ink.Umber, Ink.Grey, Ink.Night);
            }
        }

        static void Body(Shape s, BeastFrame f, Beast kind, int coat, Ink skin, Ink second)
        {
            s.Group = 1;
            s.On(Trunk);
            s.At(V(0, f.middle, 0), along);
            float l = f.front - f.rear, r = f.rear, x = f.side, d = f.down, u = f.up;
            if (kind == Beast.Hen)
            {
                // Breast low in front, back rising to the tail.
                s.Loft(10, skin, new[] { new Ring(r, 0.012f, 0.01f, 0.03f, -0.045f, -0.05f), new Ring(r + 0.05f, x * 0.62f, d * 0.4f, u * 0.8f, -0.025f), new Ring(r + 0.11f, x * 0.96f, d * 0.85f, u, -0.005f, 0.03f), new Ring(r + 0.17f, x, d, u * 0.95f), new Ring(r + 0.22f, x * 0.8f, d * 0.85f, u * 0.95f, -0.006f, 0.03f), new Ring(f.front, 0.02f, 0.02f, 0.03f, -0.02f) });
                s.AtFeet();
                foreach (int side in new[] { -1, 1 })
                {
                    s.On(side < 0 ? WingL : WingR);
                    s.Group = 6;
                    s.Ball(V(side * x * 0.93f, f.middle + 0.012f, -0.012f), V(0.018f, 0.052f, 0.088f), second, -90, 9, 5, 0.04f, Quaternion.Euler(10, side * -5, side * 6));
                    for (int i = 0; i < 3; i++) s.Rod(V(side * x * 0.95f, f.middle - 0.012f + i * 0.02f, -0.05f), V(side * x * 0.7f, f.middle + 0.004f + i * 0.024f, -0.135f), 0.014f, 0.003f, second, 4, -0.08f);
                }
                return;
            }
            bool wool = kind == Beast.Sheep, lean = kind == Beast.Dog || kind == Beast.Cat;
            System.Func<Vector3, Vector4> curl = null;
            if (wool) curl = p => { float n = Mathf.Sin(p.y * 47 + Mathf.Sin(p.x * 23) * 1.4f) * Mathf.Sin(Mathf.Atan2(p.x, p.z) * 8 + p.y * 21); var o = V(p.x, 0, p.z).normalized * (n * 0.017f); return new Vector4(o.x, 0, o.z, n * 0.13f); };
            float waist = lean ? 0.72f : 1, chest = lean ? 1.12f : 1;
            s.Loft(wool ? 20 : 13, skin, new[]
            {
                new Ring(r, 0.02f, 0.02f, 0.04f, -u * 0.3f, -0.08f), new Ring(r + l * 0.045f, x * 0.6f, d * 0.5f, u * 0.75f, -u * 0.1f), new Ring(r + l * 0.15f, x * 0.92f, d * 0.8f, u, 0, 0.03f), new Ring(r + l * 0.32f, x * 0.96f * waist, d * 0.95f * waist, u),
                new Ring(r + l * 0.5f, x * (lean ? 0.86f : 1.03f), d * (lean ? 0.84f : 1.05f), u * 0.97f), new Ring(r + l * 0.68f, x * chest, d * chest, u, 0, 0.02f), new Ring(r + l * 0.84f, x * 0.88f, d, u * 0.98f), new Ring(r + l * 0.95f, x * 0.55f, d * 0.7f, u * 0.7f), new Ring(f.front, 0.02f, d * 0.2f, u * 0.25f)
            }, false, 0, wool ? 2 : 2.2f, curl);
            s.AtFeet();
            if (kind == Beast.Cow)
            {
                // Hip bones, patches of another colour and the udder.
                foreach (int side in new[] { -1, 1 }) s.Ball(V(side * 0.2f, f.middle + 0.21f, -0.6f), V(0.09f, 0.07f, 0.12f), skin, -90, 8, 5, 0.05f);
                if (coat != 2)
                {
                    foreach (var p in new[] { V(1, 0.08f, 0.32f), V(1, 0.02f, -0.42f), V(-1, 0.1f, -0.08f), V(-1, -0.02f, -0.6f), V(-1, 0.05f, 0.5f) })
                        s.Ball(V(p.x * (f.side - 0.035f - Mathf.Abs(p.z) * 0.05f), f.middle + p.y * 0.7f - 0.02f, p.z), V(0.045f, 0.11f + p.y * 0.4f, 0.14f + 0.05f * Mathf.Sin(p.z * 9)), second, -90, 9, 5);
                    s.Ball(V(0, f.middle - f.down + 0.0f, -0.42f), V(0.12f, 0.1f, 0.15f), Ink.Skin, -90, 9, 5);
                    for (int i = 0; i < 4; i++) s.Rod(V((i % 2 - 0.5f) * 0.1f, f.middle - f.down - 0.07f, -0.42f + (i / 2 - 0.5f) * 0.1f), V((i % 2 - 0.5f) * 0.12f, f.middle - f.down - 0.13f, -0.42f + (i / 2 - 0.5f) * 0.11f), 0.014f, 0.01f, Ink.Skin, 5, -0.1f);
                }
            }
            if (kind == Beast.Pig && coat > 0) foreach (var p in new[] { V(1, 0.05f, -0.2f), V(-1, 0.08f, 0.12f), V(-1, 0, -0.32f), V(1, 0.09f, 0.2f) }) s.Ball(V(p.x * (f.side - 0.03f), f.middle + p.y, p.z), V(0.036f, 0.075f, 0.09f), second, -90, 8, 4);
            if (kind == Beast.Goat) s.Ball(V(0, f.middle - f.down * 0.55f, 0.02f), V(0.1f, 0.13f, 0.22f), second, -90, 9, 5, -0.05f);
            if (lean) s.Ball(V(0, f.middle - f.down * 0.2f, f.front * 0.72f), V(f.side * 0.62f, f.down * 0.92f, f.front * 0.34f), second, -90, 9, 5);
        }

        static void NeckOf(Shape s, BeastFrame f, Beast kind, Ink skin, Ink second)
        {
            s.Group = 2;
            Vector3 low = f.neck - (f.head - f.neck).normalized * (f.throat * 0.7f), way = f.head - low;
            float length = way.magnitude, t = f.throat;
            var turn = Quaternion.FromToRotation(Vector3.up, way);
            var back = Quaternion.Inverse(turn);
            s.Bones = p => { float h = (back * (p - low)).y / length; return h < 0.6f ? (Trunk, Neck, Part(0, 0.36f, h)) : (Neck, Head, Part(0.76f, 1.02f, h)); };
            s.At(low, turn);
            bool wool = kind == Beast.Sheep, hen = kind == Beast.Hen;
            float big = hen ? 1.35f : wool ? 1.25f : kind == Beast.Cow ? 1.35f : 1.2f;
            s.Loft(9, skin, new[] { new Ring(0, t * big, t * big * 1.15f, t * big), new Ring(length * 0.35f, t * (hen ? 0.9f : 1.05f), t * 1.12f, t * 1.05f, 0, 0.03f, wool ? 0.06f : 0), new Ring(length * 0.72f, t * (hen ? 0.55f : 0.85f), t * (hen ? 0.6f : 0.88f), t * (hen ? 0.6f : 0.9f)), new Ring(length, t * (hen ? 0.5f : 0.72f), t * (hen ? 0.5f : 0.7f), t * (hen ? 0.55f : 0.8f)) }, false, wool ? 7 : 0);
            if (kind == Beast.Cow) s.Ball(V(0, length * 0.3f, f.throat * 1.05f), V(0.03f, 0.2f, 0.09f), skin, -90, 7, 5, -0.05f); // dewlap
            s.AtFeet();
            if (kind == Beast.Dog) { s.Bones = _ => (Neck, Head, 0.3f); s.At(low, turn); s.Loft(9, Ink.Leather, new[] { new Ring(length * 0.6f, t * 0.98f), new Ring(length * 0.74f, t * 0.95f) }, true); s.AtFeet(); }
        }

        static void HeadOf(Shape s, BeastFrame f, Beast kind, int coat, Ink skin, Ink second)
        {
            float a = f.slope * Mathf.Deg2Rad, l = f.face, k = f.skull, m = f.muzzle;
            Vector3 nose = V(0, -Mathf.Sin(a), Mathf.Cos(a)), brow = V(0, Mathf.Cos(a), Mathf.Sin(a));
            s.Group = 3;
            s.On(Head);
            s.At(f.head, Quaternion.LookRotation(brow, nose)); // y towards the nose, z to the brow
            bool hen = kind == Beast.Hen, sheep = kind == Beast.Sheep, pig = kind == Beast.Pig, cat = kind == Beast.Cat, dog = kind == Beast.Dog, cow = kind == Beast.Cow, goat = kind == Beast.Goat;
            Ink face = sheep ? second : skin;
            if (hen)
            {
                s.Ball(V(0, 0.008f, 0.004f), V(0.026f, 0.031f, 0.028f), skin, -90, 8, 6);
                s.Rod(V(0, 0.03f, 0), V(0, 0.062f, -0.006f), 0.011f, 0.001f, Ink.Gold, 5);
                for (int i = 0; i < 4; i++) s.Ball(V(0, 0.028f - i * 0.016f, 0.034f - Mathf.Abs(i - 1.4f) * 0.003f), V(0.005f, 0.011f, 0.016f), Ink.Red, -90, 5, 4, 0.12f);
                foreach (int side in new[] { -1, 1 }) { s.Ball(V(side * 0.008f, 0.03f, -0.028f), V(0.006f, 0.009f, 0.017f), Ink.Red, -90, 5, 4, 0.1f); s.Ball(V(side * 0.0235f, 0.014f, 0.007f), V(0.005f, 0.006f, 0.006f), Ink.Night, -90, 5, 3, 0.1f); }
                s.AtFeet();
                return;
            }
            float broad = pig ? 1.05f : 1;
            s.Loft(10, face, new[] { new Ring(-k * 0.85f, k * 0.25f, k * 0.25f, k * 0.25f), new Ring(-k * 0.45f, k * 0.86f * broad, k * 0.75f, k * 0.8f), new Ring(k * 0.2f, k * broad, k * 0.86f, k * 0.95f, 0, 0.03f), new Ring(l * 0.5f, Mathf.Lerp(k, m, 0.62f), Mathf.Lerp(k, m, 0.6f), Mathf.Lerp(k, m, dog || cat ? 0.85f : 0.55f)), new Ring(l * 0.85f, m, m, m * (cow ? 0.95f : 0.85f), 0, 0.03f), new Ring(l, m * (cow || pig ? 0.92f : 0.7f), m * 0.75f, m * (pig ? 0.85f : 0.65f)), new Ring(l + (pig ? 0.002f : m * 0.25f), 0.003f, 0.003f, 0.003f) }, false, 0, 2.15f);
            if (cow) { s.Ball(V(0, l * 0.93f, 0), V(m * 1.04f, m * 0.6f, m * 0.95f), Ink.Skin, -90, 9, 5, -0.05f); if (coat < 2) s.Ball(V(0, k * 0.9f, k * 0.42f), V(k * 0.42f, l * 0.45f, k * 0.5f), coat == 0 ? skin : second, -90, 8, 5, 0.05f); }
            if (dog || cat) { s.Ball(V(0, l * 0.82f, -m * 0.25f), V(m * 0.95f, l * 0.22f, m * 0.8f), second, -90, 8, 5); s.Ball(V(0, l + m * 0.12f, m * 0.3f), V(m * 0.36f, m * 0.3f, m * 0.28f), cat ? Ink.Skin : Ink.Night, -90, 6, 4); }
            if (pig) { s.Rod(V(0, l - 0.01f, 0), V(0, l + 0.022f, 0.004f), m * 1.02f, m * 1.08f, Ink.Skin, 10, -0.02f); foreach (int side in new[] { -1, 1 }) s.Ball(V(side * 0.02f, l + 0.022f, 0.006f), V(0.01f, 0.004f, 0.014f), Ink.Night, -90, 6, 3); }
            if (sheep) s.Ball(V(0, -k * 0.35f, k * 0.45f), V(k * 1.15f, k * 0.85f, k * 0.85f), skin, -90, 10, 6, 0.04f);
            foreach (int side in new[] { -1, 1 })
            {
                float ex = Mathf.Lerp(k, m, 0.22f), ey = l * (cat ? 0.42f : dog ? 0.32f : 0.28f);
                if (cat) { s.Ball(V(side * 0.021f, 0.034f, 0.02f), V(0.011f, 0.008f, 0.01f), Ink.Gold, -90, 7, 4, 0.15f); s.Ball(V(side * 0.0215f, 0.0395f, 0.021f), V(0.0035f, 0.0045f, 0.008f), Ink.Night, -90, 5, 3); }
                else if (dog) s.Ball(V(side * 0.036f, 0.066f, 0.036f), V(0.011f, 0.011f, 0.011f), Ink.Night, -90, 6, 4, 0.15f);
                else s.Ball(V(side * ex * 0.95f, ey, k * 0.32f), V(k * 0.11f, k * 0.16f, k * 0.15f), Ink.Night, -90, 7, 4, 0.12f);
                if (!pig && !dog && !cat) s.Ball(V(side * m * 0.5f, l + m * 0.05f, m * 0.3f), V(m * 0.16f, m * 0.16f, m * 0.14f), Ink.Night, -90, 5, 3, -0.1f);
                // Ears.
                Vector3 root = V(side * k * 0.7f, -k * 0.45f, k * 0.5f);
                if (cat) s.Rod(V(side * 0.026f, -0.012f, 0.03f), V(side * 0.036f, -0.018f, 0.074f), 0.017f, 0.001f, skin, 4);
                else if (dog && coat == 2) s.Rod(V(side * 0.045f, -0.02f, 0.045f), V(side * 0.06f, -0.03f, 0.125f), 0.028f, 0.002f, skin, 5); // pricked
                else if (dog) { s.Rod(V(side * 0.048f, -0.02f, 0.052f), V(side * 0.078f, 0, 0.058f), 0.02f, 0.03f, skin, 5, -0.06f); s.Rod(V(side * 0.078f, 0, 0.058f), V(side * 0.093f, 0.022f, -0.02f), 0.03f, 0.008f, skin, 5, -0.1f); }
                else if (pig) { s.Rod(root + V(0, -0.01f, 0.03f), root + V(side * 0.03f, 0.03f, 0.1f), 0.045f, 0.045f, skin, 5, -0.03f); s.Rod(root + V(side * 0.03f, 0.03f, 0.1f), root + V(side * 0.035f, 0.11f, 0.085f), 0.045f, 0.004f, skin, 5, -0.06f); }
                else { float e = k * (cow ? 1.35f : 1.25f); s.Ball(root + V(side * e * 0.55f, -k * 0.1f, -k * 0.2f), V(e * 0.62f, k * 0.2f, k * 0.3f), face, -90, 8, 5, -0.03f, Quaternion.Euler(0, side * 14, 0)); }
                if (cow) { s.Rod(V(side * 0.07f, -0.07f, 0.09f), V(side * 0.2f, -0.08f, 0.13f), 0.028f, 0.022f, Ink.Bone, 7); s.Rod(V(side * 0.2f, -0.08f, 0.13f), V(side * 0.25f, -0.03f, 0.25f), 0.022f, 0.003f, Ink.Bone, 7, 0.06f); }
                if (goat) { s.Rod(V(side * 0.028f, -0.02f, 0.05f), V(side * 0.045f, -0.08f, 0.15f), 0.02f, 0.015f, Ink.OldBone, 6); s.Rod(V(side * 0.045f, -0.08f, 0.15f), V(side * 0.075f, -0.18f, 0.18f), 0.015f, 0.002f, Ink.OldBone, 6, 0.05f); }
                if (sheep && coat == 2) for (int i = 0; i < 6; i++) { float t = i * 0.9f, t2 = t + 0.9f; s.Rod(Curl(side, t), Curl(side, t2), 0.026f - i * 0.004f, 0.022f - i * 0.004f, Ink.Bone, 6, i % 2 * 0.05f); }
            }
            if (goat) s.Rod(V(0, l * 0.75f, -m * 0.7f), V(0, l * 0.95f, -m - 0.12f), 0.02f, 0.002f, second, 5, -0.05f);
            s.AtFeet();

            Vector3 Curl(int side, float t) { float w = 0.062f - t * 0.006f; return V(side * (k * 0.8f + t * 0.009f), -0.045f - Mathf.Sin(t) * w, 0.02f + Mathf.Cos(t) * w); }
        }

        static void LegOf(Shape s, BeastFrame f, Beast kind, int leg, Ink skin, Ink foot)
        {
            int first = Legs + leg * 2;
            bool hind = leg > 1, hen = kind == Beast.Hen, paw = kind == Beast.Dog || kind == Beast.Cat;
            Vector3 joint = Joint(f, leg);
            float knee = f.high * 0.5f, r = f.leg, side = (leg & 1) * 2 - 1;
            s.Group = 10 + leg;
            s.At(V(joint.x, 0, joint.z));
            if (hen)
            {
                s.On(first);
                s.Loft(7, skin, new[] { new Ring(knee - 0.005f, 0.012f), new Ring(knee + 0.045f, 0.024f), new Ring(f.high + 0.02f, 0.032f) });
                s.On(first + 1);
                s.Rod(V(0, 0.008f, 0), V(0, knee + 0.01f, 0), r * 0.85f, r, foot, 5);
                for (int i = -1; i <= 1; i++) s.Rod(V(0, 0.01f, 0), V(i * 0.026f, 0.004f, 0.046f - Mathf.Abs(i) * 0.008f), 0.006f, 0.002f, foot, 4);
                s.Rod(V(0, 0.01f, 0), V(0, 0.004f, -0.022f), 0.005f, 0.002f, foot, 4);
                s.AtFeet();
                return;
            }
            float thigh = (hind ? 2.7f : 2.1f) * r, up = f.high;
            s.Bones = p => p.y > up - r ? (Trunk, first, Part(up + r * 3.2f, up - r * 1.4f, p.y)) : (first, first + 1, Part(knee + r, knee - r, p.y));
            s.Loft(8, skin, new[] { new Ring(knee - r * 0.4f, r * 1.05f, r * 1.1f, r * 1.15f, 0, 0.02f), new Ring(knee + r * 1.6f, r * 1.2f, r * 1.35f, r * (hind ? 1.7f : 1.4f)), new Ring(up - r * 0.6f, thigh * 0.74f, thigh, thigh * 1.05f), new Ring(up + r * 1.6f, thigh * 0.72f, thigh * 1.08f, thigh * 1.1f, 0, 0.02f), new Ring(up + r * 3.6f, r * 0.5f, thigh * 0.4f, thigh * 0.4f, 0, 0, 0, 0, side * r * 0.2f) });
            s.On(first + 1);
            if (kind == Beast.Cat) s.Tone = 0.28f; // too thin for the soft shade
            float hoof = paw ? 0 : r * 1.25f;
            s.Loft(7, skin, new[] { new Ring(hoof * 0.9f, r * 0.92f, r, r), new Ring(hoof + (knee - hoof) * 0.3f, r * 0.74f, r * 0.78f, r * 0.82f), new Ring(knee * 0.8f, r * 0.8f, r * 0.86f, r * 0.9f), new Ring(knee + r * 0.3f, r * 1.04f, r * 1.1f, r * 1.14f, 0, 0.03f) });
            if (paw) s.Ball(V(0, r * 0.55f, r * 0.55f), V(r * 1.15f, r * 0.62f, r * 1.7f), foot, -90, 8, 5);
            else s.Loft(8, foot, new[] { new Ring(0, r * 1.25f, r * 1.55f, r * 1.1f, 0, 0.08f), new Ring(hoof, r * 0.98f, r * 1.05f, r * 1.02f, 0, 0.1f) });
            s.Tone = 0;
            s.AtFeet();
        }

        static void TailOf(Shape s, BeastFrame f, Beast kind, Ink skin, Ink second)
        {
            s.Group = 5;
            s.On(Tail);
            Vector3 t = f.tail;
            void Along(Ink ink, float from, float to, params Vector3[] way) { for (int i = 1; i < way.Length; i++) s.Rod(t + way[i - 1], t + way[i], Mathf.Lerp(from, to, (i - 1f) / (way.Length - 1)), Mathf.Lerp(from, to, i / (way.Length - 1f)), ink, 6); }
            switch (kind)
            {
                case Beast.Dog: Along(skin, 0.026f, 0.009f, V(0, -0.01f, 0.02f), V(0, 0.05f, -0.09f), V(0, 0.14f, -0.15f), V(0, 0.23f, -0.15f)); break;
                case Beast.Cat: Along(skin, 0.014f, 0.009f, V(0, -0.005f, 0.012f), V(0, 0.01f, -0.06f), V(0, 0.07f, -0.115f), V(0, 0.15f, -0.13f), V(0, 0.205f, -0.105f)); break;
                case Beast.Hen:
                    for (int i = 0; i < 6; i++) { float a = (18 + i / 2 * 21) * Mathf.Deg2Rad, x = (i % 2 * 2 - 1) * 0.013f; s.Rod(V(x * 0.4f, t.y, t.z + 0.02f), V(x * 1.5f, t.y + Mathf.Sin(a) * 0.115f, t.z - Mathf.Cos(a) * 0.115f), 0.017f, 0.012f, second, 5, i / 2 * 0.04f); }
                    break;
                case Beast.Pig: Along(skin, 0.013f, 0.006f, V(0, 0, 0.02f), V(0.01f, 0.03f, -0.03f), V(0.035f, 0.045f, -0.045f), V(0.03f, 0.015f, -0.065f), V(0, 0.02f, -0.075f), V(0.005f, 0.05f, -0.085f)); break;
                case Beast.Cow: Along(skin, 0.032f, 0.014f, V(0, 0, 0.03f), V(0, 0.01f, -0.05f), V(0, -0.2f, -0.085f), V(0, -0.52f, -0.08f)); s.Ball(t + V(0, -0.6f, -0.08f), V(0.035f, 0.12f, 0.035f), second, -90, 7, 5, -0.05f); break;
                case Beast.Goat: Along(second, 0.028f, 0.008f, V(0, 0, 0.02f), V(0, 0.05f, -0.045f), V(0, 0.115f, -0.06f)); break;
                default: s.Ball(t + V(0, -0.08f, -0.025f), V(0.045f, 0.11f, 0.04f), skin, -90, 7, 5, -0.03f); break;
            }
        }
    }
}
