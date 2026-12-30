using System.Collections.Generic;
using UnityEngine;

namespace ProtectTheKing
{
    /// What grows in the realms. The first ones of each realm stand on the trunks of trees and are tall, the others stand where bushes were.
    enum Growth { Basalt, Charred, EmberRock, Fissure, TallCap, FlatCap, CapGroup, Puffs, Column, Cluster, Shards, Spike }

    /// Their shapes, made once when the world is loaded. Colour: the paint; its alpha: how much of it shines by itself. All stand on zero.
    sealed class RealmShape
    {
        public const int Count = 12;

        readonly List<Vector3> points = new List<Vector3>(), normals = new List<Vector3>();
        readonly List<Color> colours = new List<Color>();
        readonly List<int> corners = new List<int>();
        readonly System.Random dice;

        RealmShape(int seed) => dice = new System.Random(seed);
        float R(float a, float b) => a + (float)dice.NextDouble() * (b - a);
        static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
        static Color C(float r, float g, float b, float glow = 0) => new Color(r, g, b, glow);
        static Vector3 Round(float angle, float r, float y = 0) => new Vector3(Mathf.Sin(angle) * r, y, Mathf.Cos(angle) * r);

        static readonly Color Rock = C(0.115f, 0.10f, 0.15f), DarkRock = C(0.060f, 0.052f, 0.085f), Violet = C(0.42f, 0.13f, 0.95f, 0.62f), Cyan = C(0.07f, 0.55f, 0.90f, 0.62f), Rose = C(0.90f, 0.16f, 0.55f, 0.55f),
            Lava = C(0.60f, 0.050f, 0.004f, 1), Hot = C(0.85f, 0.17f, 0.014f, 1), Black = C(0.030f, 0.026f, 0.027f), Ash = C(0.062f, 0.055f, 0.055f), Coal = C(0.026f, 0.022f, 0.021f),
            Stem = C(0.34f, 0.42f, 0.36f, 0.06f), Gill = C(0.04f, 0.62f, 0.44f, 0.62f), Cap = C(0.030f, 0.15f, 0.21f, 0.10f), CapRim = C(0.05f, 0.42f, 0.46f, 0.35f), Spot = C(0.40f, 1, 0.80f, 0.85f), Plum = C(0.20f, 0.05f, 0.25f, 0.08f), PlumRim = C(0.55f, 0.12f, 0.60f, 0.35f);

        /// One flat face that looks towards a side.
        void Face(Vector3 a, Vector3 b, Vector3 c, Vector3 to, Color ca, Color cb, Color cc)
        {
            var n = Vector3.Cross(b - a, c - a);
            if (n.sqrMagnitude < 1e-10f) return; // no direction: such a corner would blind the picture
            if (Vector3.Dot(n, to) < 0) { (b, c) = (c, b); (cb, cc) = (cc, cb); n = -n; }
            n.Normalize();
            for (int i = 0; i < 3; i++) { corners.Add(points.Count); points.Add(i == 0 ? a : i == 1 ? b : c); normals.Add(n); colours.Add(i == 0 ? ca : i == 1 ? cb : cc); }
        }

        /// A column with flat sides from foot to head; tip above 0 ends it in a point.
        void Prism(Vector3 foot, Vector3 head, float thick, float thin, int sides, float tip, Color low, Color high, float turn)
        {
            Vector3 up = (head - foot).normalized, x = Vector3.Cross(up, Mathf.Abs(up.y) > 0.9f ? Vector3.right : Vector3.up).normalized, z = Vector3.Cross(x, up);
            Vector3 P(Vector3 at, float r, int i) { float a = turn + i * Mathf.PI * 2 / sides; return at + (x * Mathf.Sin(a) + z * Mathf.Cos(a)) * r; }
            for (int i = 0; i < sides; i++)
            {
                Vector3 a = P(foot, thick, i), b = P(foot, thick, i + 1), c = P(head, thin, i), d = P(head, thin, i + 1), to = (a + b) / 2 - foot;
                float shade = 0.42f + 0.85f * ((i * 7 + 3) % 5) / 4f;
                Color l = Shaded(low, shade), h = Shaded(high, shade);
                Face(a, b, d, to, l, l, h); Face(a, d, c, to, l, h, h);
                Face(c, d, head + up * tip, tip > 0 ? to + up * thin : up, h, h, tip > 0 ? Shaded(high, 1.25f) : h);
            }
        }
        static Color Shaded(Color c, float by) => new Color(Mathf.Min(1, c.r * by), Mathf.Min(1, c.g * by), Mathf.Min(1, c.b * by), c.a);

        /// A round body with smooth sides out of rings: height, radius, colour. bend: how far each ring is pushed aside.
        void Turned((float y, float r, Color c)[] rings, int sides, System.Func<float, Vector3> bend, float lumps = 0, float wide = 1)
        {
            int first = points.Count;
            float lump = R(0, 6);
            for (int k = 0; k < rings.Length; k++)
            {
                var (y, r, c) = rings[k];
                var before = rings[Mathf.Max(0, k - 1)]; var after = rings[Mathf.Min(rings.Length - 1, k + 1)];
                float dy = after.y - before.y, dr = after.r - before.r;
                for (int i = 0; i <= sides; i++)
                {
                    float a = i * Mathf.PI * 2 / sides, bump = 1 + lumps * (Mathf.Sin(a * 3 + lump + y) + 0.6f * Mathf.Sin(a * 5 - y * 1.7f + lump));
                    points.Add(bend(y) + Round(a, r * bump * wide, y));
                    var n = Round(a, dy, -dr);
                    normals.Add(n.sqrMagnitude > 1e-8f ? n.normalized : Vector3.up);
                    colours.Add(c);
                }
            }
            for (int k = 0; k < rings.Length - 1; k++)
                for (int i = 0; i < sides; i++)
                {
                    int a = first + k * (sides + 1) + i, b = a + 1, c = a + sides + 1, d = c + 1;
                    void Tri(int p, int q, int s)
                    {
                        var n = Vector3.Cross(points[q] - points[p], points[s] - points[p]);
                        if (n.sqrMagnitude < 1e-12f) return;
                        if (Vector3.Dot(n, normals[p] + normals[q] + normals[s]) < 0) (q, s) = (s, q);
                        corners.Add(p); corners.Add(q); corners.Add(s);
                    }
                    Tri(a, b, d); Tri(a, d, c);
                }
        }

        /// A mushroom: stem with a skirt, a cap whose gills glow below, and spots on it.
        void Mushroom(Vector3 at, float high, float wide, float dome, Vector3 lean, Color cap, Color rim, int sides, int spots)
        {
            Vector3 Bend(float y) { float t = Mathf.Clamp01(y / high); return at + lean * (t * t); }
            float stem = Mathf.Lerp(0.13f, 0.19f, dome) * wide;
            Turned(new[] { (-0.35f, stem * 1.7f, Stem), (high * 0.12f, stem * 1.15f, Stem), (high * 0.55f, stem * 0.8f, Shaded(Stem, 0.8f)), (high * 0.97f, stem, new Color(0.20f, 0.60f, 0.45f, 0.35f)) }, Mathf.Max(5, sides - 3), Bend, 0.05f);
            float h = wide * dome;
            Turned(new[] { (high * 0.95f, stem * 0.9f, Shaded(Gill, 1.45f)), (high - h * 0.10f, wide * 0.6f, Shaded(Gill, 0.7f)), (high - h * 0.20f, wide * 0.97f, Shaded(Gill, 0.38f)), (high - h * 0.12f, wide * 1.03f, rim) }, sides, _ => at + lean);
            Turned(new[] { (high - h * 0.12f, wide * 1.03f, rim), (high + h * 0.18f, wide * 0.93f, Color.Lerp(rim, cap, 0.6f)), (high + h * 0.62f, wide * 0.62f, cap), (high + h * 0.90f, wide * 0.28f, cap), (high + h, 0.02f, cap) }, sides, _ => at + lean);
            for (int i = 0; i < spots; i++)
            {
                float a = i * 2.4f + high, t = 0.25f + 0.6f * ((i * 5 + 2) % 7) / 7f, r = wide * Mathf.Lerp(0.92f, 0.3f, t), y = high + h * Mathf.Lerp(0.2f, 0.89f, t), s = wide * (0.05f + 0.05f * ((i * 3) % 4) / 3f);
                Vector3 out3 = (Round(a, 1) * (1 - t * 0.6f) + Vector3.up * (0.4f + t)).normalized, middle = at + lean + Round(a, r, y) + out3 * 0.02f, side = Vector3.Cross(out3, Vector3.up).normalized * s, up = Vector3.Cross(side, out3);
                Face(middle - side, middle + up * 0.9f, middle + side, out3, Spot, Spot, Spot); Face(middle - side, middle + side, middle - up * 0.9f, out3, Spot, Spot, Spot);
            }
        }

        /// far: fewer sides, for those that stand deeper in the fog.
        public static Mesh Make(Growth what, bool far)
        {
            var s = new RealmShape(900 + (int)what * 17);
            float R(float a, float b) => s.R(a, b);
            switch (what)
            {
                case Growth.Basalt: // hexagonal columns of different heights, glowing where they part
                    for (int i = 0; i < (far ? 6 : 9); i++)
                    {
                        float a = i * 2.4f, r = i == 0 ? 0 : 0.42f + 0.075f * i, high = (i == 0 ? 7.6f : R(1.6f, 6.8f)) * (1 - r * 0.35f);
                        var at = Round(a, r, -0.5f); var lean = Round(a, 0.12f * r * high);
                        s.Prism(at, at + V(0, 1.1f, 0) + lean * 0.15f, 0.36f, 0.34f, 6, 0, Lava, C(0.35f, 0.055f, 0.012f, 0.7f), 0.2f);
                        s.Prism(at + V(0, 1.1f, 0) + lean * 0.15f, at + V(0, high + 0.5f, 0) + lean, 0.34f, 0.31f, 6, 0, Black, Shaded(Ash, R(0.7f, 1.2f)), 0.2f);
                    }
                    break;
                case Growth.Charred: // a burnt trunk; the fire still sits in it
                {
                    Vector3 Bend(float y) => V(0.10f * Mathf.Sin(y * 0.7f), 0, 0.14f * Mathf.Sin(y * 0.5f + 1));
                    s.Turned(new[] { (-0.4f, 0.75f, Coal), (0.35f, 0.46f, C(0.20f, 0.022f, 0.006f, 0.4f)), (0.9f, 0.38f, Coal), (1.6f, 0.34f, Coal), (3.4f, 0.27f, Coal), (5.2f, 0.17f, Coal), (6.4f, 0.05f, Lava) }, far ? 5 : 8, Bend, 0.10f);
                    for (int i = 0; i < 5; i++) { float y = 2.2f + i * 0.75f, a = i * 2.2f, l = 1.7f - i * 0.2f; var from = Bend(y) + V(0, y, 0); var mid = from + Round(a, l * 0.55f, l * 0.25f); s.Prism(from, mid, 0.10f, 0.06f, 4, 0, Coal, Coal, 0); s.Prism(mid, mid + Round(a + 0.5f, l * 0.4f, l * 0.55f), 0.06f, 0.02f, 4, 0.1f, Coal, C(0.5f, 0.07f, 0.01f, 0.6f), 0); }
                    if (!far) for (int i = 0; i < 6; i++) { float y = 0.6f + i * 0.55f, a = i * 1.9f; Vector3 at = Bend(y) + Round(a, 0.40f - y * 0.035f, y), way = Round(a, 1); s.Face(at, at + V(0, 0.5f, 0) - way * 0.03f + Round(a + 1.57f, 0.05f), at + V(0, 0.18f, 0) + Round(a + 1.57f, 0.09f), way, Lava, Hot, Lava); }
                    break;
                }
                case Growth.EmberRock:
                    for (int i = 0; i < (far ? 2 : 4); i++)
                    {
                        float a = i * 1.7f, big = i == 0 ? 0.62f : R(0.2f, 0.4f); var at = Round(a, i == 0 ? 0 : 0.7f);
                        s.Prism(at + V(0, -0.2f, 0), at + V(0, big * 0.35f, 0), big * 1.05f, big, 6, 0, Lava, C(0.4f, 0.06f, 0.012f, 0.8f), a);
                        s.Prism(at + V(0, big * 0.35f, 0), at + V(R(-0.1f, 0.1f), big * 1.1f, R(-0.1f, 0.1f)), big, big * 0.55f, 6, big * 0.12f, Black, Ash, a + 0.3f);
                    }
                    break;
                case Growth.Fissure: // cracks in the ground: seen from above only, low enough to be walked over
                    for (int arm = 0; arm < (far ? 3 : 4); arm++)
                    {
                        float a = arm * 1.75f + 0.3f; Vector3 at = V(0, 0.055f, 0); float w = 0.085f;
                        for (int k = 0; k < 4; k++)
                        {
                            a += R(-0.65f, 0.65f); Vector3 next = at + Round(a, R(0.55f, 0.95f)), side = Round(a + 1.571f, 1); float thin = k == 3 ? 0.01f : w * R(0.55f, 0.9f);
                            Color hot = k == 0 ? Hot : Lava, end = k == 3 ? C(0.35f, 0.04f, 0.01f, 0.7f) : Lava, crust = Coal; const float lip = 0.16f;
                            s.Face(at - side * w, at + side * w, next + side * thin, Vector3.up, hot, hot, end); s.Face(at - side * w, next + side * thin, next - side * thin, Vector3.up, hot, end, end);
                            foreach (float to in new[] { -1f, 1f }) { Vector3 p = at + side * (w * to), q = next + side * (thin * to), low = side * (lip * to) - V(0, 0.09f, 0); s.Face(p, q, q + low, Vector3.up, crust, crust, crust); s.Face(p, q + low, p + low, Vector3.up, crust, crust, crust); }
                            at = next; w = thin;
                        }
                    }
                    break;
                case Growth.TallCap:
                    s.Mushroom(Vector3.zero, 5.6f, 1.9f, 0.62f, V(0.5f, 0, 0.25f), Cap, CapRim, far ? 8 : 14, far ? 5 : 11);
                    s.Mushroom(V(0.75f, 0, -0.35f), 2.1f, 0.75f, 0.7f, V(0.25f, 0, -0.2f), Cap, CapRim, far ? 6 : 9, far ? 0 : 5);
                    break;
                case Growth.FlatCap:
                    s.Mushroom(Vector3.zero, 3.9f, 2.7f, 0.26f, V(-0.3f, 0, 0.35f), Plum, PlumRim, far ? 9 : 15, far ? 4 : 9);
                    s.Mushroom(V(-0.6f, 0, 0.5f), 2.5f, 1.2f, 0.3f, V(-0.4f, 0, 0.3f), Plum, PlumRim, far ? 6 : 10, 0);
                    break;
                case Growth.CapGroup:
                    for (int i = 0; i < (far ? 4 : 7); i++) { float high = R(0.25f, 0.95f); s.Mushroom(Round(i * 2.4f, 0.12f + 0.09f * i), high, high * R(0.3f, 0.48f), R(0.4f, 0.8f), Round(i * 2.4f, 0.14f), i % 3 == 0 ? Plum : Cap, i % 3 == 0 ? PlumRim : CapRim, far ? 5 : 7, 0); }
                    break;
                case Growth.Puffs: // round ones, half in the ground, full of light
                    for (int i = 0; i < (far ? 3 : 6); i++) { float r = R(0.09f, 0.27f); var at = Round(i * 2.4f, 0.12f * i); s.Turned(new[] { (-r * 0.4f, r * 0.7f, Stem), (r * 0.35f, r, C(0.10f, 0.55f, 0.50f, 0.4f)), (r * 1.05f, r * 0.72f, Gill), (r * 1.4f, 0.01f, Spot) }, far ? 5 : 8, _ => at, 0.03f); }
                    break;
                case Growth.Column: // rock from floor to roof
                    s.Turned(new[] { (-0.6f, 1.45f, DarkRock), (0.9f, 0.86f, Rock), (3, 0.56f, Rock), (5, 0.50f, Shaded(Rock, 1.2f)), (7.5f, 0.68f, Rock), (9.6f, 1.25f, DarkRock), (12, 2.6f, DarkRock) }, far ? 6 : 10, y => V(0.16f * Mathf.Sin(y * 0.8f), 0, 0.13f * Mathf.Sin(y * 0.6f + 2)), 0.09f);
                    for (int i = 0; i < (far ? 3 : 7); i++) { float a = i * 2.4f; var at = Round(a, 0.75f, R(-0.1f, 0.5f)); s.Prism(at, at + Round(a, R(0.25f, 0.6f), R(0.5f, 1.25f)), R(0.08f, 0.15f), R(0.06f, 0.1f), 5, 0.22f, Shaded(i % 3 == 0 ? Cyan : Violet, 0.6f), i % 3 == 0 ? Cyan : Violet, a); }
                    break;
                case Growth.Cluster:
                    for (int i = 0; i < (far ? 5 : 10); i++)
                    {
                        float a = i * 2.4f, lean = i == 0 ? 0.08f : R(0.2f, 0.62f), high = i == 0 ? 4.1f : R(1, 3.1f), thick = 0.1f + high * 0.075f; var at = Round(a, i == 0 ? 0 : 0.25f + 0.04f * i, -0.35f); var ink = i % 5 == 3 ? Rose : i % 2 == 0 ? Violet : Cyan;
                        s.Prism(at, at + Round(a, high * lean, high), thick * 0.85f, thick, 6, thick * 1.9f, Shaded(ink, 0.45f), ink, a);
                    }
                    for (int i = 0; i < (far ? 0 : 5); i++) { var at = Round(i * 1.26f + 0.4f, 0.62f, -0.2f); s.Prism(at, at + V(0, R(0.3f, 0.55f), 0), 0.36f, 0.2f, 5, 0.08f, DarkRock, Rock, i); }
                    break;
                case Growth.Shards:
                    for (int i = 0; i < (far ? 4 : 8); i++) { float a = i * 2.4f, high = R(0.18f, 0.7f); var at = Round(a, 0.05f * i, -0.08f); var ink = i % 3 == 0 ? Violet : Cyan; s.Prism(at, at + Round(a, high * R(0.1f, 0.6f), high), 0.035f + high * 0.06f, 0.03f + high * 0.06f, 5, high * 0.2f, Shaded(ink, 0.5f), ink, a); }
                    break;
                case Growth.Spike: // stalagmites
                    for (int i = 0; i < 3; i++) { float high = i == 0 ? 1.7f : R(0.5f, 1); var at = Round(i * 2.1f, i == 0 ? 0 : 0.42f); s.Turned(new[] { (-0.2f, high * 0.27f, DarkRock), (high * 0.3f, high * 0.15f, Rock), (high * 0.7f, high * 0.07f, Shaded(Rock, 1.25f)), (high, 0.012f, Shaded(Rock, 1.5f)) }, far ? 5 : 7, _ => at, 0.08f); }
                    break;
            }
            return s.Done(what + (far ? " far" : ""));
        }

        Mesh Done(string name)
        {
            var mesh = new Mesh { name = name, hideFlags = HideFlags.HideAndDontSave };
            if (points.Count > 65000) mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.SetVertices(points); mesh.SetNormals(normals); mesh.SetColors(colours); mesh.SetTriangles(corners, 0);
            mesh.RecalculateBounds();
            mesh.UploadMeshData(true);
            return mesh;
        }

        /// The roof over a stretch of road: a vault of rock that comes down to the ground on both sides and is open wherever a road leads in.
        /// A net of heights and no bent pipe, so it does not fold where the road turns. deep: how far it reaches to the side.
        public static Mesh Vault(Realm realm, Vector3[] roads, Terrain land, out List<Vector3> hooks)
        {
            const float step = 2.3f, deep = 21, high = 9.6f;
            var s = new RealmShape(77);
            var line = realm.Line;
            var box = new Bounds(line[0], Vector3.zero);
            foreach (var p in line) box.Encapsulate(p);
            box.Expand(new Vector3(deep * 2 + 8, 1000, deep * 2 + 8));
            var near = new List<Vector3>();
            foreach (var p in roads) if (box.Contains(p)) near.Add(p);
            int nx = Mathf.CeilToInt(box.size.x / step), nz = Mathf.CeilToInt(box.size.z / step);
            var net = new Vector3[(nx + 1) * (nz + 1)];
            var off = new float[net.Length];
            float soil = land.transform.position.y;
            for (int z = 0; z <= nz; z++)
                for (int x = 0; x <= nx; x++)
                {
                    var at = new Vector3(box.min.x + (x + s.R(-0.3f, 0.3f)) * step, 0, box.min.z + (z + s.R(-0.3f, 0.3f)) * step);
                    float best = float.MaxValue, sum = 0, weights = 0;
                    foreach (var p in line)
                    {
                        float dx = p.x - at.x, dz = p.z - at.z, d = dx * dx + dz * dz, w = 1 / (d * d + 60);
                        best = Mathf.Min(best, d); sum += p.y * w; weights += w;
                    }
                    int i = z * (nx + 1) + x;
                    float away = off[i] = Mathf.Sqrt(best);
                    if (away > deep + step * 2) { net[i] = at; continue; }
                    float road = float.MaxValue, roadHigh = 0;
                    foreach (var p in near) { float dx = p.x - at.x, dz = p.z - at.z, d = dx * dx + dz * dz; if (d < road) { road = d; roadHigh = p.y; } }
                    road = Mathf.Sqrt(road);
                    float rough = (Mathf.PerlinNoise(at.x * 0.13f, at.z * 0.13f) - 0.5f) * 4.2f + (Mathf.PerlinNoise(at.x * 0.41f + 9, at.z * 0.41f) - 0.5f) * 2, ground = land.SampleHeight(at) + soil - 0.7f, t = Mathf.Clamp01(away / deep);
                    float y = Mathf.Lerp(ground, Mathf.Max(sum / weights + high, ground + 3.5f) + rough, Mathf.Sqrt(Mathf.Max(0, 1 - t * t * t)));
                    // Over every road it stays high enough for a rider with a lance.
                    if (road < 7.5f) y = Mathf.Max(y, roadHigh + 5.2f + 1.9f * Mathf.Sqrt(1 - road * road / 57) + rough * 0.2f);
                    net[i] = new Vector3(at.x, y, at.z);
                }
            hooks = new List<Vector3>();
            for (int z = 0; z < nz; z++)
                for (int x = 0; x < nx; x++)
                {
                    int a = z * (nx + 1) + x, b = a + 1, c = a + nx + 1, d = c + 1;
                    if (off[a] > deep && off[b] > deep && off[c] > deep && off[d] > deep || Mathf.Max(Mathf.Max(off[a], off[b]), Mathf.Max(off[c], off[d])) > deep + step * 2) continue;
                    foreach (var (p, q, r) in new[] { (a, b, d), (a, d, c) })
                    {
                        float shade = s.R(0.6f, 1.25f), vein = Mathf.PerlinNoise(net[p].x * 0.21f + 40, net[p].z * 0.21f);
                        var ink = Shaded(Color.Lerp(DarkRock, Rock, s.R(0, 1)), shade);
                        if (Mathf.Abs(vein - 0.5f) < 0.05f) ink = new Color(0.085f, 0.040f, 0.19f, 0.16f); // faint bands of ore
                        s.Face(net[p], net[q], net[r], Vector3.down, ink, ink, ink);
                    }
                    if (off[a] < deep * 0.72f && s.R(0, 1) < 0.17f) hooks.Add(net[a] + Vector3.up * 0.3f);
                }
            return s.Done("Vault");
        }

        /// Cards for what floats in the air, see RealmMotes.shader.
        public static Mesh Motes(int many)
        {
            var random = new System.Random(5);
            float D() => (float)random.NextDouble();
            var at = new List<Vector3>(); var uv = new List<Vector2>(); var own = new List<Vector2>(); var tris = new List<int>();
            for (int i = 0; i < many; i++)
            {
                var p = new Vector3(D(), D(), D()); var o = new Vector2(D(), D());
                foreach (var (u, v) in new[] { (0, 0), (0, 1), (1, 1), (1, 0) }) { at.Add(p); uv.Add(new Vector2(u, v)); own.Add(o); }
                int k = i * 4; tris.AddRange(new[] { k, k + 1, k + 2, k, k + 2, k + 3 });
            }
            var mesh = new Mesh { name = "Motes", hideFlags = HideFlags.HideAndDontSave };
            mesh.SetVertices(at); mesh.SetUVs(0, uv); mesh.SetUVs(1, own); mesh.SetTriangles(tris, 0);
            return mesh;
        }
    }
}
