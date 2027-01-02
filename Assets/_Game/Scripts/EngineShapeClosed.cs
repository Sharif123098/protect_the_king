using System.Collections.Generic;
using UnityEngine;

namespace ProtectTheKing
{
    /// The second engine: the same wheels, rods and fire, but everything that is hot or turns has a casing of blue steel, and the cab is a small room with walls, a lined roof and glass on all sides.
    static partial class EngineShape
    {
        /// Whoever drives it stays inside and looks through the right front window, over the boiler and past the chimney.
        internal static readonly Vector3 Inside = V(0.45f, Deck + 1, 1.62f);
        const float Back = 1.02f, Front = 2.12f, Wall = 0.8f, Belt = 1.86f, Top = 2.74f; // the cab: its walls, and its windows from belt to top

        internal static Mesh ClosedHull(string name)
        {
            var s = new Shape(true) { Group = 1, Steely = true };
            Frame(s);
            FireBox(s);
            for (int side = -1; side <= 1; side += 2) Cylinder(s, side);
            Casing(s);
            Nose(s);
            Room(s);
            Comfort(s);
            return s.Finish(name, null);
        }

        // ---- Outside

        /// A smooth jacket around the boiler, with coils of copper that take the last warmth out of the steam: that is why it is quieter.
        static void Casing(Shape s)
        {
            s.Group = 20;
            s.Rod(V(0, High, 2.5f), V(0, High, 3.94f), Round + 0.025f, Round + 0.025f, Ink.DeepBlue, 24, -0.02f);
            foreach (float z in new[] { 2.56f, 2.9f, 3.24f, 3.58f, 3.9f }) s.Rod(V(0, High, z - 0.022f), V(0, High, z + 0.022f), Round + 0.042f, Round + 0.042f, Ink.Steel, 24);
            for (int i = 0; i < 5; i++) for (int k = -3; k <= 3; k++) { float a = k * 24 * Mathf.Deg2Rad, r = Round + 0.046f; s.Ball(V(Mathf.Sin(a) * r, High + Mathf.Cos(a) * r, 2.56f + i * 0.34f), V(0.011f, 0.009f, 0.011f), Ink.Gold, -90, 5, 3); }
            s.Group = 21;
            for (int side = -1; side <= 1; side += 2)
            {
                // Two long boxes beside the boiler cool the used steam; their sides are slats.
                float x = side * 0.5f;
                s.Box(V(x, 1.93f, 3.02f), V(0.2f, 0.16f, 0.84f), Ink.Steel, Quaternion.Euler(0, 0, -side * 14), -0.05f);
                for (int i = 0; i < 9; i++) s.Box(V(x + side * 0.1f, 1.915f, 2.66f + i * 0.09f), V(0.03f, 0.12f, 0.022f), Ink.Iron, Quaternion.Euler(0, 24 * side, -side * 14), i % 2 * 0.05f);
                var coil = new Vector3[13]; var thick = new float[13];
                for (int i = 0; i < 13; i++) { float a = i * Mathf.PI / 2; coil[i] = V(side * (0.47f + 0.035f * Mathf.Sin(a)), 1.66f + 0.045f * Mathf.Cos(a), 2.6f + i * 0.1f); thick[i] = 0.018f; }
                s.Tube(Ink.Rust, 6, coil, thick, 0.12f);
                // A skirt over the rods, open below so that one still sees them work.
                s.Box(V(side * 0.92f, 1.62f, 2.94f), V(0.03f, 0.1f, 1.5f), Ink.DeepBlue, null, 0.02f);
                s.Box(V(side * 0.94f, 1.57f, 2.94f), V(0.022f, 0.022f, 1.5f), Ink.Gold);
                for (int i = -2; i <= 2; i++)
                {
                    var turn = Quaternion.Euler(i * 20, 0, 0);
                    Vector3 at = V(side * 0.77f, Driver.y, Driver.z) + turn * V(0, Big + 0.07f, 0);
                    s.Box(at, V(0.24f, 0.03f, 0.285f), Ink.DeepBlue, turn, (i + 2) % 2 * 0.03f);
                    s.Box(at + V(side * 0.12f, 0, 0), V(0.018f, 0.05f, 0.288f), Ink.Steel, turn);
                }
            }
            // The chimney is short and wide below, with a cap against sparks; a valve beside it that opens before anything can burst.
            s.Group = 22;
            float z0 = Chimney.z;
            s.Loft(18, Ink.DeepBlue, new[] { new Ring(1.88f, 0.21f, 0.23f, 0.23f, z0), new Ring(2, 0.15f, 0.17f, 0.17f, z0), new Ring(2.5f, 0.12f, 0.135f, 0.135f, z0), new Ring(3.06f, 0.11f, 0.12f, 0.12f, z0) });
            s.Loft(18, Ink.Steel, new[] { new Ring(3.02f, 0.125f, 0.135f, 0.135f, z0), new Ring(3.12f, 0.165f, 0.175f, 0.175f, z0), new Ring(3.24f, 0.165f, 0.175f, 0.175f, z0), new Ring(3.33f, 0.1f, 0.11f, 0.11f, z0), new Ring(3.35f, 0.07f, 0.07f, 0.07f, z0, -0.5f) });
            foreach (float y in new[] { 2.04f, 2.52f, 2.98f }) s.Loft(18, Ink.Gold, new[] { new Ring(y - 0.02f, 0.13f, 0.145f, 0.145f, z0), new Ring(y, 0.157f - (y - 2) * 0.02f, 0.172f - (y - 2) * 0.02f, 0.172f - (y - 2) * 0.02f, z0), new Ring(y + 0.02f, 0.13f, 0.145f, 0.145f, z0) });
            const float dome = 2.86f;
            s.Loft(16, Ink.Gold, new[] { new Ring(1.9f, 0.17f, 0.17f, 0.17f, dome), new Ring(1.96f, 0.13f, 0.13f, 0.13f, dome), new Ring(2.06f, 0.125f, 0.125f, 0.125f, dome), new Ring(2.13f, 0.08f, 0.08f, 0.08f, dome), new Ring(2.16f, 0.01f, 0.01f, 0.01f, dome) });
            foreach (float x in new[] { -0.07f, 0.07f }) { s.Rod(V(x, 1.92f, 3.3f), V(x, 2.1f, 3.3f), 0.02f, 0.02f, Ink.Gold, 7); s.Rod(V(x, 2.1f, 3.3f), V(x, 2.17f, 3.3f), 0.034f, 0.028f, Ink.Steel, 8); }
            for (int side = -1; side <= 1; side += 2)
                s.Tube(Ink.Rust, 8, new[] { V(side * 0.1f, 2, dome - 0.05f), V(side * 0.3f, 2, dome - 0.15f), V(side * 0.58f, 1.99f, dome - 0.36f), V(side * 0.74f, 1.86f, 2.36f), V(side * Aside, 1.7f, 2.27f) }, new[] { 0.032f, 0.032f, 0.032f, 0.032f, 0.036f });
        }

        /// A round front with the blades of a wind wheel that feeds the fire, two lamps, and a bow of steel before everything.
        static void Nose(Shape s)
        {
            s.Group = 23;
            s.Ball(V(0, High, 3.93f), V(Round + 0.02f, Round + 0.02f, 0.16f), Ink.DeepBlue, -90, 20, 9, -0.02f);
            s.Rod(V(0, High, 4.03f), V(0, High, 4.085f), 0.235f, 0.225f, Ink.Steel, 20);
            s.Rod(V(0, High, 4.08f), V(0, High, 4.09f), 0.195f, 0.195f, Ink.Night, 18);
            for (int i = 0; i < 9; i++) { var turn = Quaternion.Euler(0, 0, i * 40); s.Box(V(0, High, 4.095f) + turn * V(0, 0.115f, 0), V(0.05f, 0.15f, 0.01f), Ink.Steel, turn * Quaternion.Euler(0, 32, 0), i % 2 * 0.06f); }
            s.Ball(V(0, High, 4.095f), V(0.05f, 0.05f, 0.04f), Ink.Gold, -90, 10, 6);
            for (int side = -1; side <= 1; side += 2)
            {
                float x = side * 0.5f;
                s.Rod(V(x, 0.95f, 3.95f), V(x, 1.14f, 3.95f), 0.03f, 0.03f, Ink.Steel, 7);
                s.Rod(V(x, 1.24f, 3.86f), V(x, 1.24f, 4.04f), 0.085f, 0.115f, Ink.DeepBlue, 14);
                s.Rod(V(x, 1.24f, 4.035f), V(x, 1.24f, 4.065f), 0.124f, 0.124f, Ink.Gold, 14);
                s.Rod(V(x, 1.24f, 4.06f), V(x, 1.24f, 4.072f), 0.096f, 0.096f, Ink.EmberGlow, 14);
            }
            s.Box(V(0, 1.995f, 3.97f), V(0.2f, 0.05f, 0.16f), Ink.Steel);
            s.Rod(V(0, 2.13f, 3.89f), V(0, 2.13f, 4.05f), 0.11f, 0.13f, Ink.DeepBlue, 14); s.Rod(V(0, 2.13f, 4.04f), V(0, 2.13f, 4.065f), 0.138f, 0.138f, Ink.Gold, 14); s.Rod(V(0, 2.13f, 4.06f), V(0, 2.13f, 4.072f), 0.1f, 0.1f, Ink.EmberGlow, 14);
            s.Tube(Ink.Steel, 7, new[] { V(-0.9f, 1, 3.86f), V(-0.82f, 1.02f, 4.02f), V(-0.4f, 1.03f, 4.1f), V(0.4f, 1.03f, 4.1f), V(0.82f, 1.02f, 4.02f), V(0.9f, 1, 3.86f) }, new[] { 0.028f, 0.028f, 0.028f, 0.028f, 0.028f, 0.028f });
        }

        // ---- The cab

        static void Room(Shape s)
        {
            s.Group = 24;
            for (int i = 0; i < 6; i++) s.Box(V(-0.65f + i * 0.26f, Deck - 0.035f, 1.56f), V(0.252f, 0.07f, 1.1f), Ink.Wood, null, i % 2 * 0.06f - 0.05f);
            s.Box(V(0.1f, Deck + 0.006f, 1.55f), V(0.62f, 0.014f, 0.8f), Ink.DeepRed, null, -0.06f); // a runner
            float middle = (Back + Front) / 2, length = Front - Back;
            for (int side = -1; side <= 1; side += 2)
            {
                float x = side * Wall;
                // Steel outside, leather inside, a rail of brass where one puts one's elbow.
                s.Box(V(x, (Deck + Belt) / 2, middle), V(0.05f, Belt - Deck, length), Ink.DeepBlue, null, -0.03f);
                s.Box(V(x - side * 0.032f, (Deck + Belt) / 2, middle), V(0.02f, Belt - Deck - 0.06f, length - 0.1f), Ink.Leather, null, 0.03f);
                for (int i = 0; i < 2; i++) s.Box(V(x + side * 0.027f, 1.38f, Back + 0.29f + i * 0.52f), V(0.014f, 0.6f, 0.42f), Ink.Blue, null, -0.08f);
                for (int i = 0; i < 9; i++) foreach (float y in new[] { Deck + 0.05f, Belt - 0.06f }) s.Ball(V(x + side * 0.027f, y, Back + 0.07f + i * 0.12f), V(0.008f, 0.011f, 0.011f), Ink.Gold, -90, 5, 3);
                s.Box(V(x, Belt + 0.015f, middle), V(0.1f, 0.035f, length + 0.02f), Ink.Gold, null, -0.04f);
                // Posts, a bar between the two panes, and the beam above.
                foreach (float z in new[] { Back, middle, Front }) s.Box(V(x, (Belt + Top) / 2, z), V(0.055f, Top - Belt, z == middle ? 0.035f : 0.07f), Ink.DeepBlue, null, 0.02f);
                s.Box(V(x, Top + 0.05f, middle), V(0.07f, 0.11f, length + 0.06f), Ink.DeepBlue, null, 0.04f);
                // Behind, beside the way in, and before, beside the boiler: walls up to the windows.
                s.Box(V(side * 0.585f, (Deck + Belt) / 2, Back), V(0.4f, Belt - Deck, 0.05f), Ink.DeepBlue, null, -0.03f);
                s.Box(V(side * 0.585f, Belt + 0.015f, Back), V(0.42f, 0.035f, 0.08f), Ink.Gold, null, -0.04f);
                s.Box(V(side * 0.63f, (Deck + Belt) / 2, Front - 0.03f), V(0.34f, Belt - Deck, 0.05f), Ink.DeepBlue, null, -0.05f);
                s.Box(V(side * 0.4f, 1.9f, Back), V(0.05f, 1.9f, 0.07f), Ink.Iron, null, -0.15f); // the frame of the door
                // The door is a folding one and stands open, flat against the wall: its hinges and its handle.
                s.Box(V(side * 0.47f, 1.38f, Back + 0.05f), V(0.12f, 0.84f, 0.025f), Ink.Umber, Quaternion.Euler(0, side * 12, 0), 0.04f);
                s.Ball(V(side * 0.43f, 1.45f, Back + 0.085f), V(0.016f, 0.026f, 0.016f), Ink.Gold, -90, 7, 4);
                s.Rod(V(side * 0.86f, 1.15f, Back + 0.04f), V(side * 0.86f, 1.95f, Back + 0.04f), 0.016f, 0.016f, Ink.Gold, 6); // to hold on to outside
            }
            s.Box(V(0, Top + 0.05f, Back), V(1.62f, 0.11f, 0.06f), Ink.DeepBlue, null, 0.04f); s.Box(V(0, Top + 0.05f, Front), V(1.62f, 0.11f, 0.06f), Ink.DeepBlue, null, 0.04f);
            s.Box(V(0, 2.02f, Front), V(1.62f, 0.05f, 0.06f), Ink.Gold, null, -0.05f);
            s.Box(V(0, 2.38f, Front), V(0.05f, 0.7f, 0.05f), Ink.DeepBlue);
            // The roof: a bow of sheet steel with a lining of pale boards, a gutter, and a little lid that lets out the heat.
            s.Group = 25;
            const int parts = 9;
            for (int i = 0; i < parts; i++)
            {
                float a = (i - (parts - 1) / 2f) * 7.4f, sin = Mathf.Sin(a * Mathf.Deg2Rad), drop = 1 - Mathf.Cos(a * Mathf.Deg2Rad);
                var turn = Quaternion.Euler(0, 0, -a);
                s.Box(V(sin * 1.85f, 3.08f - drop * 1.85f, middle), V(0.246f, 0.035f, length + 0.34f), Ink.DeepBlue, turn, i % 2 * 0.02f);
                s.Box(V(sin * 1.82f, 3.045f - drop * 1.82f, middle), V(0.238f, 0.018f, length - 0.02f), Ink.Straw, turn, i % 2 * 0.05f - 0.25f);
                foreach (float z in new[] { Back - 0.16f, Front + 0.16f }) s.Box(V(sin * 1.855f, 3.085f - drop * 1.855f, z), V(0.25f, 0.05f, 0.03f), Ink.Gold, turn);
            }
            s.Box(V(0, 3.13f, middle), V(0.36f, 0.06f, 0.42f), Ink.Steel, null, 0, 0.9f);
            for (int side = -1; side <= 1; side += 2) s.Rod(V(side * 0.93f, 2.87f, Back - 0.16f), V(side * 0.93f, 2.87f, Front + 0.16f), 0.018f, 0.018f, Ink.Gold, 6);
            // Both gables are closed above the beams.
            foreach (float z in new[] { Back, Front }) s.Box(V(0, 2.9f, z), V(1.3f, 0.22f, 0.045f), Ink.DeepBlue, null, 0, 0.72f);
        }

        /// What is inside: a seat with a back, a board full of clocks, two levers, a wheel of brass, pipes, a lamp.
        static void Comfort(Shape s)
        {
            s.Group = 26;
            s.Box(V(Seat.x, (Deck + Seat.y) * 0.5f - 0.03f, Seat.z - 0.03f), V(0.44f, Seat.y - Deck - 0.06f, 0.34f), Ink.Umber, null, -0.05f);
            s.Box(V(Seat.x, Seat.y - 0.055f, Seat.z - 0.03f), V(0.5f, 0.09f, 0.4f), Ink.DeepRed, null, 0.03f, 0.94f);
            s.Box(V(Seat.x, Seat.y + 0.3f, Seat.z - 0.27f), V(0.46f, 0.6f, 0.075f), Ink.DeepRed, Quaternion.Euler(-7, 0, 0), 0.02f, 0.92f);
            for (int i = 0; i < 6; i++) s.Ball(V(Seat.x - 0.11f + i % 2 * 0.22f, Seat.y + 0.14f + i / 2 * 0.17f, Seat.z - 0.215f - i / 2 * 0.02f), V(0.012f, 0.012f, 0.008f), Ink.Gold, -90, 6, 3);
            // A board of polished wood over the fire box, and on it what the boiler has to say.
            s.Box(V(0.06f, 1.83f, 2.03f), V(0.78f, 0.3f, 0.03f), Ink.Wood, null, -0.12f);
            foreach (float y in new[] { 1.675f, 1.985f }) s.Box(V(0.06f, y, 2.022f), V(0.8f, 0.018f, 0.034f), Ink.Gold);
            (float x, float y, float r)[] clocks = { (-0.2f, 1.84f, 0.085f), (0.02f, 1.84f, 0.1f), (0.24f, 1.84f, 0.085f), (0.38f, 1.9f, 0.045f), (0.38f, 1.78f, 0.045f) };
            for (int i = 0; i < clocks.Length; i++)
            {
                var (x, y, r) = clocks[i];
                s.Rod(V(x, y, 2.02f), V(x, y, 1.985f), r, r, Ink.Gold, 16); s.Rod(V(x, y, 1.987f), V(x, y, 1.98f), r * 0.82f, r * 0.82f, Ink.Bone, 16, -0.1f);
                var hand = Quaternion.Euler(0, 0, 50 - i * 37);
                s.Box(V(x, y, 1.976f) + hand * V(0, r * 0.3f, 0), V(0.008f, r * 0.8f, 0.004f), Ink.Night, hand);
                for (int k = -2; k <= 2; k++) { var mark = Quaternion.Euler(0, 0, k * 45); s.Box(V(x, y, 1.9775f) + mark * V(0, r * 0.68f, 0), V(0.005f, r * 0.14f, 0.003f), k == 2 ? Ink.Crimson : Ink.Night, mark); }
            }
            // A glass pipe that shows how high the water stands.
            s.Rod(V(-0.34f, 1.7f, 1.99f), V(-0.34f, 1.96f, 1.99f), 0.014f, 0.014f, Ink.Sapphire, 8, 0.2f); foreach (float y in new[] { 1.7f, 1.96f }) s.Rod(V(-0.34f, y - 0.018f, 1.99f), V(-0.34f, y + 0.018f, 1.99f), 0.022f, 0.022f, Ink.Gold, 8);
            // Speed on the right of the driver, brake on his left: see Levers in FigureMotion.
            foreach (float x in new[] { -0.305f, -0.535f }) s.Box(V(x, 1.5f, 1.93f), V(0.05f, 0.05f, 0.16f), Ink.Steel);
            // The wheel that lets water in, and pipes along the wall.
            const int spokes = 12;
            for (int i = 0; i < spokes; i++)
            {
                float a = i * Mathf.PI * 2 / spokes, b = (i + 1) * Mathf.PI * 2 / spokes;
                s.Rod(V(0.6f + Mathf.Cos(a) * 0.11f, 1.52f + Mathf.Sin(a) * 0.11f, 1.98f), V(0.6f + Mathf.Cos(b) * 0.11f, 1.52f + Mathf.Sin(b) * 0.11f, 1.98f), 0.014f, 0.014f, Ink.Gold, 5);
                if (i % 3 == 0) s.Rod(V(0.6f, 1.52f, 1.99f), V(0.6f + Mathf.Cos(a) * 0.11f, 1.52f + Mathf.Sin(a) * 0.11f, 1.98f), 0.009f, 0.009f, Ink.Steel, 4);
            }
            s.Rod(V(0.6f, 1.52f, 2.06f), V(0.6f, 1.52f, 1.97f), 0.02f, 0.02f, Ink.Steel, 7);
            s.Tube(Ink.Rust, 6, new[] { V(0.7f, 0.98f, 2.02f), V(0.71f, 1.7f, 2.02f), V(0.71f, 1.8f, 1.95f), V(0.71f, 1.81f, 1.2f) }, new[] { 0.02f, 0.02f, 0.02f, 0.02f });
            s.Tube(Ink.Gold, 6, new[] { V(-0.71f, 0.98f, 2.02f), V(-0.71f, 1.66f, 2.02f), V(-0.71f, 1.74f, 1.95f), V(-0.71f, 1.75f, 1.2f) }, new[] { 0.014f, 0.014f, 0.014f, 0.014f });
            // The lamp under the roof, and the cord of the whistle.
            s.Rod(V(0, 3.03f, 1.5f), V(0, 2.96f, 1.5f), 0.05f, 0.04f, Ink.Gold, 10); s.Ball(V(0, 2.93f, 1.5f), V(0.055f, 0.05f, 0.055f), Ink.EmberGlow, -90, 10, 6);
            s.Tube(Ink.Rope, 4, new[] { V(-0.2f, 2.99f, 2.06f), V(-0.2f, 2.9f, 1.8f), V(-0.2f, 2.72f, 1.72f) }, new[] { 0.007f, 0.007f, 0.007f }); s.Ball(V(-0.2f, 2.7f, 1.72f), V(0.018f, 0.03f, 0.018f), Ink.DeepRed, -90, 7, 4);
        }

        // ---- Glass

        /// All panes in one mesh, drawn with the glass of the carriage, seen from both sides: hardly there, with a stroke of light across each.
        internal static Mesh Glass(string name)
        {
            var spots = new List<Vector3>(); var tints = new List<Color32>(); var tris = new List<int>();
            void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color colour)
            {
                int f = spots.Count;
                spots.AddRange(new[] { a, b, c, d }); for (int i = 0; i < 4; i++) tints.Add(colour);
                tris.AddRange(new[] { f, f + 1, f + 2, f, f + 2, f + 3 });
            }
            void Pane(Vector3 low, Vector3 along, float high, bool faint = false)
            {
                Vector3 up = V(0, high, 0);
                Color glass = new Color(0.3f, 0.45f, 0.54f, faint ? 0.03f : 0.1f), shine = new Color(0.58f, 0.72f, 0.82f, faint ? 0.03f : 0.09f);
                Quad(low, low + along, low + along + up, low + up, glass);
                Quad(low + along * 0.16f, low + along * 0.3f, low + along * 0.62f + up, low + along * 0.48f + up, shine);
                Quad(low + along * 0.36f, low + along * 0.4f, low + along * 0.72f + up, low + along * 0.68f + up, shine);
            }
            float middle = (Back + Front) / 2, half = middle - Back - 0.05f, high = Top - Belt - 0.03f;
            for (int side = -1; side <= 1; side += 2)
            {
                float x = side * Wall;
                Pane(V(x, Belt + 0.03f, Back + 0.035f), V(0, 0, half), high);
                Pane(V(x, Belt + 0.03f, middle + 0.018f), V(0, 0, half), high);
                Pane(V(side * 0.025f, 2.045f, Front), V(side * 0.74f, 0, 0), Top - 2.05f, true); // he looks through these: as clear as can be
                Pane(V(side * 0.425f, Belt + 0.03f, Back), V(side * 0.35f, 0, 0), high);
            }
            var mesh = new Mesh { name = name };
            mesh.SetVertices(spots); mesh.SetColors(tints); mesh.SetTriangles(tris, 0);
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
