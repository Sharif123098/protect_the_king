using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using static ProtectTheKing.EditorTools.WorldLayout;

namespace ProtectTheKing.EditorTools
{
    /// The way around on top of the wall: wall walks and roofs, wooden galleries around the towers between them, a rail to the yard, and towards the outside something nobody can jump over.
    static partial class LodgeBuilder
    {
        static readonly List<(string name, Vector3[] way)> routes = new List<(string, Vector3[])>();
        const string Routes = "Temp/lodge_routes.txt";
        const float Wide = 1.5f, High = 1.05f; // of a gallery and its rails

        /// Towers on the wall: edge, metres along it (0: at its first corner), radius of the shaft.
        static readonly (int edge, float s, float r)[] towers =
        {
            (0, 23.7f, 5), (1, 0, 8), (1, 25.6f, 4.75f), (1, 59.8f, 5.5f), (2, 0, 5.6f), (2, 48.4f, 6.4f), (3, 0, 8.4f), (3, 29, 4.75f), (4, 0, 7.4f), (4, 58, 5.25f),
            (5, 0, 6), (5, 23.2f, 5), (5, 60, 5.25f), (6, 0, 7.2f), (6, 45.8f, 5.75f), (7, 0, 8.6f), (7, 27, 6.8f), (8, 0, 7.4f), (9, 17.7f, 4.8f), (10, 0, 6.4f)
        };

        /// Measures the wall walks before anything is built on them.
        static void Walks()
        {
            doorLamps.Clear();
            for (int e = 0; e < 10; e++)
            {
                Edge(e, out var from, out var along, out var inward, out float length);
                var found = new List<float>();
                foreach (var strip in strips.Where(s => s.edge == e))
                    for (float s = strip.from + 0.5f; s < strip.to; s += 1.5f)
                    {
                        Vector3 p = from + along * s + inward * 0.6f;
                        if (Physics.Raycast(V(p.x, 230, p.z), Vector3.down, out var hit, 100, ~4, QueryTriggerInteraction.Ignore)) found.Add(hit.point.y);
                    }
                if (found.Count == 0) { tops[e] = 0; continue; }
                found.Sort(); tops[e] = found[found.Count / 2];
                told.Append("\nwalk ").Append(e).Append(" at ").Append(tops[e].ToString("0.00")).Append(" (").Append(found[0].ToString("0.0")).Append(" to ").Append(found[found.Count - 1].ToString("0.0")).Append(')');
            }
        }

        static void Lap()
        {
            var on = new GameObject("Roof Walk").transform;
            on.SetParent(root, false);
            var pieces = new Shape[9]; Shape s = null; // one for each side of the castle, so that only what is before the eyes is drawn
            void Piece(int e) { s = pieces[e] ?? (pieces[e] = new Shape(true) { Flat = true }); }
            var walls = new Solids(); var stops = new Solids();
            int n = 0;
            float Odd() => (n++ * 37 % 11 - 5) * 0.012f;
            Ink Plank() => n * 7 % 5 == 1 ? Ink.Bark : n * 5 % 13 == 2 ? Ink.Umber : Ink.Wood;

            // ---- Where one can walk, to know where a rail would be in the way.
            var floors = new List<System.Func<Vector3, bool>>();
            foreach (var (edge, a, b) in strips)
            {
                Edge(edge, out var from, out var along, out var inward, out _);
                floors.Add(p => { float x = Vector3.Dot(p - from, along), z = Vector3.Dot(p - from, inward); return x > a - 0.02f && x < b + 0.02f && z > -1 && z < Back + Front + 0.05f; });
            }
            for (int e = 1; e < 8; e++)
            {
                Edge(e, out var from, out var along, out var inward, out float length);
                floors.Add(p => { float x = Vector3.Dot(p - from, along), z = Vector3.Dot(p - from, inward); return x > 0 && x < length && z > -1 && z < 1.15f; });
            }
            var arcs = new List<(Vector3 hub, float r, float from, float to, float low, float up)>();
            for (int i = 2; i < towers.Length; i++)
            {
                var (edge, at, shaft) = towers[i];
                if (edge > 7) continue; // the lap goes from the tower at the first corner to the last one before the slope
                Edge(edge, out var from, out var along, out _, out _);
                Vector3 back = -along; float low = tops[edge], up = tops[edge];
                if (at == 0) { Edge(edge - 1, out _, out var before, out _, out _); back = -before; low = tops[edge - 1]; }
                float a = Mathf.Atan2(back.x, back.z) * Mathf.Rad2Deg, b = Mathf.Atan2(along.x, along.z) * Mathf.Rad2Deg;
                b = a - Mathf.Repeat(a - b, 360); // against the clock: through the yard side
                Edge(edge, out _, out _, out var inn, out _);
                Vector3 mid = Quaternion.Euler(0, (a + b) / 2, 0) * Vector3.forward;
                if (Vector3.Dot(mid, inn) < 0) b += 360;
                var arc = (hub: from + along * at, r: shaft + 0.95f, from: a, to: b, low, up);
                arcs.Add(arc);
                floors.Add(p => { Vector3 off = Walker.Flat(p - arc.hub); float r = off.magnitude, k = Mathf.Repeat((Mathf.Atan2(off.x, off.z) * Mathf.Rad2Deg - arc.from) * Mathf.Sign(arc.to - arc.from), 360); return r > arc.r - Wide / 2 && r < arc.r + Wide / 2 && k < Mathf.Abs(arc.to - arc.from); });
            }
            bool Free(Vector3 p, int but) { for (int i = 0; i < floors.Count; i++) if (i != but && floors[i](p)) return false; return true; }

            void Rail(Vector3 a, Vector3 b, bool post)
            {
                Vector3 way = b - a; var turn = Quaternion.LookRotation(way);
                foreach (float up in new[] { 0.52f, 1f }) s.Box((a + b) / 2 + Vector3.up * up, V(0.06f, 0.08f, way.magnitude + 0.03f), Ink.Wood, turn, Odd());
                if (post) s.Box(a + Vector3.up * 0.5f, V(0.1f, 1.2f, 0.1f), Plank(), Quaternion.LookRotation(Walker.Flat(way)), Odd());
                walls.Box((a + b) / 2 + Vector3.up * High / 2, V(0.08f, High, way.magnitude + 0.06f), Quaternion.LookRotation(Walker.Flat(way)));
                stops.Box((a + b) / 2 + Vector3.up * 1.05f, V(0.08f, 2.1f, way.magnitude + 0.06f), Quaternion.LookRotation(Walker.Flat(way))); // nobody hops over it by chance
            }
            // but: the floor it belongs to; outward: which side must be empty.
            void Border(Vector3 a, Vector3 b, Vector3 outward, int but, float step = 1.2f)
            {
                int parts = Mathf.Max(1, Mathf.RoundToInt((b - a).magnitude / step));
                for (int i = 0; i < parts; i++) { Vector3 p = Vector3.Lerp(a, b, i / (float)parts), q = Vector3.Lerp(a, b, (i + 1f) / parts); if (Free((p + q) / 2 + outward * 0.25f, but)) Rail(p, q, true); }
            }

            // ---- The roofs of the houses.
            for (int i = 0; i < strips.Length; i++)
            {
                var (edge, a, b) = strips[i];
                Edge(edge, out var from, out var along, out var inward, out _);
                Piece(Mathf.Min(edge, 8));
                Vector3 P(float x, float z) => from + along * x + inward * z + Vector3.up * (tops[edge] + 0.03f);
                float front = Back + Front + 0.03f;
                Border(P(a, front), P(b, front), inward, i);
                Border(P(a + 0.05f, 1.2f), P(a + 0.05f, front), -along, i, 0.6f); Border(P(b - 0.05f, 1.2f), P(b - 0.05f, front), along, i, 0.6f);
            }
            // ---- The bare wall walk between them.
            for (int e = 1; e < 8; e++)
            {
                Edge(e, out var from, out var along, out var inward, out float length);
                Piece(e);
                for (float x = 0; x < length; x += 1.2f)
                {
                    float y = x + 1.2f, m = x + 0.6f;
                    if (e == 5 && m > 28 && m < 55.5f) continue; // the stone stairs
                    if (towers.Any(t => t.edge == e && Mathf.Abs(t.s - m) < t.r || t.edge == e + 1 && t.s == 0 && length - m < t.r)) continue;
                    Vector3 p = from + along * x + inward * 1.12f + Vector3.up * tops[e], q = p + along * (y - x);
                    if (Free((p + q) / 2 + inward * 0.25f, strips.Length + e - 1)) Rail(p, q, true);
                }
            }
            // ---- Galleries around the towers.
            for (int i = 0; i < arcs.Count; i++)
            {
                var (hub, r, a, b, low, up) = arcs[i]; Piece(towers[i + 2].edge);
                int parts = Mathf.Max(10, Mathf.RoundToInt(Mathf.Abs(b - a) * Mathf.Deg2Rad * r / 0.95f)), mine = strips.Length + 7 + i;
                float slope = 0.16f; // level at both ends
                Vector3 On(float t, float off) => hub + Quaternion.Euler(0, Mathf.Lerp(a, b, t), 0) * V(0, 0, r + off) + Vector3.up * (Mathf.Lerp(low, up, Mathf.InverseLerp(slope, 1 - slope, t)) + 0.05f);
                for (int k = 0; k < parts; k++)
                {
                    float t0 = k / (float)parts, t1 = (k + 1f) / parts;
                    Vector3 p = On(t0, 0), q = On(t1, 0); var turn = Quaternion.LookRotation(q - p);
                    walls.Box((p + q) / 2 + turn * V(0, -0.1f, 0), V(Wide, 0.2f, (q - p).magnitude + 0.22f), turn);
                    for (int d = 0; d < 4; d++) { Vector3 c = On(Mathf.Lerp(t0, t1, (d + 0.5f) / 4), 0); s.Box(c - Vector3.up * 0.03f, V(Wide + Odd(), 0.06f, (q - p).magnitude / 4 * (1 + Wide / 2 / r) - 0.012f), Plank(), turn, Odd() - 0.02f); }
                    bool open = Free(On((t0 + t1) / 2, Wide / 2 + 0.2f), mine);
                    if (open) Rail(On(t0, Wide / 2 - 0.05f), On(t1, Wide / 2 - 0.05f), true);
                    if (k % 2 == 1 && open)
                    {
                        Vector3 foot = On(t0, -Wide / 2 - 0.1f) - Vector3.up * 1.7f, head = On(t0, Wide / 2 - 0.15f) - Vector3.up * 0.15f;
                        s.Box((foot + head) / 2, V(0.13f, (head - foot).magnitude, 0.13f), Ink.Umber, Quaternion.FromToRotation(Vector3.up, head - foot), Odd());
                        s.Box(On(t0, 0) - Vector3.up * 0.13f, V(Wide + 0.2f, 0.14f, 0.13f), Ink.Bark, turn, Odd());
                    }
                }
            }

            // For the test: once around, from the first tower to the last before the slope.
            var lap = new List<Vector3>();
            void Walk(int e, float a, float b) { Edge(e, out var from, out var along, out var inward, out _); for (float x = a; x < b; x += 1) lap.Add(from + along * x + inward * 0.15f + Vector3.up * tops[e]); lap.Add(from + along * b + inward * 0.15f + Vector3.up * tops[e]); }
            float at_ = 9.4f; int now = 1, arcNow = 0;
            for (int i = 2; i < towers.Length && towers[i].edge < 8; i++, arcNow++)
            {
                var (edge, s1, shaft) = towers[i]; Edge(now, out _, out _, out _, out float length);
                float wide = shaft + 0.95f;
                Walk(now, at_, s1 == 0 ? length - wide : s1 - wide);
                var (hub, r, a, b, low, up) = arcs[arcNow];
                for (int k = 1; k < 20; k++) { float t = k / 20f; lap.Add(hub + Quaternion.Euler(0, Mathf.Lerp(a, b, t), 0) * V(0, 0, r) + Vector3.up * Mathf.Lerp(low, up, t)); }
                now = edge; at_ = s1 + wide;
            }
            Walk(now, at_, 71);
            routes.Add(("lap", lap.ToArray())); routes.Add(("lap back", Enumerable.Reverse(lap).ToArray()));
            System.IO.File.WriteAllLines(Routes, routes.Select(w => w.name + "|" + string.Join(";", w.way.Select(p => string.Join(",", new[] { p.x, p.y, p.z }.Select(f => f.ToString(System.Globalization.CultureInfo.InvariantCulture)))))));

            // ---- Nobody leaves the castle over the wall. Unseen, far higher than anybody jumps; only the gate stays open below.
            for (int e = 0; e < 10; e++)
            {
                Edge(e, out var from, out var along, out var inward, out float length);
                float top = tops[e] > 0 ? tops[e] : 184;
                stops.Box(from + along * (length / 2) - inward * 1.45f + Vector3.up * (top + 4), V(length + 1.6f, 16, 0.6f), Quaternion.LookRotation(inward));
            }
            // The ends of the ways, across the wall.
            void End(int e, float s0) { Edge(e, out var from, out var along, out var inward, out _); stops.Box(from + along * s0 + inward * 0.1f + Vector3.up * ((tops[e] > 0 ? tops[e] : 184) + 4), V(0.4f, 8.4f, 3.2f), Quaternion.LookRotation(inward)); }
            End(0, 6.6f); End(0, 18.6f); End(1, 8.4f); End(7, 74); End(9, 22.6f); End(9, 76.6f); End(9, 46.4f); End(9, 64.2f);
            for (int e = 0; e < pieces.Length; e++) if (pieces[e] != null) Thing("Galleries " + e, pieces[e].Finish("Lodge Walk " + e, null), looks[0], on, Vector3.zero);
            Hold(walls, "Lodge Walk Walls", on, false); Hold(stops, "Lodge Walk Stops", on, true);
        }
    }
}
