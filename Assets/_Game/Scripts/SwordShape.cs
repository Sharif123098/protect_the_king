using UnityEngine;

namespace ProtectTheKing
{
    /// Draws the commander's own right hand with his sword, and the forearm behind it.
    static class SwordShape
    {
        static readonly Vector3 Middle = new Vector3(0, 0.9f, 0); // where the soft shading of Shape has room on every side
        /// Where the forearm begins, seen from the grip.
        public static readonly Vector3 Wrist = new Vector3(-0.012f, -0.062f, -0.014f);

        static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

        /// Around the grip: the blade points along z, its leading edge and the knuckles along y, the back of the hand along -x.
        public static Mesh Hand()
        {
            var s = new Shape(true);
            s.At(Middle);
            // The sword, a finer sister of the guards' swords.
            s.Group = 1;
            s.Rod(V(0, 0, -0.07f), V(0, 0, 0.06f), 0.0135f, 0.015f, Ink.Leather, 8);
            for (int i = 0; i < 5; i++) s.Rod(V(0, 0, -0.062f + i * 0.026f), V(0, 0, -0.056f + i * 0.026f), 0.0162f, 0.0162f, Ink.Gold, 8, -0.1f);
            s.Ball(V(0, 0, -0.094f), V(0.017f, 0.028f, 0.026f), Ink.Gold, -90, 10, 6);
            s.Ball(V(-0.013f, 0, -0.094f), V(0.009f, 0.014f, 0.013f), Ink.Ruby, -90, 8, 4, 0.15f);
            s.Ball(V(0.013f, 0, -0.094f), V(0.009f, 0.014f, 0.013f), Ink.Ruby, -90, 8, 4, 0.15f);
            s.Box(V(0, 0, 0.07f), V(0.03f, 0.05f, 0.024f), Ink.Gold);
            for (int side = -1; side <= 1; side += 2)
            {
                s.Rod(V(0, side * 0.02f, 0.07f), V(0, side * 0.088f, 0.079f), 0.0115f, 0.0085f, Ink.Gold, 7);
                s.Rod(V(0, side * 0.086f, 0.078f), V(0, side * 0.108f, 0.09f), 0.0085f, 0.0065f, Ink.Gold, 7);
                s.Ball(V(0, side * 0.11f, 0.092f), V(0.0115f, 0.0115f, 0.0115f), Ink.Gold, -90, 7, 4, 0.05f);
                s.Facet(V(side, 0, 0), Ink.Steel, -0.2f, V(side * 0.0066f, 0.006f, 0.082f), V(side * 0.0066f, -0.006f, 0.082f), V(side * 0.0056f, -0.0035f, 0.47f), V(side * 0.0056f, 0.0035f, 0.47f)); // the fuller
            }
            s.Box(V(0, 0, 0.093f), V(0.0135f, 0.042f, 0.026f), Ink.Steel, null, -0.06f);
            s.Blade(0.08f, 0.76f, 0.88f, 0.0245f, 0.0058f, Ink.Pale, 0.68f);

            Glove(s);
            return Moved(s.Finish("Commander Hand", null));
        }

        /// Palm and fingers in dark leather, steel plates over them.
        public static void Glove(Shape s)
        {
            s.Group = 2;
            s.Box(V(-0.026f, -0.012f, -0.003f), V(0.024f, 0.078f, 0.092f), Ink.Boot);
            s.Box(V(0.004f, -0.034f, -0.006f), V(0.05f, 0.036f, 0.08f), Ink.Boot, null, -0.04f);
            s.Ball(V(-0.012f, -0.058f, -0.012f), V(0.036f, 0.034f, 0.036f), Ink.Boot, -90, 9, 5);
            s.Box(V(-0.0405f, -0.004f, 0.021f), V(0.008f, 0.052f, 0.041f), Ink.Steel, Quaternion.Euler(0, 6, 4), -0.12f, 0.9f);
            s.Box(V(-0.0415f, -0.012f, -0.021f), V(0.008f, 0.05f, 0.043f), Ink.Steel, Quaternion.Euler(0, -5, 4), -0.18f, 0.9f);
            s.Box(V(-0.036f, -0.042f, -0.004f), V(0.012f, 0.026f, 0.07f), Ink.Steel, Quaternion.Euler(0, 0, 18), -0.2f, 0.85f);
            s.Ball(V(-0.046f, -0.008f, 0), V(0.005f, 0.008f, 0.008f), Ink.Gold, -90, 6, 3);
            for (int i = 0; i < 4; i++)
            {
                float z = 0.034f - i * 0.0232f, less = i == 3 ? 0.88f : 1 - Mathf.Abs(i - 1) * 0.03f;
                float front = 0.0335f * less;
                s.Rod(V(-0.031f, 0.012f, z), V(-0.017f, front + 0.003f, z), 0.0118f, 0.0112f, Ink.Boot, 7);
                s.Rod(V(-0.017f, front + 0.003f, z), V(0.013f, front, z), 0.0112f, 0.0106f, Ink.Boot, 7);
                s.Rod(V(0.013f, front, z), V(0.027f, 0.006f, z - 0.001f), 0.0106f, 0.0094f, Ink.Boot, 7);
                s.Ball(V(-0.036f, 0.021f, z), V(0.011f, 0.0135f, 0.0122f), Ink.Steel, -90, 8, 5, 0.05f); // knuckles
                s.Box(V(-0.004f, front + 0.0115f, z), V(0.026f, 0.006f, 0.0185f), Ink.Steel, Quaternion.Euler(0, 0, -6), 0.02f, 0.85f);
                s.Box(V(0.0275f, 0.022f * less, z), V(0.006f, 0.02f, 0.0175f), Ink.Steel, Quaternion.Euler(0, 0, 28), -0.02f);
            }
            s.Rod(V(0.014f, -0.036f, 0.012f), V(0.026f, -0.012f, 0.042f), 0.0145f, 0.0125f, Ink.Boot, 7);
            s.Rod(V(0.026f, -0.012f, 0.042f), V(0.016f, 0.017f, 0.052f), 0.0125f, 0.0105f, Ink.Boot, 7);
            s.Box(V(0.031f, -0.016f, 0.042f), V(0.008f, 0.024f, 0.02f), Ink.Steel, Quaternion.Euler(-40, 0, -14));
        }

        /// From the wrist along z to beyond the elbow, y: the outer side of the arm.
        public static Mesh Arm()
        {
            var s = new Shape(true) { Group = 1 };
            s.At(V(0, 0.3f, 0)); // drawn upright, turned at the end
            s.Loft(10, Ink.Boot, new[] { new Ring(-0.02f, 0.029f, 0.03f, 0.03f), new Ring(0.05f, 0.034f, 0.036f, 0.034f), new Ring(0.1f, 0.036f, 0.038f, 0.036f) });
            // Flared cuff with gold rims, then plates that overlap up the arm.
            s.Loft(14, Ink.Steel, new[] { new Ring(0.012f, 0.053f, 0.056f, 0.05f, 0, -0.04f), new Ring(0.05f, 0.044f, 0.047f, 0.043f, 0, -0.16f), new Ring(0.085f, 0.041f, 0.044f, 0.041f, 0, -0.26f) }, true, 0, 2, null, Ink.Boot);
            s.Loft(14, Ink.Gold, new[] { new Ring(0.007f, 0.0545f, 0.0575f, 0.0515f, 0, 0.1f), new Ring(0.018f, 0.0535f, 0.0565f, 0.0505f) }, true);
            s.Loft(14, Ink.Steel, new[] { new Ring(0.078f, 0.045f, 0.05f, 0.044f, 0, -0.06f), new Ring(0.14f, 0.049f, 0.054f, 0.047f, 0, -0.16f), new Ring(0.215f, 0.054f, 0.059f, 0.052f, 0, -0.12f), new Ring(0.262f, 0.056f, 0.061f, 0.054f, 0, -0.22f) });
            s.Loft(14, Ink.Gold, new[] { new Ring(0.074f, 0.0465f, 0.0515f, 0.0455f, 0, 0.1f), new Ring(0.083f, 0.0465f, 0.0515f, 0.0455f) }, true);
            s.Loft(14, Ink.Gold, new[] { new Ring(0.254f, 0.058f, 0.063f, 0.056f), new Ring(0.266f, 0.058f, 0.063f, 0.056f, 0, 0.08f) }, true);
            s.Box(V(0, 0.165f, 0.056f), V(0.01f, 0.13f, 0.012f), Ink.Steel, Quaternion.Euler(4, 0, 0), 0, 0.6f); // a ridge
            foreach (float y in new[] { 0.115f, 0.2f })
            {
                s.Loft(12, Ink.Leather, new[] { new Ring(y, 0.052f + (y - 0.1f) * 0.05f, 0.0565f + (y - 0.1f) * 0.05f, 0.05f + (y - 0.1f) * 0.05f, 0, -0.05f), new Ring(y + 0.019f, 0.053f + (y - 0.1f) * 0.05f, 0.0575f + (y - 0.1f) * 0.05f, 0.051f + (y - 0.1f) * 0.05f) }, true);
                s.Box(V(0.03f, y + 0.01f, 0.046f), V(0.018f, 0.024f, 0.008f), Ink.Gold, Quaternion.Euler(0, 34, 0));
            }
            // Mail under a blue sleeve.
            s.Loft(11, Ink.Mail, new[] { new Ring(0.255f, 0.05f, 0.054f, 0.049f, 0, -0.1f), new Ring(0.31f, 0.058f, 0.062f, 0.057f), new Ring(0.36f, 0.058f, 0.062f, 0.057f, 0, -0.1f) });
            s.Loft(12, Ink.Blue, new[] { new Ring(0.325f, 0.076f, 0.08f, 0.076f, 0, 0.06f, 0.05f), new Ring(0.4f, 0.074f, 0.078f, 0.074f, 0, 0, 0.05f), new Ring(0.56f, 0.078f, 0.082f, 0.078f, 0, -0.05f, 0.03f), new Ring(0.8f, 0.085f, 0.09f, 0.085f, 0, -0.1f) }, true, 7, 2, null, Ink.DeepBlue);
            s.Loft(14, Ink.Gold, new[] { new Ring(0.322f, 0.078f, 0.082f, 0.078f), new Ring(0.337f, 0.078f, 0.082f, 0.078f) }, true);
            var mesh = s.Finish("Commander Arm", null);
            var lay = Quaternion.LookRotation(Vector3.up, Vector3.forward); // swaps y and z
            var spots = mesh.vertices;
            var normals = mesh.normals;
            var tris = mesh.triangles;
            for (int i = 0; i < spots.Length; i++) { spots[i] = lay * (spots[i] - V(0, 0.3f, 0)); normals[i] = lay * normals[i]; }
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
