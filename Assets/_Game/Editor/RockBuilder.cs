using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using static ProtectTheKing.EditorTools.WorldLayout;
using Object = UnityEngine.Object;
using Random = UnityEngine.Random;

namespace ProtectTheKing.EditorTools
{
    /// Cliffs, crags, fallen boulders and river rocks, so the hills look broken instead of smooth.
    /// All rocks are generated here, and merged into about 45 m wide groups.
    static class RockBuilder
    {
        const int MaxGroups = 210, MaxTriangles = 155000;
        const float PathRoom = 2.6f, HeadRoom = 4.3f;

        class Shape { public GameObject Prefab; public Mesh Mesh; public Vector3[] Corners, Points; }
        class Cell { public Transform Root; public Vector2 At; public float Largest; public readonly List<CombineInstance> Solid = new List<CombineInstance>(); }

        static Shape[] boulders, slabs, crags, cliffs;
        static Shape arch;
        static Material stone;
        static Transform parentRoot;
        static readonly List<Cell> Cells = new List<Cell>();
        static readonly List<Vector3> Big = new List<Vector3>();      // Where trees must stay out: x, z, radius.
        static readonly List<Vector3> Reserved = new List<Vector3>(); // Special places that other rocks leave alone.
        static readonly List<int> Spots = new List<int>();
        static int rocks, triangles, limit;

        public static void Build(Transform parent)
        {
            Random.InitState(9173);
            Cells.Clear(); Big.Clear(); Reserved.Clear(); Spots.Clear();
            rocks = triangles = 0;
            parentRoot = Kit.Group("Rocks", parent);
            MakeShapes();

            limit = 420;
            (searchFrom, searchTo) = (20, Main - 20);
            Gorge();
            Gap(); Gap();
            Arch();
            LeaningSlab(); LeaningSlab();
            BalancingRock();
            BoulderField();
            OnWay(5); Gap(); Gap(); LeaningSlab(); BoulderField(); // the gorge of the miners
            OnWay(4); Arch(); LeaningSlab();
            OnWay(6); Gap(); BoulderField();
            OnWay(3); Gap();
            int special = rocks;
            limit = special + 1150;
            CliffRows(130);
            limit = rocks + 200;
            Rapids(20);
            limit = rocks + 520;
            BoulderClusters(72);

            // All in one go: otherwise Unity looks through the whole project after every single mesh.
            AssetDatabase.StartAssetEditing();
            try { for (int i = 0; i < Cells.Count; i++) Finish(Cells[i], "Rock_Cell_" + i); }
            finally { AssetDatabase.StopAssetEditing(); }
            Kit.Clearings.AddRange(Big);
            Debug.Log("Rocks: " + rocks + " (" + special + " at special places), " + Cells.Count + " groups, " + triangles + " triangles");
        }

        // ---------------------------------------------------------------- placing

        static Shape Any(Shape[] shapes) => shapes[Random.Range(0, shapes.Length)];
        static Quaternion Tumbled => Random.rotationUniform;
        static Quaternion Yaw(float tilt = 0) => Quaternion.Euler(Random.Range(-tilt, tilt), Random.Range(0f, 360f), Random.Range(-tilt, tilt));
        static Vector3 Uneven(float size) => new Vector3(Random.Range(0.8f, 1.25f), Random.Range(0.7f, 1.1f), Random.Range(0.8f, 1.25f)) * size;
        static Vector2 Right(int i) { var d = PathDirection(i); return new Vector2(d.y, -d.x); }
        static Quaternion Facing(Vector2 d) => Quaternion.LookRotation(new Vector3(d.x, 0, d.y));

        /// Everything except the path: village, castle, clearings, bridges, waterfalls, water.
        static bool Allowed(float x, float z, float radius, bool inRiver = false)
        {
            if (EdgeDistance(x, z) < radius + 5 || Kit.InClearing(x, z, -radius) || VillageDistance(x, z) < 8 + radius || CastleDistance(x, z) < 10 + radius || YardDistance(x, z) < 1 + radius) return false;
            if (!inRiver && WaterDistance(x, z) < radius * 0.6f) return false;
            var p = new Vector2(x, z);
            foreach (var b in Bridges) if (Vector2.Distance(Route[b.RouteIndex], p) < b.HalfSpan + radius + 3) return false;
            foreach (var r in Rivers)
                foreach (int f in r.Falls)
                    for (int k = f; k <= f + 1; k++) if (Vector2.Distance(new Vector2(r.Points[k].x, r.Points[k].z), p) < 12 + radius) return false;
            return true;
        }

        /// Finds the height at which a turned rock grows out of the ground: its whole underside is buried, however steep the slope.
        static Vector3 Stand(Shape s, float x, float z, Quaternion turn, Vector3 scale, float sink, out float radius, out float top)
        {
            float bottom = float.MaxValue, ground = float.MaxValue;
            radius = 0; top = float.MinValue;
            var points = new Vector3[s.Points.Length];
            for (int i = 0; i < points.Length; i++)
            {
                var p = points[i] = turn * Vector3.Scale(s.Points[i], scale);
                bottom = Mathf.Min(bottom, p.y);
                top = Mathf.Max(top, p.y);
                radius = Mathf.Max(radius, Mathf.Sqrt(p.x * p.x + p.z * p.z));
            }
            foreach (var p in points) if (p.y < bottom + (top - bottom) * 0.4f) ground = Mathf.Min(ground, Kit.GroundAt(x + p.x, z + p.z));
            float y = ground - bottom - sink * (top - bottom) - 0.05f;
            top += y;
            return new Vector3(x, y, z);
        }

        /// Places a rock if there is room for it; its full radius stays outside the path.
        static bool Put(Shape s, Vector2 at, Quaternion turn, Vector3 scale, float sink, bool inRiver = false)
        {
            if (rocks >= limit || at.x < 5 || at.y < 5 || at.x > Size.x - 5 || at.y > Size.z - 5) return false;
            var position = Stand(s, at.x, at.y, turn, scale, sink, out float radius, out float top);
            if (PathDistance(at.x, at.y, out _) < PathRoom + radius || !Allowed(at.x, at.y, radius, inRiver)) return false;
            foreach (var r in Reserved) if (new Vector2(r.x - at.x, r.y - at.y).magnitude < r.z + radius) return false;
            if (top < Kit.GroundAt(at.x, at.y) + radius * 0.2f) return false; // Swallowed by the slope.
            if (inRiver && RiverDistance(at.x, at.y, out float water, out float half) < half && top < water + 0.2f) return false;
            return Add(s, position, turn, scale, radius);
        }

        /// Places a rock beside the path as close as asked, moving it away step by step until its real faces leave the path free.
        static bool Beside(Shape s, int i, float side, float offset, Quaternion turn, Vector3 scale, float sink)
        {
            for (float o = offset; o < offset + 9; o += 0.35f)
            {
                var at = Route[i] + Right(i) * (side * o);
                var position = Stand(s, at.x, at.y, turn, scale, sink, out float radius, out _);
                if (Blocks(s, position, turn, scale)) continue;
                return Allowed(at.x, at.y, radius * 0.8f) && Add(s, position, turn, scale, radius);
            }
            return false;
        }

        /// True if any face of the rock enters the walking space above the path.
        static bool Blocks(Shape s, Vector3 position, Quaternion turn, Vector3 scale)
        {
            const int n = 4;
            for (int t = 0; t < s.Corners.Length; t += 3)
            {
                Vector3 a = position + turn * Vector3.Scale(s.Corners[t], scale), b = position + turn * Vector3.Scale(s.Corners[t + 1], scale), c = position + turn * Vector3.Scale(s.Corners[t + 2], scale);
                for (int u = 0; u <= n; u++)
                    for (int v = 0; v <= n - u; v++)
                    {
                        var p = a + (b - a) * (u / (float)n) + (c - a) * (v / (float)n);
                        if (PathDistance(p.x, p.z, out int i) < PathRoom && p.y > PathHeights[i] - 0.4f && p.y < PathHeights[i] + HeadRoom) return true;
                    }
            }
            return false;
        }

        static bool Add(Shape s, Vector3 position, Quaternion turn, Vector3 scale, float radius)
        {
            int count = s.Corners.Length / 3;
            if (rocks >= limit || triangles + count > MaxTriangles) return false;
            var at = new Vector2(position.x, position.z);
            Cell cell = null;
            float best = 22;
            foreach (var c in Cells) { float d = Vector2.Distance(c.At, at); if (d < best) { best = d; cell = c; } }
            if (cell == null)
            {
                if (Cells.Count >= MaxGroups) return false;
                Cells.Add(cell = new Cell { At = at, Root = Kit.Group("Rocks " + Cells.Count, parentRoot, position) });
            }
            var rock = Object.Instantiate(s.Prefab, position, turn, cell.Root).transform;
            rock.localScale = scale;
            if (radius > 0.5f) cell.Solid.Add(new CombineInstance { mesh = s.Mesh, transform = cell.Root.worldToLocalMatrix * rock.localToWorldMatrix });
            cell.Largest = Mathf.Max(cell.Largest, radius);
            // The arch is open in the middle, so only its feet would be in the way of trees; its spot is reserved separately.
            if (radius > 1.6f && s != arch) Big.Add(new Vector3(at.x, at.y, radius * 0.8f));
            rocks++;
            triangles += count;
            return true;
        }

        static void Finish(Cell cell, string name)
        {
            Kit.Merge(cell.Root, name, false);
            var mesh = cell.Root.GetComponent<MeshFilter>().sharedMesh;
            mesh.RecalculateNormals(); // Corners are not shared, so this keeps every face flat, also on stretched rocks.
            EditorUtility.SetDirty(mesh);

            // Vanish in the fog: groups of small stones much earlier than cliffs.
            var lod = cell.Root.GetComponent<LODGroup>();
            float distance = cell.Largest > 2.5f ? 240 : cell.Largest > 1.2f ? 170 : 110;
            var levels = lod.GetLODs();
            levels[0].screenRelativeTransitionHeight = Mathf.Clamp(lod.size * QualitySettings.lodBias / (1.2f * distance), 0.01f, 0.9f);
            lod.SetLODs(levels);

            if (cell.Solid.Count == 0) return;
            var solid = new Mesh { name = name + "_Solid", indexFormat = IndexFormat.UInt32 };
            solid.CombineMeshes(cell.Solid.ToArray(), true, true);
            AssetDatabase.CreateAsset(solid, Kit.Generated + "/Meshes/" + name + "_Solid.asset");
            cell.Root.gameObject.AddComponent<MeshCollider>().sharedMesh = solid;
        }

        // ---------------------------------------------------------------- slopes

        static float Steepness(Vector2 p) => Kit.Ground.terrainData.GetSteepness(p.x / Size.x, p.y / Size.z);

        static Vector2 Downhill(Vector2 p)
        {
            var n = Kit.Ground.terrainData.GetInterpolatedNormal(p.x / Size.x, p.y / Size.z);
            var d = new Vector2(n.x, n.z);
            return d.sqrMagnitude > 1e-5f ? d.normalized : Vector2.right;
        }

        /// A random place at some distance from a random part of the path.
        static Vector2 NearPathPoint(float from, float to, int among = 0)
        {
            int i = Random.Range(0, among > 0 ? among : Route.Count);
            return Route[i] + Right(i) * (Random.value < 0.5f ? -1 : 1) * Random.Range(from, to) + Random.insideUnitCircle * 5;
        }

        /// Broken rows of rock faces along steep slopes, with their debris below.
        static void CliffRows(int wanted)
        {
            var starts = new List<Vector2>();
            for (int tries = 0; tries < 24000 && starts.Count < wanted && rocks < limit; tries++)
            {
                var p = NearPathPoint(7, 90);
                if (EdgeDistance(p.x, p.y) < 20) continue;
                float least = BiomeAt(p.x, p.y) == Biome.Rocky ? 21 : tries < 14000 ? 30 : 25;
                if (Steepness(p) < least || starts.Count(s => (s - p).sqrMagnitude < 55 * 55) > 1) continue;
                float size = Random.Range(0.55f, 1.2f); // Low ledges here, tall walls there.
                if (!Face(p, size)) continue;
                starts.Add(p);
                foreach (int way in new[] { -1, 1 })
                {
                    var q = p;
                    for (int k = Random.Range(0, 4); k > 0; k--)
                    {
                        var down = Downhill(q);
                        q += new Vector2(-down.y, down.x) * (way * Random.Range(5f, 12.5f) * Mathf.Max(0.75f, size)) + down * Random.Range(-3.5f, 3.5f);
                        if (EdgeDistance(q.x, q.y) < 20 || Steepness(q) < least - 7) break;
                        if (Random.value > 0.2f) Face(q, size * Random.Range(0.6f, 1.15f));
                    }
                }
            }
        }

        static bool Face(Vector2 p, float size)
        {
            var down = Downhill(p);
            var turn = Facing(down) * Quaternion.Euler(Random.Range(-10f, 5f), Random.Range(-24f, 24f), Random.Range(-9f, 9f));
            float kind = Random.value;
            var shape = Any(kind < 0.62f ? cliffs : kind < 0.82f ? crags : slabs);
            var scale = new Vector3(Random.Range(0.8f, 1.2f), Random.Range(0.8f, 1.15f), Random.Range(0.85f, 1.2f)) * size * (kind < 0.82f ? 1 : 1.5f);
            float sink = Random.Range(0.05f, 0.25f);
            if (!Put(shape, p, turn, scale, sink) && !Put(shape, p, turn, scale * 0.6f, sink)) return false;
            if (Random.value < 0.5f) Debris(p + down * (size * 3 + Random.Range(1f, 4.5f)), down, Random.Range(0.8f, 2f) * size, Random.Range(3, 9));
            return true;
        }

        /// One big fallen boulder and small ones that rolled further down.
        static void Debris(Vector2 p, Vector2 down, float big, int count)
        {
            Put(Any(boulders), p, Tumbled, Uneven(big), Random.Range(0.12f, 0.35f));
            for (int k = 0; k < count; k++)
            {
                float far = Random.value * Random.value;
                var at = p + down * (far * 13 - 1.5f) + Random.insideUnitCircle * (2 + big + far * 4);
                Put(Any(boulders), at, Tumbled, Uneven(big * Random.Range(0.14f, 0.5f) * (1.1f - 0.5f * far) + 0.1f), Random.Range(0.1f, 0.4f));
            }
        }

        static void BoulderClusters(int wanted)
        {
            for (int tries = 0, done = 0; tries < 11000 && done < wanted && rocks < limit; tries++)
            {
                var p = NearPathPoint(4, 65);
                if (EdgeDistance(p.x, p.y) < 20) continue;
                bool rocky = BiomeAt(p.x, p.y) == Biome.Rocky;
                if (Random.value > (rocky ? 1 : Steepness(p) > 13 ? 0.3f : 0.06f)) continue;
                // Sometimes a lone standing crag or a tilted slab leads the group.
                float kind = Random.value;
                if (kind < 0.2f) Put(Any(crags), p, Yaw(12), Uneven(Random.Range(0.35f, 0.8f)), 0.2f);
                else if (kind < 0.45f) Put(Any(slabs), p, Yaw(28), Uneven(Random.Range(0.6f, 1.3f)), 0.3f);
                int before = rocks;
                Debris(p + Random.insideUnitCircle * 3, Downhill(p), Random.Range(0.5f, 2.3f), Random.Range(1, 12));
                if (rocks > before) done++;
            }
        }

        /// Rocks in and beside the water in some stretches of the rivers.
        static void Rapids(int wanted)
        {
            for (int tries = 0, done = 0; tries < 1500 && done < wanted && rocks < limit; tries++)
            {
                var river = Rivers[Random.Range(0, Rivers.Length)];
                int first = Random.Range(1, river.Points.Length - 3), last = Mathf.Min(river.Points.Length - 2, first + Random.Range(4, 14)), before = rocks;
                if (PathDistance(river.Points[first].x, river.Points[first].z, out _) > 85) continue;
                for (int i = first; i <= last; i++)
                {
                    Vector3 c = river.Points[i], ahead = river.Points[i + 1] - river.Points[i - 1];
                    var side = new Vector2(ahead.z, -ahead.x).normalized;
                    for (int k = Random.Range(0, 4); k > 0; k--)
                    {
                        float across = Random.Range(-1.45f, 1.45f);
                        float size = Mathf.Abs(across) < 0.95f ? Random.Range(0.85f, 2f) : Random.Range(0.3f, 1.5f);
                        Put(Any(boulders), new Vector2(c.x, c.z) + side * (across * river.HalfWidths[i]) + Random.insideUnitCircle * 1.4f, Tumbled, Uneven(size), Random.Range(0.02f, 0.2f), true);
                    }
                }
                if (rocks > before) done++;
            }
        }

        // ---------------------------------------------------------------- special places

        /// How much higher the ground is than the path, some metres to the right (or left, below 0).
        static float Rise(int i, float right)
        {
            var p = Route[i] + Right(i) * right;
            return Kit.GroundAt(p.x, p.y) - PathHeights[i];
        }

        static float Bend(int i) => Vector2.Angle(PathDirection(Mathf.Max(0, i - 4)), PathDirection(Mathf.Min(Route.Count - 1, i + 4)));

        /// The free part of the path that suits a special place best, far from the other ones.
        static int searchFrom, searchTo;
        static void OnWay(int way) => (searchFrom, searchTo) = (Ways[way].From + 20, Ways[way].To - 20);

        static int Spot(Func<int, float> score, float room = 12)
        {
            int best = -1;
            float most = float.MinValue;
            for (int i = searchFrom; i < searchTo; i++)
            {
                var p = Route[i];
                if (!Allowed(p.x, p.y, room) || VillageDistance(p.x, p.y) < 35 || CastleDistance(p.x, p.y) < 30 || YardDistance(p.x, p.y) < 25) continue;
                if (Spots.Any(s => Vector2.Distance(Route[s], p) < 110)) continue;
                float value = score(i) + Random.Range(0f, 2.5f);
                if (value > most) { most = value; best = i; }
            }
            if (best < 0) Debug.LogWarning("Rocks: no free place left for a special spot");
            else Spots.Add(best);
            return best;
        }

        static void Reserve(int i, float radius) => Reserved.Add(new Vector3(Route[i].x, Route[i].y, radius));

        /// Rock walls on both sides of the path, broken and uneven.
        static void Gorge()
        {
            int middle = NearestIndex(new Vector2(1326, 872));
            Spots.Add(middle);
            foreach (int side in new[] { -1, 1 })
                for (float s = Random.Range(-17f, -13f); s < 16; s += Random.Range(2f, 4.6f))
                {
                    int i = middle + Mathf.RoundToInt(s);
                    var toPath = Facing(Right(i) * -side);
                    float size = Random.Range(0.7f, 1.15f), more = Random.value;
                    if (Random.value < 0.12f) Beside(Any(boulders), i, side, 4 + more * 3, Tumbled, Uneven(Random.Range(0.8f, 1.9f)), 0.25f);
                    else if (Random.value < 0.55f) Beside(Any(cliffs), i, side, 3.6f + more * more * 3, toPath * Quaternion.Euler(Random.Range(-8f, 4f), Random.Range(-22f, 22f), Random.Range(-7f, 7f)), Vector3.one * size, 0.1f);
                    else Beside(Any(crags), i, side, 3.4f + more * more * 3, toPath * Quaternion.Euler(Random.Range(-5f, 7f), Random.Range(0f, 360f), Random.Range(-8f, 8f)), Uneven(size), 0.12f);
                    // A second, higher row behind, here and there.
                    if (Random.value < 0.45f) Beside(Any(crags), i, side, 10 + Random.Range(0f, 5f), Yaw(9), Uneven(Random.Range(0.8f, 1.2f)), 0.15f);
                }
        }

        /// The path squeezes between two crags.
        static void Gap()
        {
            int i = Spot(k => Mathf.Clamp(Mathf.Min(Rise(k, 9), Rise(k, -9)), -4, 5) * 1.5f - Bend(k) * 0.1f);
            if (i < 0) return;
            foreach (int side in new[] { -1, 1 })
            {
                int at = i + Random.Range(-1, 2);
                Beside(Any(crags), at, side, 3, Yaw(7), Uneven(Random.Range(0.85f, 1.2f)), 0.1f);
                Beside(Any(crags), at + Random.Range(2, 4) * (Random.value < 0.5f ? -1 : 1), side, 5.5f, Yaw(12), Uneven(Random.Range(0.45f, 0.8f)), 0.15f);
                for (int k = Random.Range(2, 6); k > 0; k--)
                    Beside(Any(boulders), at + Random.Range(-5, 6), side, Random.Range(3.2f, 8f), Tumbled, Uneven(Random.Range(0.25f, 1.1f)), 0.25f);
            }
            Reserve(i, 9);
        }

        /// A natural rock arch across the path. It must stand on both feet and leave the full path free, or it is not built.
        static void Arch()
        {
            for (int tries = 0; tries < 5; tries++)
            {
                int i = Spot(k => -Mathf.Abs(Rise(k, 6.8f) - 0.6f) * 2 - Mathf.Abs(Rise(k, -6.8f) - 0.6f) * 2 - Bend(k) * 0.25f, 9);
                if (i < 0) return;
                foreach (float size in new[] { 1f, 1.12f, 1.25f })
                {
                    if (Mathf.Min(Rise(i, 6.8f * size), Rise(i, -6.8f * size)) < -2.2f) continue; // A foot would hang in the air.
                    var position = new Vector3(Route[i].x, PathHeights[i], Route[i].y);
                    var turn = Facing(PathDirection(i));
                    if (Blocks(arch, position, turn, Vector3.one * size) || !Add(arch, position, turn, Vector3.one * size, 8.6f * size)) continue;
                    foreach (int side in new[] { -1, 1 })
                    {
                        var foot = Route[i] + Right(i) * (side * 6.8f * size);
                        Big.Add(new Vector3(foot.x, foot.y, 3));
                        for (int k = Random.Range(1, 5); k > 0; k--)
                            Beside(Any(boulders), i + Random.Range(-3, 4), side, Random.Range(4.5f, 10f), Tumbled, Uneven(Random.Range(0.3f, 1.2f)), 0.3f);
                    }
                    Reserve(i, 10);
                    return;
                }
            }
            Debug.LogWarning("Rocks: the arch did not fit anywhere");
        }

        /// A long slab that leans over the path from one side.
        static void LeaningSlab()
        {
            int i = Spot(k => Mathf.Clamp(Mathf.Max(Rise(k, 8), Rise(k, -8)), -2, 5) - Bend(k) * 0.05f);
            if (i < 0) return;
            int side = Rise(i, 8) > Rise(i, -8) ? 1 : -1;
            // The slab's long axis (x) points up and towards the path; its top hangs over the walkers.
            var inward = -Right(i) * side;
            float lean = Random.Range(24f, 34f);
            var axis = Quaternion.AngleAxis(lean, Vector3.Cross(Vector3.up, new Vector3(inward.x, 0, inward.y))) * Vector3.up;
            var along = PathDirection(i);
            var turn = Quaternion.LookRotation(new Vector3(along.x, 0, along.y), Vector3.Cross(new Vector3(along.x, 0, along.y), axis)) * Quaternion.Euler(Random.Range(-10f, 10f), 0, 0);
            Beside(Any(slabs), i, side, 3, turn, new Vector3(1.75f, 1.5f, 1.35f), 0.2f);
            // The boulders it rests on, behind it.
            Beside(Any(boulders), i + 1, side, 7, Tumbled, Uneven(2.1f), 0.25f);
            Beside(Any(boulders), i - 2, side, 6.2f, Tumbled, Uneven(1.2f), 0.25f);
            Beside(Any(boulders), i + Random.Range(-4, 5), -side, 3.4f, Tumbled, Uneven(0.7f), 0.25f);
            Reserve(i, 8);
        }

        /// A huge boulder resting on a small one, on a hilltop above the path.
        static void BalancingRock()
        {
            var best = Vector2.zero;
            float most = float.MinValue;
            for (int k = 0; k < 4000; k++)
            {
                var p = NearPathPoint(12, 60, Main);
                if (EdgeDistance(p.x, p.y) < 25) continue;
                float h = Kit.GroundAt(p.x, p.y), away = PathDistance(p.x, p.y, out int i), value = Mathf.Min(16, h - PathHeights[i]) * 0.4f;
                if (away < 9) continue;
                for (int a = 0; a < 8; a++) value += Mathf.Min(6, h - Kit.GroundAt(p.x + Mathf.Sin(a * 0.785f) * 14, p.y + Mathf.Cos(a * 0.785f) * 14)) / 8;
                if (value > most && Steepness(p) < 20 && Allowed(p.x, p.y, 5)) { most = value; best = p; }
            }
            if (most == float.MinValue) return;
            var foot = boulders[0];
            var footTurn = Yaw(6);
            var footScale = new Vector3(1.4f, 2.2f, 1.3f);
            var at = Stand(foot, best.x, best.y, footTurn, footScale, 0.18f, out float radius, out _);
            var tip = foot.Points.Select(p => at + footTurn * Vector3.Scale(p, footScale)).OrderByDescending(p => p.y).First();
            if (!Add(foot, at, footTurn, footScale, radius)) return;
            // Of many ways to turn the big one, take the one whose lowest point is right under its middle.
            var top = boulders[boulders.Length - 1];
            var topScale = new Vector3(2.9f, 2.3f, 2.5f);
            var turn = Quaternion.identity;
            var low = Vector3.zero;
            float least = float.MaxValue;
            for (int k = 0; k < 40; k++)
            {
                var t = Tumbled;
                var l = top.Points.Select(p => t * Vector3.Scale(p, topScale)).OrderBy(p => p.y).First();
                if (l.x * l.x + l.z * l.z < least) { least = l.x * l.x + l.z * l.z; turn = t; low = l; }
            }
            Add(top, tip - low + Vector3.down * 0.35f, turn, topScale, 3.2f);
            Reserved.Add(new Vector3(best.x, best.y, 6));
            Big.Add(new Vector3(best.x, best.y, 9)); // Keep it visible.
        }

        /// The path winds through a field of fallen rocks.
        static void BoulderField()
        {
            int i = Spot(k => (BiomeAt(Route[k].x, Route[k].y) == Biome.Rocky ? 4 : 0) + Bend(k) * 0.06f - Mathf.Abs(Rise(k, 12)) * 0.3f - Mathf.Abs(Rise(k, -12)) * 0.3f);
            if (i < 0) return;
            for (int k = 0; k < 75; k++)
            {
                int at = i + Random.Range(-11, 12);
                float size = 0.3f + 2.4f * Mathf.Pow(Random.value, 2.2f), side = Random.value < 0.5f ? -1 : 1;
                Put(Any(boulders), Route[at] + Right(at) * (side * (3 + size + 13 * Random.value * Random.value)), Tumbled, Uneven(size), Random.Range(0.1f, 0.35f));
            }
        }

        // ---------------------------------------------------------------- shapes

        static void MakeShapes()
        {
            stone = StoneMaterial();
            boulders = Enumerable.Range(0, 7).Select(k => Hull("Rock_Boulder" + k, k < 5 ? 2 : 3, new Vector3(1.05f, 0.85f, 0.95f), k % 3 == 1, 0, 0)).ToArray();
            slabs = Enumerable.Range(0, 3).Select(k => Hull("Rock_Slab" + k, 3, new Vector3(3.3f, 0.6f, 2.1f), true, 0, 0)).ToArray();
            crags = Enumerable.Range(0, 5).Select(k => Hull("Rock_Crag" + k, 3, new Vector3(Random.Range(2f, 3f), Random.Range(4.2f, 6f), Random.Range(1.8f, 2.4f)), k % 2 == 0, Random.Range(0.35f, 0.7f), Random.Range(-0.9f, 0.9f))).ToArray();
            cliffs = Enumerable.Range(0, 5).Select(k => Cliff("Rock_Cliff" + k)).ToArray();
            arch = ArchShape();
        }

        /// A stone cut by random planes. taper narrows the top, lean shifts it sideways.
        static Shape Hull(string name, int detail, Vector3 half, bool boxy, float taper, float lean)
        {
            var planes = new List<(Vector3 normal, float distance)>();
            for (int k = 0; k < 15; k++) planes.Add((Random.onUnitSphere, Random.Range(0.72f, 1f) + (boxy ? 0.12f : 0)));
            if (boxy)
                foreach (var axis in new[] { Vector3.up, Vector3.down, Vector3.left, Vector3.right, Vector3.forward, Vector3.back })
                    planes.Add(((axis + Random.insideUnitSphere * 0.22f).normalized, Random.Range(0.68f, 0.82f)));
            float seed = Random.Range(0f, 90f);
            Vector3 Surface(Vector3 d)
            {
                float r = 1.1f;
                foreach (var (normal, distance) in planes) { float facing = Vector3.Dot(normal, d); if (facing > 0.05f) r = Mathf.Min(r, distance / facing); }
                r *= 0.92f + 0.16f * Mathf.PerlinNoise(d.x * 2.3f + d.y * 1.7f + seed, d.z * 2.3f - d.y * 1.1f + seed);
                var p = d * r;
                float narrow = Mathf.Lerp(1 + taper * 0.5f, 1 - taper, (p.y + 1) / 2);
                return Vector3.Scale(new Vector3(p.x * narrow, p.y, p.z * narrow), half) + Vector3.right * (p.y * lean);
            }

            // A twenty-sided ball whose sides are divided further.
            float g = (1 + Mathf.Sqrt(5)) / 2;
            var ball = new[] { new Vector3(-1, g, 0), new Vector3(1, g, 0), new Vector3(-1, -g, 0), new Vector3(1, -g, 0), new Vector3(0, -1, g), new Vector3(0, 1, g), new Vector3(0, -1, -g), new Vector3(0, 1, -g), new Vector3(g, 0, -1), new Vector3(g, 0, 1), new Vector3(-g, 0, -1), new Vector3(-g, 0, 1) };
            var sides = new[] { 0,11,5, 0,5,1, 0,1,7, 0,7,10, 0,10,11, 1,5,9, 5,11,4, 11,10,2, 10,7,6, 7,1,8, 3,9,4, 3,4,2, 3,2,6, 3,6,8, 3,8,9, 4,9,5, 2,4,11, 6,2,10, 8,6,7, 9,8,1 };
            var corners = new List<Vector3>();
            for (int f = 0; f < sides.Length; f += 3)
            {
                Vector3 a = ball[sides[f]], b = ball[sides[f + 1]], c = ball[sides[f + 2]];
                Vector3 P(int u, int v) => Surface((a + (b - a) * (u / (float)detail) + (c - a) * (v / (float)detail)).normalized);
                for (int u = 0; u < detail; u++)
                    for (int v = 0; v < detail - u; v++)
                    {
                        Triangle(corners, P(u, v), P(u + 1, v), P(u, v + 1), Vector3.zero);
                        if (u + v < detail - 1) Triangle(corners, P(u + 1, v), P(u + 1, v + 1), P(u, v + 1), Vector3.zero);
                    }
            }
            return Save(name, corners, true);
        }

        /// Layers of rock that step back as they rise. Long along x, its face towards +z.
        static Shape Cliff(string name)
        {
            const int points = 9;
            var corners = new List<Vector3>();
            float length = Random.Range(4f, 6f), depth = Random.Range(2.1f, 2.9f), y = 0, back = 0;
            int layers = Random.Range(4, 7);
            for (int k = 0; k < layers; k++)
            {
                float height = Random.Range(1.1f, 2.5f), wide = length * Random.Range(0.75f, 1.05f) * (1 - 0.06f * k), deep = depth * Random.Range(0.82f, 1.1f), shift = Random.Range(-0.8f, 0.8f), start = Random.Range(0f, 6.28f);
                var low = new Vector3[points];
                var high = new Vector3[points];
                for (int i = 0; i < points; i++)
                {
                    float angle = start + (i + Random.Range(-0.3f, 0.3f)) * Mathf.PI * 2 / points, c = Mathf.Cos(angle), s = Mathf.Sin(angle), rough = Random.Range(0.88f, 1.1f);
                    var p = new Vector3(Mathf.Sign(c) * Mathf.Pow(Mathf.Abs(c), 0.6f) * wide * rough + shift, 0, Mathf.Sign(s) * Mathf.Pow(Mathf.Abs(s), 0.6f) * deep * rough - back);
                    low[i] = p + Vector3.up * y;
                    high[i] = new Vector3(p.x * 0.96f, y + height * Random.Range(k == layers - 1 ? 0.6f : 0.9f, 1.08f), p.z - Random.Range(0f, 0.3f));
                }
                Vector3 middle = new Vector3(shift, y + height / 2, -back), top = middle + Vector3.up * (height / 2), bottom = middle - Vector3.up * (height / 2);
                for (int i = 0; i < points; i++)
                {
                    int j = (i + 1) % points;
                    Triangle(corners, low[i], low[j], high[i], middle);
                    Triangle(corners, low[j], high[j], high[i], middle);
                    Triangle(corners, high[i], high[j], top, middle);
                    if (k > 0) Triangle(corners, low[i], low[j], bottom, middle); // Seen where a layer sticks out.
                }
                y += height - 0.35f;
                back += Random.Range(-0.15f, 0.65f);
            }
            return Save(name, corners, true);
        }

        /// The path runs through it along z, at height 0. Inside it is about 8.5 m wide and 5.8 m high; the feet reach 4 m into the ground.
        static Shape ArchShape()
        {
            const int points = 7, bends = 10;
            var corners = new List<Vector3>();
            var rings = new List<(Vector3 centre, Vector3[] ring)>();
            for (int k = -1; k <= bends + 1; k++)
            {
                float angle = Mathf.Clamp(k, 0, bends) * Mathf.PI / bends, up = Mathf.Sin(angle);
                bool foot = k < 0 || k > bends;
                var centre = new Vector3(-6.7f * Mathf.Cos(angle), foot ? -4 : 7.7f * up, Random.Range(-0.35f, 0.35f));
                var outward = foot ? new Vector3(-Mathf.Cos(angle), 0, 0) : new Vector3(-Mathf.Cos(angle) / 6.7f, up / 7.7f, 0).normalized;
                float thick = foot ? 2.2f : Mathf.Lerp(2f, 1.45f, up) * Random.Range(0.9f, 1.08f);
                var ring = new Vector3[points];
                for (int i = 0; i < points; i++)
                {
                    float a = (i + 0.2f) * Mathf.PI * 2 / points, away = Mathf.Cos(a);
                    // The outside may bulge; the inside keeps to its size so that the opening stays wide.
                    ring[i] = centre + outward * (away * thick * (away > 0 ? Random.Range(1f, 1.4f) : Random.Range(0.85f, 1.05f))) + Vector3.forward * (Mathf.Sin(a) * thick * Random.Range(0.95f, 1.35f));
                }
                rings.Add((centre, ring));
            }
            for (int k = 0; k < rings.Count - 1; k++)
                for (int i = 0; i < points; i++)
                {
                    int j = (i + 1) % points;
                    var inside = (rings[k].centre + rings[k + 1].centre) / 2;
                    Triangle(corners, rings[k].ring[i], rings[k].ring[j], rings[k + 1].ring[i], inside);
                    Triangle(corners, rings[k].ring[j], rings[k + 1].ring[j], rings[k + 1].ring[i], inside);
                }
            return Save("Rock_Arch", corners, false);
        }

        /// Adds a triangle that faces away from a point inside the rock.
        static void Triangle(List<Vector3> corners, Vector3 a, Vector3 b, Vector3 c, Vector3 inside)
        {
            bool outward = Vector3.Dot(Vector3.Cross(b - a, c - a), (a + b + c) / 3 - inside) > 0;
            corners.Add(a);
            corners.Add(outward ? b : c);
            corners.Add(outward ? c : b);
        }

        static Shape Save(string name, List<Vector3> corners, bool solid)
        {
            if (solid) // Turn and scale around the middle.
            {
                Vector3 min = corners.Aggregate(Vector3.Min), max = corners.Aggregate(Vector3.Max), middle = (min + max) / 2;
                for (int i = 0; i < corners.Count; i++) corners[i] -= middle;
            }
            var uv = new Vector2[corners.Count];
            for (int i = 0; i < corners.Count; i += 3)
            {
                // The texture is laid on from the side that each face looks to.
                var n = Vector3.Cross(corners[i + 1] - corners[i], corners[i + 2] - corners[i]);
                float x = Mathf.Abs(n.x), y = Mathf.Abs(n.y), z = Mathf.Abs(n.z);
                for (int k = i; k < i + 3; k++)
                {
                    var p = corners[k];
                    uv[k] = (y > x && y > z ? new Vector2(p.x, p.z) : x > z ? new Vector2(p.z, p.y) : new Vector2(p.x, p.y)) * 0.2f;
                }
            }
            var mesh = new Mesh { name = name, vertices = corners.ToArray(), triangles = Enumerable.Range(0, corners.Count).ToArray(), uv = uv };
            mesh.RecalculateNormals();
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            AssetDatabase.CreateAsset(mesh, Kit.Generated + "/Meshes/" + name + ".asset");

            var root = new GameObject(name);
            root.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = root.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = stone;
            var collider = root.AddComponent<MeshCollider>();
            collider.convex = solid;
            collider.sharedMesh = mesh;
            var lod = root.AddComponent<LODGroup>();
            lod.SetLODs(new[] { new LOD(0.02f, new Renderer[] { renderer }) });
            lod.RecalculateBounds();
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, Kit.Generated + "/Prefabs/" + name + ".prefab");
            Object.DestroyImmediate(root);
            return new Shape
            {
                Prefab = prefab, Mesh = mesh, Corners = corners.ToArray(),
                Points = corners.GroupBy(p => Vector3Int.RoundToInt(p * 100)).Select(p => p.First()).ToArray()
            };
        }

        /// Dark grey-blue stone with a soft, blotchy grain.
        static Material StoneMaterial()
        {
            const int size = 128;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, true) { name = "Rock_Grain", wrapMode = TextureWrapMode.Mirror };
            var pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float blotch = Mathf.PerlinNoise(x * 0.045f + 7, y * 0.045f + 3), grain = Mathf.PerlinNoise(x * 0.21f + 40, y * 0.13f + 9), lichen = Mathf.InverseLerp(0.62f, 0.8f, Mathf.PerlinNoise(x * 0.07f + 90, y * 0.07f + 60));
                    float light = 0.55f + 0.3f * blotch + 0.2f * grain + Random.Range(-0.05f, 0.05f);
                    pixels[y * size + x] = Color.Lerp(new Color(light, light, light), new Color(light * 0.85f, light * 0.98f, light * 0.72f), lichen * 0.7f);
                }
            texture.SetPixels(pixels);
            texture.Apply(true);
            AssetDatabase.CreateAsset(texture, Kit.Generated + "/Materials/Rock_Grain.asset");
            var material = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = "Rock_Stone", enableInstancing = true };
            material.SetTexture("_BaseMap", texture);
            material.SetColor("_BaseColor", new Color(0.4f, 0.4f, 0.39f));
            material.SetFloat("_Smoothness", 0.1f);
            material.SetFloat("_Metallic", 0);
            AssetDatabase.CreateAsset(material, Kit.Generated + "/Materials/Rock_Stone.mat");
            return material;
        }
    }
}
