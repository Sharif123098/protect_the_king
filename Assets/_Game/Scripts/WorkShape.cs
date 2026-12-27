using UnityEngine;

namespace ProtectTheKing
{
    /// Draws tools for the work of FigureWork, around the right fist: what is gripped lies along z, the working end at +z.
    static class WorkShape
    {
        static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

        public static void Tool(Shape s, Held what)
        {
            switch (what)
            {
                case Held.Spade: // the other hand is 0.33 m behind, at the cross piece
                    s.Rod(V(0, 0, -0.33f), V(0, 0, 0.42f), 0.0155f, 0.0165f, Ink.Wood, 6);
                    s.Rod(V(-0.065f, 0, -0.34f), V(0.065f, 0, -0.34f), 0.0165f, 0.0165f, Ink.Wood, 6, 0.05f);
                    s.Rod(V(0, 0, 0.34f), V(0, 0, 0.47f), 0.023f, 0.021f, Ink.Iron, 6);
                    s.Plate(new[] { new Vector2(-0.095f, 0), new Vector2(0.095f, 0), new Vector2(0.092f, 0.17f), new Vector2(0.055f, 0.25f), new Vector2(0, 0.275f), new Vector2(-0.055f, 0.25f), new Vector2(-0.092f, 0.17f) }, V(0, 0, 0.445f), Quaternion.LookRotation(Vector3.up, Vector3.forward), 0.012f, Ink.Iron, 0.08f);
                    break;
                case Held.Pick: // two points, one before and one behind
                    s.Rod(V(0, 0, -0.36f), V(0, 0, 0.44f), 0.0155f, 0.0175f, Ink.Wood, 6);
                    s.Box(V(0, 0, 0.42f), V(0.045f, 0.07f, 0.06f), Ink.Iron);
                    for (int side = -1; side <= 1; side += 2) { s.Rod(V(0, side * 0.03f, 0.425f), V(0, side * 0.17f, 0.4f), 0.021f, 0.016f, Ink.Iron, 5); s.Rod(V(0, side * 0.17f, 0.4f), V(0, side * 0.29f, 0.345f), 0.016f, 0.003f, Ink.Iron, 5, 0.08f); }
                    break;
                case Held.Saw: // a frame saw: the blade below, the bow over it
                    s.Rod(V(0, -0.07f, 0.05f), V(0, 0.06f, 0.05f), 0.0155f, 0.0155f, Ink.Wood, 6);
                    s.Rod(V(0, 0.06f, 0.05f), V(0, 0.12f, 0.36f), 0.012f, 0.012f, Ink.Wood, 5); s.Rod(V(0, 0.12f, 0.36f), V(0, -0.07f, 0.74f), 0.012f, 0.014f, Ink.Wood, 5);
                    s.Box(V(0, -0.075f, 0.4f), V(0.004f, 0.035f, 0.7f), Ink.Pale);
                    for (int i = 0; i < 16; i++) s.Box(V(0, -0.095f, 0.08f + i * 0.042f), V(0.004f, 0.014f, 0.014f), Ink.Steel, Quaternion.Euler(45, 0, 0));
                    break;
            }
        }

        /// The commander's open glove, its inner side flat against z = 0, the fingers up along y. The right one has its thumb at -x.
        public static Mesh Palm(bool left)
        {
            string name = left ? "Commander Left Palm" : "Commander Right Palm";
            if (Figure.Meshes.TryGetValue(name, out var done) && done != null) return done;
            var middle = V(0, 0.9f, 0); // where the soft shading of Shape has room
            var s = new Shape(true) { Group = 2 };
            s.At(middle);
            s.Box(V(0, -0.004f, -0.017f), V(0.086f, 0.088f, 0.032f), Ink.Boot);
            s.Ball(V(0, -0.047f, -0.024f), V(0.036f, 0.024f, 0.024f), Ink.Boot, -90, 9, 5);
            s.Box(V(0, 0.012f, -0.0365f), V(0.076f, 0.05f, 0.008f), Ink.Steel, Quaternion.Euler(5, 0, 0), -0.12f, 0.9f);
            s.Box(V(0, -0.027f, -0.0385f), V(0.066f, 0.03f, 0.008f), Ink.Steel, Quaternion.Euler(-6, 0, 0), -0.18f, 0.9f);
            s.Ball(V(0, -0.006f, -0.043f), V(0.008f, 0.008f, 0.005f), Ink.Gold, -90, 6, 3);
            for (int i = 0; i < 4; i++)
            {
                float x = -0.0325f + i * 0.0217f, spread = x * 0.38f, longer = i == 1 ? 1.08f : i == 3 ? 0.82f : 1;
                Vector3 a = V(x, 0.038f, -0.017f), b = V(x + spread * 0.5f, 0.038f + 0.036f * longer, -0.021f), c = V(x + spread, 0.038f + 0.066f * longer, -0.0135f), d = V(x + spread * 1.15f, 0.038f + 0.086f * longer, -0.0085f);
                s.Rod(a, b, 0.0118f, 0.0112f, Ink.Boot, 7); s.Rod(b, c, 0.0112f, 0.0102f, Ink.Boot, 7); s.Rod(c, d, 0.0102f, 0.0075f, Ink.Boot, 7);
                s.Ball(V(x, 0.042f, -0.0295f), V(0.0112f, 0.0115f, 0.008f), Ink.Steel, -90, 8, 5, 0.05f); // knuckles
                s.Box(Vector3.Lerp(a, b, 0.62f) + V(0, 0, -0.0115f), V(0.0175f, 0.022f, 0.005f), Ink.Steel, null, 0.02f, 0.88f);
                s.Box(Vector3.Lerp(b, c, 0.55f) + V(0, 0, -0.011f), V(0.016f, 0.02f, 0.005f), Ink.Steel, Quaternion.Euler(14, 0, 0), -0.02f, 0.88f);
            }
            s.Rod(V(-0.034f, -0.026f, -0.018f), V(-0.062f, 0.004f, -0.019f), 0.0155f, 0.013f, Ink.Boot, 7);
            s.Rod(V(-0.062f, 0.004f, -0.019f), V(-0.077f, 0.036f, -0.011f), 0.013f, 0.0095f, Ink.Boot, 7);
            s.Box(V(-0.06f, 0.0f, -0.0325f), V(0.02f, 0.026f, 0.006f), Ink.Steel, Quaternion.Euler(0, 0, 40));
            var mesh = s.Finish(name, null);
            var spots = mesh.vertices;
            var normals = mesh.normals;
            var tris = mesh.triangles;
            for (int i = 0; i < spots.Length; i++) { spots[i] -= middle; if (left) { spots[i].x = -spots[i].x; normals[i].x = -normals[i].x; } }
            if (left) for (int i = 0; i < tris.Length; i += 3) (tris[i], tris[i + 1]) = (tris[i + 1], tris[i]);
            mesh.vertices = spots; mesh.normals = normals; mesh.triangles = tris;
            mesh.RecalculateBounds();
            return Figure.Meshes[name] = mesh;
        }
    }
}
