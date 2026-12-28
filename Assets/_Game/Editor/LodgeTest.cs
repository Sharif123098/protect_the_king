using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;
using static ProtectTheKing.EditorTools.WorldLayout;

namespace ProtectTheKing.EditorTools
{
    /// Sends a body as big as the commander up all stairs, through all rooms and once around on the roof, and then lets it run and jump against every metre of the edge.
    static class LodgeTest
    {
        const float Step = 0.02f, Gravity = 11.5f, Leap = 3.33f; // as in PlayerMovement

        sealed class Body
        {
            public CharacterController own; float up;
            public Vector3 At => own.transform.position;
            public Vector3 Feet => At + Vector3.down;
            public void Put(Vector3 feet) { own.enabled = false; own.transform.position = feet + Vector3.up * 1.08f; own.enabled = true; up = 0; }
            public void Go(Vector3 speed, bool jumps, float leap = Leap)
            {
                if (own.isGrounded) up = jumps ? leap : -2.5f; else up -= Gravity * Step;
                own.Move((speed + Vector3.up * up) * Step);
                if ((own.collisionFlags & CollisionFlags.Above) != 0 && up > 0) up = 0;
            }
        }

        [BridgeCommand("lodgetest")]
        public static string Run()
        {
            if (EditorApplication.isPlaying) return "ERROR during play mode";
            if (!File.Exists("Temp/lodge_routes.txt")) return "ERROR run lodges first";
            var result = new StringBuilder();
            var go = new GameObject("Lodge Test") { hideFlags = HideFlags.HideAndDontSave };
            try
            {
                Physics.SyncTransforms();
                var pattern = Object.FindFirstObjectByType<PlayerMovement>().GetComponent<CharacterController>();
                go.layer = pattern.gameObject.layer;
                pattern.enabled = false;
                var body = new Body { own = go.AddComponent<CharacterController>() };
                body.own.radius = pattern.radius; body.own.height = pattern.height; body.own.center = pattern.center; body.own.stepOffset = pattern.stepOffset; body.own.slopeLimit = pattern.slopeLimit; body.own.skinWidth = pattern.skinWidth; body.own.minMoveDistance = 0;
                var lap = new List<Vector3>(); int good = 0, all = 0;
                foreach (string line in File.ReadAllLines("Temp/lodge_routes.txt"))
                {
                    var half = line.Split('|');
                    var way = half[1].Split(';').Select(p => p.Split(',').Select(f => float.Parse(f, CultureInfo.InvariantCulture)).ToArray()).Select(f => new Vector3(f[0], f[1], f[2])).ToArray();
                    if (half[0] == "lap") lap.AddRange(way);
                    all++;
                    string bad = Follow(body, way);
                    if (bad == null) good++; else result.Append("\n  ").Append(half[0]).Append(": ").Append(bad);
                }
                result.Insert(0, "ways walked " + good + " of " + all);
                result.Append("\n").Append(Jumps(body, lap));
                pattern.enabled = true;
            }
            finally { Object.DestroyImmediate(go); foreach (var one in Object.FindObjectsByType<PlayerMovement>(FindObjectsSortMode.None)) one.GetComponent<CharacterController>().enabled = true; }
            return result.ToString();
        }

        static string Follow(Body body, Vector3[] way)
        {
            body.Put(way[0]);
            for (int i = 1; i < way.Length; i++)
            {
                float time = (way[i] - way[i - 1]).magnitude / 2.2f * 1.8f + 1.5f;
                while (true)
                {
                    Vector3 off = Flat(way[i] - body.At);
                    if (off.magnitude < 0.22f) break;
                    if ((time -= Step) < 0) { string what = ""; foreach (var hit in Physics.OverlapCapsule(body.Feet + Vector3.up * 0.4f, body.Feet + Vector3.up * 1.6f, 0.5f)) if (hit != body.own) what += hit.name + " of " + (hit.transform.parent != null ? hit.transform.parent.name : "-") + ", "; return "stuck before point " + i + " " + way[i].ToString("0.0") + " at " + body.Feet.ToString("0.0") + " touching " + what; }
                    body.Go(off.normalized * 2.2f, false);
                }
                if (Mathf.Abs(body.Feet.y - way[i].y) > 0.7f) return "wrong height at point " + i + " " + way[i].ToString("0.0") + ": feet " + body.Feet.ToString("0.0");
            }
            return null;
        }

        static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0, v.z);

        /// Every metre of the lap, and the ends of the houses beside the slope and the breach: eight ways, running, jumping all the time; once as fast as he runs, once much faster and higher, as if pushed.
        static string Jumps(Body body, List<Vector3> lap)
        {
            var spots = new List<(Vector3 at, string name)>(); Vector3 last = Vector3.one * 9999;
            foreach (var p in lap) if ((p - last).sqrMagnitude > 1) { spots.Add((p, "lap")); last = p; }
            foreach (var (edge, a, b, top) in new[] { (0, 7f, 18f, 173.6f), (9, 23.5f, 45.5f, 172.5f), (9, 65f, 76f, 172.5f) })
            {
                Vector2 p = CastleOutline[edge], q = CastleOutline[(edge + 1) % 11], w = (q - p).normalized;
                for (float x = a + 0.6f; x < b - 0.5f; x += 1.2f) spots.Add((new Vector3(p.x + w.x * x - w.y * 0.2f, top + 0.05f, p.y + w.y * x + w.x * 0.2f), "edge " + edge));
            }
            int tries = 0, outside = 0, inside = 0; float farthest = -99; var where = new List<string>();
            foreach (var (at, name) in spots)
                foreach (bool wild in new[] { false, true })
                    for (int k = 0; k < 8; k++)
                    {
                        body.Put(at); tries++;
                        Vector3 way = Quaternion.Euler(0, k * 45 + 10, 0) * Vector3.forward * (wild ? 9 : 5);
                        for (float t = 0; t < (wild ? 1.6f : 2); t += Step) body.Go(way, true, wild ? 5.5f : Leap);
                        for (int i = 0; i < 40; i++) body.Go(Vector3.zero, false);
                        float off = Off(body.At); farthest = Mathf.Max(farthest, off);
                        if (off > 1.05f) { outside++; if (where.Count < 12) where.Add((wild ? "wild " : "") + name + " from " + at.ToString("0.0") + " to " + body.Feet.ToString("0.0")); }
                        else if (body.Feet.y < at.y - 2.5f && !wild) { inside++; if (where.Count < 12) where.Add("down in the yard: " + name + " from " + at.ToString("0.0") + " to " + body.Feet.ToString("0.0")); }
                    }
            return "jumps against the edge " + tries + " from " + spots.Count + " spots: outside " + outside + ", down on the inner side when only running " + inside + ", farthest out " + farthest.ToString("0.00") + " m from the middle of the wall" + string.Concat(where.Select(w => "\n  " + w));
        }

        /// Metres beyond the line of the wall, below 0 within.
        static float Off(Vector3 at)
        {
            var p = new Vector2(at.x, at.z); float least = 9999; bool inside = false;
            for (int i = 0, j = CastleOutline.Length - 1; i < CastleOutline.Length; j = i++)
            {
                Vector2 a = CastleOutline[i], b = CastleOutline[j], way = b - a, to = p - a;
                least = Mathf.Min(least, (to - way * Mathf.Clamp01(Vector2.Dot(to, way) / way.sqrMagnitude)).magnitude);
                if (a.y > p.y != b.y > p.y && p.x < (b.x - a.x) * (p.y - a.y) / (b.y - a.y) + a.x) inside = !inside;
            }
            return inside ? -least : least;
        }
    }
}
