using System;
using UnityEngine;

namespace ProtectTheKing
{
    /// A dead tree that wakes up. Walks on four roots; its trunk splits into a mouth, its lowest branches are its arms.
    sealed class RootfiendRig : SpiritRig
    {
        const int Base = 0, Waist = 1, Top = 2, FlapL = 3, FlapR = 4, Core = 5, Glow = 6, Crown = 7, ArmL = 8, ArmR = 12, Roots = 16;
        const float Upper = 0.82f, Fore = 0.84f, Palm = 0.2f, Thigh = 0.62f, Shin = 0.62f, Stand = 0.95f, Sunk = 0.74f, MouthLow = 1.32f, MouthHigh = 2.36f;
        const float Spread = 1, Buried = 1.42f; // how far the roots reach out, awake and asleep

        static readonly float[] around = { 38, 142, 218, 322 };
        static readonly Vector3 armWay = new Vector3(0.52f, -0.84f, 0.12f).normalized;

        static Vector3 Out(float degrees) => new Vector3(Mathf.Sin(degrees * Rad), 0, Mathf.Cos(degrees * Rad));
        static Vector3 ArmWay(int side) => new Vector3(armWay.x * side, armWay.y, armWay.z);
        static Vector3 RootWay(int root) => (Out(around[root]) * 0.93f + Vector3.down * 0.4f).normalized;
        static readonly Vector3 shoulderR = new Vector3(0.4f, 2.28f, 0.02f), shoulderL = new Vector3(-0.4f, 2.2f, 0);

        // ---------------------------------------------------------------- Bones

        public override int Count => 28;
        public override Bounds Reach => new Bounds(new Vector3(0, 1.9f, 0), new Vector3(6.6f, 5.2f, 6.6f));
        public override float Size(int variant) => variant % 3 == 0 ? 1.06f : variant % 3 == 1 ? 1.15f : 0.99f;

        public override void Rest(int bone, out int parent, out Vector3 place, out Quaternion turn)
        {
            turn = Quaternion.identity;
            parent = Waist;
            switch (bone)
            {
                case Base: parent = -1; place = new Vector3(0, Stand, 0); return;
                case Waist: parent = Base; place = new Vector3(0, 1.22f, 0); return;
                case Top: place = new Vector3(0, 2.42f, -0.02f); return;
                case FlapL: place = new Vector3(-0.27f, 1.84f, 0.29f); return;
                case FlapR: place = new Vector3(0.27f, 1.84f, 0.29f); return;
                case Core: place = new Vector3(0, 1.82f, 0.04f); return;
                case Glow: parent = Top; place = new Vector3(0, 2.62f, -0.02f); return;
                case Crown: parent = Top; place = new Vector3(0, 2.74f, -0.03f); return;
            }
            if (bone < Roots)
            {
                int side = bone < ArmR ? -1 : 1, part = (bone - ArmL) % 4;
                parent = part == 0 ? Waist : bone - 1;
                Vector3 way = ArmWay(side);
                turn = Along(way, new Vector3(side, 0.2f, -0.6f));
                place = (side < 0 ? shoulderL : shoulderR) + way * (part == 0 ? 0 : part == 1 ? Upper : part == 2 ? Upper + Fore : Upper + Fore + Palm);
                return;
            }
            int leg = (bone - Roots) / 3, piece = (bone - Roots) % 3;
            parent = piece == 0 ? Base : bone - 1;
            turn = Along(RootWay(leg), Vector3.up);
            place = Socket(leg) + RootWay(leg) * (piece == 0 ? 0 : piece == 1 ? Thigh : Thigh + Shin);
        }

        static Vector3 Socket(int root) => Out(around[root]) * 0.24f + Vector3.up * 0.82f;

        // ---------------------------------------------------------------- Shape

        /// The trunk's surface, so that the bark, the two halves of the mouth and all that grows on it fit together.
        struct Trunk
        {
            public int kind;
            static readonly float[] heights = { 0.4f, 0.62f, 0.8f, 1.05f, 1.3f, 1.6f, 1.9f, 2.2f, 2.45f, 2.7f, 2.95f }, radii = { 0.3f, 0.5f, 0.55f, 0.44f, 0.38f, 0.42f, 0.43f, 0.41f, 0.35f, 0.32f, 0.29f };

            public Vector3 Middle(float y) => new Vector3(0.05f * Mathf.Sin(y * 2.1f + kind * 2), y, -0.02f + 0.04f * Mathf.Sin(y * 2.6f + kind));
            /// Long grooves in the bark, on top of an uneven trunk.
            public float Relief(float a, float y) => 0.06f * Mathf.Cos(8 * a + 0.7f * Mathf.Sin(y * 1.9f + kind)) * (0.75f + 0.5f * Mathf.Sin(2 * a + y * 1.3f + kind)) + 0.07f * Mathf.Sin(3 * a - 1.7f * y + kind * 2);
            public Vector3 At(float degrees, float y, float proud = 0)
            {
                int i = 1;
                while (i < heights.Length - 1 && heights[i] < y) i++;
                float a = degrees * Rad, r = Mathf.Lerp(radii[i - 1], radii[i], Mathf.InverseLerp(heights[i - 1], heights[i], y)) * (kind == 0 ? 1 : kind == 1 ? 0.86f : 1.12f);
                r = r * (1 + Relief(a, y)) + proud;
                return Middle(y) + new Vector3(Mathf.Sin(a) * r, 0, Mathf.Cos(a) * r);
            }
            /// The mouth is a split that runs crookedly up the grain: half its width in degrees, how far its middle wanders, and where its two halves meet.
            public float Gap(float y) => y <= MouthLow || y >= MouthHigh ? 0 : 33 * Mathf.Pow(Mathf.Sin(Mathf.InverseLerp(MouthLow, MouthHigh, y) * Mathf.PI), 0.6f) * (1 + 0.38f * Mathf.Sin(y * 8.5f + kind * 1.9f));
            public float Crooked(float y) => 10 * Mathf.Sin(y * 5.1f + kind * 2.3f) + 6 * Mathf.Sin(y * 11.7f + kind);
            public float Seam(float y) => Crooked(y) + Gap(y) * 0.3f * Mathf.Sin(y * 13 + kind);
        }

        static Vector4 To(Vector3 wanted, Vector3 from, float shade) => new Vector4(wanted.x - from.x, wanted.y - from.y, wanted.z - from.z, shade);

        public override void Draw(Shape s, int variant)
        {
            int kind = variant % 3;
            var trunk = new Trunk { kind = kind };
            Ink bark = kind == 1 ? Ink.Bark : Ink.Umber, old = Ink.DeadBark;

            void Bark(int sides, float[] heights, bool mouth, float ragLow, float ragHigh, float inside)
            {
                var rings = new Ring[heights.Length];
                for (int i = 0; i < rings.Length; i++) rings[i] = new Ring(heights[i], 1, 1, 1, 0, 0, 0, mouth ? trunk.Gap(heights[i]) : 0);
                s.Loft(sides, bark, rings, false, 0, 2, p =>
                {
                    float a = Mathf.Atan2(p.x, p.z), y = p.y, torn = Fixed(Mathf.Round(a * 7), kind);
                    var at = trunk.At(a * Mathf.Rad2Deg + (mouth ? trunk.Crooked(y) * Mathf.Clamp01(1.5f - Mathf.Abs(a) / 2) : 0), y, y > 1.05f ? -inside : 0);
                    if (y == heights[0]) at.y -= ragLow * torn;
                    if (y == heights[heights.Length - 1]) at.y += ragHigh * torn;
                    return To(at, p, trunk.Relief(a, y) * 2.8f - 0.08f + 0.08f * (torn - 0.5f));
                });
            }

            // Raw wood where it is broken through.
            void Break(float y, float wide) => s.Ball(trunk.Middle(y), new Vector3(wide, 0.05f, wide), Ink.Heartwood, -90, 9, 4, -0.2f);

            // The stump, with torn ends that show when it has pulled itself out of the ground.
            s.On(Base);
            Bark(16, new[] { 0.42f, 0.58f, 0.76f, 0.98f, 1.16f, 1.28f }, false, 0.14f, 0.24f, 0.05f);
            Break(1.16f, 0.27f);
            for (int i = 0; i < (s.Fine ? 13 : 6); i++)
            {
                float a = i * 360f / (s.Fine ? 13 : 6) + 22 * Fixed(i, kind), reach = 0.1f + 0.5f * Fixed(i, 5), high = 0.5f + 0.24f * Fixed(i, 2);
                Vector3 from = trunk.At(a, high, -0.05f), to = from + Out(a + 40 * (Fixed(i, 8) - 0.5f)) * reach + Vector3.down * (high - 0.12f - 0.16f * Fixed(i, 6)), bend = Vector3.Lerp(from, to, 0.5f) + Out(a) * 0.09f + Out(a + 90) * (0.16f * (Fixed(i, 7) - 0.5f)) + Vector3.up * 0.06f;
                Tube(s, new[] { from, bend, to }, new[] { 0.08f, 0.042f, 0.004f }, i % 3 == 0 ? old : bark, 5, -0.1f);
            }
            // The upper trunk stands in the stump like a broken bone in its socket: that is where it breaks.
            s.Bones = Chain(Waist, new Vector3(0, 0, 0), Vector3.up, 0.1f, 2.44f);
            Bark(16, new[] { 1.1f, 1.22f, MouthLow, 1.5f, 1.68f, 1.86f, 2.04f, 2.2f, MouthHigh, 2.5f, 2.64f, 2.8f, 2.9f }, true, 0.2f, 0.34f, 0);
            Break(1.2f, 0.34f);
            Break(2.84f, 0.27f);
            Mouth(s, trunk, bark);
            Face(s, trunk, bark);
            Branches(s, trunk, bark);
            for (int side = -1; side <= 1; side += 2) Arm(s, side, kind, bark);
            for (int i = 0; i < 4; i++) Root(s, i, kind, bark);
            Growth(s, trunk);
        }

        /// A long loft that runs over a strip instead of around: u goes from 0 to 1 across it.
        static void Strip(Shape s, int sides, Ink ink, float[] heights, bool shell, Ink lining, Func<float, float, Vector4> surface)
        {
            var rings = new Ring[heights.Length];
            for (int i = 0; i < rings.Length; i++) rings[i] = new Ring(heights[i], 1, 1, 1, 0, 0, 0, 1);
            s.Loft(sides, ink, rings, shell, 0, 2, p =>
            {
                float a = Mathf.Atan2(p.x, p.z) * Mathf.Rad2Deg;
                var at = surface(((a < 0 ? a + 360 : a) - 1) / 358, p.y);
                return To(at, p, at.w);
            }, lining);
        }

        static void Mouth(Shape s, Trunk trunk, Ink bark)
        {
            var heights = new[] { MouthLow, 1.5f, 1.68f, 1.86f, 2.04f, 2.2f, MouthHigh };
            s.On(Waist);
            s.Group = 2;
            Strip(s, 8, Ink.Maw, heights, false, Ink.Maw, (u, y) =>
            {
                Vector3 rim = trunk.At(trunk.Crooked(y) + trunk.Gap(y), y, -0.01f), other = trunk.At(trunk.Crooked(y) - trunk.Gap(y), y, -0.01f), at = Vector3.Lerp(other, rim, u);
                at.z -= 0.3f * Mathf.Sin(u * Mathf.PI) * Mathf.Min(1, trunk.Gap(y) / 30);
                return new Vector4(at.x, at.y, at.z, -0.3f);
            });
            // The sap that glows deep inside, and the veins of it in the bark, shrink into the wood when it sleeps.
            s.On(Core);
            s.Group = 3;
            Strip(s, 6, Ink.SapGlow, new[] { 1.42f, 1.55f, 1.68f, 1.81f, 1.94f, 2.07f, 2.2f }, false, Ink.SapGlow, (u, y) =>
            {
                float x = u * 2 - 1, k = (y - 1.81f) / 0.4f;
                Vector3 middle = trunk.At(trunk.Crooked(y), y);
                return new Vector4(middle.x * 0.6f + x * 0.12f * Mathf.Sqrt(Mathf.Max(0.02f, 1 - k * k)), y, middle.z - 0.27f + 0.02f * Mathf.Sin(y * 40 + u * 9), -0.1f - 0.5f * (x * x + k * k) + 0.22f * Mathf.Sin(u * 7 + y * 19));
            });
            for (int i = 0; i < 4; i++) Vein(s, trunk, (i % 2 == 0 ? 1 : -1) * (72 + 30 * Fixed(i, trunk.kind)), 1.34f + 0.17f * i, 0.5f - 0.07f * i, i + 20 * trunk.kind, 6);
            for (int side = -1; side <= 1; side += 2)
            {
                int flap = side < 0 ? FlapL : FlapR;
                s.On(flap);
                s.Group = 4;
                Strip(s, 3, bark, heights, true, Ink.Heartwood, (u, y) =>
                {
                    float seam = trunk.Seam(y), low = trunk.Crooked(y) - trunk.Gap(y), high = trunk.Crooked(y) + trunk.Gap(y), degrees = side > 0 ? Mathf.Lerp(seam, high, u) : Mathf.Lerp(low, seam, u), edge = side > 0 ? 1 - u : u;
                    var at = trunk.At(degrees, y, 0.012f * edge);
                    return new Vector4(at.x, at.y, at.z, trunk.Relief(degrees * Rad, y) * 2.8f - 0.08f - 0.4f * edge * edge * edge);
                });
                // No teeth: long shards of split wood that point up and down the grain, hidden behind the other half while it is shut.
                s.Group = 5 + side;
                int shards = s.Fine ? 7 : 3;
                for (int i = 0; i < shards; i++)
                {
                    float own = i + (side + trunk.kind * 2) * 9, y = Mathf.Lerp(MouthLow + 0.14f, MouthHigh - 0.14f, (i + 0.8f * Fixed(own, 1)) / shards), length = 0.1f + 0.24f * Fixed(own, 2) * Fixed(own, 3), along = Fixed(own, 4) < 0.5f ? -1 : 1;
                    var from = trunk.At(trunk.Seam(y) + side * 7, y, -0.035f);
                    var to = from + new Vector3(-side * 0.3f, along * (0.5f + 0.5f * Fixed(own, 5)), -0.4f - 0.3f * Fixed(own, 6)) * length;
                    Tube(s, new[] { from + new Vector3(side * 0.03f, -along * 0.05f, 0), Vector3.Lerp(from, to, 0.4f), to }, new[] { 0.03f, 0.02f, 0.002f }, Ink.DeadBark, 4, 0.02f - 0.2f * Fixed(own, 7));
                }
            }
            // Threads of sap that stretch when it opens.
            s.Group = 9;
            for (int i = 0; i < (s.Fine ? 3 : 1); i++)
            {
                float y = 1.58f + i * 0.21f + 0.1f * Fixed(i, trunk.kind), seam = trunk.Seam(y);
                Vector3 a = trunk.At(seam - 9, y + 0.06f, -0.08f), b = trunk.At(seam + 9, y - 0.05f, -0.08f), middle = Vector3.Lerp(a, b, 0.5f) + new Vector3(0, -0.05f, -0.04f);
                s.Bones = p => (FlapL, FlapR, Mathf.InverseLerp(a.x, b.x, p.x));
                Tube(s, new[] { a, middle, b }, new[] { 0.009f, 0.004f, 0.009f }, Ink.SapGlow, 3, -0.4f);
            }
        }

        /// A crack in the bark through which the sap shines.
        static void Vein(Shape s, Trunk trunk, float degrees, float y, float length, int own, int parts)
        {
            var path = new Vector3[parts];
            var radius = new float[parts];
            for (int i = 0; i < parts; i++)
            {
                float k = i / (parts - 1f);
                path[i] = trunk.At(degrees + 13 * (Fixed(own, i) - 0.5f), y + (k + 0.16f * (Fixed(own, i + 9) - 0.5f)) * length, 0.001f);
                radius[i] = 0.0075f * Mathf.Sin(Mathf.PI * Mathf.Clamp(k, 0.08f, 0.92f)) + 0.001f;
            }
            Tube(s, path, radius, Ink.SapGlow, 3, -0.25f);
        }

        /// Two knotholes that nobody would take for eyes: a deep one, and higher up a narrow one that has almost grown shut. Degrees around the trunk, height, half width, half height, slant.
        static (float around, float y, float wide, float high, float slant) Hole(int kind, int which) => which == 0
            ? (kind == 1 ? 19 : -20, 2.6f, 0.06f, 0.09f, kind == 2 ? 24 : -14)
            : (kind == 1 ? -26 : 27, kind == 2 ? 2.54f : 2.71f, 0.022f, 0.062f, kind == 0 ? 38 : -31);

        static void Face(Shape s, Trunk trunk, Ink bark)
        {
            s.On(Top);
            for (int which = 0; which < 2; which++)
            {
                var hole = Hole(trunk.kind, which);
                Vector3 On(float x, float y, float proud) => trunk.At(hole.around + x / 0.34f * Mathf.Rad2Deg, hole.y + y, proud);
                var lying = Quaternion.Euler(0, 0, hole.slant);
                s.Group = 10;
                s.Ball(On(0, 0, -0.022f), new Vector3(hole.wide * 1.25f, hole.high * 1.15f, 0.03f), Ink.Maw, -90, 8, 4, -0.5f, Quaternion.Euler(0, hole.around, 0) * lying);
                // The bark has grown around it in a thick uneven lip.
                int parts = s.Fine ? 9 : 5;
                var path = new Vector3[parts + 1];
                var radius = new float[parts + 1];
                for (int i = 0; i <= parts; i++)
                {
                    float a = i % parts * 2 * Mathf.PI / parts + 0.4f, own = i % parts + which * 20 + trunk.kind * 40, more = 1.3f + 0.35f * Fixed(own, 1);
                    Vector3 rim = lying * new Vector3(Mathf.Sin(a) * (hole.wide * more + 0.012f), Mathf.Cos(a) * (hole.high * more + 0.008f), 0);
                    path[i] = On(rim.x, rim.y, 0.004f);
                    radius[i] = 0.024f + 0.03f * Fixed(own, 2);
                }
                Tube(s, path, radius, bark, 5, -0.1f);
            }
            // Sap has run out of the deep one.
            var deep = Hole(trunk.kind, 0);
            s.On(Glow);
            s.Group = 3;
            Vein(s, trunk, deep.around, deep.y - 0.36f, 0.27f, 11 + trunk.kind, 5);
        }

        public override void Eyes(int variant, out int bone, out Vector3[] places, out float size, out Color colour)
        {
            // One small dim light, far inside the deep one: the other never opens.
            bone = Glow;
            var trunk = new Trunk { kind = variant % 3 };
            Rest(Glow, out _, out var middle, out _);
            var deep = Hole(trunk.kind, 0);
            places = new[] { trunk.At(deep.around + 2, deep.y - 0.02f, 0.012f) - middle };
            size = 0.011f;
            colour = new Color(0.32f, 0.72f, 0.16f);
        }

        /// The broken crown: splinters where the trunk ended, and the boughs that are left.
        static void Branches(Shape s, Trunk trunk, Ink bark)
        {
            int kind = trunk.kind;
            s.Group = 1;
            s.On(Top);
            for (int i = 0; i < (s.Fine ? 7 : 4); i++)
            {
                // Most of the trunk broke off towards one side; there it is highest.
                float a = 150 + (i - 3) * 44 + 40 * Fixed(i, kind), high = (0.05f + 0.5f * Fixed(i, 3 + kind)) * (0.35f + 0.9f * Mathf.Max(0, Mathf.Cos((a - 160) * Rad)));
                Vector3 from = trunk.At(a, 2.78f, -0.09f), to = trunk.At(a + 14 * (Fixed(i, 4) - 0.5f), 2.92f, -0.16f) + Vector3.up * high;
                Tube(s, new[] { from, Vector3.Lerp(from, to, 0.6f), to }, new[] { 0.11f, 0.075f * (0.6f + 0.6f * Fixed(i, 1)), 0.006f }, i % 3 == 1 ? Ink.DeadBark : bark, 5, -0.15f);
            }
            // A dead bough on its back.
            s.On(Waist);
            Vector3 stub = trunk.At(196 + 24 * kind, 1.95f, -0.06f), off = Out(196 + 24 * kind);
            Tube(s, new[] { stub, stub + off * 0.2f + Vector3.up * 0.06f, stub + off * 0.36f + Vector3.up * 0.24f, stub + off * 0.62f + Vector3.up * 0.34f }, new[] { 0.1f, 0.065f, 0.045f, 0.004f }, bark, 5, -0.08f);
            s.On(Crown);
            // From where, which way, how long, how thick.
            var boughs = kind == 0 ? new[] { (new Vector3(-0.16f, 2.74f, -0.06f), new Vector3(-0.75f, 0.8f, -0.2f), 1.05f, 0.085f), (new Vector3(0.18f, 2.72f, -0.08f), new Vector3(0.55f, 1, -0.35f), 0.8f, 0.07f) }
                : kind == 1 ? new[] { (new Vector3(-0.1f, 2.75f, -0.05f), new Vector3(-0.3f, 1, 0.1f), 1.25f, 0.075f), (new Vector3(0.12f, 2.72f, -0.08f), new Vector3(0.7f, 0.9f, 0), 1, 0.065f), (new Vector3(0, 2.7f, -0.16f), new Vector3(0.1f, 0.8f, -0.8f), 0.75f, 0.055f) }
                : new[] { (new Vector3(0.2f, 2.72f, -0.05f), new Vector3(1, 0.55f, -0.1f), 0.9f, 0.1f) };
            for (int b = 0; b < boughs.Length; b++)
            {
                var (from, way, length, thick) = boughs[b];
                way.Normalize();
                Vector3 across = Vector3.Cross(way, Vector3.forward).normalized;
                Vector3 On(float k) => from + way * (length * k) + (across * Mathf.Sin(k * 7 + b * 2 + kind) + Vector3.forward * Mathf.Cos(k * 6 + b)) * (0.09f * k) + Vector3.up * (0.16f * k * k);
                Tube(s, new[] { On(0), On(0.22f), On(0.45f), On(0.7f), On(1) }, new[] { thick * 1.3f, thick, thick * 0.75f, thick * 0.45f, 0.004f }, bark, 6, 0, (a, i) => 0.1f * Mathf.Sin(3 * a + i * 1.7f));
                for (int t = 0; t < (s.Fine ? 4 : 2); t++)
                {
                    float k = 0.3f + 0.17f * t, flip = t % 2 == 0 ? 1 : -1, reach = length * (0.42f - 0.05f * t);
                    Vector3 stem = On(k), aside = (way * 0.6f + across * flip + Vector3.forward * (Fixed(t, b) - 0.5f)).normalized;
                    Tube(s, new[] { stem, stem + aside * reach * 0.5f + Vector3.up * 0.03f, stem + aside * reach + Vector3.up * 0.14f }, new[] { thick * 0.5f, thick * 0.28f, 0.003f }, bark, 4, -0.05f);
                }
            }
        }

        void Arm(Shape s, int side, int kind, Ink bark)
        {
            Vector3 from = side < 0 ? shoulderL : shoulderR, way = ArmWay(side);
            var turned = Along(way, new Vector3(side, 0.2f, -0.6f));
            int first = side < 0 ? ArmL : ArmR;
            float thick = kind == 1 ? 0.85f : kind == 2 ? 1.12f : 1, wrist = Upper + Fore, own = side + kind * 3;
            s.Group = 11;
            s.On(Waist);
            s.Ball(from + new Vector3(-side * 0.08f, 0, 0), new Vector3(0.17f, 0.26f, 0.19f) * thick, bark, -90, 8, 5, -0.12f, Quaternion.Euler(0, 0, side * 24));
            s.At(from, turned);
            s.Bones = Chain(first, from, way, 0.1f, Upper, wrist);
            Vector3 P(float along, float bend = 0.13f) => new Vector3(bend * (Fixed(along, own) - 0.5f), -along, bend * (Fixed(along, own + 7) - 0.5f));
            float Knots(float a, float i) => 0.13f * Mathf.Cos(4 * a + 0.3f * i) + 0.13f * Mathf.Sin(2 * a + i * 1.9f + own);
            Tube(s, new[] { P(-0.08f), P(0.12f), P(0.3f), P(0.55f), P(0.74f), P(Upper), P(0.93f), P(1.15f), P(1.4f), P(1.58f), P(wrist + 0.03f, 0) },
                new[] { 0.15f * thick, 0.155f * thick, 0.115f * thick, 0.1f * thick, 0.105f * thick, 0.135f * thick, 0.095f * thick, 0.085f * thick, 0.095f * thick, 0.062f * thick, 0.08f * thick }, bark, 8, 0, Knots);
            // Broken twigs. The one at the elbow is a spur.
            for (int i = 0; i < (s.Fine ? 6 : 3); i++)
            {
                float along = i == 0 ? Upper : 0.28f + 0.22f * i, length = i == 0 ? 0.5f : 0.18f + 0.32f * Fixed(i, own), a = i == 0 ? 0 : 100 * i + 50 * Fixed(i, own + 2);
                Vector3 stem = P(along), aside = (Out(a) + Vector3.up * (i == 0 ? 0.5f : 0.35f)).normalized;
                Tube(s, new[] { stem, stem + aside * length * 0.55f + Vector3.down * 0.02f, stem + aside * length }, new[] { i == 0 ? 0.075f : 0.04f, 0.028f, 0.003f }, bark, 4, -0.05f);
            }
            s.On(first + 2);
            for (int i = 0; i < (s.Fine ? 3 : 1); i++)
            {
                Vector3 stem = new Vector3(0, -wrist - 0.05f * i, 0), aside = new Vector3(0.5f - Fixed(i, own), -0.5f - 0.5f * Fixed(i, own + 1), 0.55f).normalized * (0.24f + 0.2f * Fixed(i, own + 3));
                Tube(s, new[] { stem, stem + aside * 0.5f + Vector3.right * 0.02f, stem + aside }, new[] { 0.03f, 0.016f, 0.002f }, bark, 4, -0.08f);
            }
            // Four long fingers and a thumb: twigs while it sleeps, claws when it is awake.
            for (int i = 0; i < 5; i++)
            {
                float fan = i == 4 ? -side * 62 : (i - 1.5f) * 19 + 12 * (Fixed(i, own) - 0.5f), longer = i == 4 ? 0.7f : 0.72f + 0.5f * Fixed(i, own + 4);
                Vector3 spread = Quaternion.Euler(0, 0, fan) * Vector3.down, knuckle = new Vector3(0, -wrist - 0.02f, 0) + spread * 0.05f + Vector3.forward * (i == 4 ? 0.02f : 0), middle = knuckle + spread * (0.19f * longer);
                Vector3 tip = middle + (spread + Vector3.back * 0.35f + Vector3.down * 0.3f).normalized * (0.33f * longer);
                s.On(first + 2);
                Tube(s, new[] { knuckle, middle + spread * 0.02f }, new[] { 0.045f * thick, 0.033f * thick }, bark, 5, -0.05f);
                s.On(first + 3);
                Tube(s, new[] { middle - spread * 0.015f, Vector3.Lerp(middle, tip, 0.45f) + Vector3.forward * 0.035f, tip }, new[] { 0.036f * thick, 0.025f, 0.002f }, i % 2 == 0 ? Ink.Claw : Ink.DeadBark, 4, 0.05f);
            }
            s.AtFeet();
        }

        void Root(Shape s, int leg, int kind, Ink bark)
        {
            Vector3 from = Socket(leg), way = RootWay(leg);
            int first = Roots + leg * 3;
            float thick = kind == 1 ? 0.9f : kind == 2 ? 1.1f : 1, ankle = Thigh + Shin;
            s.Group = 12;
            s.At(from, Along(way, Vector3.up));
            s.Bones = Chain(first, from, way, 0.12f, Thigh, ankle);
            Vector3 P(float along) => new Vector3(0.17f * (Fixed(along, leg + kind * 5) - 0.5f), -along, 0.09f * (Fixed(along, leg + 11 + kind) - 0.5f));
            float Knots(float a, float i) => 0.14f * Mathf.Cos(4 * a + 0.4f * i) + 0.14f * Mathf.Sin(2 * a + i * 1.6f + leg);
            Tube(s, new[] { P(-0.15f), P(-0.12f), P(0.08f), P(0.3f), P(0.5f), P(Thigh), P(0.78f), P(1), P(1.18f), P(1.35f), P(1.52f), P(1.7f) },
                new[] { 0.004f, 0.17f * thick, 0.2f * thick, 0.155f * thick, 0.12f * thick, 0.12f * thick, 0.085f * thick, 0.09f * thick, 0.065f * thick, 0.05f, 0.03f, 0.003f }, bark, 8, -0.05f, Knots);
            for (int i = 0; i < (s.Fine ? 4 : 2); i++)
            {
                float along = i < 2 ? ankle - 0.02f : 0.45f + 0.42f * (i - 2), flip = (i + leg) % 2 == 0 ? 1 : -1, length = 0.3f + 0.32f * Fixed(i, leg + kind * 4);
                Vector3 stem = P(along), aside = new Vector3(flip * (i < 2 ? 0.75f : 0.9f), -0.7f, i < 2 ? 0 : -0.35f).normalized;
                if (i < 2) s.On(first + 2);
                else s.On(first + i - 2);
                Tube(s, new[] { stem, stem + aside * length * 0.5f + Vector3.forward * 0.03f, stem + aside * length }, new[] { 0.06f * thick, 0.036f, 0.003f }, bark, 4, -0.1f);
            }
            s.AtFeet();
        }

        /// What lives on it: moss, hanging lichen, or shelves of fungus.
        static void Growth(Shape s, Trunk trunk)
        {
            int kind = trunk.kind;
            s.Group = 13;
            if (kind == 2)
                for (int i = 0; i < (s.Fine ? 7 : 4); i++)
                {
                    float y = 0.85f + 0.24f * i, a = 95 + 55 * Fixed(i, 8), wide = 0.09f + 0.07f * Fixed(i, 9);
                    s.On(y < 1.2f ? Base : y < 2.3f ? Waist : Top);
                    s.Ball(trunk.At(a, y, 0.02f), new Vector3(wide, 0.035f, wide * 0.8f), Ink.Fungus, -30, 7, 3, 0, Quaternion.Euler(8, a, 0));
                }
            else
                for (int i = 0; i < (s.Fine ? 9 : 4); i++)
                {
                    // Beards of lichen under the arms and the brow of the crown.
                    float a = 62 + (s.Fine ? 30 : 70) * i, y = 2.62f - 0.12f * (i % 3), length = 0.2f + 0.3f * Fixed(i, 6);
                    s.On(Top);
                    Vector3 from = trunk.At(a, y, 0.005f);
                    Tube(s, new[] { from, from + Out(a) * 0.03f + Vector3.down * length * 0.5f, from + Out(a) * 0.02f + Vector3.down * length }, new[] { 0.028f, 0.018f, 0.002f }, Ink.Lichen, 3, -0.38f);
                }
            // Moss on the shady side.
            for (int i = 0; i < (s.Fine ? 5 : 2); i++)
            {
                float a = 170 + 32 * (i - 2) + 10 * kind, y = 1.5f + 0.17f * (i * 2 % 5);
                s.On(Waist);
                s.Ball(trunk.At(a, y, -0.03f), new Vector3(0.12f + 0.12f * Fixed(i, 4), 0.3f, 0.036f), Ink.DeepMoss, -90, 7, 4, -0.3f, Quaternion.Euler(0, a, 30 * (Fixed(i, 3) - 0.5f)));
            }
        }

        // ---------------------------------------------------------------- Movement

        public override float Thick => 0.36f;
        public override bool Target(int bone, out BodyPart part, out Vector3 middle)
        {
            middle = Vector3.zero;
            part = bone == Base ? BodyPart.Belly : bone == Waist ? BodyPart.Chest : bone == Top ? BodyPart.Head : bone >= Roots ? angles[(bone - Roots) / 3 % 4] > 180 || angles[(bone - Roots) / 3 % 4] < 0 ? BodyPart.LegL : BodyPart.LegR : bone >= ArmR ? BodyPart.ArmR : BodyPart.ArmL;
            if (bone == Waist) middle.y = 0.4f; else if (bone == Top) middle.y = 0.15f; else if (bone > Top) middle.y = -0.35f;
            return bone <= Top || bone >= ArmL && bone < Roots && (bone - ArmL) % 4 < 2 || bone >= Roots && (bone - Roots) % 3 < 2;
        }

        public override float Impact(CreatureMove move) => move == CreatureMove.Low ? 0.95f : move == CreatureMove.Hurl ? 1.45f : move == CreatureMove.Great ? 1.35f : move == CreatureMove.Doom ? 1.75f : move == CreatureMove.Attack ? 0.72f : move == CreatureMove.Heavy ? 1.12f : move == CreatureMove.Emerge ? 1.7f : 0.4f;

        public override float Length(CreatureMove move)
        {
            switch (move)
            {
                case CreatureMove.Emerge: return 2.6f;
                case CreatureMove.Attack: return 1.6f;
                case CreatureMove.Heavy: return 2.5f;
                case CreatureMove.Scream: return 2.1f;
                case CreatureMove.Hit: return 0.6f;
                case CreatureMove.Down: case CreatureMove.Daze: return 1.9f;
                case CreatureMove.Low: return 2;
                case CreatureMove.Hurl: return 2.5f;
                case CreatureMove.Great: return 2.9f;
                case CreatureMove.Doom: return 3.6f;
                default: return 3.2f;
            }
        }

        /// Hands and elbows as seen from the waist. Aim: how much a hand goes for the target instead.
        struct Pose
        {
            public Vector3 handL, handR, elbowL, elbowR, lean, hips, shift;
            public float clawL, clawR, aimL, aimR, mouth, head;

            public void To(in Pose other, float k)
            {
                handL = Vector3.LerpUnclamped(handL, other.handL, k); handR = Vector3.LerpUnclamped(handR, other.handR, k);
                elbowL = Vector3.LerpUnclamped(elbowL, other.elbowL, k); elbowR = Vector3.LerpUnclamped(elbowR, other.elbowR, k);
                lean = Vector3.LerpUnclamped(lean, other.lean, k); hips = Vector3.LerpUnclamped(hips, other.hips, k); shift = Vector3.LerpUnclamped(shift, other.shift, k);
                clawL = Mathf.LerpUnclamped(clawL, other.clawL, k); clawR = Mathf.LerpUnclamped(clawR, other.clawR, k); aimL = Mathf.LerpUnclamped(aimL, other.aimL, k); aimR = Mathf.LerpUnclamped(aimR, other.aimR, k);
                mouth = Mathf.LerpUnclamped(mouth, other.mouth, k); head = Mathf.LerpUnclamped(head, other.head, k);
            }

            /// Left becomes right.
            public void Mirror()
            {
                (handL, handR) = (Flip(handR), Flip(handL)); (elbowL, elbowR) = (Flip(elbowR), Flip(elbowL)); (clawL, clawR) = (clawR, clawL); (aimL, aimR) = (aimR, aimL);
                lean.y = -lean.y; lean.z = -lean.z; hips.y = -hips.y; hips.z = -hips.z; shift.x = -shift.x;
            }
            static Vector3 Flip(Vector3 v) => new Vector3(-v.x, v.y, v.z);
        }

        struct Foot { public Vector3 at, from; public float part, time, high, lift; public bool up, pulled; }

        readonly Foot[] feet = new Foot[4];
        readonly float[] angles = new float[4];
        Spring sink, tiltX, tiltZ, crownX, crownZ, mouth;
        Vector2 slope, gaze;
        Vector3 last, goal, fallWay;
        Quaternion heading = Quaternion.identity, toBody = Quaternion.identity;
        Pose before, shown, fallen;
        float mix, awake, hunting, speed, seed, sway, flip = 1, twitchAt, twitch, height;
        bool acting;

        public override void Step(float dt, in CreatureNow now)
        {
            if (!ready)
            {
                Wake();
                seed = Next(0, 50);
                for (int i = 0; i < 4; i++) { angles[i] = around[i] + Next(-9, 9); feet[i].at = Vector3.positiveInfinity; }
            }
            clock += dt;
            size = bones[0].parent.localScale.y; // another one when it is a champion
            if (Begins(now))
            {
                if (acting) { before = shown; mix = 1; }
                flip = now.move == CreatureMove.Attack ? -flip : Next() < 0.5f ? -1 : 1;
                if (now.move == CreatureMove.Die)
                {
                    // Away from the blow that felled it; sometimes over the arm that struck.
                    fallen = shown;
                    var away = new Vector3(reel.way.x, 0, reel.way.z);
                    fallWay = reel.force > 0.3f && away.sqrMagnitude > 0.1f && Next() < 0.7f ? Quaternion.Euler(0, Next(-28, 28), 0) * away.normalized : Out(Next(20, 42) * flip);
                }
            }
            else if (acting && now.time < 0) { before = shown; mix = 1; } // broken off
            acting = now.time >= 0;
            awake = 1 - now.hidden;
            hunting = Mathf.MoveTowards(hunting, now.mood == CreatureMood.Hunt ? 1 : 0, dt * 1.6f);
            speed = Mathf.Lerp(speed, new Vector2(now.velocity.x, now.velocity.z).magnitude / size, Follow(8, dt));
            Vector3 f = root.forward;
            heading = Quaternion.Euler(0, Mathf.Atan2(f.x, f.z) * Mathf.Rad2Deg, 0);
            toBody = Quaternion.Inverse(heading);
            goal = now.looks ? now.target / size : new Vector3(0, 1.5f, 2.2f);
            Ground(dt, now);
            Feet(dt, now);
            if (now.dead > 0) { Fall(now.dead * Length(CreatureMove.Die), dt); return; }

            var pose = Usual(dt);
            if (acting) Perform(ref pose, now.move, now.time);
            if (mix > 0) { pose.To(before, Ease(0, 1, mix)); mix -= dt / 0.22f; }
            shown = pose;
            reel.Step(dt);
            if (reel.Busy)
            {
                // Wood gives way less than flesh, and creaks back.
                pose.hips += reel.hips.at * 0.4f; pose.lean += (reel.chest.at + reel.head.at * 0.3f) * 0.6f; pose.shift += reel.shift.at + Vector3.down * (0.16f * reel.Sinks);
                pose.handL += reel.armL.at * 1.2f; pose.handR += reel.armR.at * 1.2f;
                crownX.speed += reel.head.speed.x * dt * 3; crownZ.speed += reel.head.speed.z * dt * 3;
            }
            Asleep(ref pose, now);
            Move(dt, now, pose);
        }

        Vector3 InBody(Vector3 world) => toBody * (world - last) / size;

        /// The slope it has been walking on, to keep the roots on the ground without asking for it.
        void Ground(float dt, in CreatureNow now)
        {
            Vector3 here = root.position, moved = here - last;
            last = here;
            if (moved.sqrMagnitude > 4 || float.IsInfinity(feet[0].at.x))
            {
                slope = Vector2.zero;
                for (int i = 0; i < 4; i++) feet[i] = new Foot { at = here + heading * Out(angles[i]) * (Mathf.Lerp(Spread, Buried, now.hidden) * size), pulled = now.hidden < 0.5f };
                return;
            }
            float level = Mathf.Sqrt(moved.x * moved.x + moved.z * moved.z);
            if (level > 0.003f) slope = Vector2.Lerp(slope, new Vector2(moved.x, moved.z) * (Mathf.Clamp(moved.y / level, -0.6f, 0.6f) / level), Follow(5, dt));
        }

        void Feet(float dt, in CreatureNow now)
        {
            Vector3 drive = heading * now.velocity;
            drive.y = 0;
            float quick = Mathf.InverseLerp(0.3f, 3.2f, speed), reach = Mathf.Lerp(Spread, Buried, now.hidden);
            int worst = -1;
            float most = speed > 0.25f ? 0.12f : 0.17f;
            for (int i = 0; i < 4; i++)
            {
                ref var foot = ref feet[i];
                Vector3 home = last + heading * Out(angles[i]) * (reach * size);
                if (now.hidden >= 1) { foot.pulled = foot.up = false; foot.lift = 0; foot.at = home; }
                if (!foot.pulled && now.hidden < 0.72f - 0.14f * (i * 2 % 5 % 4) && now.dead <= 0) { foot.pulled = true; Lift(ref foot, 0.55f, 0.5f); }
                if (foot.up)
                {
                    foot.part += dt / foot.time;
                    float t = Mathf.Min(1, foot.part), left = (1 - t) * foot.time;
                    Vector3 to = home + Vector3.ClampMagnitude(drive * (left + 0.16f), 0.62f * size);
                    foot.at = Vector3.LerpUnclamped(foot.from, to, t * t * (3 - 2 * t));
                    foot.lift = foot.high * Mathf.Sin(Mathf.Pow(t, 0.8f) * Mathf.PI);
                    if (t >= 1)
                    {
                        // The weight comes down.
                        foot.up = false;
                        foot.lift = 0;
                        sink.speed -= 0.35f + 0.5f * quick;
                        crownX.speed += 30 + 40 * quick;
                    }
                }
                else if (foot.pulled || now.hidden <= 0)
                {
                    Vector3 off = foot.at - home;
                    off.y = 0;
                    float wrong = off.magnitude / size;
                    if (wrong > most && !feet[(i + 1) % 4].up && !feet[(i + 3) % 4].up) { most = wrong; worst = i; }
                }
                foot.at.y = last.y + slope.x * (foot.at.x - last.x) + slope.y * (foot.at.z - last.z);
            }
            if (worst >= 0 && now.dead <= 0) Lift(ref feet[worst], Mathf.Lerp(0.55f, 0.24f, quick), Mathf.Lerp(0.2f, 0.32f, quick));
        }

        static void Lift(ref Foot foot, float time, float high) { foot.up = true; foot.from = foot.at; foot.part = 0; foot.time = time; foot.high = high; }

        /// Standing and walking: it breathes, creaks, and swings its arms like heavy boughs.
        Pose Usual(float dt)
        {
            // Wood does not move evenly: it gives way in small jerks.
            if (clock > twitchAt) { twitchAt = clock + Next(0.7f, 3.4f); twitch = Next(-1, 1); }
            float walk = Mathf.Clamp01(speed / 1.2f), breath = Drift(1.1f, seed), step = (feet[0].lift + feet[2].lift - feet[1].lift - feet[3].lift) * 3;
            creak = Mathf.Lerp(creak, twitch, Follow(16, dt));
            float stiff = Drift(0.55f, seed + 3) + 0.5f * creak;
            sway = Mathf.Lerp(sway, step, Follow(8, dt));
            float swing = sway * walk;
            var p = new Pose
            {
                handR = new Vector3(0.84f, -0.3f + 0.05f * breath, 0.42f + 0.25f * swing), handL = new Vector3(-0.88f, -0.42f - 0.05f * breath, 0.36f - 0.25f * swing),
                elbowR = new Vector3(1, 0.15f, -0.5f), elbowL = new Vector3(-1, 0.1f, -0.5f),
                clawR = 0.35f + 0.12f * Drift(1.7f, seed + 1), clawL = 0.4f + 0.12f * Drift(1.5f, seed + 6),
                lean = new Vector3(5 + 1.5f * breath + 5 * walk, 4 * stiff + 5 * swing, 2.5f * stiff - 4 * swing), hips = new Vector3(2 * walk, 0, 0),
                mouth = 0.1f + 0.06f * breath, head = 1
            };
            // Hunting: the arms come up, the mouth stands open.
            var hunt = p;
            hunt.handR = new Vector3(0.92f, 0.3f + 0.08f * breath, 0.85f + 0.2f * swing);
            hunt.handL = new Vector3(-0.86f, 0.05f - 0.08f * breath, 0.95f - 0.2f * swing);
            hunt.clawR = 0.15f + 0.1f * Drift(3.1f, seed); hunt.clawL = 0.2f + 0.1f * Drift(2.7f, seed + 2);
            hunt.lean += new Vector3(7, 0, 0);
            hunt.mouth = 0.34f + 0.1f * breath;
            p.To(hunt, Ease(0, 1, hunting));
            return p;
        }
        float creak;

        void Perform(ref Pose p, CreatureMove move, float t)
        {
            Pose usual = p, to = p;
            if (move == CreatureMove.Great) { t = Drawn(t, Impact(move), 0.72f); move = CreatureMove.Attack; }
            else if (move == CreatureMove.Doom) { t = Drawn(t, Impact(move), 1.12f); move = CreatureMove.Heavy; }
            else if (move == CreatureMove.Daze) move = CreatureMove.Down;
            switch (move)
            {
                case CreatureMove.Low:
                {
                    // Bows down to one side and drags its arm through the undergrowth.
                    float hit = Impact(move);
                    if (flip < 0) { usual.Mirror(); p = to = usual; }
                    to.handR = new Vector3(1.75f, -0.75f, -0.5f); to.elbowR = new Vector3(0.6f, 0.9f, -0.6f); to.clawR = 0.1f; to.handL = new Vector3(-0.8f, 0.35f, 0.6f);
                    to.lean = new Vector3(20, 48, -20); to.hips = new Vector3(8, 14, -5); to.shift = new Vector3(0.1f, -0.3f, -0.1f); to.mouth = 0.6f;
                    p.To(to, Ease(0, 0.62f, t));
                    float strike = Rush(0.64f, hit, t);
                    to.handR = new Vector3(0.4f, -1, 1.5f); to.elbowR = new Vector3(1, 0.7f, 0); to.clawR = 0.35f; to.lean = new Vector3(36, -16, 6); to.hips = new Vector3(14, -8, 0); to.shift = new Vector3(0, -0.34f, 0.25f); to.mouth = 0.9f;
                    p.To(to, strike);
                    p.handR.x += 0.75f * Mathf.Sin(strike * Mathf.PI);
                    to.handR = new Vector3(-1, -0.7f, 0.9f); to.lean = new Vector3(28, -50, 12);
                    p.To(to, Ease(hit, hit + 0.28f, t));
                    p.To(usual, Ease(1.35f, Length(move), t));
                    if (flip < 0) p.Mirror();
                    break;
                }
                case CreatureMove.Hurl:
                {
                    // Tears a piece out of the ground, lifts it over its crown, and throws.
                    float hit = Impact(move);
                    to.handR = new Vector3(0.35f, -1.15f, 1.15f); to.handL = new Vector3(-0.35f, -1.15f, 1.15f); to.clawL = to.clawR = 0.8f; to.lean = new Vector3(44, 0, 0); to.hips = new Vector3(12, 0, 0); to.shift = new Vector3(0, -0.32f, 0.1f); to.mouth = 0.3f;
                    p.To(to, Ease(0, 0.5f, t));
                    to.handR = new Vector3(0.4f, 2.2f, -0.3f); to.handL = new Vector3(-0.3f, 2.05f, -0.2f); to.elbowR = new Vector3(1, 0.2f, 0.2f); to.elbowL = new Vector3(-1, 0.2f, 0.2f); to.lean = new Vector3(-20, 12, 0); to.hips = new Vector3(-6, 0, 0); to.shift = new Vector3(0, 0.05f, -0.2f); to.mouth = 0.95f;
                    p.To(to, Ease(0.55f, 1.1f, t));
                    to.handR = new Vector3(0.35f, 0.5f, 1.6f); to.handL = new Vector3(-0.35f, 0.35f, 1.4f); to.clawL = to.clawR = -0.2f; to.lean = new Vector3(30, -10, 0); to.hips = new Vector3(12, 0, 0); to.shift = new Vector3(0, -0.12f, 0.3f);
                    p.To(to, Rush(1.2f, hit, t));
                    p.To(usual, Ease(1.75f, Length(move), t));
                    break;
                }
                case CreatureMove.Attack:
                {
                    // One arm goes far back, then sweeps around like a falling tree.
                    float hit = Impact(move);
                    if (flip < 0) { usual.Mirror(); p = to = usual; }
                    to.handR = new Vector3(1.35f, 1.05f, -0.6f); to.elbowR = new Vector3(0.6f, 0.4f, -1); to.clawR = -0.2f;
                    to.handL = new Vector3(-0.7f, 0.2f, 0.85f);
                    to.lean = new Vector3(-7, 44, -7); to.hips = new Vector3(-4, 12, 0); to.shift = new Vector3(0, -0.04f, -0.16f); to.mouth = 0.3f;
                    p.To(to, Ease(0, 0.46f, t));
                    float strike = Rush(0.46f, hit, t);
                    to.handR = new Vector3(0.5f, 0.1f, 1.3f); to.elbowR = new Vector3(1, 0.3f, 0); to.aimR = 0.9f; to.clawR = 0.25f;
                    to.handL = new Vector3(-1.2f, 0.2f, -0.35f);
                    to.lean = new Vector3(20, -14, 5); to.hips = new Vector3(8, -8, 0); to.shift = new Vector3(0, -0.12f, 0.3f); to.mouth = 0.75f;
                    p.To(to, strike);
                    p.handR.x += 0.6f * Mathf.Sin(strike * Mathf.PI); // around, not through itself
                    float spent = 1 - Mathf.Clamp01((t - hit) / 0.26f);
                    to.handR = new Vector3(-0.75f, -0.2f, 1); to.aimR = 0; to.clawR = 0.6f; to.elbowR = new Vector3(0.8f, 0.8f, 0.3f);
                    to.lean = new Vector3(18, -46, 9); to.hips = new Vector3(6, -14, 0);
                    p.To(to, 1 - spent * spent);
                    p.To(usual, Ease(1.08f, 1.6f, t));
                    if (flip < 0) p.Mirror();
                    break;
                }
                case CreatureMove.Heavy:
                {
                    // Both arms high above the head, a moment of dread, and down.
                    float hit = Impact(move), shake = Mathf.Sin(clock * 47) * 0.02f * Ease(0.4f, 0.75f, t);
                    to.handR = new Vector3(0.42f + shake, 2.45f, -0.1f); to.handL = new Vector3(-0.42f + shake, 2.38f, -0.15f); to.elbowR = new Vector3(1, 0.2f, 0.2f); to.elbowL = new Vector3(-1, 0.2f, 0.2f);
                    to.clawR = to.clawL = -0.2f; to.lean = new Vector3(-17, 0, 0); to.hips = new Vector3(-6, 0, 0); to.shift = new Vector3(0, 0.12f, -0.14f); to.mouth = 0.9f;
                    p.To(to, Ease(0, 0.62f, t));
                    float strike = Rush(0.82f, hit, t);
                    to.handR = new Vector3(0.3f, -0.5f, 1.4f); to.handL = new Vector3(-0.3f, -0.5f, 1.4f); to.aimR = to.aimL = 0.85f; to.clawR = to.clawL = 0.7f;
                    to.lean = new Vector3(40, 0, 0); to.hips = new Vector3(16, 0, 0); to.shift = new Vector3(0, -0.24f, 0.34f); to.mouth = 0.5f;
                    p.To(to, strike);
                    p.handR.z += 0.7f * Mathf.Sin(strike * Mathf.PI); p.handL.z += 0.7f * Mathf.Sin(strike * Mathf.PI);
                    if (t > hit) p.shift.y -= 0.07f * Mathf.Exp(-(t - hit) * 7) * Mathf.Cos((t - hit) * 22);
                    p.To(usual, Ease(1.55f, Length(move), t));
                    break;
                }
                case CreatureMove.Scream:
                {
                    to.lean = new Vector3(13, 0, 0); to.mouth = 0; to.handR = new Vector3(0.6f, 0, 0.75f); to.handL = new Vector3(-0.6f, -0.05f, 0.75f); to.clawL = to.clawR = 0.9f; to.shift = new Vector3(0, -0.14f, 0);
                    p.To(to, Ease(0, 0.34f, t));
                    float roar = Ease(0.34f, 0.6f, t), shake = Mathf.Sin(t * 53) * roar;
                    to.lean = new Vector3(-20 + 1.2f * shake, 7 * Mathf.Sin(t * 7), 1.6f * shake); to.mouth = 1 + 0.06f * shake;
                    to.handR = new Vector3(1.35f, 0.5f + 0.02f * shake, 0.25f); to.handL = new Vector3(-1.35f, 0.42f - 0.02f * shake, 0.25f); to.clawL = to.clawR = -0.3f + 0.05f * shake; to.shift = new Vector3(0, 0.08f, 0); to.head = 0.3f;
                    p.To(to, roar);
                    p.To(usual, Ease(1.55f, Length(move), t));
                    break;
                }
                case CreatureMove.Down:
                {
                    // It staggers and has to hold on to the ground before it finds its weight again.
                    float give = Ease(0, 0.22f, t) * (1 - Ease(0.9f, Length(move), t)), shake = Mathf.Sin(t * 29) * give;
                    to.lean += new Vector3(34, 30 * flip + 2 * shake, 17 * flip); to.hips += new Vector3(12, 0, 8 * flip); to.shift += new Vector3(0.12f * flip, -0.26f, 0.05f); to.mouth = 0.9f; to.clawL = to.clawR = 0.8f;
                    to.handR = new Vector3(0.7f, -0.85f, 0.9f); to.handL = new Vector3(-0.95f, -0.2f, 0.4f);
                    p.To(to, give);
                    break;
                }
                case CreatureMove.Hit:
                {
                    to.lean += new Vector3(-13, 24 * flip, 11 * flip); to.shift += new Vector3(-0.05f * flip, -0.05f, -0.16f); to.mouth = 0.6f; to.clawL = to.clawR = 0.9f;
                    to.handR += new Vector3(0.1f, 0.3f, -0.25f); to.handL += new Vector3(-0.1f, 0.3f, -0.25f);
                    p.To(to, Ease(0, 0.09f, t) * (1 - Ease(0.14f, Length(move), t)));
                    break;
                }
                case CreatureMove.Emerge:
                {
                    // Once it is free it stretches and opens its mouth for the first time.
                    float open = Ease(1.5f, 1.95f, t) * (1 - Ease(2.15f, Length(move), t));
                    to.mouth = 0.95f; to.lean = new Vector3(-11, 0, 0); to.clawL = to.clawR = -0.2f; to.handR += new Vector3(0.3f, 0.25f, -0.2f); to.handL += new Vector3(-0.3f, 0.25f, -0.2f);
                    p.To(to, open);
                    break;
                }
            }
        }

        /// Blends into the dead tree: boughs up, no movement at all.
        void Asleep(ref Pose p, in CreatureNow now)
        {
            if (now.hidden <= 0) return;
            var tree = new Pose { handR = new Vector3(1.46f, 2.4f, 0.3f), handL = new Vector3(-1.88f, 1.74f, -0.4f), elbowR = new Vector3(0.6f, -1, -0.3f), elbowL = new Vector3(-0.3f, 1, 0.5f), lean = new Vector3(-2, 0, 5), hips = new Vector3(0, 0, -3) };
            float folded = Ease(0.3f, 0.86f, awake), open = Ease(0.62f, 0.95f, awake), arch = Mathf.Sin(folded * Mathf.PI);
            float wantedMouth = p.mouth, head = p.head;
            tree.To(p, folded);
            // The boughs come down in front, not through the trunk.
            tree.handR += new Vector3(0.25f, 0, 0.35f) * arch; tree.handL += new Vector3(-0.25f, 0, 0.35f) * arch;
            tree.mouth = Mathf.Max(wantedMouth * open, 0.12f * Ease(0.1f, 0.3f, awake)); tree.head = head * open;
            // It fights its way out of the earth.
            float strain = Ease(0, 0.12f, awake) * (1 - Ease(0.6f, 0.9f, awake));
            tree.lean += new Vector3(1.6f * Mathf.Sin(clock * 31), 7 * Mathf.Sin(clock * 5.3f), 2.4f * Mathf.Sin(clock * 23) + 5 * Mathf.Sin(clock * 4.1f)) * strain;
            p = tree;
        }

        static readonly Vector3 waistUp = new Vector3(0, 1.22f - Stand, 0);

        void Move(float dt, in CreatureNow now, in Pose p)
        {
            float alive = Ease(0, 0.3f, awake), risen = Ease(0.12f, 0.72f, awake);
            float leanX = 0, leanZ = 0;
            for (int i = 0; i < 4; i++) { Vector3 way = Out(angles[i]); leanX -= way.z * feet[i].lift; leanZ += way.x * feet[i].lift; }
            sink.Pull(0, 90, 11, dt);
            tiltX.Pull(leanX * 11, 60, 10, dt); tiltZ.Pull(leanZ * 13, 60, 10, dt);

            height = Mathf.Lerp(Stand - Sunk, Stand - 0.05f * Mathf.Clamp01(speed), risen) + (Mathf.Clamp(sink.at, -0.15f, 0.1f) + 0.012f * Drift(1.1f, seed)) * alive;
            var basePlace = new Vector3(p.shift.x + 0.02f * Drift(0.7f, seed + 9) * alive, height + p.shift.y, p.shift.z);
            var baseTurn = Quaternion.Euler(p.hips.x + tiltX.at * alive, p.hips.y, p.hips.z + tiltZ.at * alive);
            Put(Base, basePlace, baseTurn);
            var waistTurn = baseTurn * Quaternion.Euler(p.lean);
            Put(Waist, basePlace + baseTurn * waistUp, waistTurn);

            // The head turns to what it hunts, slowly and with a grating stop.
            Vector2 look;
            if (now.looks)
            {
                Vector3 to = Quaternion.Inverse(waistTurn) * (goal - Grown(Top) - Vector3.up * 0.2f);
                look = new Vector2(Mathf.Clamp(Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg, -62, 62), Mathf.Clamp(-Mathf.Atan2(to.y, new Vector2(to.x, to.z).magnitude) * Mathf.Rad2Deg, -18, 24));
            }
            else look = new Vector2(34 * Drift(0.43f, seed + 5), 5 * Drift(0.6f, seed));
            gaze = Vector2.Lerp(gaze, look * p.head, Follow(4.5f, dt));
            Put(Top, Grown(Top), waistTurn * Quaternion.Euler(gaze.y * alive, gaze.x * alive, (3 * Drift(0.37f, seed + 2) + 2 * creak) * alive));

            crownX.Pull(now.velocity.z * -2, 130, 7, dt); crownZ.Pull(now.velocity.x * 2 - now.turning * 0.03f, 130, 7, dt);
            Grow(Crown, turn[Top] * Quaternion.Euler(Mathf.Clamp(crownX.at, -12, 12) * alive, 0, Mathf.Clamp(crownZ.at, -12, 12) * alive));
            mouth.Pull(p.mouth, 260, 21, dt);
            float open = now.hidden >= 1 ? 0 : Mathf.Clamp(mouth.at, 0, 1.08f);
            Jaws(open, open);
            float pulse = 1 + 0.05f * Mathf.Sin(clock * 5.2f) + 0.12f * p.mouth;
            Shine(Ease(0.04f, 0.3f, awake) * pulse, Ease(0.1f, 0.4f, awake));

            Arm(ArmL, shoulderL, p.handL, p.elbowL, p.aimL, p.clawL, -1);
            Arm(ArmR, shoulderR, p.handR, p.elbowR, p.aimR, p.clawR, 1);
            Legs(now.hidden, 0);
        }

        /// Its two halves swing outwards.
        void Jaws(float left, float right)
        {
            Grow(FlapL, turn[Waist] * Quaternion.Euler(0, -84 * left, -7 * left));
            Grow(FlapR, turn[Waist] * Quaternion.Euler(0, 84 * right, 7 * right));
        }

        void Shine(float core, float eyes)
        {
            Grow(Core, turn[Waist]);
            bones[Core].localScale = new Vector3(core, Mathf.Min(core, 1.04f), core) + Vector3.one * 0.001f;
            Grow(Glow, turn[Top]);
            bones[Glow].localScale = Vector3.one * (eyes + 0.001f);
        }

        void Arm(int bone, Vector3 shoulder, Vector3 hand, Vector3 elbow, float aim, float claw, int side)
        {
            var way = turn[Waist];
            Vector3 from = place[Waist] + way * (shoulder - rest[Waist]), to = place[Waist] + way * hand;
            if (aim > 0)
            {
                var victim = new Vector3(goal.x + 0.12f * side, Mathf.Clamp(goal.y, 0.25f, 2.4f), goal.z);
                to = Vector3.LerpUnclamped(to, victim, aim);
            }
            Limb(from, to, Upper, Fore + Palm * 0.6f, way * elbow, out var upper, out var lower, out var middle, out var end);
            Vector3 along = (end - middle).normalized, wrist = middle + along * Fore;
            Put(bone, from, upper);
            Put(bone + 1, middle, lower);
            // The hand bends a little further than the arm and the claws much further; z is the back of the hand.
            var grip = lower * Quaternion.Euler(28 * claw, 0, side * 6 * claw);
            Put(bone + 2, wrist, grip);
            Put(bone + 3, wrist + grip * new Vector3(0, -Palm, 0), grip * Quaternion.Euler(70 * claw, 0, 0));
        }

        /// The roots reach from the stump to where they stand.
        void Legs(float buried, float collapse)
        {
            for (int i = 0; i < 4; i++)
            {
                int bone = Roots + i * 3;
                ref var foot = ref feet[i];
                Vector3 way = Out(angles[i]), from = place[Base] + turn[Base] * (Socket(i) - rest[Base]), ankle = InBody(foot.at);
                ankle.y += foot.lift + Mathf.Lerp(0.09f, foot.pulled ? 0.05f : -0.05f, buried);
                Vector3 outside = ankle - from;
                outside.y = 0;
                outside = outside.sqrMagnitude > 0.01f ? outside.normalized : way;
                Limb(from, ankle, Thigh, Shin, outside * (0.45f + collapse) + Vector3.up * (1 - 0.7f * collapse - 0.45f * buried), out var upper, out var lower, out var middle, out var end);
                Put(bone, from, upper);
                Put(bone + 1, middle, lower);
                // The tip lies on the ground, hangs down while it is lifted, and is stuck in the earth of a sleeping tree.
                float down = Mathf.Lerp(0.18f, 0.6f, buried) + foot.lift * 3;
                Put(bone + 2, end, Along((outside + Vector3.down * down).normalized, Vector3.up));
            }
        }

        /// It breaks: the trunk falls out of the stump, arms and crown come off, and what lies there is only wood.
        void Fall(float t, float dt)
        {
            float writhe = Ease(0, 0.12f, t) * (1 - Ease(0.5f, 0.9f, t)), shake = Mathf.Sin(t * 43) * writhe, give = Ease(0.45f, 1.7f, t);
            Vector3 aside = Vector3.Cross(Vector3.up, fallWay);
            var baseTurn = Quaternion.AngleAxis(-13 * give, aside) * Quaternion.Euler(tiltX.at * (1 - give), 0, tiltZ.at * (1 - give));
            var basePlace = Vector3.Lerp(new Vector3(0, height, 0), -fallWay * 0.12f + Vector3.up * 0.56f, give);
            Put(Base, basePlace, baseTurn);

            // Tips over the rim of the stump, slides off it and rolls a little.
            float tip = Mathf.Clamp01((t - 0.55f) / 0.85f), over = tip * tip * (0.55f + 0.45f * tip), slide = Ease(0.62f, 1, tip), after = Mathf.Max(0, t - 1.4f), bounce = Mathf.Exp(-after * 5) * Mathf.Abs(Mathf.Sin(after * 9));
            var lean = Quaternion.Slerp(Quaternion.Euler(fallen.hips + fallen.lean), Quaternion.Euler(-12 + 4 * shake, 9 * shake, 3 * shake), Ease(0, 0.2f, t));
            lean = Quaternion.Slerp(lean, Quaternion.identity, slide);
            var waistTurn = Quaternion.AngleAxis(93 * over - 6 * bounce, aside) * lean * Quaternion.Euler(0, -26 * flip * slide, 0);
            Vector3 rim = basePlace + Vector3.up * 0.27f + fallWay * 0.3f, waist = rim + Quaternion.AngleAxis(93 * over, aside) * (-fallWay * 0.3f);
            waist = Vector3.Lerp(waist, fallWay * 0.78f + Vector3.up * 0.4f, slide) + Vector3.up * (0.1f * bounce);
            Put(Waist, waist, waistTurn);
            float crack = Ease(1.38f, 1.5f, t);
            Put(Top, Grown(Top), waistTurn * Quaternion.AngleAxis(-5 * crack, Vector3.right) * Quaternion.Euler(0, gaze.x * (1 - slide) + 14 * crack * flip, 6 * shake + 7 * crack));
            Jaws(Mathf.Lerp(0.8f * writhe, 0.4f, crack), Mathf.Lerp(0.95f * writhe, 0.12f, crack));
            float glow = Mathf.Clamp01(1 - Ease(0.7f, 1.9f, t) + 0.35f * Mathf.Sin(t * 31) * (1 - Ease(1, 2, t))) * (1 - Ease(1.7f, 2, t));
            Shine(glow, glow);

            // The crown jumps off when the trunk hits the ground.
            Loose(Crown, Grown(Crown), turn[Top], fallWay * 3.1f + aside * (0.3f * flip) + Vector3.up * 0.3f, Quaternion.AngleAxis(104, aside) * Quaternion.Euler(0, 70 * flip, 0), t - 1.36f, 0.5f, 0.35f);
            for (int side = -1; side <= 1; side += 2)
            {
                int bone = side < 0 ? ArmL : ArmR;
                Vector3 hand = side < 0 ? fallen.handL : fallen.handR;
                float free = t - (side == flip ? 1 : 1.36f);
                hand += new Vector3(0.25f * side, 0.7f, 0.2f) * writhe + new Vector3(0.1f * shake, 0.1f * shake, 0);
                Arm(bone, side < 0 ? shoulderL : shoulderR, hand, side < 0 ? fallen.elbowL : fallen.elbowR, 0, 0.8f * Ease(0, 0.4f, t), side);
                if (free <= 0) continue;
                Quaternion upper = turn[bone], fore = Quaternion.Inverse(upper) * turn[bone + 1], fist = Quaternion.Inverse(turn[bone + 1]) * turn[bone + 2], claw = Quaternion.Inverse(turn[bone + 2]) * turn[bone + 3];
                Vector3 lies = (fallWay * (0.4f + 0.3f * side * flip) + aside * side).normalized, spot = fallWay * (1.25f + 0.25f * side) + aside * (side * 0.85f) + Vector3.up * 0.14f;
                Loose(bone, place[bone], upper, spot, Along(lies, Vector3.up), free, 0.55f, 0.3f);
                float k = Ease(0, 0.5f, free);
                Put(bone + 1, place[bone] + turn[bone] * new Vector3(0, -Upper, 0), turn[bone] * Quaternion.Slerp(fore, Quaternion.Euler(0, 0, 24 * side), k));
                Put(bone + 2, place[bone + 1] + turn[bone + 1] * new Vector3(0, -Fore, 0), turn[bone + 1] * Quaternion.Slerp(fist, Quaternion.Euler(0, 0, -14), k));
                Put(bone + 3, place[bone + 2] + turn[bone + 2] * new Vector3(0, -Palm, 0), turn[bone + 2] * Quaternion.Slerp(claw, Quaternion.Euler(9, 0, 0), k));
            }
            // The roots give way and slide apart.
            for (int i = 0; i < 4; i++)
            {
                ref var foot = ref feet[i];
                foot.lift = Mathf.MoveTowards(foot.lift, 0, dt * 1.5f);
                foot.at = Vector3.Lerp(foot.at, last + heading * Out(angles[i]) * (1.3f * size) + Vector3.up * (foot.at.y - last.y), Follow(2.5f * give, dt));
            }
            Legs(0.3f * give, give);
        }

        /// A piece that has come off: flies in a low arc to where it stays.
        void Loose(int bone, Vector3 from, Quaternion way, Vector3 to, Quaternion lying, float t, float time, float arc)
        {
            float k = Mathf.Clamp01(t / time), after = Mathf.Max(0, t - time), hop = Mathf.Exp(-after * 7) * Mathf.Abs(Mathf.Sin(after * 13)) * 0.06f;
            Put(bone, Vector3.Lerp(from, to, k) + Vector3.up * (arc * 4 * k * (1 - k) + hop), Quaternion.Slerp(way, lying, k * k * (3 - 2 * k)));
        }
    }
}
