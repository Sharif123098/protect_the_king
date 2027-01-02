using System.Collections.Generic;
using UnityEngine;

namespace ProtectTheKing
{
    /// The real outlines of trees, roots and rocks near the ground. The ground itself only knows a thin post in each trunk; this knows where the foot of the trunk spreads and how a root winds, so that nobody lies or walks in it.
    /// One outline for every model: for 12 steps of height and 16 directions how far the wood reaches. Measured by the command "solids".
    public sealed class Solids : ScriptableObject
    {
        internal const int High = 12, Round = 16;
        internal const float Slice = 0.14f; // metres of one step of height, at scale 1

        [System.Serializable]
        internal struct Outline
        {
            public float[] reach; // High * Round, 0: nothing there
            public float top; // higher than all steps: it goes on upwards
            public Vector2 middle;
        }
        /// The models of the terrain, and the shapes made in code. Without reach: soft, one walks through it.
        [SerializeField] internal Outline[] models = new Outline[0], growths = new Outline[0];

        static Solids one;
        static bool looked;
        static ForestRenderer forest;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void NewGame() { one = null; looked = false; forest = null; }
        static Solids Now { get { if (!looked) { looked = true; one = Resources.Load<Solids>("Solids"); } return one; } }

        /// model as in ForestRenderer: below 0 a shape made in code.
        internal static bool Hard(int model) => Of(model, out _);
        static bool Of(int model, out Outline outline)
        {
            outline = default;
            if (Now == null) return false;
            var all = model < 0 ? one.growths : one.models;
            int i = model < 0 ? -1 - model : model;
            if (i >= all.Length) return false;
            outline = all[i];
            return outline.reach != null && outline.reach.Length > 0;
        }

        /// One of them where it stands.
        internal struct Solid { public Outline outline; public Matrix4x4 to, from; public float scale; }

        /// Those that stand within so many metres of a place. Returns how many were written into the list.
        internal static int Near(Vector3 at, float within, Solid[] into)
        {
            if (Now == null) return 0;
            if (forest == null && (Terrain.activeTerrain == null || !Terrain.activeTerrain.TryGetComponent(out forest))) return 0;
            return forest.Near(at, within, into);
        }
        internal static bool Make(int model, in Matrix4x4 stands, out Solid solid)
        {
            solid = default;
            if (!Of(model, out var outline)) return false;
            solid = new Solid { outline = outline, from = stands, to = stands.inverse, scale = ((Vector3)stands.GetColumn(0)).magnitude };
            return true;
        }

        /// Puts a place out of the wood by the shortest way, room metres from it. climbs: it may also come to lie on top of something low.
        internal static bool Out(in Solid s, ref Vector3 place, float room, bool climbs)
        {
            Vector3 q = s.to.MultiplyPoint3x4(place);
            float wide = room / s.scale;
            if (q.y > s.outline.top + wide || q.y < -0.6f) return false;
            float x = q.x - s.outline.middle.x, z = q.z - s.outline.middle.y, far = Mathf.Sqrt(x * x + z * z), a = Mathf.Atan2(x, z) / (Mathf.PI * 2) * Round;
            if (a < 0) a += Round;
            int k = (int)a, h = Mathf.Clamp((int)(q.y / Slice), 0, High - 1);
            float part = a - k;
            k %= Round;
            int next = (k + 1) % Round;
            float deep = Mathf.Lerp(s.outline.reach[h * Round + k], s.outline.reach[h * Round + next], part);
            if (deep <= 0) return false;
            deep += wide - far;
            if (deep <= 0) return false;
            if (climbs)
                for (int up = h + 1; up < High; up++)
                {
                    if (Mathf.Lerp(s.outline.reach[up * Round + k], s.outline.reach[up * Round + next], part) > far) continue;
                    float rise = up * Slice - q.y + wide;
                    if (rise > deep) break;
                    place += s.from.MultiplyVector(Vector3.up) * rise;
                    return true;
                }
            Vector3 way = far > 0.01f ? new Vector3(x / far, 0, z / far) : Vector3.forward;
            place += s.from.MultiplyVector(way) * deep;
            return true;
        }
    }

    /// Keeps one who walks out of the wood. What is lower than his knees he steps over.
    sealed class Clearance
    {
        const float Knee = 0.5f, Within = 1.2f;
        readonly Solids.Solid[] near = new Solids.Solid[5];
        Vector3 looked = Vector3.one * float.MaxValue;
        int count;

        /// The step that brings him out, and a little round it on the side he is on, or none.
        internal Vector3 Step(Vector3 feet, float room, float dt)
        {
            if ((feet - looked).sqrMagnitude > 0.8f) { looked = feet; count = Solids.Near(feet, Within + 1, near); }
            if (count == 0) return Vector3.zero;
            Vector3 at = feet + Vector3.up * Knee, was = at;
            for (int i = 0; i < count; i++) Solids.Out(near[i], ref at, room, false);
            Vector3 off = at - was;
            off.y = 0;
            if (off.sqrMagnitude < 1e-7f) return Vector3.zero;
            return Vector3.ClampMagnitude(off, 2.5f * dt);
        }
    }
}
