using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using static ProtectTheKing.EditorTools.WorldLayout;
using Object = UnityEngine.Object;
using Random = UnityEngine.Random;

namespace ProtectTheKing.EditorTools
{
    /// What the forest has swallowed: graves, ruins, hooded statues, cairns, camps and wrecks, close enough to the path to loom out of the fog.
    /// Every piece is built once and repeated at different sizes, angles and depths, so hundreds of them stay cheap.
    /// Runs before the forest, which then grows around and between them.
    static class WildsBuilder
    {
        static Material stone, wood, earth, bone, dark;
        static readonly List<Vector3> Used = new List<Vector3>(); // x, z, radius
        static int first, last;

        public static void Build(Transform parent)
        {
            Random.InitState(66013);
            Used.Clear();
            stone = AssetDatabase.LoadAssetAtPath<Material>(Kit.Generated + "/Materials/Rock_Stone.mat");
            wood = Kit.Load("Fences/big_fence").GetComponentInChildren<MeshRenderer>().sharedMaterial;
            earth = Paint("Earth", new Color(0.13f, 0.095f, 0.07f));
            dark = Paint("Dark", new Color(0.01f, 0.01f, 0.012f));
            bone = Paint("Bone", new Color(0.55f, 0.5f, 0.4f));
            bool Wild(int i) => VillageDistance(Route[i].x, Route[i].y) > 14 && CastleDistance(Route[i].x, Route[i].y) > 16;
            first = Enumerable.Range(0, Route.Count).First(Wild);
            last = Enumerable.Range(0, Route.Count).Last(Wild);

            int ruins = Ruins(Kit.Group("Ruins", parent), 62);
            int graves = Graves(Kit.Group("Graves", parent), 46);
            int odd = Oddments(Kit.Group("Oddments", parent), 190);
            Debug.Log("Wilds: " + ruins + " ruins, " + graves + " graves, " + odd + " other things");
        }

        // ---------------------------------------------------------------- helpers

        static Material Paint(string name, Color colour)
        {
            var m = new Material(Shader.Find("Universal Render Pipeline/Lit")) { enableInstancing = true };
            m.SetColor("_BaseColor", colour);
            m.SetFloat("_Smoothness", 0.05f);
            AssetDatabase.CreateAsset(m, Kit.Generated + "/Materials/Wilds_" + name + ".mat");
            return m;
        }

        static float Some(float range) => Random.Range(-range, range);
        static T Any<T>(params T[] all) => all[Random.Range(0, all.Length)];

        static Transform Block(Transform root, Material material, Vector3 at, Vector3 size, Vector3 turn = default, PrimitiveType shape = PrimitiveType.Cube)
        {
            var block = GameObject.CreatePrimitive(shape).transform;
            Object.DestroyImmediate(block.GetComponent<Collider>());
            block.SetParent(root, false);
            block.localPosition = at;
            block.localRotation = Quaternion.Euler(turn);
            block.localScale = size;
            block.GetComponent<MeshRenderer>().sharedMaterial = material;
            return block;
        }

        static void Rubble(Transform root, Vector3 around, float spread, int count)
        {
            for (int i = 0; i < count; i++)
            {
                var p = Random.insideUnitCircle * spread;
                float size = Random.Range(0.25f, 0.85f);
                Block(root, stone, around + new Vector3(p.x, size * 0.15f, p.y), new Vector3(size, size * 0.6f, size * 0.75f), new Vector3(Some(25), Random.Range(0, 360f), Some(25)));
            }
        }

        /// A tapering stone or wooden shape with few sides, standing on y = 0.
        static Transform Cone(Transform root, Material material, Vector3 at, float bottom, float top, float height, int sides, Vector3 turn = default)
        {
            var points = new List<Vector3>();
            var triangles = new List<int>();
            void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d)
            {
                int n = points.Count;
                points.AddRange(new[] { a, b, c, d });
                triangles.AddRange(new[] { n, n + 1, n + 2, n, n + 2, n + 3 });
            }
            for (int i = 0; i < sides; i++)
            {
                Vector3 a = Quaternion.Euler(0, i * 360f / sides, 0) * Vector3.forward, b = Quaternion.Euler(0, (i + 1) * 360f / sides, 0) * Vector3.forward;
                var peak = Vector3.up * height;
                Quad(b * bottom, a * bottom, a * top + peak, b * top + peak);
                Quad(peak, b * top + peak, a * top + peak, peak);
            }
            for (int i = 0; i < triangles.Count; i += 3) (triangles[i + 1], triangles[i + 2]) = (triangles[i + 2], triangles[i + 1]);
            var mesh = new Mesh { vertices = points.ToArray(), triangles = triangles.ToArray(), uv = points.Select(p => new Vector2(p.x + p.z, p.y)).ToArray() };
            // Faces must look outwards.
            mesh.RecalculateNormals();
            if (Vector3.Dot(mesh.normals[0], (points[0] + points[1]) / 2) < 0)
            {
                mesh.triangles = triangles.AsEnumerable().Reverse().ToArray();
                mesh.RecalculateNormals();
            }
            mesh.RecalculateTangents();
            var t = Kit.Group("Cone", root);
            t.localPosition = at;
            t.localRotation = Quaternion.Euler(turn);
            t.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            t.gameObject.AddComponent<MeshRenderer>().sharedMaterial = material;
            return t;
        }

        /// Room for something of this radius: clear of the path, water, buildings, landmarks and everything placed here before.
        /// ground = the lowest ground under it.
        static bool Free(Vector2 p, float radius, float mostSlope, out float ground)
        {
            ground = 0;
            if (EdgeDistance(p.x, p.y) < 12 || PathDistance(p.x, p.y, out _) < radius + 2.9f || WaterDistance(p.x, p.y) < radius + 1) return false;
            if (VillageDistance(p.x, p.y) < radius + 7 || CastleDistance(p.x, p.y) < radius + 9 || Kit.InClearing(p.x, p.y, -radius * 0.5f)) return false;
            foreach (var u in Used) if ((u.x - p.x) * (u.x - p.x) + (u.y - p.y) * (u.y - p.y) < (u.z + radius) * (u.z + radius)) return false;
            float low = float.MaxValue, high = float.MinValue;
            for (int i = 0; i <= 8; i++)
            {
                var q = i == 8 ? p : p + new Vector2(Mathf.Cos(i * Mathf.PI / 4), Mathf.Sin(i * Mathf.PI / 4)) * radius;
                if (!Physics.Raycast(new Vector3(q.x, Size.y, q.y), Vector3.down, out var hit, Size.y * 2, ~0, QueryTriggerInteraction.Ignore) || !(hit.collider is TerrainCollider)) return false;
                low = Mathf.Min(low, hit.point.y);
                high = Mathf.Max(high, hit.point.y);
            }
            ground = low;
            return high - low <= radius * 2 * mostSlope;
        }

        /// A random place beside the path, more often near than far.
        static Vector2 Beside(float nearest, float farthest, out int index)
        {
            index = Random.Range(first, last + 1);
            var d = PathDirection(index);
            float roll = Random.value;
            return Route[index] + new Vector2(d.y, -d.x) * ((Random.value < 0.5f ? -1 : 1) * Mathf.Lerp(nearest, farthest, roll * roll)) + d * Some(2);
        }

        /// Leaves a narrow gap in the trees, so the place can be glimpsed from the path.
        static void OpenTowardsPath(Vector2 p, float radius)
        {
            float path = PathDistance(p.x, p.y, out int i);
            if (path > 20) return; // farther ones are for those who explore
            for (float d = radius * 0.7f; d < path - 1; d += 2.5f)
            {
                var q = Vector2.Lerp(p, Route[i], d / path);
                Kit.Clearings.Add(new Vector3(q.x, q.y, 2));
            }
        }

        static float FacePath(Vector2 p)
        {
            PathDistance(p.x, p.y, out int i);
            var to = Route[i] - p;
            return Mathf.Atan2(to.x, to.y) * Mathf.Rad2Deg;
        }

        // ---------------------------------------------------------------- ruins

        static int Ruins(Transform group, int target)
        {
            // Local z points to the path. radius = room it needs.
            var all = new (GameObject model, float radius, float share)[]
            {
                (Kit.Module("Ruin_Corner", root =>
                {
                    Kit.Put("Castle walls/stone_half_wall_bottom.001", root, new Vector3(3, -0.4f, -2)).Rotate(0, 0, -3);
                    Kit.Put("Castle walls/stone_half_wall", root, new Vector3(-2.2f, -1.6f, -1.2f), 90).Rotate(4, 0, 0);
                    Kit.Put("Castle walls/stone_quarter_wall", root, new Vector3(-2.4f, -1.3f, 3.2f), 84);
                    Rubble(root, new Vector3(1, 0, 0.6f), 2.6f, 13);
                }), 4.4f, 0.16f),
                (Kit.Module("Ruin_Arch", root =>
                {
                    Kit.Put("Castle walls/stone_half_gate.001", root, new Vector3(3, -0.5f, 0)).Rotate(0, 0, 2);
                    Kit.Put("Castle walls/stone_quarter_wall", root, new Vector3(5.2f, -1.2f, -0.2f), 6).Rotate(0, 0, -6);
                    Kit.Put("Castle walls/stone_quarter_wall", root, new Vector3(-2.7f, -1.9f, 0.3f), -9);
                    Rubble(root, new Vector3(3.8f, 0, 1.6f), 1.6f, 9);
                }), 4.6f, 0.15f),
                (Kit.Module("Ruin_Columns", root =>
                {
                    float[] sunk = { 0.4f, 2.6f, 1.3f, 3.5f };
                    for (int i = 0; i < 4; i++)
                    {
                        Kit.Put("Columns/Stone/stone_column.001", root, new Vector3(-3.6f + i * 2.4f, -sunk[i], -1.4f)).Rotate(Some(5), 0, Some(6));
                        Block(root, stone, new Vector3(-3.6f + i * 2.4f, 0.1f, -1.4f), new Vector3(1.1f, 0.35f, 1.1f), new Vector3(0, Some(9), 0));
                    }
                    Kit.Put("Columns/Stone/stone_column.001", root, new Vector3(-1.4f, 0.25f, 1.2f), 0).Rotate(0, 24, 88);
                    Rubble(root, new Vector3(1.6f, 0, 1), 2, 7);
                }), 4.3f, 0.16f),
                (Kit.Module("Ruin_Tower", root =>
                {
                    Kit.Put("Castle walls/Tower/tower_small_destroyed", root, new Vector3(2.5f, -0.9f, -2.5f)).Rotate(2, 0, 3);
                    Rubble(root, new Vector3(0.5f, 0, 3), 2, 14);
                }), 4.2f, 0.1f),
                (Kit.Module("Ruin_LowWall", root =>
                {
                    Kit.Put("Castle walls/Short/wall_short.002", root, new Vector3(5.6f, -0.5f, 0), 4).Rotate(0, 0, 3);
                    Kit.Put("Castle walls/Short/wall_short.002", root, new Vector3(-0.8f, -0.9f, 0.3f), -7).Rotate(3, 0, -4);
                    Rubble(root, new Vector3(-0.3f, 0, 0.9f), 1.8f, 9);
                }), 4.6f, 0.19f),
                (Kit.Module("Ruin_Stairs", root =>
                {
                    Kit.Put("Stairs/stone_stairs", root, new Vector3(0, -1.9f, 2.6f), 180);
                    Kit.Put("Castle walls/stone_quarter_wall", root, new Vector3(3.6f, -0.9f, -2.4f), 8).Rotate(0, 0, 4);
                    Rubble(root, new Vector3(-1.4f, 0, 2), 2, 9);
                }), 4.2f, 0.1f),
                (Kit.Module("Ruin_Chapel", root =>
                {
                    Kit.Put("Castle walls/stone_half_gate.001", root, new Vector3(3, -0.7f, 4)).Rotate(-2, 0, 0);
                    Kit.Put("Castle walls/stone_half_wall_bottom.001", root, new Vector3(-3.4f, -0.5f, 3.4f), 90).Rotate(0, 0, 4);
                    Kit.Put("Castle walls/stone_quarter_wall", root, new Vector3(3.6f, -1.1f, 0.6f), 94);
                    Kit.Put("Castle walls/stone_half_wall", root, new Vector3(1.4f, -1.2f, -4)).Rotate(0, 0, -2);
                    Block(root, stone, new Vector3(0, 0.45f, -2.2f), new Vector3(1.9f, 0.9f, 0.9f), new Vector3(0, 5, 2));
                    Rubble(root, Vector3.zero, 3, 15);
                }), 5.6f, 0.14f)
            };
            int done = 0;
            for (int tries = 0; tries < 9000 && done < target; tries++)
            {
                float roll = Random.value;
                var kind = all[0];
                foreach (var k in all) if ((roll -= k.share) < 0) { kind = k; break; }
                float scale = Random.Range(0.85f, 1.12f), radius = kind.radius * scale;
                var p = Beside(radius + 3.2f, 34, out _);
                if (!Free(p, radius, 0.24f, out float ground)) continue;
                // Sunk to its lowest corner, so nothing hangs in the air.
                float centre = Kit.GroundAt(p.x, p.y);
                Kit.Place(kind.model, group, new Vector3(p.x, Mathf.Lerp(ground, centre, 0.35f) - Random.Range(0, 0.35f), p.y), FacePath(p) + Some(38), scale).Rotate(Some(3), 0, Some(3));
                Used.Add(new Vector3(p.x, p.y, radius + 3));
                Kit.Clearings.Add(new Vector3(p.x, p.y, radius * 0.45f)); // trees may crowd it, but not fill it
                OpenTowardsPath(p, radius);
                if (Random.value < 0.13f) Kit.PointLight(group, new Vector3(p.x, centre + 1.6f, p.y), 9, 7); // somebody is, or was, here
                done++;
            }
            return done;
        }

        // ---------------------------------------------------------------- graves

        static int Graves(Transform group, int clusters)
        {
            void Mound(Transform root) => Block(root, earth, new Vector3(0, -0.02f, 1), new Vector3(0.95f, 0.5f, 2), new Vector3(0, 3, 0), PrimitiveType.Cylinder).localScale = new Vector3(0.95f, 0.13f, 2);
            var slab = Kit.Module("Grave_Slab", root =>
            {
                Mound(root);
                Block(root, stone, new Vector3(0, 0.38f, 0), new Vector3(0.72f, 0.95f, 0.17f), new Vector3(-6, 0, 3));
                Block(root, stone, new Vector3(-0.025f, 0.86f, -0.05f), new Vector3(0.72f, 0.085f, 0.72f), new Vector3(84, 0, 3), PrimitiveType.Cylinder);
            }, true, 0.03f);
            var broken = Kit.Module("Grave_Broken", root =>
            {
                Block(root, stone, new Vector3(0, 0.12f, 0), new Vector3(0.75f, 0.55f, 0.18f), new Vector3(9, 0, -7));
                Block(root, stone, new Vector3(0.2f, 0.1f, 0.75f), new Vector3(0.7f, 0.16f, 0.6f), new Vector3(7, 32, 4));
            }, true, 0.03f);
            var cross = Kit.Module("Grave_WoodCross", root =>
            {
                Mound(root);
                Block(root, wood, new Vector3(0, 0.6f, 0), new Vector3(0.11f, 1.5f, 0.09f), new Vector3(4, 0, 6));
                Block(root, wood, new Vector3(-0.09f, 0.95f, 0.03f), new Vector3(0.75f, 0.11f, 0.08f), new Vector3(4, 0, 13));
            }, true, 0.03f);
            var stoneCross = Kit.Module("Grave_StoneCross", root =>
            {
                Block(root, stone, new Vector3(0, 0.1f, 0), new Vector3(0.85f, 0.4f, 0.6f), new Vector3(0, 0, 3));
                Block(root, stone, new Vector3(0, 0.95f, 0), new Vector3(0.24f, 1.5f, 0.2f), new Vector3(3, 0, 4));
                Block(root, stone, new Vector3(-0.06f, 1.25f, 0), new Vector3(0.95f, 0.22f, 0.18f), new Vector3(3, 0, 4));
            }, true, 0.03f);
            var tomb = Kit.Module("Grave_Tomb", root =>
            {
                Block(root, stone, new Vector3(0, 0.05f, 0), new Vector3(1.7f, 0.3f, 2.9f));
                Block(root, stone, new Vector3(0, 0.5f, 0), new Vector3(1.25f, 0.8f, 2.4f));
                Block(root, stone, new Vector3(0.24f, 0.98f, 0.18f), new Vector3(1.45f, 0.17f, 2.6f), new Vector3(0, 11, 4)); // pushed aside
                Rubble(root, new Vector3(1.2f, 0, 1), 0.5f, 3);
            }, true, 0.03f);
            var candles = Kit.Module("Grave_Candles", root =>
            {
                Block(root, stone, new Vector3(0, 0.06f, 0), new Vector3(0.7f, 0.2f, 0.5f), new Vector3(0, 12, 0));
                foreach (var c in new[] { new Vector3(-0.2f, 0.27f, 0.05f), new Vector3(0.05f, 0.33f, -0.08f), new Vector3(0.22f, 0.24f, 0.09f) })
                {
                    Block(root, bone, c, new Vector3(0.07f, c.y * 0.9f, 0.07f));
                    Kit.Flame(root, c + Vector3.up * (c.y * 0.45f + 0.09f), 0.07f);
                }
            }, false, 0.012f);
            var gate = Kit.Module("Grave_Gate", root =>
            {
                foreach (int side in new[] { -1, 1 })
                {
                    Block(root, stone, new Vector3(side * 1.25f, 0.95f, 0), new Vector3(0.45f, 2.3f, 0.45f), new Vector3(side * 2, 0, side * -3));
                    Cone(root, stone, new Vector3(side * 1.21f, 2.08f, 0), 0.36f, 0.02f, 0.4f, 4, new Vector3(0, 45, 0));
                }
                for (int i = 0; i < 6; i++) Block(root, wood, new Vector3(-0.95f + i * 0.2f, 0.75f, 0.12f + i * 0.09f), new Vector3(0.05f, 1.5f - i % 2 * 0.15f, 0.05f), new Vector3(3, 0, 4));
                Block(root, wood, new Vector3(-0.45f, 1.1f, 0.34f), new Vector3(1.2f, 0.06f, 0.05f), new Vector3(0, -24, 4));
            }, true, 0.03f);
            var fences = FenceModules();

            int graves = 0, done = 0;
            for (int tries = 0; tries < 9000 && done < clusters; tries++)
            {
                // From two forgotten graves to a whole sunken burial ground.
                float size = Random.value < 0.22f ? Random.Range(6.5f, 9) : Random.Range(2.4f, 5);
                var centre = Beside(size + 3, 26, out _);
                if (!Free(centre, size, 0.34f, out _)) continue;
                float yaw = FacePath(centre) + 180 + Some(50);
                int wanted = Mathf.RoundToInt(size * size * Random.Range(0.26f, 0.4f)) + 1;
                var placed = new List<Vector2>();
                bool tombs = size > 4;
                for (int k = 0; k < wanted * 9 && placed.Count < wanted; k++)
                {
                    var p = centre + Random.insideUnitCircle * size;
                    if (placed.Any(q => (q - p).sqrMagnitude < 3.2f) || PathDistance(p.x, p.y, out _) < 3.4f) continue;
                    placed.Add(p);
                    float roll = Random.value;
                    var model = tombs && placed.Count == 1 ? tomb : roll < 0.4f ? slab : roll < 0.57f ? broken : roll < 0.8f ? cross : roll < 0.94f ? stoneCross : tomb;
                    var normal = Kit.Ground.terrainData.GetInterpolatedNormal(p.x / Size.x, p.y / Size.z);
                    var t = Kit.Place(model, group, new Vector3(p.x, Kit.GroundAt(p.x, p.y) - Random.Range(0.02f, 0.2f), p.y), 0, Random.Range(0.85f, 1.2f));
                    t.rotation = Quaternion.FromToRotation(Vector3.up, normal) * Quaternion.Euler(Some(7), yaw + Some(16), Some(9));
                }
                graves += placed.Count;
                if (size > 5.5f || Random.value < 0.3f)
                {
                    float face = FacePath(centre);
                    for (int side = 0; side < 9; side++)
                    {
                        if (Random.value < 0.35f) continue;
                        var dir = Quaternion.Euler(0, face + side * 40 + Some(6), 0) * Vector3.forward;
                        var p = centre + new Vector2(dir.x, dir.z) * (size + 0.7f);
                        if (PathDistance(p.x, p.y, out _) < 3.6f) continue;
                        bool entrance = side == 0 && size > 5.5f;
                        Kit.Place(entrance ? gate : Any(fences), group, new Vector3(p.x, Kit.GroundAt(p.x, p.y) - 0.08f, p.y), face + side * 40, 1).Rotate(Some(8), 0, Some(5));
                    }
                }
                if (Random.value < 0.45f && placed.Count > 0)
                {
                    var p = placed[placed.Count - 1] + Random.insideUnitCircle.normalized * 0.9f;
                    var foot = new Vector3(p.x, Kit.GroundAt(p.x, p.y), p.y);
                    Kit.Place(candles, group, foot, Random.Range(0, 360f));
                    Kit.PointLight(group, foot + Vector3.up * 0.9f, 8, 5);
                }
                Used.Add(new Vector3(centre.x, centre.y, size + 1.5f));
                if (size > 3) Kit.Clearings.Add(new Vector3(centre.x, centre.y, size * 0.4f));
                OpenTowardsPath(centre, size);
                done++;
            }
            return graves;
        }

        static GameObject[] fenceModules;
        static GameObject[] FenceModules()
        {
            GameObject Fence(string name, params string[] pieces) => Kit.Module(name, root =>
            {
                for (int i = 0; i < pieces.Length; i++)
                    if (pieces[i] != null) Kit.Put("Fences/Small/" + pieces[i], root, new Vector3(-pieces.Length * 0.75f + i * 1.5f, -0.06f - (i % 2) * 0.12f, 0)).Rotate(Some(9), Some(4), Some(4));
            }, true, 0.03f);
            return fenceModules = new[]
            {
                Fence("Wilds_FenceA", "fence.001", "fence_half.002", null), Fence("Wilds_FenceB", "fence_half.001", "fence.003"), Fence("Wilds_FenceC", "fence", "fence.004", "fence_half.003")
            };
        }

        // ---------------------------------------------------------------- everything else

        static int Oddments(Transform group, int target)
        {
            var statue = Kit.Module("Wilds_Statue", root =>
            {
                // A hooded figure with its head bowed.
                Block(root, stone, new Vector3(0, 0.25f, 0), new Vector3(1.2f, 0.9f, 1.2f), new Vector3(0, 0, 2));
                Cone(root, stone, new Vector3(0, 0.68f, 0), 0.5f, 0.25f, 1.15f, 8);
                Cone(root, stone, new Vector3(0, 1.62f, 0), 0.24f, 0.44f, 0.24f, 8); // chest and shoulders
                Cone(root, stone, new Vector3(0, 1.86f, 0), 0.44f, 0.16f, 0.2f, 8);
                Cone(root, stone, new Vector3(0, 1.98f, 0.02f), 0.17f, 0.25f, 0.24f, 8, new Vector3(16, 0, 0)); // hood
                Cone(root, stone, new Vector3(0, 2.21f, 0.085f), 0.25f, 0.04f, 0.27f, 8, new Vector3(-6, 0, 0));
                Block(root, dark, new Vector3(0, 2.13f, 0.265f), new Vector3(0.23f, 0.26f, 0.08f), new Vector3(16, 0, 0)); // no face
                Block(root, stone, new Vector3(-0.17f, 1.72f, 0.33f), new Vector3(0.17f, 0.17f, 0.55f), new Vector3(-18, 28, 0));
                Block(root, stone, new Vector3(0.17f, 1.72f, 0.33f), new Vector3(0.17f, 0.17f, 0.55f), new Vector3(-18, -28, 0));
            }, true, 0.03f);
            var fallen = Kit.Module("Wilds_FallenStatue", root =>
            {
                Block(root, stone, new Vector3(0, 0.15f, -1), new Vector3(1.2f, 0.9f, 1.2f), new Vector3(6, 14, -5));
                Cone(root, stone, new Vector3(0.1f, 0.3f, -0.2f), 0.48f, 0.27f, 1.5f, 8, new Vector3(86, 12, 0));
                Cone(root, stone, new Vector3(0.75f, 0.12f, 1.75f), 0.24f, 0.07f, 0.5f, 7, new Vector3(80, 70, 0));
            }, true, 0.03f);
            var cairn = Kit.Module("Wilds_Cairn", root =>
            {
                float y = 0;
                for (int i = 0; i < 6; i++)
                {
                    float size = 1.05f - i * 0.15f;
                    Block(root, stone, new Vector3(Some(0.07f), y + size * 0.17f, Some(0.07f)), new Vector3(size, size * 0.4f, size * 0.85f), new Vector3(Some(7), i * 47, Some(7)));
                    y += size * 0.36f;
                }
            }, true, 0.03f);
            var standing = Kit.Module("Wilds_StandingStones", root =>
            {
                Cone(root, stone, new Vector3(-0.9f, -0.3f, 0), 0.62f, 0.34f, 3.1f, 5, new Vector3(4, 10, 6));
                Cone(root, stone, new Vector3(0.8f, -0.3f, 0.4f), 0.55f, 0.36f, 2.2f, 5, new Vector3(-6, 50, -9));
                Cone(root, stone, new Vector3(0.3f, 0.15f, -1.4f), 0.5f, 0.32f, 2.3f, 5, new Vector3(84, 40, 0));
            }, true, 0.03f);
            var cart = Kit.Module("Wilds_Wreck", root =>
            {
                Kit.Put("Miscellaneous/wagon", root, new Vector3(0, 0.45f, 0)).Rotate(8, 0, 62);
                Kit.Put("Miscellaneous/Boxes/box.001", root, new Vector3(1.5f, -0.15f, 0.9f), 31).Rotate(12, 0, 9);
                Kit.Put("Miscellaneous/Barrels/barrel.001", root, new Vector3(-1.3f, 0.45f, 1.3f), 0).Rotate(90, 40, 0);
            }, true, 0.03f);
            var camp = Kit.Module("Wilds_Camp", root =>
            {
                Kit.Put("Miscellaneous/Windbreaks/windbreak.003", root, new Vector3(0, -0.1f, -1.3f)).Rotate(-24, 0, 3);
                Kit.Put("Miscellaneous/firewood_no_support", root, new Vector3(1.9f, -0.05f, -0.8f), 70);
                Kit.Put("Miscellaneous/firewood_single", root, new Vector3(-0.2f, 0, 1.9f), 84);
                Kit.Put("Miscellaneous/bag", root, new Vector3(-1.4f, -0.05f, -0.4f), 40);
                for (int i = 0; i < 7; i++) Block(root, stone, Quaternion.Euler(0, i * 51, 0) * new Vector3(0, 0.08f, 0.55f) + new Vector3(0, 0, 0.6f), new Vector3(0.3f, 0.24f, 0.24f), new Vector3(0, i * 51 + 9, 0));
            }, true, 0.03f);
            var totem = Kit.Module("Wilds_Totem", root =>
            {
                Block(root, wood, new Vector3(0, 1.2f, 0), new Vector3(0.14f, 2.9f, 0.14f), new Vector3(3, 0, -4));
                Block(root, wood, new Vector3(0.05f, 2, 0), new Vector3(1.2f, 0.09f, 0.09f), new Vector3(0, 0, 8));
                foreach (float x in new[] { -0.45f, 0.1f, 0.55f }) // skulls, roughly
                {
                    Block(root, bone, new Vector3(x, 1.75f + x * 0.14f, 0.06f), new Vector3(0.2f, 0.2f, 0.26f), new Vector3(12, x * 30, 5));
                    Block(root, bone, new Vector3(x, 1.63f + x * 0.14f, 0.14f), new Vector3(0.13f, 0.09f, 0.15f), new Vector3(22, x * 30, 5));
                }
                for (int i = 0; i < 4; i++) Block(root, wood, Quaternion.Euler(0, i * 90 + 20, 0) * new Vector3(0, 0.3f, 0.5f), new Vector3(0.07f, 1.2f, 0.07f), new Vector3(35, i * 90 + 20, 0));
            }, true, 0.03f);
            var shrine = Kit.Module("Wilds_Shrine", root =>
            {
                Block(root, stone, new Vector3(0, 0.1f, 0), new Vector3(1.2f, 0.4f, 1), new Vector3(0, 0, 3));
                Block(root, stone, new Vector3(0, 0.75f, -0.05f), new Vector3(0.55f, 1.2f, 0.45f), new Vector3(0, 0, 3));
                Block(root, wood, new Vector3(0, 1.38f, 0), new Vector3(0.95f, 0.07f, 0.8f), new Vector3(0, 0, 3));
                Block(root, wood, new Vector3(0, 1.75f, -0.32f), new Vector3(0.85f, 0.7f, 0.06f), new Vector3(0, 0, 3));
                Block(root, wood, new Vector3(-0.3f, 2.2f, 0.02f), new Vector3(0.8f, 0.06f, 1), new Vector3(0, 0, 40));
                Block(root, wood, new Vector3(0.3f, 2.2f, 0.02f), new Vector3(0.8f, 0.06f, 1), new Vector3(0, 0, -36));
                Kit.Flame(root, new Vector3(0, 1.55f, 0), 0.1f);
            }, true, 0.025f);
            var well = Kit.Module("Wilds_OldWell", root =>
            {
                for (int i = 0; i < 9; i++) if (i != 4) Block(root, stone, Quaternion.Euler(0, i * 40, 0) * new Vector3(0, 0.3f, 1), new Vector3(0.68f, 0.95f - i % 3 * 0.14f, 0.32f), new Vector3(0, i * 40, i % 2 * 4));
                Block(root, wood, new Vector3(0.2f, 0.75f, 0), new Vector3(2, 0.08f, 0.3f), new Vector3(0, 20, 9));
                Block(root, wood, new Vector3(-0.1f, 0.72f, 0.4f), new Vector3(1.8f, 0.08f, 0.28f), new Vector3(0, -8, -5));
                Rubble(root, new Vector3(-1, 0, -1), 0.6f, 4);
            }, true, 0.03f);
            var logs = Kit.Module("Wilds_Logs", root =>
            {
                for (int i = 0; i < 6; i++) Kit.Put("Miscellaneous/firewood_single", root, new Vector3((i < 3 ? i : i < 5 ? i - 2.5f : 1) * 0.46f - 0.3f, (i < 3 ? 0 : i < 5 ? 0.38f : 0.76f) - 0.05f, Some(0.2f)), Some(3), 1.1f);
                foreach (var r in root.GetComponentsInChildren<MeshRenderer>()) r.sharedMaterials = Enumerable.Repeat(wood, r.sharedMaterials.Length).ToArray();
            }, true, 0.03f);

            // model, room, share, room for a light in front, height of that light
            var all = new (GameObject model, float radius, float share, float light)[]
            {
                (statue, 0.9f, 0.13f, 0), (fallen, 1.6f, 0.05f, 0), (cairn, 0.8f, 0.14f, 0), (standing, 1.9f, 0.12f, 0), (cart, 2.1f, 0.07f, 0), (camp, 2.6f, 0.07f, 0.12f),
                (totem, 0.8f, 0.11f, 0), (shrine, 0.9f, 0.08f, 1.7f), (well, 1.6f, 0.05f, 0), (logs, 1.4f, 0.05f, 0), (fenceModules[0], 1.8f, 0.05f, 0), (fenceModules[2], 2.2f, 0.08f, 0)
            };
            int done = 0;
            for (int tries = 0; tries < 12000 && done < target; tries++)
            {
                float roll = Random.value;
                var kind = all[0];
                foreach (var k in all) if ((roll -= k.share) < 0) { kind = k; break; }
                var p = Beside(kind.radius + 3, 24, out _);
                if (!Free(p, kind.radius, 0.38f, out float ground)) continue;
                float centre = Kit.GroundAt(p.x, p.y);
                bool statues = kind.model == statue;
                // The statues all watch the path.
                var t = Kit.Place(kind.model, group, new Vector3(p.x, Mathf.Lerp(ground, centre, 0.6f) - 0.06f, p.y), FacePath(p) + (statues || kind.light > 1 ? Some(12) : Some(180)), Random.Range(0.85f, statues ? 1.45f : 1.2f));
                t.Rotate(Some(5), 0, Some(5));
                if (kind.model == camp && Random.value < 0.6f)
                {
                    var fire = t.TransformPoint(new Vector3(0, 0.3f, 0.6f));
                    Kit.Flame(t, fire, 0.32f);
                    Kit.PointLight(group, fire + Vector3.up * 0.7f, 14, 14);
                }
                else if (kind.light > 1) Kit.PointLight(group, t.TransformPoint(new Vector3(0, 1.7f, 0.8f)), 9, 7);
                Used.Add(new Vector3(p.x, p.y, kind.radius + 1));
                done++;
            }
            return done;
        }
    }
}
