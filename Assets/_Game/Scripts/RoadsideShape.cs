using System;
using UnityEngine;

namespace ProtectTheKing
{
    /// The small things that lie and grow beside the roads. Every shape stands on the ground at zero.
    static class RoadsideShape
    {
        public enum Kind { FlyAgaric, BrownCaps, Shelves, Branch, Fork, LeafHeap, Pebbles, Boulder, Root, Bones, Skull, WhiteFlowers, BlueFlowers, Thistle, Cones, Nettles, Stump, Ferns, Milestone, Wheel, Boot, Shield, Arrows, Bucket, Horseshoe, Cairn }
        public const int Count = 26;

        static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

        public static Mesh Make(Kind kind)
        {
            var s = new Shape(true) { Group = 1, Tone = 0.04f };
            var dice = new System.Random(500 + (int)kind * 31);
            float R(float a, float b) => a + (float)dice.NextDouble() * (b - a);
            Vector3 Round(float r0, float r1, float y = 0) { float a = R(0, 6.283f), r = R(r0, r1); return V(Mathf.Sin(a) * r, y, Mathf.Cos(a) * r); }

            void Mushroom(Vector3 at, float high, float wide, Ink cap, Ink stem, bool dots, float flat)
            {
                Vector3 lean = V(R(-0.25f, 0.25f), 1, R(-0.25f, 0.25f)).normalized, top = at + lean * high;
                s.Made = Stuff.Skin;
                s.Tube(stem, 6, new[] { at - V(0, 0.02f, 0), at + lean * (high * 0.5f) + V(R(-0.01f, 0.01f), 0, 0), top }, new[] { wide * 0.3f, wide * 0.2f, wide * 0.18f });
                var way = Quaternion.FromToRotation(Vector3.up, lean);
                s.Ball(top, V(wide, wide * flat, wide), cap, -12, 9, 4, 0, way);
                s.Ball(top, V(wide * 0.94f, wide * 0.1f, wide * 0.94f), stem, -90, 9, 2, -0.15f, way); // the gills
                s.Made = null;
                if (dots) for (int i = 0; i < 7; i++) { float a = i * 2.4f, b = 0.35f + i % 3 * 0.24f; var d = V(Mathf.Sin(a) * b, 0, Mathf.Cos(a) * b); d.y = Mathf.Sqrt(Mathf.Max(0, 1 - b * b)) * flat; s.Ball(top + way * (d * wide), V(1, 0.5f, 1) * (wide * 0.12f), Ink.White, -90, 5, 2); }
            }
            void Twig(Vector3 from, Vector3 way, float length, float thick, int depth, Ink ink)
            {
                Vector3 side = Vector3.Cross(way, Vector3.up).normalized, mid = from + way * (length * 0.5f) + side * R(-0.12f, 0.12f) * length, end = from + way * length + side * R(-0.1f, 0.1f) * length;
                mid.y = Mathf.Max(thick * 0.6f, mid.y); end.y = Mathf.Max(thick * 0.4f, end.y);
                s.Tube(ink, 6, new[] { from, mid, end }, new[] { thick, thick * 0.78f, thick * 0.45f });
                if (depth <= 0) return;
                for (int i = 0; i < 3; i++) { float t = 0.3f + i * 0.24f; var at = t < 0.5f ? Vector3.Lerp(from, mid, t * 2) : Vector3.Lerp(mid, end, t * 2 - 1); Twig(at, Quaternion.Euler(R(-25, 5), (i % 2 == 0 ? 1 : -1) * R(28, 62), 0) * way, length * R(0.32f, 0.5f), thick * 0.5f, depth - 1, ink); }
            }
            void Leaf(Vector3 at, Vector3 way, float length, float wide, Ink ink, float droop, float shade = 0)
            {
                Vector3 side = Vector3.Cross(way, Vector3.up).normalized * wide, mid = at + way * (length * 0.55f) + V(0, droop * 0.35f, 0), tip = at + way * length - V(0, droop, 0), n = Vector3.Cross(side, way).normalized;
                if (n.y < 0) n = -n;
                s.Facet(n, ink, shade, at, mid - side, tip, mid + side); s.Facet(-n, ink, shade - 0.14f, at, mid - side, tip, mid + side);
            }
            void Stone(Vector3 at, float r, Ink ink, float flat)
            {
                s.Made = Stuff.Stone;
                float a = R(0, 6), b = R(0, 6), pale = R(-0.05f, 0.17f);
                s.Skin(ink, Around(9), new[] { -30f, 0, 24, 48, 70, 90 }, (u, v) =>
                {
                    float m = u * Mathf.Deg2Rad, k = v * Mathf.Deg2Rad, bump = 1 + 0.16f * Mathf.Sin(m * 2 + a) + 0.1f * Mathf.Sin(m * 5 + b) + 0.12f * Mathf.Sin(k * 5 + m + b);
                    return (at + V(Mathf.Sin(m) * Mathf.Cos(k), Mathf.Sin(k) * flat, Mathf.Cos(m) * Mathf.Cos(k)) * (r * bump), pale + 0.08f * Mathf.Sin(m * 3 + b), Color.Lerp(Color.white, new Color(0.5f, 0.66f, 0.3f), Mathf.Clamp01((v - 20) / 50) * Mathf.Clamp01(Mathf.Sin(m + a) + 0.4f)));
                }, p => p - at + V(0, r * 0.1f, 0));
                s.Made = null;
            }

            switch (kind)
            {
                case Kind.FlyAgaric: for (int i = 0; i < 5; i++) Mushroom(Round(0.03f, 0.24f), R(0.07f, 0.19f), R(0.05f, 0.1f), Ink.Crimson, Ink.Fur, true, R(0.45f, 0.8f)); break;
                case Kind.BrownCaps: for (int i = 0; i < 9; i++) Mushroom(Round(0.02f, 0.3f), R(0.05f, 0.13f), R(0.03f, 0.075f), i % 3 == 0 ? Ink.Rust : Ink.Leather, Ink.Fur, false, R(0.35f, 0.6f)); break;
                case Kind.Shelves: // a rotten log with fungus
                    s.Made = Stuff.Bark;
                    s.Tube(Ink.Bark, 9, new[] { V(-0.75f, 0.12f, 0), V(-0.1f, 0.14f, 0.05f), V(0.7f, 0.1f, -0.06f) }, new[] { 0.15f, 0.17f, 0.12f });
                    s.Made = Stuff.Wood;
                    foreach (var (x, r) in new[] { (-0.752f, 0.146f), (0.702f, 0.117f) }) s.Rod(V(x - 0.004f, x < 0 ? 0.12f : 0.1f, x < 0 ? 0 : -0.06f), V(x + 0.004f, x < 0 ? 0.12f : 0.1f, x < 0 ? 0 : -0.06f), r, r, Ink.Heartwood, 9);
                    s.Made = Stuff.Skin;
                    for (int i = 0; i < 9; i++) { float a = R(-0.5f, 1.1f); s.Ball(V(R(-0.6f, 0.55f), 0.13f + Mathf.Sin(a) * 0.13f, 0.03f + Mathf.Cos(a) * 0.15f), V(R(0.04f, 0.085f), 0.013f, R(0.04f, 0.07f)), i % 2 == 0 ? Ink.Fungus : Ink.Straw, -90, 7, 3, 0.05f, Quaternion.Euler(R(-12, 12), 0, 0)); }
                    s.Made = null; break;
                case Kind.Branch: Twig(V(-0.55f, 0.03f, 0), V(1, 0.03f, 0.1f).normalized, 1.25f, 0.032f, 2, Ink.Bark); break;
                case Kind.Fork: Twig(V(-0.35f, 0.035f, -0.2f), V(1, 0.08f, 0.3f).normalized, 0.9f, 0.04f, 1, Ink.DeadBark); Twig(V(-0.1f, 0.035f, -0.08f), V(0.5f, 0.1f, 1).normalized, 0.7f, 0.028f, 1, Ink.DeadBark); break;
                case Kind.LeafHeap:
                    for (int i = 0; i < 46; i++) { var at = Round(0, 0.42f); at.y = 0.12f * Mathf.Exp(-at.sqrMagnitude * 9) + R(0.004f, 0.02f); float a = R(0, 6.28f); Leaf(at, V(Mathf.Sin(a), R(-0.1f, 0.35f), Mathf.Cos(a)).normalized, R(0.07f, 0.13f), R(0.02f, 0.035f), i % 5 == 0 ? Ink.Gold : i % 3 == 0 ? Ink.Rust : i % 2 == 0 ? Ink.Leather : Ink.Hide, 0.015f, R(-0.2f, 0.1f)); }
                    break;
                case Kind.Pebbles: for (int i = 0; i < 8; i++) Stone(Round(0, 0.36f), R(0.035f, 0.11f), Ink.Cloth, R(0.5f, 0.8f)); break;
                case Kind.Boulder: Stone(V(0, 0.02f, 0), 0.34f, Ink.Cloth, 0.72f); Stone(V(0.36f, 0, 0.14f), 0.15f, Ink.Cloth, 0.7f); Stone(V(-0.26f, 0, 0.27f), 0.1f, Ink.Cloth, 0.6f); break;
                case Kind.Root:
                    s.Made = Stuff.Bark;
                    for (int i = 0; i < 4; i++) { float z = i * 0.13f - 0.2f, h = R(0.05f, 0.16f); s.Tube(Ink.Bark, 7, new[] { V(-0.7f + R(0, 0.2f), -0.05f, z + R(-0.1f, 0.1f)), V(-0.3f, h, z), V(0.05f, h * 0.4f, z * 0.6f + R(-0.1f, 0.1f)), V(0.35f, h * 0.9f, z * 1.4f), V(0.75f + R(-0.1f, 0.1f), -0.05f, z * 2) }, new[] { 0.02f, 0.045f, 0.05f, 0.04f, 0.015f }); }
                    s.Made = null; break;
                case Kind.Bones:
                    s.Tube(Ink.OldBone, 6, new[] { V(-0.35f, 0.035f, 0), V(0, 0.05f, 0.03f), V(0.38f, 0.03f, 0) }, new[] { 0.022f, 0.026f, 0.02f });
                    for (int i = 0; i < 6; i++) { float x = -0.25f + i * 0.1f, w = 0.2f - Mathf.Abs(i - 2) * 0.025f; for (int side = -1; side < 2; side += 2) if ((i + side) % 5 != 0) s.Tube(Ink.OldBone, 5, new[] { V(x, 0.045f, 0.015f), V(x + 0.01f, w * 0.85f, side * w * 0.6f), V(x + 0.03f, w * 0.75f, side * w * 1.05f), V(x + 0.05f, 0.03f, side * w * 1.15f) }, new[] { 0.012f, 0.012f, 0.01f, 0.004f }); }
                    break;
                case Kind.Skull: // of a deer, with one antler
                    s.Loft(8, Ink.OldBone, new[] { new Ring(0.02f, 0.05f, 0.04f, 0.05f), new Ring(0.06f, 0.075f, 0.13f, 0.09f, 0, 0.05f), new Ring(0.11f, 0.065f, 0.1f, 0.085f, 0, 0.08f), new Ring(0.145f, 0.02f, 0.02f, 0.03f) });
                    s.Box(V(0, 0.045f, 0.18f), V(0.055f, 0.045f, 0.14f), Ink.OldBone, Quaternion.Euler(8, 0, 0), 0.02f, 0.8f);
                    for (int side = -1; side < 2; side += 2) s.Ball(V(side * 0.055f, 0.08f, 0.07f), V(0.02f, 0.02f, 0.024f), Ink.Night, -90, 6, 3);
                    s.Tube(Ink.Antler, 6, new[] { V(0.05f, 0.12f, -0.03f), V(0.17f, 0.24f, -0.1f), V(0.24f, 0.4f, -0.05f), V(0.2f, 0.52f, 0.05f) }, new[] { 0.016f, 0.014f, 0.011f, 0.003f }); s.Tube(Ink.Antler, 5, new[] { V(0.17f, 0.24f, -0.1f), V(0.26f, 0.29f, 0.0f), V(0.28f, 0.38f, 0.06f) }, new[] { 0.011f, 0.008f, 0.002f });
                    break;
                case Kind.WhiteFlowers: case Kind.BlueFlowers: case Kind.Thistle:
                    for (int i = 0; i < 11; i++)
                    {
                        Vector3 at = Round(0.02f, 0.3f), top = at + V(R(-0.05f, 0.05f), R(0.14f, kind == Kind.Thistle ? 0.5f : 0.3f), R(-0.05f, 0.05f));
                        s.Rod(at, top, 0.005f, 0.003f, Ink.Moss, 3);
                        for (int k = 0; k < 2; k++) { float a = R(0, 6.28f); Leaf(Vector3.Lerp(at, top, 0.15f + k * 0.3f), V(Mathf.Sin(a), 0.7f, Mathf.Cos(a)).normalized, R(0.07f, 0.13f), 0.011f, Ink.Moss, 0.03f, R(-0.1f, 0.1f)); }
                        if (kind == Kind.WhiteFlowers) { for (int k = 0; k < 5; k++) { float a = k * 1.257f; Leaf(top, V(Mathf.Sin(a), 0.25f, Mathf.Cos(a)).normalized, 0.032f, 0.01f, Ink.White, 0.004f); } s.Ball(top + V(0, 0.005f, 0), V(0.009f, 0.007f, 0.009f), Ink.Gold, -90, 5, 2); }
                        else if (kind == Kind.BlueFlowers) for (int k = 0; k < 4; k++) s.Ball(Vector3.Lerp(at, top, 1 - k * 0.12f) + V(Mathf.Sin(k * 2.1f) * 0.018f, -0.005f, Mathf.Cos(k * 2.1f) * 0.018f), V(0.011f, 0.016f, 0.011f), k % 2 == 0 ? Ink.Violet : Ink.Sapphire, -90, 5, 3, 0.15f);
                        else { s.Ball(top, V(0.022f, 0.024f, 0.022f), Ink.DeepMoss, -90, 6, 3); for (int k = 0; k < 6; k++) { float a = k * 1.05f; s.Rod(top + V(0, 0.015f, 0), top + V(Mathf.Sin(a) * 0.022f, 0.05f, Mathf.Cos(a) * 0.022f), 0.005f, 0.002f, Dye.Rose, 3, 0.1f); } }
                    }
                    break;
                case Kind.Cones: for (int i = 0; i < 6; i++) { Vector3 at = Round(0.02f, 0.28f, 0.022f); var way = Quaternion.Euler(90 + R(-12, 12), R(0, 360), 0); s.Ball(at, V(0.026f, 0.042f, 0.026f), Ink.Leather, -90, 7, 5, R(-0.1f, 0.1f), way); for (int k = 0; k < 12; k++) { float a = k * 2.4f, y = -0.03f + k * 0.0055f; var d = V(Mathf.Sin(a), 0.4f, Mathf.Cos(a)); s.Box(at + way * (V(0, y, 0) + d * 0.022f), V(0.014f, 0.004f, 0.012f), Ink.Heartwood, way * Quaternion.LookRotation(d), 0.05f); } } break;
                case Kind.Nettles:
                    for (int i = 0; i < 7; i++) { Vector3 at = Round(0.02f, 0.24f), top = at + V(R(-0.06f, 0.06f), R(0.3f, 0.62f), R(-0.06f, 0.06f)); s.Rod(at, top, 0.006f, 0.003f, Ink.DeepMoss, 4); for (int k = 0; k < 8; k++) { float a = k * 1.57f + (k / 2) * 0.8f + i; Leaf(Vector3.Lerp(at, top, 0.25f + k * 0.1f), V(Mathf.Sin(a), 0.35f, Mathf.Cos(a)).normalized, 0.13f - k * 0.008f, 0.026f, k % 3 == 0 ? Ink.DeepMoss : Ink.Moss, 0.04f, R(-0.1f, 0.12f)); } }
                    break;
                case Kind.Stump:
                    s.Made = Stuff.Bark;
                    s.Loft(12, Ink.Bark, new[] { new Ring(-0.05f, 0.34f, 0.32f, 0.33f, 0, -0.1f, 0.14f), new Ring(0.06f, 0.25f, 0.24f, 0.25f, 0, 0, 0.09f), new Ring(0.2f, 0.2f, 0.2f, 0.2f, 0, 0, 0.05f), new Ring(0.34f, 0.19f, 0.185f, 0.19f, 0, 0.05f, 0.04f) }, true, 6);
                    s.Made = Stuff.Wood;
                    s.Rod(V(0, 0.3f, 0), V(0, 0.325f, 0), 0.185f, 0.18f, Ink.Heartwood, 12, 0.05f);
                    for (int i = 0; i < 5; i++) s.Box(V(R(-0.1f, 0.1f), 0.36f, -0.13f + i * 0.02f), V(0.05f, R(0.06f, 0.16f), 0.015f), Ink.Heartwood, Quaternion.Euler(R(-9, 9), 0, R(-9, 9)));
                    s.Made = null;
                    for (int i = 0; i < 4; i++) Mushroom(V(0.2f + R(0, 0.12f), 0, -0.16f + i * 0.1f), R(0.05f, 0.09f), R(0.025f, 0.045f), Ink.Straw, Ink.Fur, false, 0.5f);
                    break;
                case Kind.Ferns:
                    for (int i = 0; i < 8; i++)
                    {
                        float a = i * 0.785f + R(-0.2f, 0.2f), l = R(0.35f, 0.6f); Vector3 way = V(Mathf.Sin(a), 0, Mathf.Cos(a)), side = V(way.z, 0, -way.x);
                        Vector3 On(float t) => way * (l * t) + V(0, l * (0.95f * t - 0.95f * t * t) + 0.02f, 0);
                        for (int k = 1; k < 8; k++) { float t = k / 8f, w = 0.13f * Mathf.Sin(Mathf.PI * Mathf.Pow(1 - t, 0.75f)) + 0.02f; for (int e = -1; e < 2; e += 2) Leaf(On(t), (side * e + way * 0.45f - V(0, 0.15f, 0)).normalized, w, 0.017f, i % 3 == 0 ? Ink.DeepMoss : Ink.Moss, 0.012f, 0.1f * t - 0.08f); }
                        s.Tube(Ink.DeepMoss, 3, new[] { On(0), On(0.33f), On(0.66f), On(1) }, new[] { 0.005f, 0.004f, 0.003f, 0.001f });
                    }
                    break;
                case Kind.Milestone:
                    s.Made = Stuff.Stone; s.Tone = 0.14f;
                    s.At(Vector3.zero, Quaternion.Euler(4, 0, 6));
                    s.Loft(10, Ink.Cloth, new[] { new Ring(-0.1f, 0.19f, 0.13f, 0.13f, 0, -0.15f), new Ring(0.1f, 0.185f, 0.125f, 0.125f, 0, -0.05f), new Ring(0.6f, 0.17f, 0.115f, 0.115f), new Ring(0.74f, 0.13f, 0.1f, 0.1f, 0, 0.05f), new Ring(0.8f, 0.05f, 0.05f, 0.05f, 0, 0.05f), new Ring(0.81f, 0.001f, 0.001f, 0.001f) }, false, 0, 3);
                    for (int i = 0; i < 3; i++) s.Box(V(-0.05f + i * 0.05f, 0.5f, 0.121f), V(0.014f, 0.13f, 0.01f), Ink.Night); s.Box(V(0, 0.36f, 0.123f), V(0.15f, 0.014f, 0.01f), Ink.Night);
                    s.AtFeet(); Stone(V(0.22f, 0, 0.1f), 0.09f, Ink.Cloth, 0.6f); break;
                case Kind.Wheel:
                    s.At(V(0, 0.1f, 0), Quaternion.Euler(80, 0, 8));
                    for (int i = 0; i < 14; i++) if (i != 3 && i != 4) { float a = i * Mathf.PI / 7, b = a + Mathf.PI / 7; Vector3 p = V(Mathf.Cos(a), Mathf.Sin(a), 0) * 0.5f, q = V(Mathf.Cos(b), Mathf.Sin(b), 0) * 0.5f; s.Box((p + q) / 2, V((q - p).magnitude + 0.02f, 0.06f, 0.055f), Ink.Umber, Quaternion.Euler(0, 0, (a + b) / 2 * Mathf.Rad2Deg + 90), R(-0.05f, 0.08f)); }
                    s.Rod(V(0, 0, -0.08f), V(0, 0, 0.08f), 0.075f, 0.065f, Ink.Heartwood, 9);
                    for (int i = 0; i < 7; i++) if (i != 2) { float a = i * Mathf.PI * 2 / 7; var d = V(Mathf.Cos(a), Mathf.Sin(a), 0); s.Rod(d * 0.06f, d * (i == 4 ? 0.28f : 0.49f), 0.02f, 0.016f, Ink.Wood, 5); }
                    s.AtFeet(); break;
                case Kind.Boot:
                    s.At(V(0, 0.05f, 0), Quaternion.Euler(0, 0, 82));
                    s.Loft(9, Ink.Leather, new[] { new Ring(0, 0.04f, 0.17f, 0.05f, 0, -0.1f), new Ring(0.05f, 0.045f, 0.15f, 0.055f), new Ring(0.09f, 0.045f, 0.07f, 0.055f), new Ring(0.17f, 0.045f, 0.05f, 0.055f), new Ring(0.3f, 0.055f, 0.06f, 0.06f, 0, 0.05f) }, true);
                    s.Box(V(0, -0.008f, 0.05f), V(0.075f, 0.016f, 0.23f), Ink.Boot); s.AtFeet(); break;
                case Kind.Shield:
                    s.Made = Stuff.Wood;
                    s.At(V(0, 0.1f, 0), Quaternion.Euler(-74, 20, 0));
                    var line = new Vector2[16]; for (int i = 0; i < 16; i++) { float a = i * Mathf.PI / 8, r = i == 3 || i == 4 ? 0.24f : 0.36f; line[i] = new Vector2(Mathf.Cos(a) * r, Mathf.Sin(a) * r); }
                    s.Board(line, new Vector2(0.4f, 0.4f), Ink.Iron, Ink.Rust);
                    s.Made = null; s.AtFeet(); s.Ball(V(0, 0.16f, 0.02f), V(0.07f, 0.04f, 0.07f), Ink.Iron, 0, 8, 3); break;
                case Kind.Arrows:
                    for (int i = 0; i < 4; i++) { Vector3 at = Round(0.03f, 0.26f, -0.03f), way = V(R(-0.5f, 0.5f), 1, R(-0.4f, 0.4f)).normalized; float l = i == 2 ? 0.25f : R(0.45f, 0.6f); s.Rod(at, at + way * l, 0.006f, 0.006f, Ink.Wood, 4); if (i != 2) for (int k = 0; k < 3; k++) { var side = Quaternion.AngleAxis(k * 120, way) * Vector3.Cross(way, Vector3.right).normalized; Vector3 a = at + way * (l - 0.12f), b = at + way * (l - 0.01f), n = Vector3.Cross(side, way); s.Facet(n, Ink.Crimson, 0, a, a + side * 0.022f + way * 0.02f, b + side * 0.022f, b); s.Facet(-n, Ink.Crimson, -0.1f, a, a + side * 0.022f + way * 0.02f, b + side * 0.022f, b); } }
                    break;
                case Kind.Bucket:
                    s.At(V(0, 0.13f, 0), Quaternion.Euler(0, 0, 86));
                    s.Made = Stuff.Wood; s.Loft(11, Ink.Wood, new[] { new Ring(-0.14f, 0.1f), new Ring(0, 0.118f), new Ring(0.15f, 0.133f) }, true); s.Made = null;
                    foreach (float y in new[] { -0.09f, 0.09f }) s.Loft(11, Ink.Iron, new[] { new Ring(y, 0.116f + y * 0.11f), new Ring(y + 0.025f, 0.118f + y * 0.11f) }, true);
                    s.AtFeet(); break;
                case Kind.Horseshoe:
                    { var way = new Vector3[9]; var thick = new float[9]; for (int i = 0; i < 9; i++) { float a = Mathf.Lerp(-2.45f, 2.45f, i / 8f); way[i] = V(Mathf.Sin(a) * 0.065f, 0.012f, Mathf.Cos(a) * 0.075f); thick[i] = 0.011f; } s.Tube(Ink.Iron, 5, way, thick); for (int i = 0; i < 5; i++) Stone(Round(0.12f, 0.3f), R(0.02f, 0.05f), Ink.Cloth, 0.7f); }
                    break;
                case Kind.Cairn: // stones that somebody piled up
                    { float y = 0; for (int i = 0; i < 6; i++) { float r = 0.2f - i * 0.028f; Stone(V(R(-0.02f, 0.02f), y, R(-0.02f, 0.02f)), r, Ink.Cloth, 0.5f); y += r * 0.72f; } }
                    break;
            }
            var mesh = s.Finish("Roadside " + kind, null);
            return mesh;
        }

        static float[] Around(int parts) { var all = new float[parts + 1]; for (int i = 0; i <= parts; i++) all[i] = i * 360f / parts - 180; return all; }
    }
}
