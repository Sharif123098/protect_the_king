using System;
using UnityEngine;

namespace ProtectTheKing
{
    /// What the commander may have in his hands besides his weapons.
    enum Cargo { None, Sack, Bucket, Stones, Ore, Fish, Logs, Axe, Hammer, Pick, Spade, Tongs, Rod, Taper, Rope, Fist, Bandage, Letter, Bread }

    /// Draws them as he sees them himself: near, from above, with all their folds and ropes. Burden holds them before his eye.
    static class LoadShape
    {
        static Mesh[] meshes;
        static Mesh thread, die, sleeve, floats;

        static int Count => Enum.GetValues(typeof(Cargo)).Length;
        static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

        /// The saved meshes, so that none has to be drawn while playing.
        public static void Give(Mesh[] all) => meshes = all;
        public static Mesh[] Draw() { meshes = null; foreach (Cargo one in Enum.GetValues(typeof(Cargo))) Of(one); return meshes; }

        public static Mesh Of(Cargo what)
        {
            if (meshes == null || meshes.Length != Count) meshes = new Mesh[Count];
            ref var mesh = ref meshes[(int)what];
            if (mesh == null && what != Cargo.None && what != Cargo.Fist) mesh = Make(what);
            return mesh;
        }

        static readonly Vector3 Middle = new Vector3(0, 0.9f, 0); // where the soft shading of Shape has room on every side

        static Mesh Make(Cargo what)
        {
            var s = new Shape(true) { Tone = 0.1f };
            s.At(Middle);
            switch (what)
            {
                case Cargo.Sack: Sack(s); break;
                case Cargo.Bucket:
                    s.Loft(16, Ink.Wood, new[] { new Ring(-0.28f, 0.02f, 0.02f, 0.02f, 0, -0.2f), new Ring(-0.28f, 0.115f), new Ring(-0.14f, 0.135f), new Ring(0, 0.152f, 0.152f, 0.152f, 0, 0.12f) }, true);
                    for (int i = 0; i < 13; i++) { var way = Quaternion.Euler(0, i * 27.7f, 0); s.Rod(way * V(0, -0.27f, 0.118f), way * V(0, 0.004f, 0.155f), 0.0035f, 0.0035f, Ink.Umber, 4, -0.05f); } // the staves
                    foreach (float y in new[] { -0.24f, -0.05f }) { float r = 0.122f + (y + 0.28f) * 0.13f; s.Loft(16, Ink.Iron, new[] { new Ring(y, r + 0.003f), new Ring(y + 0.024f, r + 0.006f) }, true); }
                    s.Rod(V(0, -0.05f, 0), V(0, -0.046f, 0), 0.142f, 0.142f, Ink.DeepBlue, 16, 0.12f);
                    for (int i = 0; i < 3; i++) s.Ball(V(0.03f - i * 0.045f, -0.045f, 0.05f - i * 0.04f), V(0.035f - i * 0.008f, 0.002f, 0.012f), Ink.Pale, -90, 8, 2, 0.1f, Quaternion.Euler(0, 30 + i * 20, 0)); // light on the water
                    for (int i = 0; i < 9; i++)
                    {
                        float a = Mathf.Lerp(-88, 88, i / 9f) * Mathf.Deg2Rad, b = Mathf.Lerp(-88, 88, (i + 1) / 9f) * Mathf.Deg2Rad;
                        s.Rod(V(Mathf.Sin(a) * 0.155f, Mathf.Cos(a) * 0.17f - 0.01f, 0), V(Mathf.Sin(b) * 0.155f, Mathf.Cos(b) * 0.17f - 0.01f, 0), 0.0065f, 0.0065f, Ink.Iron, 5);
                    }
                    s.Rod(V(-0.055f, 0.156f, 0), V(0.055f, 0.156f, 0), 0.016f, 0.016f, Ink.Wood, 8, 0.05f);
                    break;
                case Cargo.Stones: Box(s, (i, r) => { s.Box(V(-0.13f + i % 4 * 0.088f, 0.06f + i / 4 % 2 * 0.012f, i / 4 * 0.1f - 0.09f), V(0.1f, 0.09f, 0.095f), i % 3 == 0 ? Ink.OldBone : Ink.Grey, Quaternion.Euler(r * 9, i * 13 - 40, r * 14 - 7), r * 0.14f - 0.02f, 0.86f); }); break;
                case Cargo.Ore: Box(s, (i, r) => { var at = V(-0.14f + i % 4 * 0.092f, 0.07f + r * 0.02f, i / 4 * 0.1f - 0.09f); s.Ball(at, V(0.055f, 0.05f, 0.052f), Ink.Umber, -90, 6, 4, r * 0.1f - 0.12f, Quaternion.Euler(i * 40, i * 71, 0)); s.Ball(at + V(0.012f, 0.042f, -0.012f), V(0.018f, 0.012f, 0.014f), i % 3 == 0 ? Ink.Gold : Ink.Pale, -90, 5, 3, 0.1f); }); break;
                case Cargo.Fish: Box(s, (i, r) =>
                {
                    if (i > 6) return;
                    var turn = Quaternion.Euler(0, 78 + r * 30 + i % 2 * 180, 0); var at = V(-0.03f + r * 0.06f, 0.065f + i % 3 * 0.012f, -0.1f + i * 0.034f);
                    s.Ball(at, V(0.026f, 0.022f, 0.12f), i % 2 == 0 ? Ink.Pale : Ink.Steel, -90, 8, 6, -0.02f, turn);
                    s.Ball(at + turn * V(0, 0, -0.13f), V(0.007f, 0.03f, 0.03f), Ink.Iron, -90, 5, 3, 0.05f, turn);
                    s.Ball(at + turn * V(0.012f, 0.014f, 0.088f), V(0.005f, 0.005f, 0.005f), Ink.Black, -90, 5, 3);
                }); break;
                case Cargo.Logs:
                    for (int i = 0; i < 6; i++)
                    {
                        float y = i < 3 ? -0.06f : i < 5 ? 0.03f : 0.115f, z = i < 3 ? (i - 1) * 0.105f : i < 5 ? (i - 3.5f) * 0.105f : 0.005f, off = i * 37 % 10 * 0.006f - 0.03f;
                        s.Rod(V(-0.27f + off, y, z), V(0.27f + off, y + 0.008f, z + 0.006f), 0.054f, 0.05f, i % 2 == 0 ? Ink.Bark : Ink.Wood, 8, 0.02f * (i % 3));
                        foreach (int side in new[] { -1, 1 }) s.Rod(V(side * 0.27f + off, y + 0.004f, z), V(side * 0.274f + off, y + 0.004f, z), 0.043f, 0.043f, Ink.Straw, 8, -0.04f);
                    }
                    foreach (float x in new[] { -0.13f, 0.14f }) for (int i = 0; i < 9; i++) { float a = i * Mathf.PI * 2 / 9, b = a + Mathf.PI * 2 / 9; s.Rod(V(x, 0.02f + Mathf.Cos(a) * 0.16f, Mathf.Sin(a) * 0.17f), V(x, 0.02f + Mathf.Cos(b) * 0.16f, Mathf.Sin(b) * 0.17f), 0.008f, 0.008f, Ink.Rope, 5); }
                    break;

                // The tools lie along z, the right fist in the middle.
                case Cargo.Axe:
                    s.Rod(V(0, 0, -0.34f), V(0, 0, 0.42f), 0.015f, 0.014f, Ink.Wood, 8, 0.05f);
                    s.Box(V(0, 0, 0.39f), V(0.036f, 0.075f, 0.07f), Ink.Iron);
                    s.Plate(new[] { new Vector2(0, -0.032f), new Vector2(0.14f, -0.1f), new Vector2(0.162f, 0), new Vector2(0.14f, 0.09f), new Vector2(0, 0.032f) }, V(0, 0.02f, 0.39f), Quaternion.LookRotation(Vector3.right, Vector3.forward), 0.018f, Ink.Steel);
                    break;
                case Cargo.Hammer:
                    s.Rod(V(0, 0, -0.1f), V(0, 0, 0.27f), 0.015f, 0.013f, Ink.Wood, 8, 0.05f);
                    s.Box(V(0, 0.01f, 0.285f), V(0.06f, 0.15f, 0.065f), Ink.Iron, null, 0.05f, 0.92f);
                    s.Box(V(0, 0.092f, 0.285f), V(0.066f, 0.014f, 0.07f), Ink.Steel);
                    break;
                case Cargo.Pick:
                    s.Rod(V(0, 0, -0.34f), V(0, 0, 0.44f), 0.016f, 0.015f, Ink.Wood, 8, 0.05f);
                    s.Box(V(0, 0, 0.42f), V(0.046f, 0.06f, 0.07f), Ink.Iron);
                    foreach (int side in new[] { -1, 1 }) { s.Rod(V(0, side * 0.02f, 0.425f), V(0, side * 0.15f, 0.405f), 0.019f, 0.015f, Ink.Iron, 6); s.Rod(V(0, side * 0.15f, 0.405f), V(0, side * 0.265f, 0.355f), 0.015f, 0.003f, Ink.Steel, 6); }
                    break;
                case Cargo.Spade:
                    s.Rod(V(0, 0, -0.4f), V(0, 0, 0.4f), 0.015f, 0.015f, Ink.Wood, 8, 0.05f);
                    s.Plate(new[] { new Vector2(-0.09f, 0), new Vector2(0.09f, 0), new Vector2(0.085f, 0.16f), new Vector2(0, 0.25f), new Vector2(-0.085f, 0.16f) }, V(0, 0, 0.36f), Quaternion.LookRotation(Vector3.up, Vector3.forward), 0.012f, Ink.Iron, 0.05f);
                    s.Rod(V(0, 0, 0.34f), V(0, 0.012f, 0.46f), 0.02f, 0.008f, Ink.Iron, 6);
                    break;
                case Cargo.Tongs:
                    foreach (int side in new[] { -1, 1 }) { s.Rod(V(side * 0.012f, 0, -0.08f), V(-side * 0.006f, 0, 0.3f), 0.008f, 0.008f, Ink.Iron, 6); s.Rod(V(-side * 0.006f, 0, 0.3f), V(side * 0.017f, 0, 0.41f), 0.009f, 0.007f, Ink.Iron, 6); }
                    s.Ball(V(0, 0, 0.3f), V(0.016f, 0.014f, 0.016f), Ink.Steel, -90, 8, 4);
                    s.Box(V(0, 0, 0.44f), V(0.03f, 0.026f, 0.1f), Ink.Umber, null, -0.1f);
                    s.Box(V(0, 0, 0.545f), V(0.032f, 0.024f, 0.14f), Ink.EmberGlow, null, 0.25f, 0.9f);
                    break;
                case Cargo.Rod:
                    s.Rod(V(0, 0, -0.26f), V(0, 0, 0.12f), 0.013f, 0.011f, Ink.Leather, 8);
                    s.Rod(V(0, 0, 0.12f), V(0, 0.02f, 0.9f), 0.0095f, 0.006f, Ink.Wood, 7, 0.06f);
                    s.Rod(V(0, 0.02f, 0.9f), V(0, 0, 1.6f), 0.006f, 0.0025f, Ink.Wood, 6, 0.06f);
                    foreach (float z in new[] { 0.3f, 0.6f, 0.9f, 1.2f }) s.Rod(V(0, z * 0.02f, z), V(0, z * 0.02f, z + 0.014f), 0.0115f - z * 0.004f, 0.0115f - z * 0.004f, Ink.Rope, 6);
                    break;
                case Cargo.Taper:
                    s.Rod(V(0, 0, -0.07f), V(0, 0, 0.2f), 0.0125f, 0.011f, Ink.OldBone, 9, 0.2f);
                    for (int i = 0; i < 3; i++) { var way = Quaternion.Euler(0, 0, i * 130 + 20); s.Rod(way * V(0, 0.011f, 0.19f), way * V(0, 0.0125f, 0.13f - i * 0.02f), 0.003f, 0.0045f, Ink.OldBone, 5, 0.25f); }
                    s.Rod(V(0, 0, 0.2f), V(0, 0.002f, 0.217f), 0.0018f, 0.0018f, Ink.Black, 4);
                    s.Rod(V(0, 0, -0.012f), V(0, 0, -0.004f), 0.036f, 0.04f, Ink.Gold, 12); // a small plate, against the wax
                    break;
                case Cargo.Rope:
                    for (int i = 0; i < 40; i++) { float a = -1.1f + i * 0.055f, twist = i * 0.9f; s.Rod(V(Mathf.Sin(twist) * 0.004f, Mathf.Cos(twist) * 0.004f, a), V(Mathf.Sin(twist + 0.9f) * 0.004f, Mathf.Cos(twist + 0.9f) * 0.004f, a + 0.055f), 0.011f, 0.011f, Ink.Rope, 6, i % 2 * 0.09f); }
                    break;
                case Cargo.Bandage:
                    s.Loft(12, Ink.White, new[] { new Ring(-0.045f, 0.012f), new Ring(-0.045f, 0.046f), new Ring(0.045f, 0.046f), new Ring(0.045f, 0.012f) });
                    s.Loft(10, Ink.Bone, new[] { new Ring(0.046f, 0.03f), new Ring(0.0475f, 0.012f) });
                    for (int i = 0; i < 5; i++) s.Box(V(0.05f + i * 0.045f, -0.004f * i * i, -0.044f + i * 0.004f), V(0.05f, 0.003f, 0.085f), Ink.White, Quaternion.Euler(0, 0, -5 - i * 9), 0.05f);
                    break;
                case Cargo.Letter:
                    s.Box(V(0, 0, 0.09f), V(0.13f, 0.004f, 0.19f), Ink.Bone, null, 0.2f);
                    s.Box(V(0, 0.003f, 0.05f), V(0.128f, 0.003f, 0.1f), Ink.Bone, Quaternion.Euler(2, 0, 0), 0.08f);
                    s.Ball(V(0, 0.006f, 0.1f), V(0.02f, 0.006f, 0.02f), Ink.Crimson, -90, 9, 4, 0.1f);
                    break;
                case Cargo.Bread:
                    s.Ball(V(0, 0.02f, 0.05f), V(0.07f, 0.05f, 0.12f), Ink.Leather, -90, 12, 7, 0.14f);
                    for (int i = -1; i <= 1; i++) s.Box(V(0, 0.064f - 0.01f * i * i, 0.05f + i * 0.065f), V(0.08f, 0.009f, 0.014f), Ink.Straw, Quaternion.Euler(i * 14, 24, 0), 0.05f);
                    break;
            }
            return Moved(s.Finish("Load " + what, null));
        }

        /// A full sack of burlap: heavy below, creased, its neck bound with rope and the rest of the cloth standing up like an ear.
        static void Sack(Shape s)
        {
            Vector4 Crease(Vector3 p)
            {
                float round = Mathf.Atan2(p.x, p.z), low = Mathf.InverseLerp(0.12f, -0.18f, p.y);
                float lump = Mathf.Sin(round * 3 + p.y * 14) * 0.007f + Mathf.Sin(round * 7 - p.y * 31) * 0.0035f, sag = Mathf.Max(0, Mathf.Sin(p.y * 42 + Mathf.Sin(round * 2) * 1.6f)) * 0.006f * low;
                Vector3 outward = new Vector3(p.x, 0, p.z).normalized * (lump + sag);
                return new Vector4(outward.x, 0, outward.z, lump * 9 + sag * 7);
            }
            s.Loft(26, Ink.Sack, new[]
            {
                new Ring(-0.27f, 0.03f, 0.03f, 0.03f, 0, -0.1f), new Ring(-0.262f, 0.13f), new Ring(-0.22f, 0.178f, 0.158f, 0.158f), new Ring(-0.16f, 0.198f, 0.172f, 0.172f, 0, 0.02f), new Ring(-0.1f, 0.202f, 0.174f, 0.174f, 0, 0.05f),
                new Ring(-0.04f, 0.194f, 0.166f, 0.166f, 0, 0.06f), new Ring(0.02f, 0.172f, 0.148f, 0.148f, 0, 0.08f), new Ring(0.07f, 0.136f, 0.12f, 0.12f, 0, 0.06f)
            }, false, 0, 2.3f, Crease);
            // The cloth gathers towards the neck in deep folds, and opens again above it.
            s.Group = 1;
            s.Loft(27, Ink.Sack, new[] { new Ring(0.055f, 0.142f, 0.126f, 0.126f, 0, 0.06f, 0.02f), new Ring(0.095f, 0.106f, 0.096f, 0.096f, 0, 0.05f, 0.09f), new Ring(0.13f, 0.066f, 0.062f, 0.062f, 0, 0, 0.17f), new Ring(0.152f, 0.044f, 0.043f, 0.043f, 0, -0.1f, 0.2f) }, false, 9);
            s.Loft(27, Ink.Sack, new[] { new Ring(0.152f, 0.043f, 0.042f, 0.042f, 0, -0.1f, 0.2f), new Ring(0.185f, 0.05f, 0.044f, 0.044f, 0, 0, 0.24f), new Ring(0.225f, 0.078f, 0.05f, 0.05f, 0, 0.08f, 0.3f), new Ring(0.262f, 0.094f, 0.052f, 0.052f, -0.012f, 0.14f, 0.34f) }, true, 9, 2, null, Ink.Umber);
            // The rope goes round three times and ends in a knot with two loose ends.
            s.Group = 2;
            for (int k = 0; k < 3; k++)
                for (int i = 0; i < 12; i++)
                {
                    float a = i * Mathf.PI / 6, b = a + Mathf.PI / 6, y = 0.137f + k * 0.013f;
                    s.Rod(V(Mathf.Sin(a) * 0.052f, y + i * 0.001f, Mathf.Cos(a) * 0.052f), V(Mathf.Sin(b) * 0.052f, y + (i + 1) * 0.001f, Mathf.Cos(b) * 0.052f), 0.0085f, 0.0085f, Ink.Rope, 6, 0.1f + i % 2 * 0.1f);
                }
            s.Ball(V(-0.012f, 0.15f, -0.062f), V(0.02f, 0.017f, 0.016f), Ink.Rope, -90, 8, 5, 0.15f);
            foreach (int side in new[] { -1, 1 })
            {
                Vector3 at = V(-0.012f, 0.148f, -0.066f), then = at + V(side * 0.04f, -0.035f, -0.03f), last = then + V(side * 0.012f, -0.075f, -0.024f);
                s.Rod(at, then, 0.0075f, 0.007f, Ink.Rope, 6, 0.12f); s.Rod(then, last, 0.007f, 0.0065f, Ink.Rope, 6, 0.05f); s.Ball(last, V(0.011f, 0.012f, 0.011f), Ink.Rope, -90, 6, 4, 0.12f);
            }
            // A seam with coarse stitches down the front, and a patch.
            for (int i = 0; i < 9; i++)
            {
                float y = -0.2f + i * 0.031f, r = 0.176f - Mathf.Max(0, y + 0.06f) * 0.42f;
                s.Box(V(0.07f, y, -r * 0.94f), V(0.026f, 0.006f, 0.008f), Ink.Rope, Quaternion.Euler(0, -22, i % 2 * 24 - 12), 0.05f);
            }
            var patch = Quaternion.Euler(4, 26, 8);
            s.Box(V(-0.094f, -0.07f, -0.148f), V(0.092f, 0.084f, 0.008f), Ink.Leather, patch, 0.02f);
            for (int i = 0; i < 8; i++) { float a = i * Mathf.PI / 4; s.Box(V(-0.094f, -0.07f, -0.148f) + patch * V(Mathf.Clamp(Mathf.Cos(a) * 1.3f, -1, 1) * 0.044f, Mathf.Clamp(Mathf.Sin(a) * 1.3f, -1, 1) * 0.04f, -0.006f), V(0.012f, 0.004f, 0.004f), Ink.Rope, patch * Quaternion.Euler(0, 0, i * 45), 0.15f); }
        }

        /// An open box with two bars, full of something.
        static void Box(Shape s, Action<int, float> fill)
        {
            s.Box(V(0, -0.075f, 0), V(0.42f, 0.02f, 0.3f), Ink.Wood, null, -0.05f);
            foreach (int side in new[] { -1, 1 })
            {
                for (int i = 0; i < 2; i++) { s.Box(V(0, -0.035f + i * 0.075f, side * 0.15f), V(0.44f, 0.062f, 0.018f), Ink.Wood, Quaternion.Euler(0, 0, side * (i - 0.5f)), 0.05f + i * 0.06f); s.Box(V(side * 0.21f, -0.035f + i * 0.075f, 0), V(0.018f, 0.062f, 0.3f), Ink.Wood, null, 0.02f + i * 0.06f); }
                foreach (int end in new[] { -1, 1 }) s.Box(V(side * 0.195f, 0, end * 0.162f), V(0.034f, 0.17f, 0.014f), Ink.Leather, null, 0.06f);
                foreach (int end in new[] { -1, 1 }) for (int k = 0; k < 2; k++) s.Ball(V(side * 0.195f, -0.035f + k * 0.075f, end * 0.17f), V(0.006f, 0.006f, 0.004f), Ink.Iron, -90, 6, 3);
            }
            s.Group = 1;
            for (int i = 0; i < 12; i++) fill(i, i * 0.618f % 1);
        }

        /// One metre along z, to be stretched: a fishing line, a cord.
        public static Mesh Thread => thread != null ? thread : thread = Small("Thread", s => s.Rod(Vector3.zero, V(0, 0, 1), 0.0022f, 0.0022f, Ink.White, 4, 0.2f));
        public static Mesh Float => floats != null ? floats : floats = Small("Float", s => { s.Ball(Vector3.zero, V(0.05f, 0.045f, 0.05f), Ink.Crimson, -90, 9, 6, 0.2f); s.Ball(V(0, -0.012f, 0), V(0.052f, 0.03f, 0.052f), Ink.White, -90, 9, 4, 0.2f); s.Rod(V(0, 0.03f, 0), V(0, 0.12f, 0), 0.007f, 0.005f, Ink.White, 5, 0.2f); });

        /// A small flame, for candles.
        public static Mesh Flame => flame != null ? flame : flame = FigureBody.Glow("Candle Flame", false, true);
        static Mesh flame;

        /// A cube of bone with its eyes; the value that lies up is found with DieTurn.
        public static Mesh Die => die != null ? die : die = Small("Die", s =>
        {
            s.Box(Vector3.zero, V(0.06f, 0.06f, 0.06f), Ink.Bone, null, 0.25f);
            for (int v = 1; v <= 6; v++)
            {
                var face = Quaternion.Inverse(DieTurn(v));
                foreach (var p in v == 1 ? new[] { Vector2.zero } : v == 2 ? new[] { new Vector2(-1, -1), new Vector2(1, 1) } : v == 3 ? new[] { new Vector2(-1, -1), Vector2.zero, new Vector2(1, 1) } :
                    v == 4 ? new[] { new Vector2(-1, -1), new Vector2(1, 1), new Vector2(-1, 1), new Vector2(1, -1) } : v == 5 ? new[] { new Vector2(-1, -1), new Vector2(1, 1), new Vector2(-1, 1), new Vector2(1, -1), Vector2.zero } :
                    new[] { new Vector2(-1, -1), new Vector2(1, 1), new Vector2(-1, 1), new Vector2(1, -1), new Vector2(-1, 0), new Vector2(1, 0) })
                    s.Ball(face * V(p.x * 0.016f, 0.0302f, p.y * 0.016f), V(0.0062f, 0.0015f, 0.0062f), Ink.Black, -90, 6, 2, -0.4f, face);
            }
        });

        /// How it lies when this value is up.
        public static Quaternion DieTurn(int value) => value == 1 ? Quaternion.identity : value == 6 ? Quaternion.Euler(180, 0, 0) : value == 2 ? Quaternion.Euler(90, 0, 0) : value == 5 ? Quaternion.Euler(-90, 0, 0) : value == 3 ? Quaternion.Euler(0, 0, 90) : Quaternion.Euler(0, 0, -90);

        /// The bare forearm of somebody else, one metre along z from his fist.
        public static Mesh Sleeve => sleeve != null ? sleeve : sleeve = Small("Sleeve", s =>
        {
            s.Rod(Vector3.zero, V(0, 0, 0.4f), 0.034f, 0.048f, Ink.Tan, 9, 0.05f);
            s.Rod(V(0, 0, 0.38f), V(0, 0, 1), 0.066f, 0.085f, Ink.Cloth, 9, 0.02f);
            s.Rod(V(0, 0, 0.375f), V(0, 0, 0.41f), 0.07f, 0.07f, Ink.Leather, 9);
            for (int i = 0; i < 4; i++) s.Ball(V(0.036f - i * 0.004f, 0.012f, -0.045f + i * 0.024f), V(0.03f, 0.022f, 0.0135f), Ink.Tan, -90, 7, 4, 0.05f);
            s.Ball(V(0, 0, -0.012f), V(0.04f, 0.038f, 0.05f), Ink.Tan, -90, 9, 6, 0.02f);
        });

        static Mesh Small(string name, Action<Shape> draw) { var s = new Shape(true) { Tone = 0.1f }; s.At(Middle); draw(s); return Moved(s.Finish(name, null)); }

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
