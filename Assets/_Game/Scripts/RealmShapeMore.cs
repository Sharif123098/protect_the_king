using System.Collections.Generic;
using UnityEngine;

namespace ProtectTheKing
{
    /// The shapes of the later realms: graves, ice, blossom, bones, the sunken city, the giants, the cathedral, the swamp and the edge of the world.
    sealed partial class RealmShape
    {
        static readonly Color Slab = C(0.105f, 0.11f, 0.112f), SlabDark = C(0.052f, 0.056f, 0.058f), Moss = C(0.045f, 0.075f, 0.032f), Bark = C(0.045f, 0.035f, 0.030f), Ghost = C(0.16f, 0.75f, 0.34f, 0.85f),
            Snow = C(0.50f, 0.57f, 0.67f, 0.05f), Ice = C(0.13f, 0.36f, 0.56f, 0.30f), IceTip = C(0.36f, 0.66f, 0.86f, 0.42f), Needle = C(0.022f, 0.052f, 0.052f),
            Petal = C(0.56f, 0.19f, 0.29f, 0.17f), PetalDark = C(0.30f, 0.075f, 0.15f, 0.12f), PetalPale = C(0.72f, 0.38f, 0.47f, 0.22f), Warm = C(1, 0.44f, 0.13f, 1),
            Bone = C(0.36f, 0.32f, 0.24f, 0.03f), BoneDark = C(0.17f, 0.14f, 0.10f), Venom = C(0.38f, 0.85f, 0.10f, 0.9f),
            Marble = C(0.075f, 0.125f, 0.13f), Weed = C(0.018f, 0.12f, 0.075f, 0.10f), Coral = C(0.34f, 0.030f, 0.075f, 0.30f), CoralTip = C(0.80f, 0.15f, 0.10f, 0.55f), Sea = C(0.06f, 0.62f, 0.78f, 0.70f),
            Titan = C(0.135f, 0.14f, 0.15f), TitanDark = C(0.060f, 0.064f, 0.072f), Amber = C(1, 0.50f, 0.10f, 1),
            Gothic = C(0.15f, 0.135f, 0.125f), GothicDark = C(0.068f, 0.060f, 0.060f), Wax = C(0.50f, 0.40f, 0.26f, 0.12f),
            Mud = C(0.045f, 0.042f, 0.022f), Slime = C(0.40f, 0.72f, 0.06f, 0.65f), Leaf = C(0.040f, 0.085f, 0.020f, 0.04f),
            Void = C(0.032f, 0.028f, 0.052f), VoidPale = C(0.085f, 0.075f, 0.13f), Star = C(0.24f, 0.42f, 1, 0.95f);

        static Vector3 Turn(Vector3 v, float angle) => Quaternion.Euler(0, angle * Mathf.Rad2Deg, 0) * v;

        /// A block; its edges are a little uneven.
        void Box(Vector3 middle, Vector3 size, Quaternion lie, Color low, Color high, float top = 1)
        {
            var p = new Vector3[8];
            for (int i = 0; i < 8; i++) { float s = (i & 2) == 0 ? 1 : top; p[i] = middle + lie * V(((i & 1) == 0 ? -0.5f : 0.5f) * size.x * s, ((i & 2) == 0 ? -0.5f : 0.5f) * size.y, ((i & 4) == 0 ? -0.5f : 0.5f) * size.z * s); }
            void Side(int a, int b, int c, int d)
            {
                var to = (p[a] + p[b] + p[c] + p[d]) / 4 - middle; float shade = R(0.8f, 1.2f);
                Color Of(int i) => Shaded((i & 2) == 0 ? low : high, shade);
                Face(p[a], p[b], p[c], to, Of(a), Of(b), Of(c)); Face(p[a], p[c], p[d], to, Of(a), Of(c), Of(d));
            }
            Side(0, 1, 3, 2); Side(4, 5, 7, 6); Side(0, 2, 6, 4); Side(1, 3, 7, 5); Side(2, 3, 7, 6); Side(0, 1, 5, 4);
        }

        /// A smooth hose along points.
        void Tube(Vector3[] way, float[] thick, int sides, System.Func<float, Color> ink)
        {
            int first = points.Count, n = way.Length;
            Vector3 x = Vector3.zero;
            for (int k = 0; k < n; k++)
            {
                var along = (way[Mathf.Min(n - 1, k + 1)] - way[Mathf.Max(0, k - 1)]).normalized;
                x = k == 0 ? Vector3.Cross(along, Mathf.Abs(along.y) > 0.9f ? Vector3.right : Vector3.up).normalized : (x - along * Vector3.Dot(x, along)).normalized;
                var z = Vector3.Cross(x, along);
                var c = ink(k / (n - 1f));
                for (int i = 0; i <= sides; i++) { float a = i * Mathf.PI * 2 / sides; var to = x * Mathf.Sin(a) + z * Mathf.Cos(a); points.Add(way[k] + to * thick[k]); normals.Add(to); colours.Add(c); }
            }
            for (int k = 0; k < n - 1; k++) for (int i = 0; i < sides; i++) { int a = first + k * (sides + 1) + i, c = a + sides + 1; Smooth(a, a + 1, c + 1); Smooth(a, c + 1, c); }
        }
        void Smooth(int p, int q, int s)
        {
            var n = Vector3.Cross(points[q] - points[p], points[s] - points[p]);
            if (n.sqrMagnitude < 1e-12f) return;
            if (Vector3.Dot(n, normals[p] + normals[q] + normals[s]) < 0) (q, s) = (s, q);
            corners.Add(p); corners.Add(q); corners.Add(s);
        }
        /// The same, bent through three points.
        void Bow(Vector3 a, Vector3 b, Vector3 c, float from, float to, int parts, int sides, Color low, Color high)
        {
            var way = new Vector3[parts + 1]; var thick = new float[parts + 1];
            for (int i = 0; i <= parts; i++) { float t = i / (float)parts; way[i] = Vector3.Lerp(Vector3.Lerp(a, b, t), Vector3.Lerp(b, c, t), t); thick[i] = Mathf.Lerp(from, to, t); }
            Tube(way, thick, sides, t => Color.Lerp(low, high, t));
        }

        /// A lumpy round body.
        void Lump(Vector3 middle, Vector3 size, int sides, int rings, float rough, Color low, Color high)
        {
            var p = new Vector3[(rings + 1) * sides];
            for (int k = 0; k <= rings; k++) for (int i = 0; i < sides; i++)
            {
                float up = Mathf.PI * k / rings, a = i * Mathf.PI * 2 / sides + k * 0.3f, r = k == 0 || k == rings ? 1 : 1 + R(-rough, rough);
                p[k * sides + i] = middle + Vector3.Scale(V(Mathf.Sin(up) * Mathf.Sin(a), -Mathf.Cos(up), Mathf.Sin(up) * Mathf.Cos(a)) * r, size);
            }
            for (int k = 0; k < rings; k++) for (int i = 0; i < sides; i++)
            {
                int j = (i + 1) % sides; Vector3 a = p[k * sides + i], b = p[k * sides + j], c = p[(k + 1) * sides + i], d = p[(k + 1) * sides + j];
                float shade = R(0.78f, 1.22f); Color l = Shaded(Color.Lerp(low, high, k / (float)rings), shade), h = Shaded(Color.Lerp(low, high, (k + 1f) / rings), shade);
                Face(a, b, d, (a + d) / 2 - middle, l, l, h); Face(a, d, c, (a + d) / 2 - middle, l, h, h);
            }
        }

        /// A flat thing seen from both sides.
        void Sheet(Vector3 a, Vector3 b, Vector3 c, Color ink, Color tip) { var n = Vector3.Cross(b - a, c - a); Face(a, b, c, n, ink, ink, tip); Face(a, b, c, -n, ink, ink, tip); }
        void Pane(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color ink) { Sheet(a, b, c, ink, ink); Sheet(a, c, d, ink, ink); }

        /// Loose leaves or petals on the skin of a lump, so that its edge is ragged.
        void Flakes(Vector3 middle, Vector3 size, int many, float big, Color one, Color two)
        {
            for (int i = 0; i < many; i++)
            {
                float y = 1 - 2 * (i + 0.5f) / many, r = Mathf.Sqrt(1 - y * y), a = i * 2.4f + middle.x * 3;
                Vector3 to = V(Mathf.Sin(a) * r, y, Mathf.Cos(a) * r), at = middle + Vector3.Scale(to, size) * R(0.94f, 1.16f), side = Vector3.Cross(to, V(R(-1, 1), R(0.2f, 1), R(-1, 1))).normalized * big * R(0.6f, 1.2f), up = Vector3.Cross(side, to) + to * big * R(-0.2f, 0.6f);
                var ink = Color.Lerp(one, two, R(0, 1));
                Sheet(at - side, at + side * 0.4f - up * 0.5f, at + up, ink, Shaded(ink, 1.2f));
            }
        }

        /// Cracks in the ground, low enough to be walked over.
        void Cracks(int arms, Color core, Color hot, Color cold, Color crust)
        {
            for (int arm = 0; arm < arms; arm++)
            {
                float a = arm * 1.75f + 0.3f; Vector3 at = V(0, 0.055f, 0); float w = 0.085f;
                for (int k = 0; k < 4; k++)
                {
                    a += R(-0.65f, 0.65f); Vector3 next = at + Round(a, R(0.55f, 0.95f)), side = Round(a + 1.571f, 1); float thin = k == 3 ? 0.01f : w * R(0.55f, 0.9f);
                    Color from = k == 0 ? core : hot, end = k == 3 ? cold : hot; const float lip = 0.16f;
                    Face(at - side * w, at + side * w, next + side * thin, Vector3.up, from, from, end); Face(at - side * w, next + side * thin, next - side * thin, Vector3.up, from, end, end);
                    foreach (float to in new[] { -1f, 1f }) { Vector3 p = at + side * (w * to), q = next + side * (thin * to), low = side * (lip * to) - V(0, 0.09f, 0); Face(p, q, q + low, Vector3.up, crust, crust, crust); Face(p, q + low, p + low, Vector3.up, crust, crust, crust); }
                    at = next; w = thin;
                }
            }
        }

        /// A bare tree that grasps about.
        void Bare(float high, float thick, int arms, int sides, Color low, Color high2)
        {
            Vector3 bend = V(high * 0.10f, high * 0.45f, -high * 0.07f), top = V(-high * 0.04f, high, high * 0.09f);
            Bow(V(0, -0.4f, 0), bend, top, thick, thick * 0.22f, 6, sides, low, high2);
            for (int i = 0; i < 4; i++) { float a = i * 1.6f + 0.4f; Bow(V(0, 0.55f, 0), Round(a, thick * 1.3f, 0.25f), Round(a, thick * 2.3f, -0.2f), thick * 0.5f, thick * 0.15f, 2, 4, low, low); }
            for (int i = 0; i < arms; i++)
            {
                float t = 0.42f + 0.5f * i / arms, a = i * 2.4f, l = high * (0.42f - 0.2f * t);
                Vector3 from = Vector3.Lerp(Vector3.Lerp(V(0, -0.4f, 0), bend, t), Vector3.Lerp(bend, top, t), t), mid = from + Round(a, l * 0.7f, l * 0.12f), tip = from + Round(a + 0.5f, l, l * 0.6f);
                Bow(from, mid, tip, thick * (0.55f - 0.35f * t), 0.02f, 4, 4, low, high2);
                Bow(Vector3.Lerp(mid, tip, 0.3f), Vector3.Lerp(mid, tip, 0.6f) + Round(a - 0.9f, l * 0.2f), Vector3.Lerp(mid, tip, 0.6f) + Round(a - 1.2f, l * 0.42f, l * 0.18f), thick * 0.12f, 0.012f, 2, 3, low, high2);
            }
        }

        void More(Growth what, bool far)
        {
            int sides = far ? 5 : 8;
            var still = Quaternion.identity;
            switch (what)
            {
                // The graveyard
                case Growth.Obelisk: // a monument with a cross, and a grave light that is no candle
                    Box(V(0, 0.05f, 0), V(1.5f, 0.6f, 1.5f), still, Moss, SlabDark); Box(V(0, 0.62f, 0), V(1.1f, 0.6f, 1.1f), still, SlabDark, Slab, 0.92f);
                    Box(V(0.03f, 2.35f, 0), V(0.66f, 2.9f, 0.66f), Quaternion.Euler(1.5f, 7, 2), SlabDark, Slab, 0.7f); Box(V(0.08f, 3.88f, 0.03f), V(0.72f, 0.2f, 0.72f), Quaternion.Euler(1.5f, 7, 2), Slab, Slab);
                    Box(V(0.10f, 4.60f, 0.04f), V(0.18f, 1.3f, 0.16f), Quaternion.Euler(2, 7, 4), Slab, Slab); Box(V(0.12f, 4.80f, 0.04f), V(0.80f, 0.18f, 0.15f), Quaternion.Euler(2, 7, 4), Slab, Slab);
                    foreach (float to in new[] { -1f, 1f }) { Lump(V(0, 1.02f, to * 0.46f), V(0.045f, 0.10f, 0.045f), 5, 3, 0, Ghost, Ghost); Prism(V(0, 0.90f, to * 0.46f), V(0, 0.95f, to * 0.46f), 0.09f, 0.10f, 6, 0, SlabDark, Slab, 0); }
                    if (!far) for (int i = 0; i < 5; i++) Bow(Round(i * 1.3f, 0.62f, 0), Round(i * 1.3f + 0.4f, 0.55f, 1.1f), Round(i * 1.3f + 1, 0.40f, R(1.4f, 2.6f)), 0.045f, 0.012f, 3, 3, Moss, Moss);
                    break;
                case Growth.DeadOak: Bare(6.8f, 0.46f, far ? 6 : 10, sides, Bark, Shaded(Bark, 1.8f)); break;
                case Growth.Stones: // gravestones, sunk and leaning
                    for (int i = 0; i < 3; i++)
                    {
                        var at = V(-0.75f + i * 0.75f, 0, R(-0.3f, 0.3f)); float high = R(0.55f, 0.95f), w = R(0.40f, 0.52f); var lie = Quaternion.Euler(R(-14, 14), R(-15, 15), R(-11, 11));
                        Box(at + V(0, high * 0.42f, 0), V(w, high, 0.13f), lie, Shaded(Moss, 1.2f), Slab);
                        if (i == 1) { Box(at + lie * V(0, high * 1.1f, 0), V(0.11f, 0.5f, 0.10f), lie, Slab, Slab); Box(at + lie * V(0, high * 1.18f, 0), V(0.34f, 0.11f, 0.10f), lie, Slab, Slab); }
                        else Prism(at + lie * V(0, high * 0.92f, -0.065f), at + lie * V(0, high * 0.92f, 0.065f), w * 0.5f, w * 0.5f, 8, 0, Slab, Slab, 0);
                        if (!far) Lump(at + V(0, -0.03f, 0.62f), V(0.27f, 0.14f, 0.55f), 6, 4, 0.12f, Mud, Moss);
                    }
                    break;
                case Growth.OpenGrave: // something came out of it, and its light is still in there
                    for (int i = 0; i < 4; i++) { Vector3 P(int k) => V((k & 3) == 0 || (k & 3) == 3 ? -0.38f : 0.38f, 0.05f, (k & 3) < 2 ? -0.85f : 0.85f); Face(V(0, 0.05f, 0), P(i), P(i + 1), Vector3.up, Shaded(Ghost, 0.6f), Shaded(Ghost, 0.03f), Shaded(Ghost, 0.03f)); }
                    Box(V(0, 0.42f, 1.02f), V(0.62f, 1, 0.14f), Quaternion.Euler(-9, 4, 5), Moss, Slab); Box(V(0.72f, 0.16f, 0.1f), V(0.62f, 0.08f, 1.75f), Quaternion.Euler(0, 9, 24), Bark, Shaded(Bark, 2));
                    foreach (float to in new[] { -1f, 1f }) for (int i = 0; i < (far ? 2 : 4); i++) Lump(V(to * 0.52f, 0, -0.75f + i * 0.5f), V(0.22f, 0.17f, 0.32f), 5, 3, 0.2f, Mud, Mud);
                    break;

                // The frozen pass
                case Growth.IcePillar:
                    for (int i = 0; i < (far ? 5 : 9); i++) { float a = i * 2.4f, high = i == 0 ? 6.2f : R(1.2f, 4.6f), w = 0.14f + high * 0.065f; var at = Round(a, i == 0 ? 0 : 0.30f + 0.03f * i, -0.3f); Prism(at, at + Round(a, high * 0.09f, high), w, w * 0.55f, 6, w * 1.6f, Ice, IceTip, a); }
                    Lump(V(0, 0, 0), V(1.15f, 0.42f, 1.15f), sides + 1, 4, 0.1f, Snow, Snow);
                    break;
                case Growth.SnowPine: // heavy with snow
                    Tube(new[] { V(0, -0.4f, 0), V(0.05f, 3, 0), V(0, 6.8f, 0) }, new[] { 0.32f, 0.2f, 0.05f }, 5, _ => Bark);
                    for (int k = 0; k < (far ? 4 : 6); k++)
                    {
                        float t = k / (far ? 4f : 6f), y = 1.5f + t * 5.2f, r = 1.75f * (1 - t * 0.82f); int n = far ? 6 : 9;
                        for (int i = 0; i < n; i++)
                        {
                            float a = (i + k * 0.37f) * Mathf.PI * 2 / n, half = Mathf.PI / n * 1.12f, l = r * R(0.82f, 1.15f); Vector3 top = V(0, y + 1.15f * (1 - t * 0.35f), 0), tip = Round(a, l, y - 0.28f * r), one = Round(a - half, l * 0.62f, y + 0.05f), two = Round(a + half, l * 0.62f, y + 0.05f);
                            Face(top, one, tip, Round(a - 0.2f, 1, 1), Snow, Shaded(Snow, 0.8f), Shaded(Snow, 1.05f)); Face(top, tip, two, Round(a + 0.2f, 1, 1), Snow, Shaded(Snow, 1.05f), Shaded(Snow, 0.7f));
                            Vector3 low = V(0, y + 0.25f, 0); Face(low, one, tip, Vector3.down, Needle, Needle, Needle); Face(low, tip, two, Vector3.down, Needle, Needle, Needle);
                        }
                    }
                    break;
                case Growth.SnowRock:
                    for (int i = 0; i < 3; i++) { var at = Round(i * 2.1f, i == 0 ? 0 : 0.55f); float b = i == 0 ? 0.55f : R(0.2f, 0.36f); Lump(at, V(b, b * 0.75f, b * 0.9f), sides, 4, 0.16f, SlabDark, Slab); Lump(at + V(0, b * 0.42f, 0), V(b * 0.98f, b * 0.45f, b * 0.9f), sides, 4, 0.07f, Snow, Snow); }
                    break;
                case Growth.IceShards:
                    for (int i = 0; i < (far ? 4 : 8); i++) { float a = i * 2.4f, high = R(0.25f, 1.0f); var at = Round(a, 0.06f * i, -0.08f); Prism(at, at + Round(a, high * R(0.1f, 0.5f), high), 0.05f + high * 0.06f, 0.03f + high * 0.04f, 5, high * 0.25f, Ice, IceTip, a); }
                    break;

                // The valley of blossom
                case Growth.BlossomTall: case Growth.BlossomWide:
                {
                    bool wide = what == Growth.BlossomWide; float high = wide ? 3.7f : 5.4f, reach = wide ? 2.5f : 1.55f;
                    Vector3 mid = V(0.45f, high * 0.5f, -0.2f), top = V(-0.1f, high, 0.2f);
                    Bow(V(0, -0.4f, 0), mid, top, 0.42f, 0.15f, 6, sides, Shaded(Bark, 1.3f), Bark);
                    if (!far) for (int i = 0; i < 4; i++) Bow(V(0, 0.4f, 0), Round(i * 1.57f, 0.5f, 0.2f), Round(i * 1.57f + 0.2f, 0.95f, -0.15f), 0.2f, 0.06f, 2, 4, Bark, Bark);
                    int clouds = wide ? 7 : 6;
                    for (int i = 0; i < clouds; i++)
                    {
                        float a = i * 2.4f + 0.5f, r = i == 0 ? 0 : reach * R(0.65f, 1), b = R(0.75f, 1.1f) * (wide ? 1.1f : 1); var at = Round(a, r, high + (i == 0 ? 0.85f : R(-0.1f, 0.6f))); var size = V(b * 1.2f, b * 0.62f, b * 1.1f);
                        Bow(Vector3.Lerp(mid, top, 0.5f + 0.5f * R(0, 1)), Vector3.Lerp(top, at, 0.55f), at, 0.12f, 0.04f, far ? 1 : 3, far ? 3 : 4, Bark, Bark);
                        Lump(at, size, far ? 6 : 8, far ? 3 : 5, 0.14f, PetalDark, Petal);
                        Flakes(at, size, far ? 9 : 46, far ? 0.30f : 0.17f, Petal, PetalPale);
                    }
                    break;
                }
                case Growth.StoneLantern: // somebody still lights them
                    Prism(V(0, -0.2f, 0), V(0, 0.16f, 0), 0.34f, 0.30f, 6, 0, SlabDark, Slab, 0); Prism(V(0, 0.16f, 0), V(0, 0.78f, 0), 0.13f, 0.11f, 6, 0, SlabDark, Slab, 0); Prism(V(0, 0.78f, 0), V(0, 0.90f, 0), 0.20f, 0.27f, 6, 0, Slab, Slab, 0);
                    Prism(V(0, 0.90f, 0), V(0, 1.18f, 0), 0.17f, 0.17f, 6, 0, Warm, Shaded(Warm, 0.8f), 0);
                    for (int i = 0; i < 6; i++) { float a = i * Mathf.PI / 3; Box(Round(a, 0.185f, 1.04f), V(0.05f, 0.30f, 0.05f), Quaternion.Euler(0, i * 60, 0), SlabDark, SlabDark); }
                    Prism(V(0, 1.18f, 0), V(0, 1.24f, 0), 0.42f, 0.38f, 6, 0.26f, SlabDark, Slab, 0);
                    break;
                case Growth.BlossomBush:
                    for (int i = 0; i < 3; i++) { var at = Round(i * 2.1f, 0.33f, 0.28f); var size = Vector3.one * R(0.28f, 0.42f); Lump(at, size, 6, 3, 0.15f, Leaf, PetalDark); Flakes(at, size, far ? 7 : 34, far ? 0.13f : 0.10f, Petal, PetalPale); }
                    break;

                // Where the dragons lie
                case Growth.Rib: // one rib of a chest as high as a house
                    Bow(V(0, -0.6f, 0), V(-1.5f, 4.6f, 0.1f), V(1.7f, 7.6f, 0.2f), 0.62f, 0.10f, far ? 6 : 10, sides, BoneDark, Bone);
                    Lump(V(0, 0, 0), V(0.85f, 0.45f, 0.65f), sides, 4, 0.15f, BoneDark, BoneDark);
                    if (!far) for (int i = 0; i < 4; i++) { float t = 0.3f + i * 0.15f; Vector3 at = Vector3.Lerp(Vector3.Lerp(V(0, -0.6f, 0), V(-1.5f, 4.6f, 0.1f), t), Vector3.Lerp(V(-1.5f, 4.6f, 0.1f), V(1.7f, 7.6f, 0.2f), t), t); Sheet(at - V(0, 0.15f, 0), at + V(0, 0.15f, 0), at + V(R(-0.2f, 0.2f), -R(0.5f, 1.1f), 0.1f), BoneDark, SlabDark); }
                    break;
                case Growth.DragonSkull: // it looks at whoever passes
                {
                    Lump(V(0, 1.15f, -0.5f), V(0.95f, 0.85f, 1.05f), sides, 6, 0.06f, BoneDark, Bone); Box(V(0, 0.92f, 0.85f), V(1.05f, 0.62f, 1.75f), Quaternion.Euler(9, 0, 0), BoneDark, Bone, 0.72f); Box(V(0, 0.22f, 0.65f), V(0.92f, 0.28f, 2.1f), Quaternion.Euler(-4, 0, 0), BoneDark, BoneDark, 0.9f);
                    foreach (float to in new[] { -1f, 1f })
                    {
                        Lump(V(to * 0.55f, 1.35f, 0.24f), V(0.2f, 0.2f, 0.2f), 6, 4, 0, Venom, Venom); Box(V(to * 0.55f, 1.62f, 0.25f), V(0.6f, 0.16f, 0.55f), Quaternion.Euler(12, 0, to * -16), Bone, Bone);
                        Bow(V(to * 0.55f, 1.6f, -0.9f), V(to * 1.25f, 2.7f, -1.5f), V(to * 0.95f, 3.7f, -2.5f), 0.24f, 0.02f, 6, 5, Bone, BoneDark); Bow(V(to * 0.8f, 1.2f, -0.9f), V(to * 1.35f, 1.5f, -1.5f), V(to * 1.4f, 2.1f, -2), 0.15f, 0.015f, 4, 4, Bone, BoneDark);
                        for (int i = 0; i < (far ? 3 : 7); i++) { var at = V(to * (0.46f - i * 0.02f), 0.66f, 0.2f + i * 0.21f); Prism(at, at - V(to * -0.03f, 0.26f, 0), 0.055f, 0.03f, 4, 0.12f, Bone, Bone, 0); }
                    }
                    break;
                }
                case Growth.Bones:
                    for (int i = 0; i < (far ? 4 : 8); i++) { float a = i * 2.4f, l = R(0.35f, 0.8f), b = R(0, 6); Vector3 at = Round(a, 0.13f * i, 0.07f), way = Round(b, l * 0.5f, R(-0.03f, 0.12f)); Bow(at - way, at + V(0, 0.08f, 0), at + way, 0.05f, 0.04f, 3, 4, BoneDark, Bone); if (!far) { Lump(at - way, Vector3.one * 0.075f, 5, 3, 0.1f, Bone, Bone); Lump(at + way, Vector3.one * 0.075f, 5, 3, 0.1f, Bone, Bone); } }
                    Lump(V(0.1f, 0.16f, 0.1f), V(0.17f, 0.18f, 0.21f), 6, 4, 0.06f, BoneDark, Bone);
                    break;
                case Growth.Eggs: // not all of them are cold
                    for (int i = 0; i < (far ? 3 : 5); i++) { float b = R(0.17f, 0.3f); var at = Round(i * 2.4f, 0.12f + 0.09f * i, b * 0.9f); Turned(new[] { (at.y - b, 0.03f, Venom), (at.y - b * 0.4f, b * 0.8f, Shaded(Venom, 0.45f)), (at.y + b * 0.3f, b * 0.78f, C(0.10f, 0.13f, 0.05f, 0.25f)), (at.y + b * 1.35f, 0.015f, BoneDark) }, far ? 6 : 8, _ => V(at.x, 0, at.z), 0.03f); }
                    for (int i = 0; i < 7; i++) { float a = i * 0.9f; Bow(Round(a, 0.62f, 0), Round(a + 0.5f, 0.72f, 0.16f), Round(a + 1, 0.6f, 0.04f), 0.05f, 0.03f, 2, 3, Bark, BoneDark); }
                    break;

                // The sunken kingdom
                case Growth.SunkenColumn: // of a palace that nobody remembers
                {
                    bool Rib(int i) => i % 2 == 0; int n = far ? 8 : 14; float[] ys = { 0.5f, 2.2f, 3.9f, 5.3f };
                    Box(V(0, 0.02f, 0), V(1.45f, 0.5f, 1.45f), Quaternion.Euler(3, 12, -2), Shaded(Marble, 0.6f), Marble); Prism(V(0, 0.25f, 0), V(0, 0.5f, 0), 0.68f, 0.60f, 10, 0, Marble, Marble, 0);
                    for (int k = 0; k < 3; k++) { Vector3 off = V(R(-0.05f, 0.05f), 0, R(-0.05f, 0.05f)); for (int i = 0; i < n; i++) { float a = i * 6.2832f / n, b = (i + 1) * 6.2832f / n, ra = Rib(i) ? 0.52f : 0.46f, rb = Rib(i + 1) ? 0.52f : 0.46f; float end = k == 2 ? R(-0.5f, 0.4f) : 0; Vector3 p = off + Round(a, ra, ys[k]), q = off + Round(b, rb, ys[k]), s = off + Round(a, ra * 0.97f, ys[k + 1] + end), t = off + Round(b, rb * 0.97f, ys[k + 1] + end); Color l = Shaded(Marble, 0.75f + 0.12f * k), h = Shaded(Marble, 0.9f + 0.1f * k); Face(p, q, t, Round((a + b) / 2, 1), l, l, h); Face(p, t, s, Round((a + b) / 2, 1), l, h, h); Face(s, t, off + V(0, ys[k + 1], 0), Vector3.up, h, h, h); } }
                    for (int i = 0; i < (far ? 3 : 7); i++) { float a = i * 1.1f, y = R(0.6f, 3.2f); Vector3 at = Round(a, 0.5f, y), side = Round(a + 1.57f, 0.10f); Vector3 tip = Round(a + R(-0.3f, 0.3f), 0.85f, y + R(0.7f, 1.6f)), mid = Vector3.Lerp(at, tip, 0.5f) + Round(a, 0.16f); Sheet(at - side, at + side, mid, Weed, Shaded(Weed, 1.6f)); Sheet(mid - side * 0.8f, mid + side * 0.8f, tip, Weed, Shaded(Weed, 2)); }
                    break;
                }
                case Growth.CoralTree:
                    for (int i = 0; i < (far ? 5 : 8); i++)
                    {
                        float a = i * 2.4f, l = R(2.4f, 4.4f); Vector3 from = Round(a, 0.14f, -0.3f), mid = Round(a, 0.45f + 0.10f * i, l * 0.5f), tip = Round(a + 0.3f, 0.35f + 0.17f * i, l); Bow(from, mid, tip, 0.21f, 0.05f, 6, far ? 5 : 8, Shaded(Coral, 0.45f), CoralTip);
                        for (int k = 0; k < (far ? 1 : 3); k++) { float t = 0.45f + 0.18f * k; Vector3 at = Vector3.Lerp(Vector3.Lerp(from, mid, t), Vector3.Lerp(mid, tip, t), t); float b = a + (k % 2 == 0 ? 1.2f : -1.2f); Bow(at, at + Round(b, 0.4f, 0.2f), at + Round(b, 0.5f, 0.9f), 0.09f, 0.045f, 3, 4, Coral, CoralTip); }
                    }
                    break;
                case Growth.SeaGrass:
                    for (int i = 0; i < (far ? 7 : 16); i++) { float a = i * 2.4f, l = R(0.6f, 1.7f), r = 0.05f * i; Vector3 at = Round(a, r, -0.05f), side = Round(a + 1.2f, 0.055f), one = at + Round(a + 1, 0.16f, l * 0.35f), two = at + Round(a - 0.4f, 0.12f, l * 0.7f), tip = at + Round(a + 0.8f, 0.34f, l); var c = Shaded(Weed, R(0.8f, 1.7f)); Pane(at - side, at + side, one + side, one - side, c); Pane(one - side, one + side, two + side, two - side, Shaded(c, 1.2f)); Sheet(two - side, two + side, tip, c, Shaded(Sea, 0.6f)); }
                    break;
                case Growth.Anemones:
                    for (int i = 0; i < (far ? 2 : 4); i++) { var at = Round(i * 2.4f, 0.17f * i); float b = R(0.13f, 0.24f); Turned(new[] { (-0.1f, b * 1.2f, SlabDark), (b, b, Shaded(Sea, 0.3f)), (b * 1.7f, b * 1.05f, Shaded(Sea, 0.55f)), (b * 1.65f, 0.01f, Sea) }, 6, _ => at); for (int k = 0; k < (far ? 5 : 9); k++) { float a = k * 0.72f; Vector3 p = at + Round(a, b * 0.8f, b * 1.6f); Bow(p, p + Round(a, b * 0.6f, b * 0.9f), p + Round(a + 0.5f, b * 1.3f, b * 1.1f), 0.025f, 0.012f, 2, 3, Sea, Shaded(Sea, 1.3f)); } }
                    break;

                // The valley of giants
                case Growth.Colossus: // a king of stone who leans on his sword; under the hood it glimmers
                {
                    int n = far ? 7 : 12;
                    Box(V(0, 0.1f, 0), V(1.9f, 0.9f, 1.9f), Quaternion.Euler(0, 6, 0), TitanDark, TitanDark, 0.94f);
                    Turned(new[] { (0.5f, 0.88f, TitanDark), (2.6f, 0.70f, Titan), (4.6f, 0.62f, Titan), (6, 0.88f, Titan), (6.7f, 0.92f, Titan), (7.2f, 0.34f, TitanDark) }, n, _ => Vector3.zero, 0.035f);
                    Lump(V(0, 7.75f, 0.10f), V(0.52f, 0.72f, 0.55f), n, 6, 0.03f, TitanDark, Titan); Lump(V(0, 7.62f, 0.44f), V(0.32f, 0.42f, 0.22f), 7, 4, 0, Coal, Coal);
                    foreach (float to in new[] { -1f, 1f })
                    {
                        Lump(V(to * 0.13f, 7.72f, 0.65f), V(0.055f, 0.04f, 0.04f), 5, 3, 0, Amber, Amber); Lump(V(to * 0.98f, 6.45f, 0), V(0.44f, 0.42f, 0.46f), far ? 6 : 8, 4, 0.05f, TitanDark, Titan);
                        Bow(V(to * 1.02f, 6.3f, 0.05f), V(to * 1.25f, 4.9f, 0.55f), V(to * 0.12f, 4.55f, 1.12f), 0.29f, 0.19f, 5, far ? 5 : 7, Titan, Titan);
                    }
                    Box(V(0, 4.65f, 1.15f), V(0.42f, 0.32f, 0.36f), still, Titan, Titan); Box(V(0, 4.32f, 1.15f), V(1.35f, 0.17f, 0.2f), still, TitanDark, TitanDark); Box(V(0, 2.35f, 1.15f), V(0.42f, 3.9f, 0.11f), Quaternion.Euler(0, 0, 180), Titan, TitanDark, 0.9f);
                    break;
                }
                case Growth.GiantHand: // it reaches out of the earth
                    Turned(new[] { (-0.6f, 0.95f, TitanDark), (0.4f, 0.74f, TitanDark), (1.8f, 0.60f, Titan), (2.5f, 0.72f, Titan) }, far ? 6 : 10, y => V(0, 0, 0.06f * y), 0.05f);
                    Lump(V(0, 3.15f, 0.2f), V(0.95f, 1.02f, 0.46f), far ? 6 : 10, 6, 0.05f, Titan, Titan);
                    for (int i = 0; i < 4; i++) { float x = -0.68f + i * 0.45f, l = i == 0 || i == 3 ? 1.5f : 2; var at = V(x, 3.75f, 0.18f); var way = new[] { at, at + V(x * 0.18f, l * 0.42f, -0.05f), at + V(x * 0.25f, l * 0.78f, 0.28f), at + V(x * 0.22f, l * 0.88f, 0.78f) }; Tube(way, new[] { 0.24f, 0.235f, 0.20f, 0.12f }, far ? 5 : 7, _ => Titan); for (int k = 1; k < 3; k++) Lump(way[k], Vector3.one * 0.26f, 6, 4, 0.05f, TitanDark, Titan); }
                    Bow(V(0.75f, 2.7f, 0.25f), V(1.55f, 3, 0.55f), V(1.4f, 3.95f, 0.85f), 0.29f, 0.13f, 5, far ? 5 : 7, Titan, Titan);
                    break;
                case Growth.Rubble:
                    for (int i = 0; i < (far ? 3 : 6); i++) { float b = R(0.22f, 0.62f); Box(Round(i * 2.4f, 0.16f * i, b * 0.25f), V(b, b * 0.72f, b * 0.86f), Quaternion.Euler(R(-25, 25), R(0, 90), R(-25, 25)), TitanDark, Titan, R(0.8f, 1)); }
                    break;
                case Growth.FallenShield: // as wide as a cart
                {
                    var lie = Quaternion.Euler(-24, 0, 8); int n = far ? 8 : 14; Vector3 boss = V(0, 0.55f, 0);
                    for (int i = 0; i < n; i++) { float a = i * 6.2832f / n, b = (i + 1) * 6.2832f / n; Vector3 p = V(0, 0.32f, 0) + lie * Round(a, 0.9f), q = V(0, 0.32f, 0) + lie * Round(b, 0.9f), r = V(0, 0.42f, 0) + lie * Round(a, 0.72f), s = V(0, 0.42f, 0) + lie * Round(b, 0.72f); var c = i % 4 == 0 ? Amber * 0.35f : TitanDark; c.a = i % 4 == 0 ? 0.5f : 0; Face(p, q, s, Vector3.up, Titan, Titan, Titan); Face(p, s, r, Vector3.up, Titan, Titan, Titan); Face(r, s, boss, Vector3.up, c, c, Titan); Face(p, q, q - V(0, 0.6f, 0), Round(a, 1), TitanDark, TitanDark, TitanDark); Face(p, q - V(0, 0.6f, 0), p - V(0, 0.6f, 0), Round(a, 1), TitanDark, TitanDark, TitanDark); }
                    Lump(boss, V(0.22f, 0.13f, 0.22f), 7, 4, 0, Titan, Titan);
                    break;
                }

                // The forgotten cathedral
                case Growth.Pier: // a bundle of shafts that opens into ribs of a vault that has fallen
                    Prism(V(0, -0.3f, 0), V(0, 0.5f, 0), 0.92f, 0.80f, 8, 0, GothicDark, Gothic, 0.39f); Prism(V(0, 0.5f, 0), V(0, 8.2f, 0), 0.40f, 0.38f, 8, 0, GothicDark, Gothic, 0.39f);
                    for (int i = 0; i < (far ? 4 : 8); i++) { float a = i * 6.2832f / (far ? 4 : 8); Tube(new[] { Round(a, 0.52f, 0.45f), Round(a, 0.47f, 4), Round(a, 0.45f, 8.1f) }, new[] { 0.14f, 0.11f, 0.11f }, far ? 4 : 6, _ => Gothic); if (i % (far ? 1 : 2) == 0) Bow(Round(a, 0.4f, 8), Round(a, 0.75f, 10), Round(a, R(1.7f, 3.2f), R(10.4f, 11.2f)), 0.17f, 0.12f, 5, 4, Gothic, GothicDark); }
                    foreach (float y in new[] { 4.1f, 8.1f }) Prism(V(0, y - 0.14f, 0), V(0, y + 0.14f, 0), 0.60f, 0.70f, 8, 0, Gothic, Gothic, 0.39f);
                    break;
                case Growth.GlassWindow: // the glass still shines, though there is no sun behind it
                {
                    Color[] glass = { C(0.85f, 0.05f, 0.07f, 0.72f), C(0.05f, 0.14f, 0.92f, 0.72f), C(1, 0.55f, 0.06f, 0.75f), C(0.05f, 0.62f, 0.24f, 0.66f), C(0.48f, 0.07f, 0.72f, 0.70f) };
                    Box(V(0, 0.45f, 0), V(1.9f, 1.4f, 0.5f), still, GothicDark, Gothic, 0.96f);
                    foreach (float to in new[] { -1f, 1f }) { Box(V(to * 0.86f, 2.9f, 0), V(0.24f, 3.7f, 0.42f), still, Gothic, Gothic); Bow(V(to * 0.86f, 4.6f, 0), V(to * 0.80f, 5.75f, 0), V(0, 6.5f, 0), 0.19f, 0.17f, 5, 5, Gothic, Gothic); }
                    Box(V(0, 3.1f, 0), V(0.10f, 4, 0.16f), still, GothicDark, GothicDark); int rows = far ? 5 : 9, across = far ? 2 : 4;
                    for (int y = 0; y < rows; y++) for (int x = 0; x < across; x++)
                    {
                        float y0 = 1.2f + 4.9f * y / rows, y1 = 1.2f + 4.9f * (y + 0.93f) / rows; float Half(float h) => h < 4.6f ? 0.74f : 0.74f * Mathf.Sqrt(Mathf.Max(0, 1 - (h - 4.6f) * (h - 4.6f) / 3.3f)); float X(float h, float k) => Half(h) * (k / across * 2 - 1);
                        if (dice.NextDouble() < 0.14) continue; // broken long ago
                        Pane(V(X(y0, x + 0.05f), y0, 0), V(X(y0, x + 0.95f), y0, 0), V(X(y1, x + 0.95f), y1, 0), V(X(y1, x + 0.05f), y1, 0), Shaded(glass[(x * 2 + y * 3 + (x ^ y)) % 5], R(0.55f, 1)));
                    }
                    break;
                }
                case Growth.Candles:
                    for (int i = 0; i < (far ? 5 : 10); i++) { float high = R(0.12f, 0.55f); var at = Round(i * 2.4f, 0.055f * i); Prism(at - V(0, 0.05f, 0), at + V(0, high, 0), 0.05f, 0.04f, 6, 0, Wax, Shaded(Wax, 1.5f), 0); Prism(at + V(0, high + 0.01f, 0), at + V(0, high + 0.07f, 0), 0.012f, 0.026f, 4, 0.10f, Warm, Warm, 0); }
                    break;
                case Growth.Pew: // benches, and slabs with names on them
                    Box(V(0, 0.40f, 0), V(1.5f, 0.08f, 0.38f), Quaternion.Euler(4, 0, 7), Bark, Shaded(Bark, 2)); Box(V(0, 0.75f, -0.22f), V(1.5f, 0.62f, 0.07f), Quaternion.Euler(-9, 0, 7), Bark, Shaded(Bark, 2)); foreach (float to in new[] { -1f, 1f }) Box(V(to * 0.70f, 0.36f + to * 0.06f, -0.05f), V(0.09f, 0.85f, 0.45f), Quaternion.Euler(0, 0, 7), Bark, Bark);
                    Box(V(0.35f, 0.02f, 0.85f), V(1.1f, 0.18f, 0.7f), Quaternion.Euler(3, 17, 2), GothicDark, Gothic);
                    break;

                // The swamp
                case Growth.PodStalk: // it nods after whoever passes
                    Bow(V(0, -0.3f, 0), V(-0.5f, 3.2f, 0.2f), V(0.7f, 4.7f, 0.1f), 0.24f, 0.09f, 8, sides, Mud, Leaf);
                    Turned(new[] { (3.45f, 0.05f, Slime), (3.7f, 0.36f, Slime), (4.2f, 0.46f, Shaded(Slime, 0.65f)), (4.7f, 0.24f, Leaf), (4.95f, 0.05f, Leaf) }, sides + 1, _ => V(0.78f, 0, 0.1f), 0.05f);
                    for (int i = 0; i < 6; i++) { float a = i * 1.05f, l = R(1, 1.7f); Vector3 side = Round(a + 1.57f, 0.2f), mid = Round(a, l * 0.55f, 0.75f), tip = Round(a, l, 0.15f); Sheet(mid - side, mid + side, V(0, 0.1f, 0), Leaf, Leaf); Sheet(mid - side, mid + side, tip, Leaf, Shaded(Leaf, 2)); }
                    if (!far) for (int i = 0; i < 6; i++) { float a = i * 1.05f; Bow(V(0.78f, 3.55f, 0.1f) + Round(a, 0.1f), V(0.78f, 3.2f, 0.1f) + Round(a, 0.2f), V(0.78f, 2.8f, 0.1f) + Round(a + 0.6f, 0.12f), 0.02f, 0.008f, 3, 3, Slime, Slime); }
                    break;
                case Growth.StiltTree:
                    for (int i = 0; i < (far ? 5 : 8); i++) { float a = i * 6.2832f / (far ? 5 : 8); Bow(V(0, 2.1f, 0), Round(a, 0.95f, 1.9f), Round(a + 0.15f, R(1, 1.35f), -0.3f), 0.15f, 0.08f, 5, far ? 4 : 5, Mud, Mud); }
                    Bow(V(0, 1.8f, 0), V(0.4f, 4.2f, 0.3f), V(-0.2f, 6.6f, 0), 0.36f, 0.13f, 6, sides, Mud, Bark);
                    for (int i = 0; i < 5; i++)
                    {
                        float a = i * 2.4f; Vector3 from = V(0.1f, 4.6f + i * 0.4f, 0.1f), tip = Round(a, 2.1f, 6.2f + (i % 3) * 0.45f); Bow(from, Round(a, 1.1f, 5.9f), tip, 0.11f, 0.03f, 4, 4, Mud, Bark); Lump(tip, V(1.0f, 0.36f, 0.95f), far ? 5 : 7, 3, 0.25f, Shaded(Leaf, 0.5f), Leaf);
                        for (int k = 0; k < (far ? 3 : 7); k++) { var at = Vector3.Lerp(from, tip, 0.35f + 0.1f * k) + V(0, 0.1f, 0); var side = Round(a + k, 0.09f); Sheet(at - side, at + side, at - V(R(-0.1f, 0.1f), R(0.9f, 2.1f), 0), Moss, Shaded(Moss, 0.5f)); }
                    }
                    break;
                case Growth.Reeds:
                    for (int i = 0; i < (far ? 7 : 15); i++) { float a = i * 2.4f, l = R(0.7f, 1.7f); Vector3 at = Round(a, 0.055f * i, -0.05f), tip = at + Round(a, 0.22f, l), side = Round(a + 1.57f, 0.025f); Sheet(at - side, at + side, tip, Leaf, Shaded(Leaf, 2)); if (i % 3 == 0) Prism(Vector3.Lerp(at, tip, 0.8f), tip, 0.035f, 0.035f, 5, 0.05f, i % 2 == 0 ? Slime : Bark, i % 2 == 0 ? Slime : Bark, 0); }
                    break;
                case Growth.SlimePool: // flat, and it glows from below
                    for (int i = 0; i < 4; i++) { var at = Round(i * 2.4f, 0.36f * i * 0.7f, 0.05f + 0.006f * i); float r = R(0.3f, 0.55f); int n = far ? 6 : 9; for (int k = 0; k < n; k++) { float a = k * 6.2832f / n, b = (k + 1) * 6.2832f / n; Face(at, at + Round(a, r), at + Round(b, r), Vector3.up, i % 2 == 0 ? Shaded(Slime, 0.55f) : Leaf, i % 2 == 0 ? Shaded(Slime, 0.18f) : Leaf, i % 2 == 0 ? Shaded(Slime, 0.18f) : Shaded(Leaf, 1.4f)); } }
                    for (int i = 0; i < (far ? 2 : 5); i++) { float b = R(0.05f, 0.13f); Lump(Round(i * 2, 0.15f * i, 0.07f), Vector3.one * b, 6, 4, 0, Slime, Shaded(Slime, 1.3f)); }
                    break;

                // The edge of the world
                case Growth.Monolith: // black, and split from top to bottom
                    foreach (float to in new[] { -1f, 1f }) { Box(V(to * 0.34f, 2.9f, 0), V(0.60f, 6.4f + to * 0.5f, 0.72f), Quaternion.Euler(1, 5, to * -1.6f), Void, VoidPale, 0.78f); }
                    foreach (float to in new[] { -1f, 1f }) { Face(V(-0.05f, 0, to * 0.33f), V(0.05f, 0, to * 0.33f), V(0.01f, 5.6f, to * 0.27f), V(0, 0, to), Star, Star, Shaded(Star, 0.6f)); }
                    for (int i = 0; i < (far ? 2 : 5); i++) { float b = R(0.10f, 0.26f); Lump(Round(i * 2.4f, R(0.7f, 1.2f), 5.5f + i * 0.55f), V(b, b * 1.4f, b), 5, 3, 0.2f, Void, VoidPale); }
                    break;
                case Growth.FloatRock: // the rest of the ground hangs above its own hole
                    Prism(V(0, -0.4f, 0), V(0, 1.3f, 0), 0.85f, 0.42f, 7, 0.35f, Void, VoidPale, 0.3f);
                    for (int i = 0; i < (far ? 4 : 8); i++) { float b = R(0.10f, 0.3f); Lump(Round(i * 2.4f, R(0.1f, 0.55f), 1.9f + i * 0.17f), V(b, b * 0.8f, b), 5, 3, 0.2f, Void, VoidPale); }
                    Turned(new[] { (3.2f, 0.04f, Star), (3.7f, 0.35f, Shaded(Star, 0.35f)), (4.5f, 1.0f, Void), (5.2f, 1.75f, VoidPale), (5.45f, 1.7f, VoidPale), (5.6f, 0.02f, Shaded(VoidPale, 1.3f)) }, far ? 7 : 11, _ => Vector3.zero, 0.09f);
                    for (int i = 0; i < 4; i++) { float a = i * 1.7f; Bow(Round(a, 0.8f, 4.3f), Round(a, 0.95f, 3.7f), Round(a + 0.4f, 0.8f, R(2.4f, 3.2f)), 0.06f, 0.012f, 3, 3, Bark, Bark); }
                    for (int i = 0; i < 2; i++) { var at = Round(i * 3, 0.7f, 5.5f); Prism(at, at + V(0.1f, 1.1f - i * 0.4f, 0), 0.2f, 0.15f, 5, 0.2f, VoidPale, VoidPale, 0); }
                    break;
                case Growth.HoverStones:
                    for (int i = 0; i < (far ? 4 : 8); i++) { float b = R(0.06f, 0.24f); Lump(Round(i * 2.4f, 0.10f * i, 0.12f + 0.22f * i), V(b, b * 0.75f, b), 6, 3, 0.2f, i % 3 == 0 ? Shaded(Star, 0.5f) : Void, VoidPale); }
                    break;
                case Growth.Rift: Cracks(far ? 3 : 4, Shaded(Star, 1.4f), Star, Shaded(Star, 0.3f), Void); break;
                default: Late(what, far); break;
            }
        }
    }
}
