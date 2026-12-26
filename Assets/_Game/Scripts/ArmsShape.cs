using UnityEngine;

namespace ProtectTheKing
{
    /// Draws what the commander holds besides his sword: his bow and his long gun, and the hands on them.
    static class ArmsShape
    {
        static readonly Vector3 Middle = new Vector3(0, 0.9f, 0);
        public const float Limb = 0.56f, Bent = 0.17f, Barrel = 0.86f; // half the bow, how far its tips stand back, the gun

        static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

        /// The bow stands upright around its grip and shoots along z.
        public static Mesh Bow()
        {
            var s = new Shape(true) { Group = 1 };
            s.At(Middle);
            const int parts = 14;
            Vector3 On(float k) => V(0, k * Limb, -Bent * k * k + (Mathf.Abs(k) > 0.84f ? (Mathf.Abs(k) - 0.84f) * 0.35f : 0));
            for (int i = 0; i < parts; i++)
            {
                float a = i * 2f / parts - 1, b = (i + 1) * 2f / parts - 1;
                s.Rod(On(a), On(b), Mathf.Lerp(0.017f, 0.007f, Mathf.Abs(a)), Mathf.Lerp(0.017f, 0.007f, Mathf.Abs(b)), i % 4 == 0 ? Ink.Umber : Ink.Wood, 8, Mathf.Abs(a + b) * 0.03f);
            }
            s.Rod(V(0, -0.055f, 0), V(0, 0.06f, 0), 0.02f, 0.02f, Ink.Leather, 9);
            foreach (float y in new[] { -0.062f, 0.062f, 0.2f, -0.2f }) s.Rod(On(y / Limb) - V(0, 0.006f, 0), On(y / Limb) + V(0, 0.006f, 0), 0.0205f, 0.0205f, Ink.Gold, 9);
            for (int side = -1; side <= 1; side += 2) s.Ball(On(side * 0.985f), V(0.01f, 0.014f, 0.01f), Ink.OldBone, -90, 7, 4);
            return Moved(s.Finish("Commander Bow", null));
        }

        /// One metre along z; it is stretched to its place.
        public static Mesh Cord()
        {
            var s = new Shape(true) { Group = 1 };
            s.At(Middle);
            s.Rod(V(0, 0, 0), V(0, 0, 1), 0.0022f, 0.0022f, Ink.Fur, 4);
            return Moved(s.Finish("Bow String", null));
        }

        public static Mesh Arrow()
        {
            var s = new Shape(true) { Group = 1 };
            s.At(Middle);
            Volley.DrawArrow(s);
            return Moved(s.Finish("Commander Arrow", null));
        }

        /// The gun around the grip behind its lock, along z.
        public static Mesh Gun()
        {
            var s = new Shape(true) { Group = 1 };
            s.At(Middle);
            FigureBody.Musket(s, Barrel);
            return Moved(s.Finish("Commander Gun", null));
        }

        /// A gloved hand around a grip along z, knuckles along y. The right one has its back along -x, the left one is its mirror image.
        public static Mesh Glove(bool left)
        {
            var s = new Shape(true);
            s.At(Middle);
            SwordShape.Glove(s);
            var mesh = Moved(s.Finish(left ? "Commander Left Glove" : "Commander Right Glove", null));
            if (!left) return mesh;
            var spots = mesh.vertices;
            var normals = mesh.normals;
            var tris = mesh.triangles;
            for (int i = 0; i < spots.Length; i++) { spots[i].x = -spots[i].x; normals[i].x = -normals[i].x; }
            for (int i = 0; i < tris.Length; i += 3) (tris[i], tris[i + 1]) = (tris[i + 1], tris[i]);
            mesh.vertices = spots;
            mesh.normals = normals;
            mesh.triangles = tris;
            mesh.RecalculateBounds();
            return mesh;
        }

        static Mesh Moved(Mesh mesh)
        {
            var spots = mesh.vertices;
            for (int i = 0; i < spots.Length; i++) spots[i] -= Middle;
            mesh.vertices = spots;
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
