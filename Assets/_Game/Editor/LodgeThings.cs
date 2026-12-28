using System.Collections.Generic;
using UnityEngine;

namespace ProtectTheKing.EditorTools
{
    using Deed = ProtectTheKing.HouseDeed;
    using Haunt = ProtectTheKing.HouseHaunt;

    /// Everything that can stand in a room: tables, beds, shelves, fires, tools. Drawn from the shared palette, with the light of the room's own lamps painted on.
    sealed class Room
    {
        public const float Deep = 5.95f, Walk = 4.55f; // from the wall to the front; from Walk on it stays free to pass

        public readonly Shape s = new Shape(true) { Flat = true };
        public float W, H = 4.1f, X0, X1, B; // whole width and height; what may be furnished: from X0 to X1, and from B towards the front
        public bool Stairs, Upper;
        public System.Random dice;
        public int n;
        public Haunt haunt;
        public Vector3 food;
        public readonly List<float> chimneys = new List<float>();
        public Color ambient = new Color(0.2f, 0.175f, 0.15f);
        public readonly List<(Vector3 at, Color colour, float strong, float reach, float fire)> lamps = new List<(Vector3, Color, float, float, float)>();
        public readonly List<(Vector3 middle, Vector3 size, Quaternion turn)> solid = new List<(Vector3, Vector3, Quaternion)>();
        public readonly List<HouseLife.Seat> seats = new List<HouseLife.Seat>();
        public readonly List<Bounds> sleepers = new List<Bounds>();

        public static readonly Color Warm = new Color(1, 0.62f, 0.3f), Fire = new Color(1, 0.45f, 0.17f), Candle = new Color(1, 0.76f, 0.46f), Cold = new Color(0.45f, 0.62f, 1), Green = new Color(0.4f, 1, 0.45f), Violet = new Color(0.75f, 0.42f, 1), Rose = new Color(1, 0.4f, 0.42f);

        public static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
        public static Quaternion Yaw(float a) => Quaternion.Euler(0, a, 0);
        public float R(float a, float b) => a + (float)dice.NextDouble() * (b - a);
        public T Pick<T>(params T[] some) => some[dice.Next(some.Length)];
        public float Odd() => (n++ * 37 % 11 - 5) * 0.012f;
        public Ink Plank() => n * 7 % 5 == 1 ? Ink.Bark : n * 5 % 13 == 2 ? Ink.Umber : Ink.Wood;
        public float Mid => (X0 + X1) / 2;
        public float Zc => (B + Walk) / 2;

        public void Lamp(Vector3 at, Color colour, float strong, float reach = 6.5f, float fire = 0.5f) => lamps.Add((at, colour, strong, reach, fire));
        public void Hard(Vector3 middle, Vector3 size, Quaternion? turn = null) => solid.Add((middle, size, turn ?? Quaternion.identity));
        public void Who(Deed deed, Role role, float x, float z, float yaw, float high = 0, Held held = Held.None, Vector3? other = null, float y = 0) =>
            seats.Add(new HouseLife.Seat { deed = deed, role = role, at = V(x, y, z), yaw = yaw, high = high, held = held, other = other ?? Vector3.zero, number = (short)seats.Count });

        public void Box(float x, float y, float z, float w, float h, float d, Ink ink, float yaw = 0, float shade = 0) => s.Box(V(x, y, z), V(w, h, d), ink, Yaw(yaw), shade + Odd());
        /// The same as seen from a thing that stands at a place and is turned.
        void On(Vector3 at, float yaw, float x, float y, float z, float w, float h, float d, Ink ink, float shade = 0) { var t = Yaw(yaw); s.Box(at + t * V(x, y, z), V(w, h, d), ink, t, shade + Odd()); }

        // ---- Furniture

        public void Table(float x, float z, float w, float d, float yaw = 0, float high = 0.74f, Ink? cloth = null)
        {
            var at = V(x, 0, z);
            int boards = Mathf.Max(2, Mathf.RoundToInt(d / 0.28f));
            for (int i = 0; i < boards; i++) On(at, yaw, 0, high - 0.03f, (i + 0.5f) / boards * d - d / 2, w + Odd(), 0.06f, d / boards - 0.012f, cloth.HasValue && i > 0 && i < boards - 1 ? cloth.Value : Plank());
            foreach (int a in new[] { -1, 1 }) { foreach (int b in new[] { -1, 1 }) On(at, yaw, a * (w / 2 - 0.14f), high / 2 - 0.03f, b * (d / 2 - 0.1f), 0.09f, high - 0.06f, 0.09f, Ink.Bark); On(at, yaw, a * (w / 2 - 0.14f), 0.16f, 0, 0.06f, 0.07f, d - 0.24f, Ink.Umber); }
            Hard(at + Vector3.up * high / 2, V(w, high, d), Yaw(yaw));
        }

        public void Bench(float x, float z, float w, float yaw = 0)
        {
            var at = V(x, 0, z);
            On(at, yaw, 0, 0.43f, 0, w, 0.06f, 0.32f, Plank());
            foreach (int a in new[] { -1, 1 }) On(at, yaw, a * (w / 2 - 0.16f), 0.2f, 0, 0.07f, 0.4f, 0.28f, Ink.Bark);
            Hard(at + Vector3.up * 0.23f, V(w, 0.46f, 0.3f), Yaw(yaw));
        }

        public void Stool(float x, float z, float high = 0.46f)
        {
            s.Rod(V(x, high - 0.06f, z), V(x, high, z), 0.19f, 0.19f, Plank(), 8, Odd());
            for (int i = 0; i < 3; i++) { var way = Yaw(i * 120 + x * 50) * Vector3.forward; s.Rod(V(x, 0, z) + way * 0.18f, V(x, high - 0.05f, z) + way * 0.1f, 0.022f, 0.025f, Ink.Bark, 5); }
        }

        /// yaw: where he looks who sits on it.
        public void Chair(float x, float z, float yaw, Ink seat = Ink.Wood, bool arms = false, float size = 1)
        {
            var at = V(x, 0, z);
            On(at, yaw, 0, 0.43f, 0, 0.46f * size, 0.06f, 0.44f, seat);
            foreach (int a in new[] { -1, 1 })
            {
                On(at, yaw, a * 0.2f * size, 0.2f, 0.18f, 0.05f, 0.42f, 0.05f, Ink.Bark); On(at, yaw, a * 0.2f * size, 0.52f, -0.2f, 0.05f, 1.04f, 0.05f, Ink.Bark);
                if (arms) { On(at, yaw, a * 0.24f * size, 0.68f, 0, 0.06f, 0.05f, 0.44f, Ink.Umber); On(at, yaw, a * 0.24f * size, 0.56f, 0.18f, 0.05f, 0.24f, 0.05f, Ink.Bark); }
            }
            for (int i = 0; i < 2; i++) On(at, yaw, 0, 0.68f + i * 0.24f, -0.21f, 0.4f * size, 0.13f, 0.035f, arms ? seat : Ink.Wood);
            Hard(at + Yaw(yaw) * V(0, 0.5f, -0.05f), V(0.44f * size, 1, 0.42f), Yaw(yaw));
        }

        public void Bowl(float x, float y, float z, Ink inside = Ink.Rust) { s.Rod(V(x, y, z), V(x, y + 0.06f, z), 0.06f, 0.1f, Ink.Umber, 8); s.Rod(V(x, y + 0.045f, z), V(x, y + 0.062f, z), 0.088f, 0.088f, inside, 8, 0.05f); }
        public void Loaf(float x, float y, float z, float yaw) => s.Ball(V(x, y + 0.03f, z), V(0.09f, 0.07f, 0.15f), Ink.Leather, -20, 8, 4, 0.12f + Odd(), Yaw(yaw));
        public void Mug(float x, float y, float z) { s.Rod(V(x, y, z), V(x, y + 0.13f, z), 0.05f, 0.046f, Ink.Wood, 7); s.Rod(V(x, y + 0.13f, z), V(x, y + 0.137f, z), 0.043f, 0.03f, Ink.White, 7); }
        public void Jug(float x, float y, float z, Ink ink = Ink.Rust) { s.At(V(x, y, z)); s.Loft(9, ink, new[] { new Ring(0, 0.06f), new Ring(0.09f, 0.1f), new Ring(0.18f, 0.08f), new Ring(0.24f, 0.045f), new Ring(0.29f, 0.06f), new Ring(0.27f, 0.02f) }); s.AtFeet(); s.Box(V(x + 0.1f, y + 0.18f, z), V(0.02f, 0.14f, 0.025f), ink); }
        public void Cheese(float x, float y, float z) { s.Rod(V(x, y, z), V(x, y + 0.09f, z), 0.14f, 0.14f, Ink.Gold, 10, 0.05f); s.Box(V(x + 0.09f, y + 0.05f, z + 0.09f), V(0.13f, 0.1f, 0.02f), Ink.Straw, Yaw(45)); }
        public void Roast(float x, float y, float z) { s.Rod(V(x, y, z), V(x, y + 0.02f, z), 0.24f, 0.26f, Ink.Steel, 12); s.Ball(V(x, y + 0.1f, z), V(0.15f, 0.11f, 0.19f), Ink.Rust, -40, 9, 5, 0.1f); foreach (int a in new[] { -1, 1 }) { s.Rod(V(x + a * 0.1f, y + 0.09f, z + 0.12f), V(x + a * 0.13f, y + 0.17f, z + 0.25f), 0.045f, 0.018f, Ink.Rust, 6, 0.1f); s.Ball(V(x + a * 0.13f, y + 0.18f, z + 0.26f), Vector3.one * 0.022f, Ink.Bone, -90, 5, 3); } for (int i = 0; i < 6; i++) s.Ball(V(x, y + 0.04f, z) + Yaw(i * 60 + 20) * V(0, 0, 0.2f), Vector3.one * 0.035f, i % 2 == 0 ? Ink.Moss : Ink.Crimson, -90, 5, 3); }
        public void Fruit(float x, float y, float z) { s.Rod(V(x, y, z), V(x, y + 0.07f, z), 0.09f, 0.17f, Ink.Wood, 9); for (int i = 0; i < 6; i++) s.Ball(V(x, y + 0.09f + (i == 5 ? 0.06f : 0), z) + Yaw(i * 72) * V(0, 0, i == 5 ? 0 : 0.085f), Vector3.one * 0.052f, i % 3 == 0 ? Ink.Gold : i % 3 == 1 ? Ink.Crimson : Ink.Moss, -90, 6, 4, 0.05f); }

        public void Candles(float x, float y, float z, float strong = 0.55f, bool lamp = true)
        {
            for (int i = 0; i < 3; i++) { float h = 0.1f + i * 0.05f; var at = V(x, y, z) + Yaw(i * 120 + x * 90) * V(0, 0, 0.045f); s.Rod(at, at + Vector3.up * h, 0.02f, 0.018f, Ink.Bone, 6, 0.1f); Flame(at + Vector3.up * (h + 0.035f), 0.02f); }
            s.Rod(V(x, y, z), V(x, y + 0.012f, z), 0.1f, 0.1f, Ink.Iron, 8);
            if (lamp) Lamp(V(x, y + 0.35f, z), Candle, strong, 4.2f, 0.35f);
        }
        public void Flame(Vector3 at, float size) { s.Ball(at, V(size * 0.6f, size * 1.5f, size * 0.6f), Ink.EmberGlow, -90, 5, 4, 0.2f); }

        public void Lay(float x, float z, float w, float d, int seatsEach, float yaw = 0, bool feast = true)
        {
            // Bowls before the seats, the dishes in the middle.
            var t = Yaw(yaw); var at = V(x, 0.74f, z);
            void P(System.Action<float, float, float> what, float a, float b) { var p = at + t * V(a, 0, b); what(p.x, p.y, p.z); }
            for (int i = 0; i < seatsEach; i++)
                foreach (int side in new[] { -1, 1 }) { float a = ((i + 0.5f) / seatsEach - 0.5f) * w; P((px, py, pz) => Bowl(px, py, pz, Pick(Ink.Rust, Ink.Gold, Ink.Leather)), a - side * 0.02f, side * (d / 2 - 0.17f)); if (n++ % 3 == 0) P(Mug, a + 0.2f, side * (d / 2 - 0.2f)); }
            int many = Mathf.Max(2, Mathf.FloorToInt(w / 0.6f));
            for (int i = 0; i < many; i++)
            {
                float a = ((i + 0.5f) / many - 0.5f) * (w - 0.3f), b = Odd();
                switch ((i + dice.Next(2) * 3) % 6) { case 0: P((px, py, pz) => Loaf(px, py, pz, R(0, 180)), a, b); break; case 1: P(feast ? Roast : (System.Action<float, float, float>)Fruit, a, b); break; case 2: P((px, py, pz) => Jug(px, py, pz), a, b); break; case 3: P((px, py, pz) => Candles(px, py, pz), a, b); break; case 4: P(Cheese, a, b); break; default: P(Fruit, a, b); break; }
            }
            food = at;
        }

        /// A table with people on both sides. deeds are given round the table.
        public void Meal(float x, float z, float w, float yaw, float d, Ink? cloth, bool feast, params (Deed deed, Role role)[] folk)
        {
            int each = Mathf.Max(1, folk.Length / 2);
            Table(x, z, w, d, yaw, 0.74f, cloth); Lay(x, z, w, d, each, yaw, feast);
            var t = Yaw(yaw);
            foreach (int side in new[] { -1, 1 })
            {
                var bench = V(x, 0, z) + t * V(0, 0, side * (d / 2 + 0.3f)); Bench(bench.x, bench.z, w - 0.05f, yaw);
                for (int i = 0; i < each; i++)
                {
                    int k = (side + 1) / 2 * each + i; if (k >= folk.Length) continue;
                    var p = V(x, 0, z) + t * V(((i + 0.5f) / each - 0.5f) * w, 0, side * (d / 2 + 0.3f));
                    Who(folk[k].deed, folk[k].role, p.x, p.z, yaw + (side < 0 ? 0 : 180), 0.46f, folk[k].deed == Deed.Bread ? Held.Bread : Held.None);
                }
            }
        }

        /// Against a wall: its back at the place, open towards yaw.
        public void Shelf(float x, float z, float w, float high, float yaw, string of)
        {
            var at = V(x, 0, z);
            const float d = 0.36f;
            On(at, yaw, 0, high / 2, 0.02f, w, high, 0.03f, Ink.Umber, -0.1f);
            foreach (int a in new[] { -1, 1 }) On(at, yaw, a * (w / 2 - 0.025f), high / 2, d / 2, 0.05f, high, d, Ink.Bark);
            int rows = Mathf.Max(2, Mathf.RoundToInt(high / 0.46f));
            var t = Yaw(yaw);
            for (int j = 0; j <= rows; j++)
            {
                float y = 0.05f + j * (high - 0.07f) / rows;
                On(at, yaw, 0, y, d / 2, w - 0.06f, 0.035f, d, Plank());
                if (j == rows) break;
                float room = (high - 0.07f) / rows - 0.05f;
                for (float a = -w / 2 + 0.1f; a < w / 2 - 0.1f;)
                {
                    var p = at + t * V(a, y + 0.02f, d * 0.55f);
                    if (dice.NextDouble() < 0.12) { a += 0.16f; continue; }
                    switch (of)
                    {
                        case "books": { float thick = R(0.035f, 0.07f), tall = Mathf.Min(room, R(0.22f, 0.33f)); On(at, yaw, a + thick / 2, y + 0.02f + tall / 2, d * 0.5f, thick * 0.92f, tall, 0.22f, Pick(Ink.Crimson, Ink.DeepBlue, Ink.Moss, Ink.Leather, Ink.Violet, Ink.Umber, Ink.Bone)); a += thick; break; }
                        case "pots": s.At(p + Vector3.zero); s.Loft(8, Pick(Ink.Rust, Ink.Cloth, Ink.DeepBlue, Ink.Leather), new[] { new Ring(0, 0.055f), new Ring(0.09f, 0.095f), new Ring(0.17f, 0.075f), new Ring(0.21f, 0.05f), new Ring(0.23f, 0.06f), new Ring(0.22f, 0.02f) }); s.AtFeet(); a += 0.24f; break;
                        case "flasks": { var ink = Pick(Ink.SapGlow, Ink.GhostGlow, Ink.Crimson, Ink.Violet, Ink.Blue, Ink.EmberGlow); s.Ball(p + Vector3.up * 0.065f, Vector3.one * 0.065f, ink, -90, 7, 5, -0.25f); s.Rod(p + Vector3.up * 0.11f, p + Vector3.up * 0.2f, 0.022f, 0.026f, Ink.Pale, 6); a += 0.19f; break; }
                        case "bread": s.Ball(p + Vector3.up * 0.03f, V(0.09f, 0.075f, 0.13f), Ink.Leather, -20, 7, 4, 0.12f + Odd(), t); a += 0.21f; break;
                        case "cloth": { float wide = R(0.16f, 0.26f), tall = Mathf.Min(room, R(0.12f, 0.3f)); On(at, yaw, a + wide / 2, y + 0.02f + tall / 2, d * 0.5f, wide * 0.94f, tall, 0.28f, Pick(Ink.Crimson, Ink.Blue, Ink.Moss, Ink.White, Ink.Violet, Ink.Gold)); a += wide; break; }
                        case "cheese": s.Rod(p, p + Vector3.up * 0.11f, 0.12f, 0.12f, Pick(Ink.Gold, Ink.Straw, Ink.Crimson), 9); a += 0.28f; break;
                        default: { float size = R(0.12f, 0.2f); On(at, yaw, a + size / 2, y + 0.02f + size / 2, d * 0.5f, size * 0.95f, size, 0.2f, Pick(Ink.Wood, Ink.Leather, Ink.Iron, Ink.Sack)); a += size + 0.04f; break; }
                    }
                }
            }
            Hard(at + t * V(0, high / 2, d / 2), V(w, high, d), t);
        }

        public void Barrel(float x, float z, float k = 1, bool lies = false, float yaw = 0, float y = 0)
        {
            var turn = lies ? Yaw(yaw) * Quaternion.Euler(90, 0, 0) : Yaw(yaw);
            s.At(V(x, y + (lies ? 0.36f * k : 0), z) - (lies ? turn * V(0, 0.45f * k, 0) : Vector3.zero), turn);
            s.Loft(10, Plank(), new[] { new Ring(0, 0.02f), new Ring(0, 0.27f * k), new Ring(0.25f * k, 0.35f * k), new Ring(0.6f * k, 0.36f * k), new Ring(0.9f * k, 0.27f * k), new Ring(0.88f * k, 0.02f) });
            foreach (float h in new[] { 0.15f, 0.7f }) s.Loft(10, Ink.Iron, new[] { new Ring(h * k, 0.33f * k), new Ring((h + 0.07f) * k, 0.345f * k) }, true);
            s.AtFeet();
            Hard(V(x, y + 0.42f * k, z), V(0.62f * k, 0.84f * k, 0.62f * k), Yaw(yaw));
        }
        public void Crate(float x, float z, float k, float yaw = 0, float y = 0)
        {
            var at = V(x, y, z);
            On(at, yaw, 0, k / 2, 0, k, k, k, Ink.Wood); foreach (float h in new[] { 0.07f, 0.93f }) foreach (float a in new[] { -0.47f, 0.47f }) { On(at, yaw, 0, h * k, a * k, 1.03f * k, 0.09f * k, 0.09f * k, Ink.Bark); On(at, yaw, a * k, h * k, 0, 0.09f * k, 0.09f * k, 1.03f * k, Ink.Bark); }
            Hard(at + Vector3.up * k / 2, Vector3.one * k, Yaw(yaw));
        }
        public void Sack(float x, float z, float k = 1, Ink ink = Ink.Sack, float y = 0) { s.At(V(x, y, z), Yaw(x * 77)); s.Loft(9, ink, new[] { new Ring(0, 0.2f * k, 0.17f * k, 0.17f * k), new Ring(0.18f * k, 0.27f * k, 0.22f * k, 0.22f * k), new Ring(0.42f * k, 0.2f * k, 0.17f * k, 0.17f * k), new Ring(0.55f * k, 0.07f * k), new Ring(0.64f * k, 0.12f * k), new Ring(0.62f * k, 0.02f) }); s.AtFeet(); s.Rod(V(x, y + 0.53f * k, z), V(x, y + 0.57f * k, z), 0.08f * k, 0.08f * k, Ink.Rope, 7); }
        public void Basket(float x, float z, Ink of, float y = 0, float k = 1) { s.Rod(V(x, y, z), V(x, y + 0.24f * k, z), 0.17f * k, 0.24f * k, Ink.Straw, 10, Odd()); s.Rod(V(x, y + 0.22f * k, z), V(x, y + 0.27f * k, z), 0.25f * k, 0.25f * k, Ink.Rope, 10); for (int i = 0; i < 9; i++) s.Ball(V(x, y + (i == 8 ? 0.33f : 0.27f) * k, z) + Yaw(i * 137) * V(0, 0, i == 8 ? 0 : (0.05f + i * 0.016f) * k), Vector3.one * 0.07f * k, of, -90, 6, 4, Odd()); }

        /// A great fireplace at the back wall.
        public void Hearth(float x, float w = 1.9f, bool pot = false, float strong = 1.7f)
        {
            float z = B;
            chimneys.Add(x);
            for (int j = 0; j < 6; j++) foreach (int a in new[] { -1, 1 }) s.Box(V(x + a * (w / 2 - 0.13f), 0.13f + j * 0.25f, z + 0.38f), V(0.3f + Odd(), 0.245f, 0.74f + Odd()), j % 3 == 1 ? Ink.Grey : Ink.Cloth, null, Odd());
            s.Box(V(x, 1.58f, z + 0.42f), V(w + 0.24f, 0.2f, 0.94f), Ink.Bark, null, 0.02f);
            for (int j = 0; j < 7; j++) { float k = 1 - j / 7f; float y = 1.72f + j * (H - 1.7f) / 7; s.Box(V(x, y + (H - 1.7f) / 14 - 0.04f, z + 0.12f + 0.22f * k), V(0.7f + (w - 0.6f) * k, (H - 1.7f) / 7, 0.24f + 0.44f * k), j % 2 == 0 ? Ink.Cloth : Ink.Grey, null, Odd() - 0.05f); }
            s.Box(V(x, 0.8f, z + 0.03f), V(w - 0.4f, 1.6f, 0.05f), Ink.Black);
            s.Box(V(x, 0.04f, z + 0.55f), V(w + 0.3f, 0.09f, 1.15f), Ink.Cloth, null, -0.05f);
            for (int i = 0; i < 4; i++) s.Rod(V(x - 0.38f + i * 0.09f, 0.14f + i % 2 * 0.1f, z + 0.28f + i * 0.05f), V(x + 0.35f - i * 0.06f, 0.15f + i % 2 * 0.1f, z + 0.45f - i * 0.05f), 0.07f, 0.06f, Ink.Bark, 6);
            for (int i = 0; i < 6; i++) Flame(V(x - 0.3f + i * 0.12f, 0.32f + i * 2 % 3 * 0.07f, z + 0.36f + i % 2 * 0.07f), 0.13f + i * 2 % 3 * 0.03f);
            for (int i = 0; i < 4; i++) { s.Box(V(x - w * 0.36f + i * w * 0.24f, 1.68f + 0.1f, z + 0.62f), V(0.1f, 0.2f, 0.1f), Pick(Ink.Rust, Ink.Steel, Ink.DeepBlue)); }
            if (pot) { s.Rod(V(x, 1.5f, z + 0.42f), V(x, 0.98f, z + 0.42f), 0.012f, 0.012f, Ink.Iron, 4); Kettle(V(x, 0.62f, z + 0.42f), 0.27f, Ink.Rust); }
            Lamp(V(x, 0.75f, z + 0.95f), Fire, strong, 7.5f, 1);
            Hard(V(x, 1, z + 0.38f), V(w + 0.2f, 2, 0.8f));
        }
        public void Kettle(Vector3 at, float r, Ink soup) { s.At(at); s.Loft(11, Ink.Iron, new[] { new Ring(0, 0.05f), new Ring(0.06f, r * 0.75f), new Ring(r * 0.8f, r), new Ring(r * 1.25f, r * 0.86f), new Ring(r * 1.35f, r * 0.95f), new Ring(r * 1.2f, r * 0.8f) }); s.AtFeet(); s.Rod(at + Vector3.up * r * 1.12f, at + Vector3.up * r * 1.17f, r * 0.8f, r * 0.8f, soup, 10); }

        public void Bed(float x, float z, float yaw, Ink blanket, bool sleeps, float y = 0, Ink hair = Ink.Hair, float k = 1)
        {
            // The head lies at the end towards yaw.
            var at = V(x, y, z); var t = Yaw(yaw);
            float l = 2 * k, w = 0.92f * k;
            On(at, yaw, 0, 0.3f, 0, w, 0.1f, l, Ink.Wood); On(at, yaw, 0, 0.42f, 0, w - 0.08f, 0.16f, l - 0.08f, Ink.Straw);
            On(at, yaw, 0, 0.55f, l / 2, w + 0.06f, 0.95f, 0.07f, Ink.Umber); On(at, yaw, 0, 0.4f, -l / 2, w + 0.06f, 0.62f, 0.07f, Ink.Umber);
            foreach (int a in new[] { -1, 1 }) foreach (int b in new[] { -1, 1 }) On(at, yaw, a * w / 2, 0.15f, b * l / 2, 0.08f, 0.3f, 0.08f, Ink.Bark);
            s.Ball(at + t * V(0, 0.52f, l / 2 - 0.26f), V(0.3f, 0.09f, 0.17f), Ink.White, -90, 9, 5, 0, t);
            if (sleeps)
            {
                float side = n++ % 2 * 2 - 1;
                s.Ball(at + t * V(0.02f * side, 0.62f, l / 2 - 0.28f), V(0.1f, 0.105f, 0.12f), Pick(Ink.Skin, Ink.Tan), -90, 9, 6, 0.02f, t);
                s.Ball(at + t * V(0.02f * side, 0.625f, l / 2 - 0.235f), V(0.112f, 0.1f, 0.1f), hair, -90, 8, 5, 0, t);
                s.Ball(at + t * V(0, 0.5f, 0.2f), V(0.3f, 0.23f, 0.5f), blanket, -20, 11, 6, 0.02f, t);
                s.Ball(at + t * V(0.04f * side, 0.5f, -0.45f), V(0.24f, 0.15f, 0.52f), blanket, -20, 10, 5, 0, t);
                sleepers.Add(new Bounds(at + t * V(0, 0.72f, 0.2f), t * V(0.7f, 0.42f, 1) is var b2 ? V(Mathf.Abs(b2.x), 0.42f, Mathf.Abs(b2.z)) : Vector3.one));
            }
            On(at, yaw, 0, 0.51f, -0.28f, w - 0.02f, 0.06f, l * 0.68f, blanket); On(at, yaw, w / 2 - 0.01f, 0.4f, -0.28f, 0.03f, 0.24f, l * 0.68f, blanket, -0.06f); On(at, yaw, -w / 2 + 0.01f, 0.4f, -0.28f, 0.03f, 0.24f, l * 0.68f, blanket, -0.06f);
            On(at, yaw, 0, 0.545f, l * 0.06f, w - 0.02f, 0.03f, 0.16f, Ink.White);
            Hard(at + Vector3.up * 0.4f, V(w, 0.8f, l), t);
        }
        public void Bunk(float x, float z, float yaw, bool low, bool up)
        {
            Bed(x, z, yaw, Pick(Ink.Moss, Ink.DeepBlue, Ink.Cloth, Ink.DeepRed), low, 0, Pick(Ink.Hair, Ink.Black, Ink.Red)); Bed(x, z, yaw, Pick(Ink.Moss, Ink.DeepBlue, Ink.Cloth, Ink.DeepRed), up, 1.15f, Pick(Ink.Blond, Ink.Grey, Ink.Hair));
            var t = Yaw(yaw); foreach (int a in new[] { -1, 1 }) foreach (int b in new[] { -1, 1 }) { var p = V(x, 0.95f, z) + t * V(a * 0.48f, 0, b * 1.02f); s.Box(p, V(0.08f, 1.9f, 0.08f), Ink.Bark, t); }
            Hard(V(x, 1, z), V(0.95f, 2, 2), t);
        }

        public void Rug(float x, float z, float w, float d, Ink a, Ink b) { Box(x, 0.012f, z, w, 0.02f, d, a); Box(x, 0.018f, z, w - 0.3f, 0.02f, d - 0.3f, b); Box(x, 0.024f, z, w - 0.44f, 0.02f, d - 0.44f, a); for (int i = 0; i < 3; i++) Box(x + (i - 1) * (w - 0.8f) / 2.6f, 0.03f, z, 0.26f, 0.02f, 0.26f, b, 45); }
        public void Cloth(float x, float y, float w, float h, Ink ink, Ink sign, float? z = null)
        {
            float at = z ?? 0.05f;
            s.Rod(V(x - w / 2 - 0.08f, y, at + 0.02f), V(x + w / 2 + 0.08f, y, at + 0.02f), 0.025f, 0.025f, Ink.Gold, 6);
            for (int i = 0; i < 5; i++) s.Box(V(x, y - h * (i + 0.5f) / 5, at + 0.01f * Mathf.Sin(i * 1.7f + x)), V(w, h / 5 + 0.01f, 0.02f), ink, null, i % 2 * 0.03f);
            s.Box(V(x, y - h * 0.45f, at + 0.025f), V(w * 0.36f, w * 0.36f, 0.02f), sign, Quaternion.Euler(0, 0, 45)); s.Box(V(x, y - h * 0.45f, at + 0.032f), V(w * 0.16f, w * 0.16f, 0.02f), ink, Quaternion.Euler(0, 0, 45));
            foreach (int a in new[] { -1, 1 }) s.Box(V(x + a * w * 0.25f, y - h - 0.05f, at), V(w * 0.35f, w * 0.35f, 0.018f), ink, Quaternion.Euler(0, 0, 45));
        }
        public void Painting(float x, float y, float w, float h, float z = 0.04f)
        {
            s.Box(V(x, y, z), V(w + 0.12f, h + 0.12f, 0.05f), Ink.Gold); int kind = dice.Next(3);
            s.Box(V(x, y + h * 0.15f, z + 0.03f), V(w, h * 0.7f, 0.01f), kind == 0 ? Ink.DeepBlue : kind == 1 ? Ink.Umber : Ink.Rust); s.Box(V(x, y - h * 0.32f, z + 0.03f), V(w, h * 0.36f, 0.012f), kind == 1 ? Ink.DeepRed : Ink.Moss);
            if (kind == 1) { s.Ball(V(x, y + h * 0.14f, z + 0.03f), V(w * 0.15f, h * 0.17f, 0.02f), Ink.Skin, -90, 8, 5); s.Box(V(x, y - h * 0.22f, z + 0.035f), V(w * 0.5f, h * 0.4f, 0.015f), Ink.Crimson); }
            else { s.Ball(V(x + w * 0.24f, y + h * 0.3f, z + 0.03f), V(w * 0.08f, w * 0.08f, 0.015f), Ink.White, -90, 8, 5); s.Box(V(x - w * 0.15f, y - h * 0.02f, z + 0.035f), V(w * 0.18f, h * 0.4f, 0.012f), Ink.Cloth); }
        }
        public void Chandelier(float x, float z, float y, float strong = 1.25f, Color? colour = null)
        {
            s.Rod(V(x, H, z), V(x, y + 0.45f, z), 0.014f, 0.014f, Ink.Iron, 4);
            for (int i = 0; i < 8; i++)
            {
                var a = V(x, y, z) + Yaw(i * 45) * V(0, 0, 0.52f); var b = V(x, y, z) + Yaw(i * 45 + 45) * V(0, 0, 0.52f);
                s.Box((a + b) / 2, V(0.05f, 0.07f, (b - a).magnitude + 0.02f), Ink.Bark, Quaternion.LookRotation(b - a));
                if (i % 2 == 0) s.Rod(a, V(x, y + 0.47f, z), 0.009f, 0.009f, Ink.Iron, 4);
                s.Rod(a + Vector3.up * 0.03f, a + Vector3.up * 0.14f, 0.024f, 0.02f, Ink.Bone, 5); Flame(a + Vector3.up * 0.185f, 0.032f);
            }
            Lamp(V(x, y - 0.1f, z), colour ?? Candle, strong, 7.5f, 0.3f);
        }
        public void Torch(float x, float z, float yaw, float strong = 0.9f) { var t = Yaw(yaw); var at = V(x, 1.75f, z); s.Rod(at, at + t * V(0, 0.35f, 0.22f), 0.03f, 0.04f, Ink.Bark, 6); s.Rod(at + t * V(0, 0.3f, 0.19f), at + t * V(0, 0.38f, 0.24f), 0.06f, 0.07f, Ink.Iron, 7); Flame(at + t * V(0, 0.52f, 0.25f), 0.09f); Flame(at + t * V(0.03f, 0.47f, 0.26f), 0.07f); Lamp(at + t * V(0, 0.6f, 0.5f), Warm, strong, 6.5f, 0.8f); }
        public void Lantern(float x, float y, float z, Ink ink, Color colour, float strong = 0.7f) { s.Rod(V(x, y + 0.6f, z), V(x, y + 0.16f, z), 0.008f, 0.008f, Ink.Iron, 4); s.Ball(V(x, y, z), V(0.11f, 0.15f, 0.11f), ink, -90, 8, 6, 0.3f); s.Rod(V(x, y + 0.13f, z), V(x, y + 0.17f, z), 0.07f, 0.02f, Ink.Iron, 7); Lamp(V(x, y - 0.05f, z), colour, strong, 5, 0.2f); }

        public void Chest(float x, float z, float yaw, bool gold)
        {
            var at = V(x, 0, z); On(at, yaw, 0, 0.25f, 0, 0.9f, 0.48f, 0.52f, Ink.Wood); foreach (float a in new[] { -0.36f, 0, 0.36f }) On(at, yaw, a, 0.25f, 0, 0.07f, 0.5f, 0.55f, Ink.Iron);
            var t = Yaw(yaw);
            if (gold) { s.Box(at + t * V(0, 0.72f, -0.31f), V(0.9f, 0.5f, 0.1f), Ink.Wood, t * Quaternion.Euler(-12, 0, 0)); for (int i = 0; i < 26; i++) s.Ball(at + t * V(R(-0.38f, 0.38f), 0.49f + R(0, 0.07f), R(-0.2f, 0.2f)), V(0.045f, 0.018f, 0.045f), i % 9 == 0 ? Ink.Ruby : Ink.Gold, -90, 5, 3, 0.1f, Quaternion.Euler(R(-40, 40), 0, R(-40, 40))); }
            else { s.At(at + t * V(-0.45f, 0.48f, 0), t * Quaternion.Euler(0, 0, -90)); s.Loft(10, Ink.Wood, new[] { new Ring(0, 0.02f), new Ring(0, 0.16f, 0.27f, 0.27f), new Ring(0.9f, 0.16f, 0.27f, 0.27f), new Ring(0.9f, 0.02f) }); s.AtFeet(); On(at, yaw, 0, 0.47f, 0.28f, 0.12f, 0.14f, 0.03f, Ink.Gold); }
            Hard(at + Vector3.up * 0.3f, V(0.9f, 0.6f, 0.54f), t);
        }

        // ---- Tools and arms

        public void Rack(float x, float z, float w, float yaw)
        {
            var at = V(x, 0, z); var t = Yaw(yaw);
            foreach (float y in new[] { 0.55f, 1.3f }) On(at, yaw, 0, y, 0.05f, w, 0.09f, 0.1f, Ink.Bark);
            foreach (int a in new[] { -1, 1 }) On(at, yaw, a * w / 2, 0.75f, 0.05f, 0.09f, 1.5f, 0.12f, Ink.Umber);
            int many = Mathf.FloorToInt(w / 0.2f);
            for (int i = 0; i < many; i++)
            {
                float a = (i + 0.5f) / many * w - w / 2; int kind = (i + n) % 4; Vector3 foot = at + t * V(a, 0.05f, 0.2f), tip = at + t * V(a, kind == 0 ? 1.35f : 1.9f, 0.1f);
                if (kind == 0) { Vector3 way = (tip - foot).normalized; s.Rod(foot + way * 0.12f, foot + way * 0.95f, 0.012f, 0.03f, Ink.Steel, 4, 0.05f); s.Box(foot + way * 0.98f, V(0.2f, 0.035f, 0.045f), Ink.Gold, t); s.Rod(foot + way * 0.98f, foot + way * 1.18f, 0.02f, 0.02f, Ink.Leather, 6); }
                else { s.Rod(foot, tip, 0.018f, 0.016f, Ink.Wood, 5); if (kind == 1) s.Box(tip - t * V(0.09f, 0.12f, 0), V(0.2f, 0.26f, 0.025f), Ink.Steel, t); else s.Rod(tip, tip + (tip - foot).normalized * 0.26f, 0.04f, 0.002f, Ink.Steel, 4); }
            }
            Hard(at + t * V(0, 0.75f, 0.12f), V(w, 1.5f, 0.3f), t);
        }
        public void ShieldOn(float x, float y, Ink a, Ink b, float z = 0.06f) { s.At(V(x, y, z)); s.Board(new[] { new Vector2(-0.27f, 0.3f), new Vector2(0, 0.34f), new Vector2(0.27f, 0.3f), new Vector2(0.27f, 0), new Vector2(0.16f, -0.24f), new Vector2(0, -0.38f), new Vector2(-0.16f, -0.24f), new Vector2(-0.27f, 0) }, new Vector2(0.6f, 0.2f), Ink.Steel, a); s.AtFeet(); s.Box(V(x, y, z + 0.03f), V(0.07f, 0.5f, 0.02f), b); s.Box(V(x, y + 0.08f, z + 0.03f), V(0.42f, 0.07f, 0.02f), b); foreach (int side in new[] { -1, 1 }) s.Rod(V(x - side * 0.45f, y - 0.45f, z - 0.03f), V(x + side * 0.45f, y + 0.45f, z - 0.03f), 0.012f, 0.02f, Ink.Steel, 4); }
        public void Armour(float x, float z, float yaw)
        {
            s.Rod(V(x, 0, z), V(x, 1.5f, z), 0.04f, 0.035f, Ink.Bark, 6); for (int i = 0; i < 2; i++) s.Box(V(x, 0.03f, z), V(0.55f, 0.05f, 0.07f), Ink.Bark, Yaw(yaw + 45 + i * 90));
            s.At(V(x, 0.85f, z), Yaw(yaw)); s.Loft(12, Ink.Steel, new[] { new Ring(0, 0.17f, 0.13f, 0.12f), new Ring(0.16f, 0.16f, 0.13f, 0.11f), new Ring(0.4f, 0.2f, 0.17f, 0.13f), new Ring(0.55f, 0.17f, 0.11f, 0.11f), new Ring(0.6f, 0.07f) });
            s.Loft(10, Ink.Crimson, new[] { new Ring(-0.28f, 0.2f, 0.17f, 0.17f), new Ring(0.02f, 0.165f, 0.13f, 0.12f) }, true); s.AtFeet();
            foreach (int a in new[] { -1, 1 }) s.Ball(V(x, 1.36f, z) + Yaw(yaw) * V(a * 0.22f, 0, 0), V(0.09f, 0.08f, 0.09f), Ink.Steel, -30, 8, 4);
            s.Ball(V(x, 1.58f, z), V(0.11f, 0.15f, 0.125f), Ink.Steel, -50, 10, 6, 0.04f); s.Box(V(x, 1.57f, z) + Yaw(yaw) * V(0, 0, 0.12f), V(0.15f, 0.02f, 0.02f), Ink.Black, Yaw(yaw)); s.Ball(V(x, 1.77f, z) - Yaw(yaw) * V(0, 0, 0.05f), V(0.025f, 0.08f, 0.13f), Ink.Crimson, -90, 6, 4, 0, Yaw(yaw));
            Hard(V(x, 0.9f, z), V(0.45f, 1.8f, 0.4f));
        }
        public void Anvil(float x, float z, float yaw = 0) { s.Rod(V(x, 0, z), V(x, 0.45f, z), 0.24f, 0.21f, Ink.Bark, 9); On(V(x, 0, z), yaw, 0, 0.5f, 0, 0.24f, 0.1f, 0.18f, Ink.Iron); On(V(x, 0, z), yaw, 0, 0.64f, 0, 0.48f, 0.17f, 0.2f, Ink.Iron, 0.05f); s.Rod(V(x, 0.66f, z) + Yaw(yaw) * V(0.24f, 0, 0), V(x, 0.7f, z) + Yaw(yaw) * V(0.5f, 0, 0), 0.075f, 0.01f, Ink.Iron, 7); Hard(V(x, 0.36f, z), V(0.5f, 0.72f, 0.4f), Yaw(yaw)); }
        public void Wheel(Vector3 at, Quaternion turn, float r) { for (int i = 0; i < 12; i++) { var a = at + turn * Quaternion.Euler(0, 0, i * 30) * V(r, 0, 0); var b = at + turn * Quaternion.Euler(0, 0, i * 30 + 30) * V(r, 0, 0); s.Rod(a, b, 0.045f, 0.045f, Plank(), 5, Odd()); if (i % 2 == 0) s.Rod(at, a, 0.025f, 0.03f, Ink.Wood, 5); } s.Rod(at + turn * V(0, 0, -0.1f), at + turn * V(0, 0, 0.1f), 0.09f, 0.09f, Ink.Umber, 8); }
        public void Hay(float x, float z, float w, float h, float d) { s.Ball(V(x, 0, z), V(w / 2, h, d / 2), Ink.Straw, 0, 13, 6, 0, null); for (int i = 0; i < 26; i++) { var p = V(x + R(-0.5f, 0.5f) * w, R(0, 0.15f), z + R(-0.5f, 0.5f) * d); s.Rod(p, p + V(R(-0.3f, 0.3f), R(0.02f, 0.16f), R(-0.3f, 0.3f)), 0.012f, 0.006f, Ink.Straw, 3, 0.1f); } Hard(V(x, h * 0.4f, z), V(w * 0.8f, h * 0.8f, d * 0.8f)); }
        public void Easel(float x, float z, float yaw) { var t = Yaw(yaw); var at = V(x, 0, z); foreach (float a in new[] { -0.35f, 0.35f }) s.Rod(at + t * V(a, 0, 0.1f), at + t * V(a * 0.2f, 1.9f, -0.1f), 0.022f, 0.02f, Ink.Wood, 5); s.Rod(at + t * V(0, 0, -0.55f), at + t * V(0, 1.8f, -0.12f), 0.022f, 0.02f, Ink.Wood, 5); var tilt = t * Quaternion.Euler(-6, 0, 0); s.Box(at + t * V(0, 0.86f, 0.08f), V(0.8f, 0.05f, 0.09f), Ink.Bark, t); s.Box(at + t * V(0, 1.3f, 0.02f), V(0.78f, 0.82f, 0.03f), Ink.Bone, tilt); s.Box(at + t * V(0, 1.42f, 0.045f), V(0.7f, 0.5f, 0.01f), Ink.DeepBlue, tilt); s.Box(at + t * V(0, 1.06f, 0.075f), V(0.7f, 0.25f, 0.01f), Ink.Moss, tilt); s.Ball(at + t * V(0.18f, 1.52f, 0.045f), V(0.07f, 0.07f, 0.012f), Ink.Gold, -90, 8, 5, 0.1f, tilt); s.Box(at + t * V(-0.13f, 1.27f, 0.062f), V(0.13f, 0.32f, 0.01f), Ink.Cloth, tilt); Hard(at + Vector3.up * 0.9f, V(0.8f, 1.8f, 0.5f), t); }
        public void Tub(float x, float z, float r, Ink water, bool foam) { s.Rod(V(x, 0, z), V(x, 0.5f, z), r * 0.88f, r, Plank(), 13); foreach (float y in new[] { 0.1f, 0.38f }) s.Rod(V(x, y, z), V(x, y + 0.05f, z), r * 0.93f + y * 0.1f, r * 0.94f + y * 0.1f, Ink.Iron, 13); s.Rod(V(x, 0.44f, z), V(x, 0.505f, z), r * 0.92f, r * 0.92f, water, 13, 0.05f); if (foam) for (int i = 0; i < 9; i++) s.Ball(V(x, 0.5f, z) + Yaw(i * 137) * V(0, 0, 0.1f + i * 0.045f), Vector3.one * R(0.04f, 0.09f), Ink.White, 0, 6, 3, 0.1f); Hard(V(x, 0.25f, z), V(r * 1.8f, 0.5f, r * 1.8f)); }
        public void Line(float x0, float x1, float z, float y) { s.Rod(V(x0, y, z), V(x1, y, z), 0.01f, 0.01f, Ink.Rope, 4); for (float x = x0 + 0.35f; x < x1 - 0.3f; x += R(0.55f, 0.8f)) { float w = R(0.35f, 0.55f), h = R(0.5f, 0.95f); var ink = Pick(Ink.White, Ink.Bone, Ink.Crimson, Ink.Blue, Ink.White, Ink.Moss); s.Cloth(V(x, y, z), w, h, 4, 4, (u, v) => new Vector2(0, 0.05f * v * Mathf.Sin(u * 7 + x * 3)), (u, v) => (ink, -0.05f + 0.06f * Mathf.Sin(u * 9))); } }
        public void Scroll(float x, float y, float z, float w, float d, float yaw) { var t = Yaw(yaw); s.Box(V(x, y + 0.008f, z), V(w, 0.012f, d), Ink.Bone, t, 0.05f); for (int i = 0; i < 7; i++) s.Box(V(x, y + 0.017f, z) + t * V(R(-0.4f, 0.4f) * w, 0, R(-0.4f, 0.4f) * d), V(R(0.05f, 0.25f) * w, 0.006f, 0.02f), Pick(Ink.DeepBlue, Ink.Rust, Ink.Moss, Ink.Umber), Yaw(R(0, 180))); foreach (int a in new[] { -1, 1 }) s.Rod(V(x, y + 0.03f, z) + t * V(a * w / 2, 0, -d / 2), V(x, y + 0.03f, z) + t * V(a * w / 2, 0, d / 2), 0.025f, 0.025f, Ink.Bone, 6); }
        public void Herbs(float x0, float x1, float z) { float y = Mathf.Min(H - 0.35f, 3); s.Rod(V(x0, y, z), V(x1, y, z), 0.025f, 0.025f, Ink.Bark, 5); for (float x = x0 + 0.2f; x < x1; x += R(0.22f, 0.4f)) { if (n++ % 4 == 0) { s.Ball(V(x, y - 0.32f, z), V(0.08f, 0.2f, 0.08f), Ink.Rust, -90, 7, 5, 0.05f); s.Rod(V(x, y, z), V(x, y - 0.14f, z), 0.008f, 0.008f, Ink.Rope, 3); } else for (int i = 0; i < 4; i++) s.Rod(V(x, y - 0.04f, z), V(x, y - 0.42f, z) + Yaw(i * 90 + x * 40) * V(0, 0, 0.08f), 0.02f, 0.035f, n % 3 == 0 ? Ink.DeepMoss : Ink.Moss, 4, 0.05f); } }
        public void Globe(float x, float z) { s.Rod(V(x, 0, z), V(x, 0.62f, z), 0.16f, 0.03f, Ink.Umber, 8); s.Ball(V(x, 0.95f, z), Vector3.one * 0.3f, Ink.DeepBlue, -90, 13, 8, 0.05f); for (int i = 0; i < 6; i++) { var d = Quaternion.Euler(R(-50, 40), i * 60, 0) * Vector3.forward; s.Ball(V(x, 0.95f, z) + d * 0.21f, Vector3.one * 0.115f, Ink.Moss, -90, 7, 5, 0.05f); } for (int i = 0; i < 12; i++) { var a = Quaternion.Euler(23, 0, i * 30) * V(0.35f, 0, 0); var b = Quaternion.Euler(23, 0, i * 30 + 30) * V(0.35f, 0, 0); s.Rod(V(x, 0.95f, z) + a, V(x, 0.95f, z) + b, 0.014f, 0.014f, Ink.Gold, 4); } Hard(V(x, 0.6f, z), V(0.55f, 1.2f, 0.55f)); }
        public void Plant(float x, float z, float k = 1, float y = 0) { s.Rod(V(x, y, z), V(x, y + 0.3f * k, z), 0.13f * k, 0.18f * k, Ink.Rust, 9); for (int i = 0; i < 11; i++) { var way = Quaternion.Euler(-R(35, 80), i * 137, 0) * Vector3.forward; Vector3 from = V(x, y + 0.28f * k, z), to = from + way * R(0.3f, 0.55f) * k; s.Rod(from, to, 0.012f, 0.008f, Ink.DeepMoss, 3); s.Ball(to, V(0.09f, 0.04f, 0.12f) * k, i % 5 == 0 ? Ink.Crimson : Ink.Moss, -90, 5, 3, Odd(), Quaternion.LookRotation(way)); } }
        public void Cradle(float x, float z, float yaw) { var t = Yaw(yaw); var at = V(x, 0, z); foreach (int a in new[] { -1, 1 }) { On(at, yaw, a * 0.22f, 0.45f, 0, 0.04f, 0.3f, 0.8f, Ink.Wood); On(at, yaw, 0, 0.48f, a * 0.4f, 0.46f, 0.42f, 0.04f, Ink.Umber); for (int i = -3; i < 3; i++) s.Rod(at + t * V(i * 0.09f, 0.03f + i * i * 0.008f, a * 0.36f), at + t * V((i + 1) * 0.09f, 0.03f + (i + 1) * (i + 1) * 0.008f, a * 0.36f), 0.025f, 0.025f, Ink.Bark, 5); } On(at, yaw, 0, 0.32f, 0, 0.42f, 0.05f, 0.78f, Ink.Wood); s.Ball(at + t * V(0, 0.42f, -0.06f), V(0.17f, 0.15f, 0.29f), Ink.White, -30, 9, 5, 0, t); s.Ball(at + t * V(0, 0.5f, 0.24f), Vector3.one * 0.085f, Ink.Skin, -90, 8, 6, 0.05f); Hard(at + Vector3.up * 0.35f, V(0.5f, 0.7f, 0.84f), t); }
        public void Blocks(float x, float z) { for (int i = 0; i < 9; i++) { float a = i * 1.9f; int level = i < 5 ? 0 : i < 8 ? 1 : 2; Box(x + Mathf.Cos(a) * (0.28f - level * 0.12f), 0.06f + level * 0.12f, z + Mathf.Sin(a) * (0.28f - level * 0.12f), 0.12f, 0.12f, 0.12f, Pick(Ink.Crimson, Ink.Blue, Ink.Gold, Ink.Moss), a * 40); } }
        public void ToyHorse(float x, float z, float yaw, Ink ink) { var t = Yaw(yaw); var at = V(x, 0, z); foreach (int a in new[] { -1, 1 }) { for (int i = -3; i < 3; i++) s.Rod(at + t * V(a * 0.13f, 0.03f + i * i * 0.012f, i * 0.12f), at + t * V(a * 0.13f, 0.03f + (i + 1) * (i + 1) * 0.012f, (i + 1) * 0.12f), 0.022f, 0.022f, Ink.Bark, 5); foreach (int b in new[] { -1, 1 }) s.Rod(at + t * V(a * 0.12f, 0.07f, b * 0.2f), at + t * V(a * 0.07f, 0.4f, b * 0.17f), 0.025f, 0.035f, ink, 5); } s.Ball(at + t * V(0, 0.46f, 0), V(0.12f, 0.12f, 0.27f), ink, -90, 9, 6, 0, t); s.Rod(at + t * V(0, 0.5f, 0.2f), at + t * V(0, 0.76f, 0.33f), 0.07f, 0.05f, ink, 7); s.Ball(at + t * V(0, 0.77f, 0.42f), V(0.055f, 0.06f, 0.12f), ink, -90, 7, 5, 0, t); s.Box(at + t * V(0, 0.58f, -0.02f), V(0.2f, 0.04f, 0.2f), Ink.Crimson, t); }
        public void Loom(float x, float z, float yaw) { var t = Yaw(yaw); var at = V(x, 0, z); foreach (int a in new[] { -1, 1 }) { On(at, yaw, a * 0.75f, 0.9f, 0, 0.1f, 1.8f, 0.1f, Ink.Bark); On(at, yaw, a * 0.75f, 0.45f, 0.45f, 0.1f, 0.9f, 0.1f, Ink.Bark); On(at, yaw, a * 0.75f, 0.85f, 0.25f, 0.08f, 0.1f, 0.6f, Ink.Umber); } On(at, yaw, 0, 1.76f, 0, 1.6f, 0.1f, 0.12f, Ink.Wood); On(at, yaw, 0, 0.85f, 0.45f, 1.6f, 0.1f, 0.1f, Ink.Wood); for (int i = 0; i < 22; i++) s.Rod(at + t * V(-0.65f + i * 0.062f, 1.72f, 0.02f), at + t * V(-0.65f + i * 0.062f, 0.89f, 0.42f), 0.006f, 0.006f, i / 4 % 2 == 0 ? Ink.White : Ink.Crimson, 3, 0.1f); for (int i = 0; i < 6; i++) { float k = i / 6f; s.Box(at + t * V(0, 0.92f + k * 0.42f, 0.41f - k * 0.2f), V(1.34f, 0.085f, 0.012f), i % 3 == 0 ? Ink.Gold : i % 3 == 1 ? Ink.Crimson : Ink.DeepBlue, t * Quaternion.Euler(-26, 0, 0)); } Hard(at + t * V(0, 0.9f, 0.2f), V(1.65f, 1.8f, 0.6f), t); }
        public void Altar(float x, float z) { Box(x, 0.45f, z, 1.7f, 0.9f, 0.7f, Ink.Cloth); Box(x, 0.94f, z, 1.9f, 0.09f, 0.85f, Ink.Grey, 0, 0.05f); Box(x, 0.92f, z + 0.02f, 0.7f, 0.14f, 0.88f, Ink.Crimson); Box(x, 0.6f, z + 0.43f, 0.7f, 0.6f, 0.02f, Ink.Crimson); Box(x, 0.6f, z + 0.445f, 0.12f, 0.4f, 0.02f, Ink.Gold); foreach (int a in new[] { -1, 1 }) Candles(x + a * 0.65f, 0.985f, z, 0.8f); s.Rod(V(x, 0.98f, z), V(x, 1.06f, z), 0.09f, 0.03f, Ink.Gold, 8); s.Rod(V(x, 1.06f, z), V(x, 1.24f, z), 0.03f, 0.1f, Ink.Gold, 9); Hard(V(x, 0.5f, z), V(1.9f, 1, 0.85f)); }

        /// Coloured glass, lit from behind.
        public void Glass(float x, float y, float w, float h, float z = 0.04f) { Box(x, y, z - 0.01f, w + 0.2f, h + 0.2f, 0.05f, Ink.Cloth); int nx = 3, ny = 5; var inks = new[] { Ink.Crimson, Ink.Gold, Ink.Blue, Ink.Moss, Ink.Violet, Ink.Sapphire }; for (int j = 0; j < ny; j++) for (int i = 0; i < nx; i++) s.Box(V(x + (i - 1) * w / 3, y + (j - 2) * h / 5, z + 0.025f), V(w / 3 - 0.03f, h / 5 - 0.03f, 0.02f), inks[(i * 2 + j * 3 + (i == 1 && j == 2 ? 1 : 0)) % 6], null, 0.3f); Lamp(V(x, y, z + 0.7f), Color.Lerp(Violet, Candle, 0.4f), 0.8f, 5, 0); }
    }
}
