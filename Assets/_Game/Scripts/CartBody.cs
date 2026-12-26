using UnityEngine;

namespace ProtectTheKing
{
    /// Draws the king's open cart: a carved wooden body with a cushioned bench, shafts for one horse, two lanterns, and its wheels.
    public static class CartBody
    {
        public const float Front = 0.95f, Rear = -0.8f, FrontWheel = 0.44f, RearWheel = 0.56f, Half = 0.84f; // axles along z, wheels, how far out they stand
        public const float Bench = 1.22f, Hitch = 1.75f, HorseAhead = 2.95f; // height of the bench, where the shafts turn, the middle of the horse
        /// The king sits on the left, the commander on the right.
        public static readonly Vector3 KingSeat = new Vector3(-0.34f, Bench, -0.62f), GuestSeat = new Vector3(0.36f, Bench, -0.58f), Lamp = new Vector3(0.66f, 1.95f, 1.22f);

        static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

        public static Mesh Body(string name, bool fine)
        {
            var s = new Shape(fine) { Group = 1 };
            // Floor and frame.
            for (int i = 0; i < 5; i++) s.Box(V(-0.52f + i * 0.26f, 0.8f, 0.1f), V(0.25f, 0.06f, 2.5f), Ink.Wood, null, i % 2 * 0.05f - 0.04f);
            foreach (float x in new[] { -0.44f, 0.44f }) s.Box(V(x, 0.7f, 0.08f), V(0.09f, 0.13f, 2.6f), Ink.Umber);
            foreach (float z in new[] { Front, Rear }) { float y = z > 0 ? FrontWheel : RearWheel; s.Rod(V(-Half - 0.06f, y, z), V(Half + 0.06f, y, z), 0.045f, 0.045f, Ink.Iron, 7); s.Box(V(0, (y + 0.68f) * 0.5f + 0.02f, z), V(1.1f, 0.7f - y, 0.12f), Ink.Umber); }

            // Sides that rise to the back, dark red with gold rims.
            s.Group = 2;
            for (int side = -1; side <= 1; side += 2)
            {
                var outline = new[] { new Vector2(-1.12f, 0.8f), new Vector2(1.3f, 0.8f), new Vector2(1.42f, 1.22f), new Vector2(0.9f, 1.16f), new Vector2(0.25f, 1.14f), new Vector2(-0.35f, 1.42f), new Vector2(-0.75f, 1.6f), new Vector2(-1.22f, 1.66f) };
                var across = Quaternion.Euler(0, -90, 0); // x of the outline comes to lie along z
                s.Plate(outline, V(side * 0.66f, 0, 0), across, 0.05f, Ink.DeepRed, -0.02f);
                for (int i = 1; i < outline.Length; i++)
                {
                    Vector3 a = V(side * 0.66f, outline[i - 1].y, outline[i - 1].x), b = V(side * 0.66f, outline[i].y, outline[i].x);
                    s.Rod(a, b, 0.028f, 0.028f, Ink.Gold, 6, i == 1 ? -0.1f : 0.02f);
                }
                // Carved posts and a crown on the side.
                foreach (float z in new[] { -0.5f, 0.35f, 1.0f }) s.Box(V(side * 0.695f, 0.99f, z), V(0.03f, 0.34f, 0.07f), Ink.Umber);
                Crown(s, V(side * 0.692f, 0.96f, -0.08f), side);
                s.Box(V(side * 0.79f, 0.62f, 0.12f), V(0.26f, 0.035f, 0.34f), Ink.Iron); // the step
                s.Rod(V(side * 0.7f, 0.8f, 0.12f), V(side * 0.86f, 0.62f, 0.12f), 0.015f, 0.015f, Ink.Iron, 5);
            }
            // Front board and high back.
            s.Box(V(0, 1.0f, 1.36f), V(1.3f, 0.44f, 0.05f), Ink.DeepRed, Quaternion.Euler(14, 0, 0));
            s.Rod(V(-0.66f, 1.22f, 1.42f), V(0.66f, 1.22f, 1.42f), 0.03f, 0.03f, Ink.Gold, 6);
            var back = new[] { new Vector2(-0.66f, 0.8f), new Vector2(0.66f, 0.8f), new Vector2(0.68f, 1.66f), new Vector2(0.42f, 1.86f), new Vector2(0, 1.98f), new Vector2(-0.42f, 1.86f), new Vector2(-0.68f, 1.66f) };
            s.Plate(back, V(0, 0, -1.17f), Quaternion.Euler(-6, 0, 0), 0.06f, Ink.DeepRed);
            for (int i = 2; i < back.Length - 1; i++) s.Rod(Quaternion.Euler(-6, 0, 0) * back[i] + V(0, 0, -1.17f), Quaternion.Euler(-6, 0, 0) * back[i + 1] + V(0, 0, -1.17f), 0.032f, 0.032f, Ink.Gold, 6);
            for (int side = -1; side <= 1; side += 2) s.Ball(V(side * 0.68f, 1.72f, -1.35f), V(0.055f, 0.07f, 0.055f), Ink.Gold, -90, 8, 5);

            // The bench with cushions and furs.
            s.Group = 3;
            s.Box(V(0, 0.98f, -0.72f), V(1.24f, 0.34f, 0.6f), Ink.Umber, null, -0.06f);
            for (int side = -1; side <= 1; side += 2)
            {
                s.Loft(12, Ink.Crimson, new[] { new Ring(1.14f, 0.27f, 0.27f, 0.27f, -0.7f, -0.1f, 0, 0, side * 0.31f), new Ring(1.17f, 0.3f, 0.3f, 0.29f, -0.7f, 0, 0, 0, side * 0.31f), new Ring(1.21f, 0.28f, 0.28f, 0.27f, -0.7f, 0.05f, 0, 0, side * 0.31f), new Ring(1.23f, 0.02f, 0.02f, 0.02f, -0.7f, 0, 0, 0, side * 0.31f) }, false, 0, 3.4f);
                s.Box(V(side * 0.31f, 1.48f, -1.09f), V(0.56f, 0.44f, 0.1f), Ink.Crimson, Quaternion.Euler(-9, 0, 0), 0.02f, 0.94f);
                if (s.Fine) for (int i = 0; i < 4; i++) s.Ball(V(side * 0.31f + (i % 2 - 0.5f) * 0.26f, 1.38f + i / 2 * 0.2f, -1.035f - i / 2 * 0.03f), V(0.016f, 0.016f, 0.012f), Ink.Gold, -90, 5, 3);
            }
            s.Ball(V(0.03f, 1.6f, -1.16f), V(0.5f, 0.1f, 0.09f), Ink.Fur, -90, 10, 5);
            // Luggage behind the front board: a chest, a barrel of powder, a bundle of arrows.
            s.Group = 4;
            s.Box(V(-0.3f, 0.99f, 1.02f), V(0.5f, 0.28f, 0.34f), Ink.Leather); s.Box(V(-0.3f, 1.15f, 1.02f), V(0.5f, 0.06f, 0.34f), Ink.Leather, null, 0.08f, 0.86f);
            foreach (float x in new[] { -0.46f, -0.14f }) s.Box(V(x, 1.01f, 1.02f), V(0.04f, 0.35f, 0.36f), Ink.Iron);
            s.Rod(V(0.12f, 0.83f, 1.06f), V(0.12f, 1.17f, 1.06f), 0.13f, 0.13f, Ink.Wood, 10); foreach (float y in new[] { 0.9f, 1.09f }) s.Rod(V(0.12f, y, 1.06f), V(0.12f, y + 0.03f, 1.06f), 0.138f, 0.138f, Ink.Iron, 10);
            for (int i = 0; i < (s.Fine ? 7 : 3); i++) { float a = i * 2.4f; var foot = V(0.42f + Mathf.Sin(a) * 0.045f, 0.83f, 1.1f + Mathf.Cos(a) * 0.045f); s.Rod(foot, foot + V(0.02f, 0.56f, 0.05f), 0.007f, 0.007f, Ink.Wood, 4); s.Box(foot + V(0.02f, 0.5f, 0.045f), V(0.03f, 0.1f, 0.004f), i % 2 == 0 ? Ink.Pale : Ink.Crimson, Quaternion.Euler(-5, i * 40, 0)); }
            s.Rod(V(0.42f, 0.98f, 1.115f), V(0.42f, 1.02f, 1.12f), 0.075f, 0.075f, Ink.Rope, 8);

            // Two posts with lanterns.
            s.Group = 5;
            foreach (float x in new[] { -Lamp.x, Lamp.x })
            {
                s.Rod(V(x, 0.85f, 1.3f), V(x, 2.12f, 1.34f), 0.022f, 0.018f, Ink.Iron, 6);
                s.Rod(V(x, 2.12f, 1.34f), V(x, 2.14f, Lamp.z), 0.014f, 0.014f, Ink.Iron, 5);
                Vector3 hook = V(x, 2.13f, Lamp.z);
                s.At(hook);
                s.Loft(6, Ink.Iron, new[] { new Ring(-0.09f, 0.075f, 0.075f, 0.075f, 0, -0.1f), new Ring(-0.078f, 0.068f), new Ring(-0.03f, 0.014f), new Ring(0, 0.004f) });
                s.Loft(6, Ink.Iron, new[] { new Ring(-0.27f, 0.055f), new Ring(-0.26f, 0.066f), new Ring(-0.235f, 0.064f), new Ring(-0.23f, 0.004f) });
                for (int i = 0; i < 6; i++) { float a = i * Mathf.PI / 3; s.Rod(V(Mathf.Sin(a) * 0.058f, -0.24f, Mathf.Cos(a) * 0.058f), V(Mathf.Sin(a) * 0.058f, -0.08f, Mathf.Cos(a) * 0.058f), 0.006f, 0.006f, Ink.Iron, 4); }
                s.Ball(V(0, -0.165f, 0), V(0.022f, 0.045f, 0.022f), Ink.EmberGlow, -90, 6, 4, 0.3f);
                s.AtFeet();
            }
            return s.Finish(name, null);
        }

        static void Crown(Shape s, Vector3 at, int side)
        {
            Vector3 P(float z, float y) => at + V(side * 0.004f, y, z);
            s.Facet(V(side, 0, 0), Ink.Gold, 0.05f, P(-0.15f, -0.08f), P(0.15f, -0.08f), P(0.15f, 0), P(-0.15f, 0));
            for (int i = -1; i <= 1; i++) s.Facet(V(side, 0, 0), Ink.Gold, 0.08f, P(i * 0.105f - 0.045f, 0), P(i * 0.105f + 0.045f, 0), P(i * 0.125f, i == 0 ? 0.15f : 0.11f));
        }

        /// Drawn around its hinge, which lies at the front of the cart.
        public static Mesh Shafts(string name, bool fine)
        {
            var s = new Shape(fine) { Group = 1 };
            const float up = 1.2f; // so that Shape has room below
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 a = V(side * 0.42f, up - 0.06f, -0.25f), b = V(side * 0.46f, up + 0.02f, 0.5f), c = V(side * 0.4f, up + 0.06f, 1.7f);
                s.Rod(a, b, 0.036f, 0.034f, Ink.Umber, 7); s.Rod(b, c, 0.034f, 0.022f, Ink.Umber, 7);
                s.Ball(c, V(0.03f, 0.03f, 0.04f), Ink.Gold, -90, 6, 4);
            }
            s.Rod(V(-0.42f, up - 0.06f, -0.2f), V(0.42f, up - 0.06f, -0.2f), 0.04f, 0.04f, Ink.Iron, 7);
            return Moved(s.Finish(name, null), V(0, -up, 0));
        }

        /// Around its middle, turning about x.
        public static Mesh Wheel(string name, float radius, bool fine)
        {
            var s = new Shape(fine) { Group = 1 };
            int spokes = radius > 0.5f ? 10 : 8, parts = fine ? 20 : 12;
            var middle = V(0, 1, 0);
            Vector3 On(float a, float r, float x) => middle + V(x, Mathf.Cos(a) * r, Mathf.Sin(a) * r);
            for (int i = 0; i < parts; i++)
            {
                float a = i * Mathf.PI * 2 / parts, b = (i + 1) * Mathf.PI * 2 / parts, inner = radius - 0.075f;
                for (int side = -1; side <= 1; side += 2) s.Facet(V(side, 0, 0), Ink.Wood, i % 2 * 0.04f, On(a, inner, side * 0.03f), On(b, inner, side * 0.03f), On(b, radius, side * 0.034f), On(a, radius, side * 0.034f));
                Vector3 way = On((a + b) * 0.5f, 1, 0) - middle;
                s.Facet(way, Ink.Iron, 0.04f, On(a, radius, -0.034f), On(b, radius, -0.034f), On(b, radius, 0.034f), On(a, radius, 0.034f));
                s.Facet(-way, Ink.Wood, -0.1f, On(a, inner, -0.03f), On(b, inner, -0.03f), On(b, inner, 0.03f), On(a, inner, 0.03f));
            }
            for (int i = 0; i < spokes; i++) { float a = (i + 0.5f) * Mathf.PI * 2 / spokes; s.Rod(On(a, 0.05f, 0), On(a, radius - 0.06f, 0), 0.026f, 0.02f, Ink.DeepRed, 5); }
            s.Rod(middle - V(0.08f, 0, 0), middle + V(0.08f, 0, 0), 0.075f, 0.075f, Ink.Wood, 10);
            for (int side = -1; side <= 1; side += 2) s.Rod(middle + V(side * 0.075f, 0, 0), middle + V(side * 0.115f, 0, 0), 0.05f, 0.03f, Ink.Gold, 8);
            return Moved(s.Finish(name, null), -middle);
        }

        static Mesh Moved(Mesh mesh, Vector3 by)
        {
            var spots = mesh.vertices;
            for (int i = 0; i < spots.Length; i++) spots[i] += by;
            mesh.vertices = spots;
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
