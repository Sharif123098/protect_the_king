using System.Collections.Generic;
using UnityEngine;

namespace ProtectTheKing
{
    /// What stays of a blow: open cuts and holes on the bodies of the creatures, and dark spots on the ground. A fixed number of each; the oldest makes room for the newest.
    static class Gashes
    {
        const int Most = 30, MostOnOne = 6, Spots = 26, Rim = 9;

        sealed class Mark { public Transform at; public MeshFilter shape; public CreatureBody on; }

        /// Points of a body that belong to one bone, in that bone's space.
        sealed class Hide_ { public Vector3[] spots, normals; public int[] bone; }

        static readonly Mark[] marks = new Mark[Most];
        static readonly Dictionary<Mesh, Hide_> hides = new Dictionary<Mesh, Hide_>();
        static Mesh cutFlesh, cutWood, holeFlesh, holeWood, pools;
        static readonly Vector3[] poolSpots = new Vector3[Spots * (Rim + 1)], poolNormals = new Vector3[Spots * (Rim + 1)];
        static GameObject ground;
        static int next, nextPool;
        static float nextDrop;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void NewGame() { System.Array.Clear(marks, 0, Most); hides.Clear(); cutFlesh = cutWood = holeFlesh = holeWood = pools = null; ground = null; next = nextPool = 0; nextDrop = 0; }

        /// Opens the skin where the blow has met it. bone, mesh: of the body as it is drawn. along: which way the blade has gone.
        public static void Open(CreatureBody body, Mesh mesh, Transform[] bones, int bone, Vector3 place, Vector3 way, Vector3 along, bool hole, bool wood, float size)
        {
            var stuff = Ambushes.Stuff;
            if (stuff == null || mesh == null || !mesh.isReadable || bone < 0) return;
            if (!hides.TryGetValue(mesh, out var hide)) hides[mesh] = hide = Read(mesh);
            // The point of the skin that looks at the blow and lies nearest to where it came.
            var frame = bones[bone];
            Vector3 at = frame.InverseTransformPoint(place), against = frame.InverseTransformDirection(-way).normalized;
            int best = -1;
            float most = 0.05f;
            for (int i = 0; i < hide.bone.Length; i++)
            {
                if (hide.bone[i] != bone) continue;
                float worth = Vector3.Dot(hide.normals[i], against) - (hide.spots[i] - at).magnitude * 1.8f + 0.6f;
                if (worth > most) { most = worth; best = i; }
            }
            if (best < 0) return;
            int which = -1, his = 0, oldest = -1;
            for (int i = 0; i < Most; i++)
            {
                int k = (next + i) % Most;
                var m = marks[k];
                if (m != null && m.at != null && m.on == body) { his++; if (oldest < 0) oldest = k; }
                else if (which < 0 && (m == null || m.at == null || m.on == null)) which = k;
            }
            if (his >= MostOnOne) which = oldest;
            if (which < 0) which = next;
            next = (which + 1) % Most;
            var mark = marks[which];
            if (mark == null || mark.at == null)
            {
                var made = new GameObject("Gash");
                mark = marks[which] = new Mark { at = made.transform, shape = made.AddComponent<MeshFilter>() };
                var skin = made.AddComponent<MeshRenderer>();
                skin.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                skin.sharedMaterial = stuff;
            }
            mark.on = body;
            mark.shape.sharedMesh = hole ? wood ? holeWood != null ? holeWood : holeWood = Cut(true, true) : holeFlesh != null ? holeFlesh : holeFlesh = Cut(true, false)
                : wood ? cutWood != null ? cutWood : cutWood = Cut(false, true) : cutFlesh != null ? cutFlesh : cutFlesh = Cut(false, false);
            Vector3 normal = hide.normals[best], run = Vector3.ProjectOnPlane(frame.InverseTransformDirection(along), normal);
            if (run.sqrMagnitude < 0.01f) run = Vector3.ProjectOnPlane(new Vector3(0.3f, 1, 0.2f), normal);
            mark.at.SetParent(frame, false);
            mark.at.localPosition = hide.spots[best] + normal * 0.004f;
            mark.at.localRotation = Quaternion.LookRotation(normal, run);
            mark.at.localScale = Vector3.one * (size * Random.Range(0.8f, 1.25f));
            if (!mark.at.gameObject.activeSelf) mark.at.gameObject.SetActive(true);
        }

        /// It is somebody else now, or away for good.
        public static void Heal(CreatureBody body) { foreach (var m in marks) if (m != null && m.on == body) { m.on = null; if (m.at != null) m.at.gameObject.SetActive(false); } }

        /// The body itself is not to be seen just now, or is again.
        public static void Hide(CreatureBody body, bool away) { foreach (var m in marks) if (m != null && m.on == body && m.at != null) m.at.gameObject.SetActive(!away); }

        static Hide_ Read(Mesh mesh)
        {
            var weights = mesh.boneWeights;
            var binds = mesh.bindposes;
            var spots = mesh.vertices;
            var normals = mesh.normals;
            var hide = new Hide_ { spots = spots, normals = normals, bone = new int[spots.Length] };
            for (int i = 0; i < spots.Length; i++)
            {
                int b = i < weights.Length && weights[i].weight0 > 0.6f ? weights[i].boneIndex0 : -1;
                hide.bone[i] = b;
                if (b < 0) continue;
                spots[i] = binds[b].MultiplyPoint3x4(spots[i]);
                normals[i] = binds[b].MultiplyVector(normals[i]).normalized;
            }
            return hide;
        }

        static Vector2 Paint(Ink ink, float shade) => new Vector2(((int)ink % Shape.Across + 0.5f) / Shape.Across, ((int)ink / Shape.Across + shade) / Shape.Up);

        /// A narrow lens with a dark heart, slightly bent, or a small torn hole. It looks along z.
        static Mesh Cut(bool hole, bool wood)
        {
            const int Steps = 12;
            var spots = new Vector3[Steps * 3];
            var uvs = new Vector2[Steps * 3];
            var normals = new Vector3[Steps * 3];
            var tris = new List<int>();
            for (int i = 0; i < Steps; i++)
            {
                float a = i * Mathf.PI * 2 / Steps, torn = 1 + (i % 2 == 0 ? 0.22f : -0.1f) * (hole ? 1 : 0.6f), y = Mathf.Cos(a), x = Mathf.Sin(a);
                Vector2 rim = hole ? new Vector2(x, y) * (0.03f * torn) : new Vector2(x * 0.017f * torn + 0.018f * (1 - y * y), y * 0.12f), deep = hole ? rim * 0.5f : new Vector2(x * 0.007f + 0.018f * (1 - y * y * 0.8f), y * 0.09f);
                spots[i] = rim;
                spots[Steps + i] = new Vector3(rim.x, rim.y, 0) * 0.82f + new Vector3(0, 0, 0.007f); // the lips stand up a little
                spots[Steps * 2 + i] = new Vector3(deep.x, deep.y, 0.004f);
                uvs[i] = Paint(wood ? Ink.DeadBark : Ink.BruisedFlesh, 0.4f);
                uvs[Steps + i] = Paint(wood ? Ink.Heartwood : Ink.Gore, 0.75f);
                uvs[Steps * 2 + i] = Paint(wood ? Ink.Heartwood : Ink.Gore, 0.25f);
                normals[i] = normals[Steps + i] = (new Vector3(x, y, 1)).normalized;
                normals[Steps * 2 + i] = Vector3.forward;
                int n = (i + 1) % Steps;
                for (int band = 0; band < 2; band++) { int o = band * Steps; Face(o + i, o + n, o + Steps + i); Face(o + n, o + Steps + n, o + Steps + i); }
                if (i > 1) Face(Steps * 2, Steps * 2 + i - 1, Steps * 2 + i);
            }
            return new Mesh { name = "Gash", vertices = spots, normals = normals, uv = uvs, triangles = tris.ToArray() };

            void Face(int a, int b, int c)
            {
                // Seen from before, whichever way round they came.
                bool turned = Vector3.Cross(spots[b] - spots[a], spots[c] - spots[a]).z < 0;
                tris.Add(a); tris.Add(turned ? c : b); tris.Add(turned ? b : c);
            }
        }

        /// A dark spot on the ground below, or a little way on in the direction of the blow.
        public static void Drip(Vector3 place, Vector3 way, float size)
        {
            float now = Time.time;
            var stuff = Ambushes.Stuff;
            if (stuff == null || now < nextDrop && nextDrop < now + 1) return;
            nextDrop = now + 0.12f;
            Vector3 from = place + Walker.Flat(way).normalized * Random.Range(0.1f, 0.9f) + new Vector3(Random.Range(-0.25f, 0.25f), 0.3f, Random.Range(-0.25f, 0.25f));
            if (!Physics.Raycast(from, Vector3.down, out var hit, 4, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) || hit.normal.y < 0.75f || hit.collider.GetComponentInParent<Life>() != null) return;
            if (ground == null) Pools(stuff);
            int first = nextPool * (Rim + 1);
            nextPool = (nextPool + 1) % Spots;
            Vector3 up = hit.normal, right = Vector3.Cross(up, Quaternion.Euler(0, Random.Range(0, 360), 0) * Vector3.forward).normalized, ahead = Vector3.Cross(right, up);
            float narrow = Random.Range(0.5f, 1);
            poolSpots[first] = hit.point + up * 0.018f;
            poolNormals[first] = up;
            for (int i = 0; i < Rim; i++)
            {
                float a = i * Mathf.PI * 2 / Rim, r = size * Random.Range(0.6f, 1.25f);
                poolSpots[first + 1 + i] = hit.point + (right * (Mathf.Sin(a) * narrow) + ahead * Mathf.Cos(a)) * r + up * 0.012f;
                poolNormals[first + 1 + i] = up;
            }
            pools.SetVertices(poolSpots);
            pools.SetNormals(poolNormals);
            pools.bounds = new Bounds(hit.point, Vector3.one * 300);
        }

        static void Pools(Material stuff)
        {
            System.Array.Clear(poolSpots, 0, poolSpots.Length);
            var uvs = new Vector2[poolSpots.Length];
            var tris = new int[Spots * Rim * 3];
            for (int s = 0, t = 0; s < Spots; s++)
                for (int i = 0; i <= Rim; i++)
                {
                    int o = s * (Rim + 1);
                    uvs[o + i] = Paint(Ink.Gore, i == 0 ? 0.3f : 0.12f);
                    if (i == Rim) continue;
                    tris[t++] = o; tris[t++] = o + 1 + i; tris[t++] = o + 1 + (i + 1) % Rim;
                }
            pools = new Mesh { name = "Spots" };
            pools.MarkDynamic();
            pools.vertices = poolSpots;
            pools.normals = poolNormals;
            pools.uv = uvs;
            pools.triangles = tris;
            ground = new GameObject("Spots");
            ground.AddComponent<MeshFilter>().sharedMesh = pools;
            var skin = ground.AddComponent<MeshRenderer>();
            skin.sharedMaterial = stuff;
            skin.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }
    }
}
