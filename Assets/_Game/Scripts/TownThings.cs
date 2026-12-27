using System;
using UnityEngine;

[assembly: System.Runtime.CompilerServices.InternalsVisibleTo("Assembly-CSharp-Editor")] // the builders draw things too

namespace ProtectTheKing
{
    /// The things people carry. Each is drawn around the fist: what is gripped lies along z, what hangs or is carried stands upright.
    static class TownThings
    {
        static Mesh[] meshes, glows;
        static Material glow;

        static int Count => Enum.GetValues(typeof(Held)).Length;
        static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

        /// The unlit material of flames, for the light in the bottle.
        public static Material Glow
        {
            get => glow != null ? glow : glow = OrderMarker.GlowMaterial(new Color(1, 0.78f, 0.36f, 0.9f));
            set => glow = value;
        }

        /// The saved meshes, so that none has to be drawn while playing.
        public static void Give(Mesh[] things, Mesh[] shines, Material material) { meshes = things; glows = shines; if (material != null) glow = material; }

        /// Draws everything, for the builder.
        public static void Draw(out Mesh[] things, out Mesh[] shines)
        {
            meshes = null; glows = null;
            foreach (Held one in Enum.GetValues(typeof(Held))) { Of(one); GlowOf(one); }
            things = meshes; shines = glows;
        }

        public static Mesh Of(Held what)
        {
            if (meshes == null) meshes = new Mesh[Count]; else if (meshes.Length < Count) Array.Resize(ref meshes, Count);
            ref var mesh = ref meshes[(int)what];
            if (mesh == null && what != Held.None) mesh = Make(what);
            return mesh;
        }

        public static Mesh GlowOf(Held what)
        {
            if (what != Held.Bottle && what != Held.Lantern) return null;
            if (glows == null) glows = new Mesh[Count]; else if (glows.Length < Count) Array.Resize(ref glows, Count);
            ref var mesh = ref glows[(int)what];
            if (mesh == null) mesh = what == Held.Bottle ? Shine("Held Bottle Shine") : FigureBody.Glow("Held Lantern Shine", false, true, V(0, -0.31f, 0));
            return mesh;
        }

        static Mesh Make(Held what)
        {
            var s = new Shape(true) { Tone = 0.12f };
            switch (what)
            {
                case Held.Bottle: // stands upright in the fist
                    s.At(V(-0.015f, 0.02f, 0.012f));
                    s.Loft(10, Ink.SapGlow, new[] { new Ring(-0.075f, 0.02f), new Ring(-0.07f, 0.034f), new Ring(-0.035f, 0.044f), new Ring(0, 0.038f), new Ring(0.03f, 0.018f), new Ring(0.036f, 0.014f) });
                    s.Loft(8, Ink.Pale, new[] { new Ring(0.03f, 0.016f), new Ring(0.062f, 0.014f), new Ring(0.07f, 0.02f), new Ring(0.078f, 0.018f) });
                    s.Rod(V(0, 0.07f, 0), V(0, 0.1f, 0), 0.012f, 0.014f, Ink.Wood, 6);
                    s.Loft(8, Ink.Gold, new[] { new Ring(0.028f, 0.0205f), new Ring(0.037f, 0.018f) }, true);
                    break;

                case Held.Basket:
                    s.Loft(12, Ink.Straw, new[] { new Ring(-0.3f, 0.1f, 0.1f, 0.1f, 0, -0.2f), new Ring(-0.29f, 0.13f), new Ring(-0.2f, 0.15f, 0.15f, 0.15f, 0, 0, 0.03f), new Ring(-0.14f, 0.165f, 0.165f, 0.165f, 0, 0.08f) }, true, 7);
                    s.Loft(12, Ink.Rope, new[] { new Ring(-0.15f, 0.17f), new Ring(-0.125f, 0.172f) }, true);
                    Handle(s, 0.165f, -0.13f, Ink.Rope);
                    for (int i = 0; i < 6; i++) s.Ball(V(Mathf.Sin(i * 1.05f) * 0.08f, -0.14f + i % 2 * 0.02f, Mathf.Cos(i * 1.05f) * 0.08f), V(0.045f, 0.04f, 0.045f), i % 3 == 0 ? Ink.Crimson : i % 3 == 1 ? Ink.Moss : Ink.Rust, -90, 7, 4);
                    break;

                case Held.Bucket:
                    s.Loft(12, Ink.Wood, new[] { new Ring(-0.47f, 0.02f, 0.02f, 0.02f, 0, -0.2f), new Ring(-0.47f, 0.11f), new Ring(-0.21f, 0.145f, 0.145f, 0.145f, 0, 0.05f) }, true);
                    foreach (float y in new[] { -0.44f, -0.27f }) s.Loft(12, Ink.Iron, new[] { new Ring(y, 0.117f + (y + 0.47f) * 0.13f), new Ring(y + 0.025f, 0.12f + (y + 0.47f) * 0.13f) }, true);
                    s.Rod(V(0, -0.25f, 0), V(0, -0.245f, 0), 0.135f, 0.135f, Ink.DeepBlue, 12, -0.2f);
                    Handle(s, 0.145f, -0.22f, Ink.Iron);
                    break;

                case Held.Sack: // over the right shoulder, the neck of it in the fist
                    s.Rod(V(0, 0, 0.01f), V(0.02f, 0.11f, -0.13f), 0.03f, 0.05f, Ink.Sack, 7);
                    s.Rod(V(0.005f, 0.03f, -0.03f), V(0.01f, 0.05f, -0.055f), 0.045f, 0.047f, Ink.Rope, 7);
                    s.Ball(V(0.035f, 0.02f, -0.33f), V(0.17f, 0.25f, 0.16f), Ink.Sack, -90, 10, 7, 0, Quaternion.Euler(24, 0, 8));
                    s.Ball(V(0.03f, 0.13f, -0.2f), V(0.1f, 0.09f, 0.12f), Ink.Sack, -90, 9, 5, 0.03f, Quaternion.Euler(-30, 0, 0));
                    s.Box(V(0.08f, 0.02f, -0.485f), V(0.1f, 0.1f, 0.03f), Ink.Rope, Quaternion.Euler(-6, 8, 12), -0.08f);
                    break;

                case Held.Bread:
                    s.Ball(V(-0.02f, 0.03f, 0.06f), V(0.075f, 0.055f, 0.16f), Ink.Leather, -90, 9, 5, 0.1f);
                    for (int i = -1; i <= 1; i++) s.Box(V(-0.02f, 0.082f - 0.012f * i * i, 0.06f + i * 0.07f), V(0.06f, 0.008f, 0.012f), Ink.Fur, Quaternion.Euler(i * 14, 24, 0));
                    break;

                case Held.Crate:
                    s.At(V(-0.2f, 0.09f, 0.06f));
                    s.Box(Vector3.zero, V(0.42f, 0.24f, 0.3f), Ink.Wood);
                    for (int side = -1; side <= 1; side += 2)
                    {
                        s.Box(V(0, side * 0.1f, 0.155f), V(0.44f, 0.04f, 0.015f), Ink.Leather); s.Box(V(0, side * 0.1f, -0.155f), V(0.44f, 0.04f, 0.015f), Ink.Leather);
                        s.Box(V(side * 0.2f, 0, 0.158f), V(0.04f, 0.24f, 0.015f), Ink.Leather); s.Box(V(side * 0.2f, 0, -0.158f), V(0.04f, 0.24f, 0.015f), Ink.Leather);
                    }
                    for (int i = 0; i < 7; i++) s.Ball(V((i % 4 - 1.5f) * 0.09f, 0.125f, (i / 4 - 0.4f) * 0.13f), V(0.05f, 0.045f, 0.05f), i % 2 == 0 ? Ink.Rust : Ink.Straw, -90, 7, 4);
                    break;

                case Held.Lantern:
                    s.Rod(V(0, 0, -0.03f), V(0, 0, 0.03f), 0.008f, 0.008f, Ink.Iron, 5);
                    Handle(s, 0.05f, -0.15f, Ink.Iron);
                    s.Loft(6, Ink.Iron, new[] { new Ring(-0.2f, 0.075f), new Ring(-0.15f, 0.02f), new Ring(-0.145f, 0.003f) });
                    s.Loft(6, Ink.Iron, new[] { new Ring(-0.37f, 0.07f), new Ring(-0.35f, 0.07f), new Ring(-0.34f, 0.05f) });
                    for (int i = 0; i < 4; i++) { float a = (i + 0.5f) * Mathf.PI / 2; s.Rod(V(Mathf.Sin(a) * 0.055f, -0.35f, Mathf.Cos(a) * 0.055f), V(Mathf.Sin(a) * 0.055f, -0.195f, Mathf.Cos(a) * 0.055f), 0.006f, 0.006f, Ink.Iron, 4); }
                    break;

                case Held.Hammer:
                    s.Rod(V(0, 0, -0.09f), V(0, 0, 0.24f), 0.013f, 0.012f, Ink.Wood, 6);
                    s.Box(V(0, 0, 0.255f), V(0.055f, 0.13f, 0.06f), Ink.Iron, null, 0.05f, 0.9f);
                    break;

                case Held.Axe: // the blade is far from the fist, the end of the shaft for the other hand
                    s.Rod(V(0, 0, -0.38f), V(0, 0, 0.42f), 0.014f, 0.013f, Ink.Wood, 6);
                    s.Box(V(0, 0, 0.39f), V(0.034f, 0.07f, 0.07f), Ink.Iron);
                    s.Plate(new[] { new Vector2(0, -0.03f), new Vector2(0.13f, -0.09f), new Vector2(0.15f, 0), new Vector2(0.13f, 0.08f), new Vector2(0, 0.03f) }, V(0, -0.02f, 0.39f), Quaternion.LookRotation(Vector3.right, Vector3.forward) * Quaternion.Euler(0, 0, 0), 0.014f, Ink.Steel, 0.05f);
                    break;

                case Held.Broom: // the brush at +z
                    s.Rod(V(0, 0, -0.28f), V(0, 0, 1.02f), 0.013f, 0.013f, Ink.Wood, 6);
                    s.Rod(V(0, 0, 0.98f), V(0, 0, 1.08f), 0.03f, 0.045f, Ink.Rope, 8);
                    for (int i = 0; i < 9; i++) { float a = i * 2.4f, r = 0.012f + i % 3 * 0.012f; s.Rod(V(Mathf.Sin(a) * r, Mathf.Cos(a) * r, 1.05f), V(Mathf.Sin(a) * r * 2.6f, Mathf.Cos(a) * r * 2.6f, 1.36f + i % 4 * 0.02f), 0.018f, 0.008f, Ink.Straw, 4, i % 3 * 0.06f - 0.06f); }
                    break;

                case Held.Pitchfork:
                    s.Rod(V(0, 0, -0.75f), V(0, 0, 0.72f), 0.014f, 0.014f, Ink.Wood, 6);
                    s.Rod(V(-0.09f, 0, 0.72f), V(0.09f, 0, 0.72f), 0.011f, 0.011f, Ink.Iron, 5);
                    for (int i = -1; i <= 1; i++) { s.Rod(V(i * 0.085f, 0, 0.72f), V(i * 0.09f, 0.015f, 0.9f), 0.009f, 0.007f, Ink.Iron, 5); s.Rod(V(i * 0.09f, 0.015f, 0.9f), V(i * 0.085f, 0.05f, 1.04f), 0.007f, 0.002f, Ink.Iron, 5); }
                    break;

                case Held.Ladle:
                    s.Rod(V(0, 0, -0.12f), V(0, 0, 0.42f), 0.012f, 0.013f, Ink.Wood, 6);
                    s.Ball(V(0, 0, 0.46f), V(0.045f, 0.03f, 0.055f), Ink.Wood, -90, 8, 4, 0.05f);
                    break;

                case Held.Rod:
                    s.Rod(V(0, 0, -0.28f), V(0, 0, 0.12f), 0.013f, 0.011f, Ink.Leather, 7);
                    s.Rod(V(0, 0, 0.12f), V(0, 0.01f, 0.9f), 0.0095f, 0.006f, Ink.Wood, 6, 0.06f);
                    s.Rod(V(0, 0.01f, 0.9f), V(0, 0, 1.6f), 0.006f, 0.003f, Ink.Wood, 5, 0.06f);
                    break;

                case Held.Staff:
                    s.Rod(V(0, 0, -1.04f), V(0.008f, 0, -0.3f), 0.014f, 0.016f, Ink.Wood, 6);
                    s.Rod(V(0.008f, 0, -0.3f), V(0, 0, 0.36f), 0.016f, 0.02f, Ink.Wood, 6);
                    s.Ball(V(0, 0, 0.38f), V(0.03f, 0.034f, 0.036f), Ink.Wood, -90, 7, 4);
                    break;
                default: WorkShape.Tool(s, what); break;
            }
            return s.Finish("Held " + what, null);
        }

        /// A bow from side to side through the fist.
        static void Handle(Shape s, float wide, float low, Ink ink)
        {
            for (int i = 0; i < 6; i++)
            {
                float a = Mathf.Lerp(-90, 90, i / 6f) * Mathf.Deg2Rad, b = Mathf.Lerp(-90, 90, (i + 1) / 6f) * Mathf.Deg2Rad;
                s.Rod(V(0, low - Mathf.Cos(a) * low, Mathf.Sin(a) * wide), V(0, low - Mathf.Cos(b) * low, Mathf.Sin(b) * wide), 0.007f, 0.007f, ink, 4);
            }
        }

        /// The light of the medicine: a bright heart and soft green shells around it. The material tints it, therefore so much blue.
        static Mesh Shine(string name)
        {
            var spots = new System.Collections.Generic.List<Vector3>();
            var tints = new System.Collections.Generic.List<Color32>();
            var tris = new System.Collections.Generic.List<int>();
            foreach (var (r, a) in new[] { (0.036f, 0.8f), (0.06f, 0.2f), (0.09f, 0.12f), (0.135f, 0.07f), (0.19f, 0.04f) })
            {
                int first = spots.Count;
                const int sides = 8, rings = 5;
                for (int j = 0; j <= rings; j++)
                    for (int i = 0; i <= sides; i++)
                    {
                        float up = Mathf.Lerp(-90, 90, j / (float)rings) * Mathf.Deg2Rad, round = i * Mathf.PI * 2 / sides;
                        spots.Add(V(-0.015f, -0.012f, 0.012f) + V(Mathf.Sin(round) * Mathf.Cos(up), Mathf.Sin(up), Mathf.Cos(round) * Mathf.Cos(up)) * r);
                        tints.Add(new Color(0.45f, 1, 1, a));
                        if (i == 0 || j == 0) continue;
                        int v = first + j * (sides + 1) + i;
                        tris.Add(v - sides - 2); tris.Add(v - 1); tris.Add(v - sides - 1); tris.Add(v - sides - 1); tris.Add(v - 1); tris.Add(v);
                    }
            }
            var mesh = new Mesh { name = name };
            mesh.SetVertices(spots);
            mesh.SetColors(tints);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
