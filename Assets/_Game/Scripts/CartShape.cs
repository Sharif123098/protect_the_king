using UnityEngine;

namespace ProtectTheKing
{
    /// Draws what is fixed to the carriage: springs, hubs, bow lanterns, banners, crossbow, bell and healer's chest. All in the space of the carriage, except hubs (around the axle, for the right side) and what moves on the roof (around RoofPivot).
    /// Nobody may bump into it: beside the carriage nothing reaches further than the wheels but the hubs, the deck stays free, and in the middle of the roof there is room for whatever climbs up there.
    static class CartShape
    {
        static readonly Vector3 Middle = new Vector3(0, 1, 0); // where the soft shading of Shape has room
        const float Roof = CartBody.Floor + 2.12f, FlagHigh = Roof + 1.2f;
        static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

        internal static Vector3 RoofPivot(int number) => number == 1 ? V(0, FlagHigh, -1.39f) : V(-0.78f, Roof + 0.42f, 1.14f);

        /// Null: nothing to see.
        internal static Mesh Of(Shelf shelf, int number, bool second)
        {
            if (shelf == Shelf.Wheels) return CartBody.Wheel("Ware Wheel " + number + (second ? " Big" : " Small"), second ? CartBody.RearWheel : CartBody.FrontWheel, true, number);
            if (number == 0 || second && shelf != Shelf.Roof) return null;
            bool around = shelf == Shelf.Hubs || second;
            var s = new Shape(true) { Group = 1 };
            if (around) s.At(Middle);
            switch (shelf)
            {
                case Shelf.Springs: Springs(s); break;
                case Shelf.Hubs: if (number == 1) Spikes(s); else Scythes(s); break;
                case Shelf.Front: Lanterns(s); break;
                case Shelf.Roof: if (number == 1) { if (second) Banners(s); else Poles(s); } else if (second) Crossbow(s); else Stand(s); break;
                case Shelf.Aboard: if (number == 1) Bell(s); else Chest(s); break;
                default: return null;
            }
            var mesh = s.Finish("Ware " + shelf + " " + number + (second ? " Moving" : ""), null);
            return around ? CartBody.Moved(mesh, -Middle) : mesh;
        }

        /// The part of a fitting that its picture in the shop shows. Pairs show only one of the two.
        internal static Bounds Look(Shelf shelf, Mesh mesh)
        {
            switch (shelf)
            {
                case Shelf.Springs: return new Bounds(V(0.82f, 0.74f, 1.98f), V(0.2f, 0.5f, 0.6f));
                case Shelf.Front: return new Bounds(V(0.93f, 1.74f, 2.75f), V(0.36f, 0.78f, 0.36f));
                case Shelf.Aboard: return mesh.name.EndsWith("1") ? new Bounds(V(0.8f, Roof + 0.31f, 1.17f), V(0.42f, 0.62f, 0.3f)) : new Bounds(V(0.84f, 0.6f, 0.1f), V(0.36f, 0.4f, 0.9f));
                case Shelf.Roof: return mesh.name.Contains("1") ? new Bounds(V(0.97f, -0.36f, 0), V(0.6f, 0.95f, 0.1f)) : mesh.bounds;
                default: return mesh.bounds;
            }
        }

        /// Two leaves of steel at every corner, bent like the neck of a swan, from the axle up to the floor.
        static void Springs(Shape s)
        {
            foreach (float z in new[] { CartBody.Front, CartBody.Rear })
                for (int side = -1; side <= 1; side += 2)
                {
                    float x = side * 0.82f, y = (z > 0 ? CartBody.FrontWheel : CartBody.RearWheel) + 0.07f, way = Mathf.Sign(z), top = CartBody.Floor - 0.1f;
                    for (int leaf = 0; leaf < 2; leaf++)
                    {
                        float d = leaf * 0.045f;
                        s.Tube(Ink.Steel, 6, new[] { V(x, y + d, z - way * 0.1f), V(x, y + d, z + way * 0.14f), V(x, y + 0.04f + d, z + way * (0.32f - d)), V(x, Mathf.Lerp(y, top, 0.6f), z + way * (0.4f - d * 1.3f)), V(x, top, z + way * (0.26f - d)), V(x, top + 0.03f, z + way * 0.12f) }, new[] { 0.026f, 0.026f, 0.023f, 0.021f, 0.019f, 0.016f }, leaf * -0.08f);
                    }
                    s.Box(V(x, y + 0.02f, z), V(0.09f, 0.11f, 0.12f), Ink.Iron);
                    s.Ball(V(x, top + 0.02f, z + way * 0.12f), V(0.034f, 0.034f, 0.034f), Ink.Gold, -90, 8, 5);
                }
        }

        static void Boss(Shape s)
        {
            s.Rod(V(0.1f, 0, 0), V(0.15f, 0, 0), 0.085f, 0.07f, Ink.Iron, 10);
            s.Rod(V(0.095f, 0, 0), V(0.115f, 0, 0), 0.095f, 0.095f, Ink.Gold, 10);
        }

        static void Spikes(Shape s)
        {
            Boss(s);
            s.Rod(V(0.14f, 0, 0), V(0.3f, 0, 0), 0.032f, 0.002f, Ink.Steel, 6, 0.05f);
            for (int i = 0; i < 6; i++) { float a = i * Mathf.PI / 3, y = Mathf.Cos(a), z = Mathf.Sin(a); s.Rod(V(0.125f, y * 0.055f, z * 0.055f), V(0.235f, y * 0.15f, z * 0.15f), 0.018f, 0.0015f, Ink.Steel, 5, i % 2 * 0.06f); }
        }

        /// Three curved blades that turn with the wheel.
        static void Scythes(Shape s)
        {
            Boss(s);
            s.Rod(V(0.14f, 0, 0), V(0.24f, 0, 0), 0.026f, 0.003f, Ink.Steel, 6);
            const int parts = 7;
            for (int blade = 0; blade < 3; blade++)
            {
                (Vector3 back, Vector3 edge) At(float k)
                {
                    float far = 0.05f + 0.31f * k, turn = blade * Mathf.PI * 2 / 3 + 1.05f * k * k, wide = 0.06f * (1 - k * k) + 0.002f, x = 0.165f + 0.07f * k * k;
                    Vector3 way = V(0, Mathf.Cos(turn), Mathf.Sin(turn)), along = V(0, -Mathf.Sin(turn), Mathf.Cos(turn));
                    return (V(x, 0, 0) + way * far - along * wide * 0.4f, V(x, 0, 0) + way * far + along * wide * 0.6f);
                }
                for (int i = 0; i < parts; i++)
                {
                    var (a, b) = At(i / (float)parts);
                    var (c, d) = At((i + 1f) / parts);
                    for (int side = -1; side <= 1; side += 2)
                    {
                        Vector3 off = V(side * 0.004f, 0, 0), m = Vector3.Lerp(a, b, 0.6f), n = Vector3.Lerp(c, d, 0.6f);
                        s.Facet(off, Ink.Steel, side * 0.04f, a + off, m + off, n + off, c + off);
                        s.Facet(off, Ink.Pale, side * 0.04f + 0.06f, m + off, b, d, n + off);
                    }
                }
            }
        }

        /// A great lantern on a curved arm at both ends of the foot board.
        static void Lanterns(Shape s)
        {
            for (int side = -1; side <= 1; side += 2)
            {
                float x = side * 0.86f, top = 2.02f, z = 2.75f;
                s.Tube(Ink.Iron, 6, new[] { V(x, 1.34f, 2.73f), V(side * 1, 1.5f, z), V(side * 1.03f, 1.8f, z), V(side * 0.99f, 2.05f, z), V(x, 2.1f, z), V(x, top, z) }, new[] { 0.024f, 0.022f, 0.02f, 0.018f, 0.015f, 0.01f });
                s.Ball(V(x, 1.36f, 2.735f), V(0.045f, 0.045f, 0.045f), Ink.Gold, -90, 8, 5);
                s.At(V(x, top, z));
                s.Loft(6, Ink.Gold, new[] { new Ring(-0.15f, 0.125f, 0.125f, 0.125f, 0, -0.1f), new Ring(-0.13f, 0.112f), new Ring(-0.05f, 0.03f), new Ring(0, 0.008f) });
                s.Loft(6, Ink.Iron, new[] { new Ring(-0.46f, 0.085f), new Ring(-0.44f, 0.108f), new Ring(-0.4f, 0.105f), new Ring(-0.39f, 0.006f) });
                for (int i = 0; i < 6; i++) { float a = i * Mathf.PI / 3; s.Rod(V(Mathf.Sin(a) * 0.096f, -0.4f, Mathf.Cos(a) * 0.096f), V(Mathf.Sin(a) * 0.096f, -0.14f, Mathf.Cos(a) * 0.096f), 0.009f, 0.009f, Ink.Iron, 4); }
                s.Rod(V(0, -0.39f, 0), V(0, -0.33f, 0), 0.04f, 0.03f, Ink.Iron, 7);
                s.Ball(V(0, -0.27f, 0), V(0.036f, 0.075f, 0.036f), Ink.EmberGlow, -90, 7, 5, 0.3f);
                s.AtFeet();
            }
        }

        static void Poles(Shape s)
        {
            for (int side = -1; side <= 1; side += 2)
            {
                float x = side * 0.97f, z = -1.36f;
                s.Rod(V(x, Roof + 0.02f, z), V(x, FlagHigh + 0.06f, z), 0.026f, 0.019f, Ink.Umber, 7);
                s.Rod(V(x, Roof + 0.05f, z), V(x, Roof + 0.16f, z), 0.045f, 0.035f, Ink.Gold, 8);
                s.Ball(V(x, FlagHigh + 0.11f, z), V(0.04f, 0.06f, 0.04f), Ink.Gold, -90, 8, 5);
            }
        }

        /// Two swallow-tailed cloths with a golden hem and a crown, each on its bar.
        static void Banners(Shape s)
        {
            for (int side = -1; side <= 1; side += 2)
            {
                float x = side * 0.97f;
                s.Rod(V(x - 0.26f, 0, 0), V(x + 0.26f, 0, 0), 0.013f, 0.013f, Ink.Gold, 6);
                foreach (float end in new[] { -0.26f, 0.26f }) s.Ball(V(x + end, 0, 0), V(0.022f, 0.022f, 0.022f), Ink.Gold, -90, 7, 4);
                s.Cloth(V(x, -0.012f, -0.012f), 0.46f, 0.84f, 12, 12, (u, v) => new Vector2(-0.2f * v * v * (1 - Mathf.Abs(u - 0.5f) * 2), 0.022f * Mathf.Sin(u * 7 + side) * v),
                    (u, v) => Mathf.Abs(u - 0.5f) > 0.43f || v < 0.06f || v > 0.94f ? (Ink.Gold, 0) : Crowned(u, v) ? (Ink.Gold, 0.05f) : (Ink.Crimson, Mathf.Sin(u * 7 + side) * 0.05f));
            }
        }
        static bool Crowned(float u, float v) { float x = Mathf.Abs(u - 0.5f) * 0.46f, y = (0.34f - v) * 0.84f; return x < 0.115f && y > -0.09f && y < 0.02f + 0.07f * Mathf.Abs(Mathf.Cos(x * 38)); }

        static void Stand(Shape s)
        {
            Vector3 at = RoofPivot(2);
            s.Rod(V(at.x, Roof + 0.02f, at.z), V(at.x, at.y - 0.05f, at.z), 0.05f, 0.032f, Ink.Iron, 8);
            s.Rod(V(at.x, Roof + 0.05f, at.z), V(at.x, Roof + 0.1f, at.z), 0.12f, 0.1f, Ink.Iron, 10);
            for (int i = 0; i < 3; i++) { float a = i * Mathf.PI * 2 / 3; s.Rod(V(at.x, at.y - 0.12f, at.z), V(at.x + Mathf.Sin(a) * 0.14f, Roof + 0.08f, at.z + Mathf.Cos(a) * 0.14f), 0.014f, 0.014f, Ink.Iron, 5); }
            // A box of bolts beside it.
            s.Box(V(-0.88f, Roof + 0.2f, 0.72f), V(0.16f, 0.14f, 0.34f), Ink.Leather, null, 0, 0.94f);
            for (int i = 0; i < 5; i++) s.Rod(V(-0.93f + i % 3 * 0.045f, Roof + 0.24f, 0.6f + i * 0.05f), V(-0.93f + i % 3 * 0.045f, Roof + 0.35f, 0.58f + i * 0.05f), 0.008f, 0.008f, i % 2 == 0 ? Ink.Pale : Ink.Crimson, 4);
        }

        /// It shoots along z.
        static void Crossbow(Shape s)
        {
            s.Box(V(0, 0, 0.06f), V(0.07f, 0.085f, 0.92f), Ink.Umber, null, 0, 0.8f);
            s.Box(V(0, -0.01f, -0.36f), V(0.055f, 0.15f, 0.16f), Ink.Umber, Quaternion.Euler(-16, 0, 0), -0.04f);
            s.Box(V(0, 0, 0.42f), V(0.1f, 0.11f, 0.12f), Ink.Iron);
            for (int side = -1; side <= 1; side += 2)
            {
                s.Tube(Ink.Steel, 6, new[] { V(0, 0.01f, 0.47f), V(side * 0.16f, 0.01f, 0.465f), V(side * 0.32f, 0.01f, 0.41f), V(side * 0.45f, 0.01f, 0.31f) }, new[] { 0.026f, 0.023f, 0.017f, 0.01f });
                s.Rod(V(side * 0.445f, 0.015f, 0.315f), V(0, 0.055f, -0.08f), 0.006f, 0.006f, Ink.Rope, 4);
                s.Rod(V(side * 0.03f, 0, -0.2f), V(side * 0.13f, 0, -0.2f), 0.012f, 0.012f, Ink.Iron, 5);
                s.Rod(V(side * 0.13f, -0.06f, -0.2f), V(side * 0.13f, 0.06f, -0.2f), 0.01f, 0.01f, Ink.Iron, 5); // the crank
            }
            s.Rod(V(0, 0.06f, -0.07f), V(0, 0.055f, 0.52f), 0.011f, 0.01f, Ink.Wood, 5);
            s.Rod(V(0, 0.055f, 0.52f), V(0, 0.054f, 0.6f), 0.02f, 0.001f, Ink.Steel, 5);
            foreach (float turn in new[] { 0f, 120, 240 }) s.Box(V(0, 0.06f, -0.01f) + Quaternion.Euler(0, 0, turn) * V(0, 0.022f, 0), V(0.003f, 0.035f, 0.1f), Ink.Crimson, Quaternion.Euler(0, 0, turn));
        }

        static void Bell(Shape s)
        {
            float z = CartFittings.BellAt.z, x = CartFittings.BellAt.x, top = Roof + 0.56f;
            for (int side = -1; side <= 1; side += 2)
            {
                s.Rod(V(x + side * 0.17f, Roof + 0.02f, z), V(x + side * 0.15f, top, z), 0.024f, 0.02f, Ink.Umber, 7);
                s.Rod(V(x + side * 0.17f, Roof + 0.05f, z), V(x + side * 0.168f, Roof + 0.11f, z), 0.036f, 0.032f, Ink.Gold, 7);
                s.Ball(V(x + side * 0.15f, top + 0.05f, z), V(0.03f, 0.036f, 0.03f), Ink.Gold, -90, 7, 4);
            }
            s.Box(V(x, top, z), V(0.38f, 0.045f, 0.055f), Ink.Umber);
            s.Loft(14, Ink.Gold, new[] { new Ring(top - 0.31f, 0.118f, 0.118f, 0.118f, z, 0, 0, 0, x), new Ring(top - 0.295f, 0.112f, 0.112f, 0.112f, z, 0.05f, 0, 0, x), new Ring(top - 0.24f, 0.085f, 0.085f, 0.085f, z, 0, 0, 0, x), new Ring(top - 0.15f, 0.07f, 0.07f, 0.07f, z, 0, 0, 0, x), new Ring(top - 0.09f, 0.058f, 0.058f, 0.058f, z, 0, 0, 0, x), new Ring(top - 0.06f, 0.024f, 0.024f, 0.024f, z, 0, 0, 0, x), new Ring(top - 0.02f, 0.014f, 0.014f, 0.014f, z, 0, 0, 0, x) }, true);
            s.Rod(V(x, top - 0.18f, z), V(x + 0.012f, top - 0.33f, z), 0.008f, 0.01f, Ink.Iron, 5);
            s.Ball(V(x + 0.012f, top - 0.335f, z), V(0.024f, 0.024f, 0.024f), Ink.Iron, -90, 7, 4);
            s.Tube(Ink.Rope, 4, new[] { V(x + 0.012f, top - 0.35f, z), V(x + 0.08f, Roof + 0.08f, z + 0.18f), V(0.92f, Roof - 0.3f, 1.43f), V(0.93f, Roof - 0.55f, 1.46f) }, new[] { 0.006f, 0.006f, 0.006f, 0.008f }); // for the coachman's hand
        }

        /// Under the floor between the wheels, one on each side: leather chests with iron bands and a red cross on linen.
        static void Chest(Shape s)
        {
            for (int side = -1; side <= 1; side += 2)
            {
                float x = side * 0.84f, y = 0.585f, z = 0.08f;
                s.Box(V(x, y, z), V(0.27f, 0.3f, 0.84f), Ink.Umber, null, side * 0.02f);
                s.Box(V(x, y + 0.17f, z), V(0.285f, 0.05f, 0.86f), Ink.Leather, null, 0.05f, 0.94f);
                foreach (float off in new[] { -0.33f, 0.33f }) { s.Box(V(x, y + 0.01f, z + off), V(0.292f, 0.37f, 0.05f), Ink.Iron); s.Rod(V(x, y + 0.16f, z + off), V(x, CartBody.Floor - 0.06f, z + off), 0.014f, 0.014f, Ink.Iron, 5); }
                float face = x + side * 0.137f;
                s.Box(V(face, y - 0.005f, z), V(0.012f, 0.23f, 0.26f), Ink.White);
                s.Box(V(face + side * 0.006f, y - 0.005f, z), V(0.012f, 0.17f, 0.055f), Ink.Crimson); s.Box(V(face + side * 0.006f, y - 0.005f, z), V(0.012f, 0.055f, 0.17f), Ink.Crimson);
                // Bottles in loops of leather at both ends.
                foreach (float off in new[] { -0.22f, 0.22f }) { s.Rod(V(face + side * 0.012f, y - 0.09f, z + off), V(face + side * 0.012f, y + 0.01f, z + off), 0.024f, 0.022f, off < 0 ? Ink.Sapphire : Ink.Ruby, 7); s.Rod(V(face + side * 0.012f, y + 0.01f, z + off), V(face + side * 0.012f, y + 0.05f, z + off), 0.01f, 0.011f, Ink.Wood, 6); s.Box(V(face + side * 0.014f, y - 0.03f, z + off), V(0.052f, 0.02f, 0.07f), Ink.Leather); }
            }
        }
    }
}
