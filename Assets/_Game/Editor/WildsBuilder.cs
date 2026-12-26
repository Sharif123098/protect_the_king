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
    /// What the forest has swallowed: graves, crypts, temple ruins, hooded statues, bones, cages, camps, wrecks and bog pools, close enough to the path to loom out of the fog.
    /// Every kind of forest has its own things, so each stretch of the road tells another story.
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

            int pools = Pools(Kit.Group("Bog Pools", parent), 34);
            int ruins = Ruins(Kit.Group("Ruins", parent), 74);
            int graves = Graves(Kit.Group("Graves", parent), 54);
            int odd = Oddments(Kit.Group("Oddments", parent), 330);
            int paving = Paving(Kit.Group("Old Paving", parent));
            Debug.Log("Wilds: " + pools + " pools, " + ruins + " ruins, " + graves + " graves, " + odd + " other things, " + paving + " pieces of old road");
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
                Kit.Clearings.Add(new Vector3(q.x + Some(0.8f), q.y + Some(0.8f), Random.Range(2.1f, 3.1f)));
            }
        }

        static int Nearest(Vector2 p) { PathDistance(p.x, p.y, out int i); return i; }

        static float FacePath(Vector2 p)
        {
            PathDistance(p.x, p.y, out int i);
            var to = Route[i] - p;
            return Mathf.Atan2(to.x, to.y) * Mathf.Rad2Deg;
        }

        // ---------------------------------------------------------------- ruins

        const string Temple = "Assets/(P&W)Temple_Edition/Prefabs/", Necro = "Assets/EmaceArt/NecroPOLY Dark Corners/Prefabs/Assets/";

        /// Fallen temples: where the old faith was, and where the bog has eaten it.
        static (GameObject model, float radius, float share)[] Temples()
        {
            void T(Transform root, string piece, float x, float y, float z, float yaw = 0, float pitch = 0, float roll = 0, float scale = 1) =>
                Kit.Piece(Temple + piece, root, new Vector3(x, y, z), Quaternion.Euler(pitch, yaw, roll), scale);
            return new[]
            {
                (Kit.Module("Temple_Arch", root =>
                {
                    T(root, "High_Detailed/Archs/HD_Arch_2A", 0, 3, 0, 0, 2, 3);
                    T(root, "High_Detailed/Walls/HD_Wall_2B", -4, 0.7f, -0.3f, 8, 0, -5);
                    T(root, "High_Detailed/Walls/HD_Wall_4A", 4, 0.1f, 0.6f, -20, 8, 4);
                    Rubble(root, new Vector3(3, 0, 1.4f), 1.5f, 8);
                }), 4.7f, 0.2f),
                (Kit.Module("Temple_Rotunda", root =>
                {
                    T(root, "High_Detailed/Rounded_Walls/HD_Rounded_Wall_1A", 0, 1.1f, -3.2f);
                    T(root, "High_Detailed/Rounded_Walls/HD_Rounded_Wall_1B", -3.4f, 0.1f, -1.1f, 62, 0, 3);
                    T(root, "High_Detailed/Rounded_Walls/HD_Rounded_Wall_3A", 3.3f, 0.2f, -1.2f, -58, 0, -4);
                    T(root, "High_Detailed/Small_Objects/Post_1A", 0, 0.9f, 0.4f, 20, 3, 0, 0.85f);
                    Rubble(root, new Vector3(2, 0, 1.6f), 1.8f, 9);
                }), 4.9f, 0.17f),
                (Kit.Module("Temple_Stack", root =>
                {
                    T(root, "Unique/Unique_Stack_A2", 0.6f, 4.2f, -1.4f, 200); // leans already
                    T(root, "High_Detailed/Walls/HD_Wall_3A", -2.4f, 0.15f, 1.2f, 32, 6, 5);
                    Rubble(root, new Vector3(-1, 0, 1.6f), 2, 10);
                }), 4, 0.15f),
                (Kit.Module("Temple_Crypt", root =>
                {
                    // The mouth of a tunnel, half swallowed by the hill. Nobody has seen its end.
                    T(root, "High_Detailed/Archs/HD_Tunnel_1B", 0, 0.8f, -1.6f, 0, -3, 2);
                    Block(root, dark, new Vector3(0, 0.5f, -3), new Vector3(5, 4, 0.2f));
                    T(root, "High_Detailed/Small_Objects/Post_1B", -3.2f, 0.5f, 1.8f, 0, 4, 6, 0.8f);
                    T(root, "High_Detailed/Small_Objects/Post_1B", 3.3f, 0.2f, 2, 30, -8, -10, 0.8f);
                    Rubble(root, new Vector3(1.6f, 0, 2), 1.4f, 7);
                }), 4.8f, 0.15f),
                (Kit.Module("Temple_Wall", root =>
                {
                    T(root, "Unique/Unique_Wall_B", -2.2f, 0.5f, 0, 5, 2, 0);
                    T(root, "Unique/Unique_Wall_C", 2.1f, 0.2f, 0.3f, -6, -3, -4);
                    T(root, "High_Detailed/Walls/HD_Wall_2C", 0, 1.1f, -1.1f, 3, 0, 3);
                    Rubble(root, new Vector3(0.5f, 0, 1.2f), 2, 8);
                }), 4.5f, 0.18f),
                (Kit.Module("Temple_Altar", root =>
                {
                    T(root, "Unique/Unique_Platform_1A", 0, 0.35f, 0, 0, 2, -3);
                    T(root, "High_Detailed/Small_Objects/Bowl_1A", 0.2f, 1.1f, 0.1f, 0, 0, 0, 0.6f);
                    Kit.Flame(root, new Vector3(0.2f, 1.6f, 0.1f), 0.3f, Tone.Violet);
                }), 3.4f, 0.15f)
            };
        }

        static int Ruins(Transform group, int target)
        {
            var temples = Temples();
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
                var p = Beside(7.5f, 34, out _);
                var biome = BiomeAt(p.x, p.y);
                if (Random.value > (biome == Biome.Ruined ? 1 : biome == Biome.Graves || biome == Biome.Rocky ? 0.3f : biome == Biome.Meadow || biome == Biome.Pine || biome == Biome.Burnt ? 0.08f : 0.18f)) continue;
                bool temple = Random.value < (biome == Biome.Ruined ? 0.8f : biome == Biome.Swamp || biome == Biome.Thicket ? 0.75f : 0.2f);
                var from = temple ? temples : all;
                var kind = from[0];
                foreach (var k in from) if ((roll -= k.share) < 0) { kind = k; break; }
                float scale = Random.Range(0.85f, 1.12f), radius = kind.radius * scale;
                if (!Free(p, radius, 0.24f, out float ground)) continue;
                // Sunk to its lowest corner, so nothing hangs in the air.
                float centre = Kit.GroundAt(p.x, p.y);
                Kit.Place(kind.model, group, new Vector3(p.x, Mathf.Lerp(ground, centre, 0.35f) - Random.Range(0, 0.35f), p.y), FacePath(p) + Some(38), scale).Rotate(Some(3), 0, Some(3));
                Used.Add(new Vector3(p.x, p.y, radius + 3));
                Kit.Clearings.Add(new Vector3(p.x, p.y, radius * 0.45f)); // trees may crowd it, but not fill it
                OpenTowardsPath(p, radius);
                if (kind.model.name == "Temple_Altar") Kit.PointLight(group, new Vector3(p.x, centre + 2.4f, p.y), 12, 12, Tone.Violet, LampHabit.Breathing);
                else if (Random.value < 0.13f) Kit.PointLight(group, new Vector3(p.x, centre + 1.6f, p.y), 9, 7, temple ? Tone.Ghost : (Tone?)null); // somebody is, or was, here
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
            GameObject Candles(string name, Tone tone) => Kit.Module(name, root =>
            {
                Block(root, stone, new Vector3(0, 0.06f, 0), new Vector3(0.7f, 0.2f, 0.5f), new Vector3(0, 12, 0));
                foreach (var c in new[] { new Vector3(-0.2f, 0.27f, 0.05f), new Vector3(0.05f, 0.33f, -0.08f), new Vector3(0.22f, 0.24f, 0.09f) })
                {
                    Block(root, bone, c, new Vector3(0.07f, c.y * 0.9f, 0.07f));
                    Kit.Flame(root, c + Vector3.up * (c.y * 0.45f + 0.09f), 0.07f, tone);
                }
            }, false, 0.012f);
            var candles = Candles("Grave_Candles", Tone.Candle);
            var coldCandles = Candles("Grave_CandlesCold", Tone.Violet);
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
            // A house for the dead, its door ajar. Local z points to the path.
            var crypt = Kit.Module("Grave_Crypt", root =>
            {
                Block(root, stone, new Vector3(0, 0, 0), new Vector3(3.5f, 0.6f, 4.1f), new Vector3(1, 0, 1));
                foreach (int side in new[] { -1, 1 })
                {
                    Block(root, stone, new Vector3(side * 1.3f, 1.35f, 0), new Vector3(0.4f, 2.3f, 3.3f), new Vector3(0, 0, side));
                    Block(root, stone, new Vector3(side * 0.95f, 1.35f, 1.5f), new Vector3(0.7f, 2.3f, 0.4f));
                    Block(root, stone, new Vector3(side * 0.78f, 2.95f, 0), new Vector3(2, 0.22f, 3.9f), new Vector3(0, 0, side * -31));
                    Kit.Piece(Temple + "High_Detailed/Small_Objects/Post_1C", root, new Vector3(side * 1.5f, 0.55f, 2.2f), Quaternion.Euler(0, side * 12, side * 4), 0.45f);
                }
                Block(root, stone, new Vector3(0, 1.35f, -1.5f), new Vector3(2.6f, 2.3f, 0.4f));
                Block(root, stone, new Vector3(0, 2.62f, 1.5f), new Vector3(1.9f, 0.6f, 0.38f));
                Block(root, stone, new Vector3(0, 0.12f, 2.3f), new Vector3(1.7f, 0.32f, 0.7f), new Vector3(0, 3, 0));
                Block(root, dark, new Vector3(0, 1.2f, 1.2f), new Vector3(1.3f, 2.1f, 0.1f));
                Block(root, wood, new Vector3(0.42f, 1.25f, 1.72f), new Vector3(0.09f, 1.95f, 1), new Vector3(0, 28, 2)); // the open door
                Kit.Piece(Necro + "Halloween/EA_Decor_Ornament_01a.001_PRE", root, new Vector3(0, 2.72f, 1.7f), Quaternion.identity, 0.7f);
                Kit.Piece(Necro + "Halloween/EA_Decor_Chain_01b.001_PRE", root, new Vector3(-0.75f, 2.3f, 1.74f), Quaternion.identity, 0.9f);
            }, true, 0.03f);
            var fences = FenceModules();

            int graves = 0, done = 0;
            for (int tries = 0; tries < 9000 && done < clusters; tries++)
            {
                // From two forgotten graves to a whole sunken burial ground.
                float size = Random.value < 0.22f ? Random.Range(6.5f, 9) : Random.Range(2.4f, 5);
                var centre = Beside(size + 3, 26, out _);
                var biome = BiomeAt(centre.x, centre.y);
                if (Random.value > (biome == Biome.Graves ? 1 : biome == Biome.Dead || biome == Biome.Ruined ? 0.3f : biome == Biome.Meadow || biome == Biome.Burnt ? 0.06f : 0.14f)) continue;
                if (!Free(centre, size, 0.34f, out float low)) continue;
                float yaw = FacePath(centre) + 180 + Some(50);
                int wanted = Mathf.RoundToInt(size * size * Random.Range(0.26f, 0.4f)) + 1;
                var placed = new List<Vector2>();
                bool tombs = size > 4;
                if (size > 4.4f && (biome == Biome.Graves || Random.value < 0.4f))
                {
                    // At the back, looking at the road over all the graves.
                    var back = centre + (centre - Route[Nearest(centre)]).normalized * (size * 0.45f);
                    Kit.Place(crypt, group, new Vector3(back.x, Mathf.Min(Kit.GroundAt(back.x, back.y), low + 0.8f), back.y), FacePath(back) + Some(14), Random.Range(0.9f, 1.15f)).Rotate(Some(2), 0, Some(2));
                    for (int k = 0; k < 7; k++) placed.Add(back + (Vector2)(Quaternion.Euler(0, 0, k * 60) * Vector3.up) * (k == 6 ? 0 : 1.7f)); // no graves under it
                }
                int built = placed.Count;
                wanted += built;
                for (int k = 0; k < wanted * 9 && placed.Count < wanted; k++)
                {
                    var p = centre + Random.insideUnitCircle * size;
                    if (placed.Any(q => (q - p).sqrMagnitude < 3.2f) || PathDistance(p.x, p.y, out _) < 3.4f) continue;
                    placed.Add(p);
                    float roll = Random.value;
                    var model = tombs && placed.Count == built + 1 ? tomb : roll < 0.4f ? slab : roll < 0.57f ? broken : roll < 0.8f ? cross : roll < 0.94f ? stoneCross : tomb;
                    var normal = Kit.Ground.terrainData.GetInterpolatedNormal(p.x / Size.x, p.y / Size.z);
                    var t = Kit.Place(model, group, new Vector3(p.x, Kit.GroundAt(p.x, p.y) - Random.Range(0.02f, 0.2f), p.y), 0, Random.Range(0.85f, 1.2f));
                    t.rotation = Quaternion.FromToRotation(Vector3.up, normal) * Quaternion.Euler(Some(7), yaw + Some(16), Some(9));
                }
                graves += placed.Count - built;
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
                if (Random.value < 0.45f && placed.Count > built)
                {
                    var p = placed[placed.Count - 1] + Random.insideUnitCircle.normalized * 0.9f;
                    var foot = new Vector3(p.x, Kit.GroundAt(p.x, p.y), p.y);
                    bool cold = Random.value < 0.55f;
                    Kit.Place(cold ? coldCandles : candles, group, foot, Random.Range(0, 360f));
                    Kit.PointLight(group, foot + Vector3.up * 0.9f, 8, 6, cold ? Tone.Violet : Tone.Candle);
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

            void Pumpkin(Transform root, string kind, float x, float z, float yaw, float scale, float roll = 0)
            {
                var t = Kit.Piece(Necro + "Halloween/EA_Pumpkin_" + kind + "_PRE", root, new Vector3(x, -0.04f, z), Quaternion.Euler(0, yaw, roll), scale, 1);
                Kit.Tint(t, Tone.Ember);
            }
            var pumpkins = Kit.Module("Wilds_Pumpkins", root =>
            {
                Pumpkin(root, "01a", -0.6f, 0.2f, 12, 0.42f);
                Pumpkin(root, "01b", 0.75f, -0.3f, 200, 0.5f, 5);
                Pumpkin(root, "01b", 0.2f, 0.95f, 80, 0.27f);
                Pumpkin(root, "01a", -1.3f, -0.8f, 300, 0.24f, 70); // rolled over
                Kit.Piece(Necro + "Halloween/EA_Pumpkin_Piece_01a.001_PRE", root, new Vector3(1.4f, 0, 0.7f), Quaternion.Euler(8, 40, 0), 0.6f);
            }, true, 0.025f);
            var scarecrow = Kit.Module("Wilds_Scarecrow", root =>
            {
                // It has turned its head to the road.
                Block(root, wood, new Vector3(0, 1.1f, 0), new Vector3(0.12f, 2.6f, 0.12f), new Vector3(4, 0, 3));
                Block(root, wood, new Vector3(-0.05f, 1.75f, 0.1f), new Vector3(2, 0.1f, 0.1f), new Vector3(0, 0, -7));
                Cone(root, earth, new Vector3(-0.02f, 0.75f, 0.06f), 0.46f, 0.24f, 1.15f, 7, new Vector3(4, 0, 3));
                foreach (int side in new[] { -1, 1 }) Block(root, earth, new Vector3(side * 0.62f - 0.05f, 1.72f - side * 0.08f, 0.1f), new Vector3(0.75f, 0.24f, 0.2f), new Vector3(0, 0, -7));
                Pumpkin(root, "01c", -0.1f, 0.1f, 8, 0.24f, 9);
                root.GetChild(root.childCount - 1).localPosition = new Vector3(-0.12f, 2.02f, 0.12f);
            }, true, 0.025f);
            var gibbet = Kit.Module("Wilds_Gibbet", root =>
            {
                Block(root, wood, new Vector3(0, 2.2f, 0), new Vector3(0.24f, 5, 0.24f), new Vector3(2, 0, -4));
                Block(root, wood, new Vector3(0.9f, 4.5f, 0), new Vector3(2.4f, 0.17f, 0.17f), new Vector3(0, 0, -3));
                Block(root, wood, new Vector3(0.5f, 4, 0), new Vector3(1.3f, 0.12f, 0.12f), new Vector3(0, 0, 45));
                foreach (var c in new[] { (x: 1.75f, y: 2.15f, turn: 20f), (x: 0.85f, y: 2.75f, turn: 70f) })
                {
                    Kit.Piece(Necro + "Halloween/EA_Decor_Chain_01b.001_PRE", root, new Vector3(c.x, 4.45f, 0), Quaternion.Euler(0, c.turn, 0), (4.45f - c.y - 0.95f) / 1.41f);
                    var cage = Kit.Piece("Miscellaneous/cage", root, new Vector3(c.x, c.y, 0), Quaternion.Euler(4, c.turn, 6), 0.5f);
                    cage.localScale = Vector3.Scale(cage.localScale, new Vector3(1, 2.1f, 1));
                    Skull(root, new Vector3(c.x + 0.05f, c.y + 0.15f, 0.05f), c.turn, 0.9f);
                }
            }, true, 0.025f);
            var ribs = Kit.Module("Wilds_GiantBones", root =>
            {
                // Something huge died here, long ago.
                for (int i = 0; i < 6; i++)
                {
                    float size = 1.9f - Mathf.Abs(i - 2) * 0.27f, z = i * 0.85f - 2.1f;
                    foreach (int side in new[] { -1, 1 })
                    {
                        if (i == 4 && side == 1) continue; // broken off
                        Cone(root, bone, new Vector3(side * 0.25f, -0.2f, z), 0.13f, 0.1f, size * 0.8f, 5, new Vector3(0, 0, side * -52));
                        Cone(root, bone, new Vector3(side * (0.25f + size * 0.62f), size * 0.48f - 0.2f, z), 0.1f, 0.07f, size * 0.75f, 5, new Vector3(0, 0, side * -6));
                        Cone(root, bone, new Vector3(side * (0.33f + size * 0.7f), size * 1.2f - 0.2f, z), 0.07f, 0.015f, size * 0.65f, 5, new Vector3(6, 0, side * 46));
                    }
                }
                Cone(root, bone, new Vector3(0, -0.05f, -2.6f), 0.2f, 0.16f, 5.2f, 6, new Vector3(88, 0, 0));
                Skull(root, new Vector3(0.2f, 0.35f, 3.4f), 14, 4.6f);
            }, true, 0.03f);
            var bones = Kit.Module("Wilds_Bones", root =>
            {
                for (int i = 0; i < 13; i++)
                {
                    var p = Random.insideUnitCircle * 0.75f;
                    if (i % 4 == 0) Skull(root, new Vector3(p.x, 0.1f + 0.05f * (i % 3), p.y), Random.Range(0, 360f), Random.Range(0.85f, 1.1f));
                    else Block(root, bone, new Vector3(p.x, 0.05f + 0.03f * (i % 4), p.y), new Vector3(0.06f, 0.06f, Random.Range(0.3f, 0.6f)), new Vector3(Some(12), Random.Range(0, 360f), 0));
                }
            }, true, 0.018f);
            GameObject Circle(string name, Tone tone, int count) => Kit.Module(name, root =>
            {
                for (int i = 0; i < count; i++)
                {
                    float angle = i * 360f / count + Some(14), height = Random.Range(1, 2.9f);
                    var at = Quaternion.Euler(0, angle, 0) * Vector3.forward * Random.Range(2.5f, 3.2f);
                    if (i == 2) Cone(root, stone, at + Vector3.up * 0.2f, 0.42f, 0.3f, 2.2f, 5, new Vector3(86, angle + 40, 0)); // one has fallen
                    else Cone(root, stone, at + Vector3.down * 0.3f, Random.Range(0.4f, 0.6f), Random.Range(0.2f, 0.36f), height, 5, new Vector3(Some(9), angle, Some(9)));
                }
                Block(root, stone, new Vector3(0, 0.15f, 0), new Vector3(1.5f, 0.45f, 1.1f), new Vector3(3, 20, 0));
                Skull(root, new Vector3(0.1f, 0.47f, 0.1f), 15, 1);
                foreach (var c in new[] { new Vector3(-0.45f, 0.42f, 0.2f), new Vector3(0.5f, 0.42f, -0.25f), new Vector3(0.45f, 0.42f, 0.3f) })
                {
                    Block(root, bone, c, new Vector3(0.08f, 0.2f, 0.08f));
                    Kit.Flame(root, c + Vector3.up * 0.18f, 0.08f, tone);
                }
            }, true, 0.03f);
            var circle = Circle("Wilds_StoneCircle", Tone.Ghost, 8);
            var bogCircle = Circle("Wilds_BogCircle", Tone.Bog, 6);
            var witch = Kit.Module("Wilds_Cauldron", root =>
            {
                Kit.Piece("Miscellaneous/cauldron", root, new Vector3(0, 0.25f, 0), Quaternion.Euler(3, 20, -2), 0.85f);
                Cone(root, Kit.GlowOf(Tone.Bog), new Vector3(0, 0.92f, 0), 0.5f, 0.42f, 0.05f, 9);
                for (int i = 0; i < 3; i++) Block(root, wood, Quaternion.Euler(0, i * 120, 0) * new Vector3(0, 0.12f, 0.5f), new Vector3(0.14f, 0.14f, 0.9f), new Vector3(8, i * 120, 0));
                Skull(root, new Vector3(1.1f, 0.08f, 0.5f), 220, 1);
                Skull(root, new Vector3(0.9f, 0.08f, 0.85f), 300, 0.9f);
                Kit.Piece("Miscellaneous/basket", root, new Vector3(-1.2f, 0, -0.3f), Quaternion.Euler(0, 50, 0), 0.7f);
                Kit.Piece("Miscellaneous/Vases/vase", root, new Vector3(-0.9f, 0, 0.8f), Quaternion.Euler(0, 0, 5), 0.5f);
            }, true, 0.025f);
            var wagonCamp = Kit.Module("Wilds_WagonCamp", root =>
            {
                Kit.Put("Miscellaneous/wagon", root, new Vector3(-1.3f, 0.12f, -0.8f), 62, 1.35f).Rotate(4, 0, 9);
                Kit.Put("Miscellaneous/Windbreaks/windbreak.002", root, new Vector3(1.7f, -0.1f, -1.4f), 18).Rotate(-28, 0, 4);
                Kit.Put("Storage/chest", root, new Vector3(0.7f, -0.05f, 0.5f), 140);
                Kit.Put("Miscellaneous/Barrels/barrel.002", root, new Vector3(-2.6f, 0.4f, 0.9f), 0).Rotate(90, 65, 0);
                Kit.Put("Miscellaneous/bucket", root, new Vector3(0.2f, 0.18f, 1.5f), 0).Rotate(86, 20, 0);
                for (int i = 0; i < 6; i++) Block(root, stone, Quaternion.Euler(0, i * 60, 0) * new Vector3(0, 0.08f, 0.5f) + new Vector3(1.3f, 0, 1.3f), new Vector3(0.28f, 0.22f, 0.24f), new Vector3(0, i * 60 + 9, 0));
                Kit.Piece("Miscellaneous/firewood_single", root, new Vector3(1.3f, 0.05f, 1.3f), Quaternion.Euler(0, 40, 0), 0.6f);
                Skull(root, new Vector3(-0.4f, 0.1f, 1.8f), 170, 1);
            }, true, 0.03f);
            var arch = Kit.Module("Wilds_BrokenArch", root =>
            {
                Kit.Piece(Necro + "Ruins/EA_Arch_Wall04_Ruin_01b_PRE", root, Vector3.down * 0.15f, Quaternion.Euler(0, 0, 2), 0.85f, 1);
                Rubble(root, new Vector3(0, 0, 1.4f), 1.3f, 5);
            }, true, 0.03f);
            var charred = Kit.Module("Wilds_CharredFrame", root =>
            {
                // The last beams of a house, still glowing in the cracks.
                foreach (var b in new[] { (x: -1.7f, z: -1.2f, h: 3.1f, t: 4f), (x: 1.6f, z: -1.3f, h: 2.2f, t: -8f), (x: -1.5f, z: 1.2f, h: 1.4f, t: 9f), (x: 1.8f, z: 1.1f, h: 2.8f, t: 3f) })
                    Block(root, dark, new Vector3(b.x, b.h / 2 - 0.2f, b.z), new Vector3(0.24f, b.h, 0.24f), new Vector3(b.t, 0, b.t * 0.7f));
                Block(root, dark, new Vector3(0, 2.2f, -1.2f), new Vector3(3.6f, 0.2f, 0.2f), new Vector3(0, 0, -16));
                Block(root, dark, new Vector3(0.3f, 0.7f, 0), new Vector3(0.2f, 0.2f, 3.6f), new Vector3(24, 30, 0));
                Block(root, dark, new Vector3(-0.6f, 0.35f, 0.3f), new Vector3(0.18f, 0.18f, 3), new Vector3(-9, -50, 0));
                Rubble(root, new Vector3(0.4f, 0, 0.2f), 1.5f, 6);
                foreach (var v in new[] { new Vector3(0.2f, 0.25f, 0.1f), new Vector3(-0.8f, 0.2f, 0.5f) }) Kit.Flame(root, v, 0.16f, Tone.Ember);
            }, true, 0.03f);
            var mounds = Kit.Module("Wilds_Hillock", root =>
            {
                Kit.Piece(Necro + "Halloween/Ground/EA03_Environment_Hillock_01c_PRE", root, Vector3.down * 0.1f, Quaternion.identity, 0.62f);
                Kit.Piece(Necro + "Roads/EA01_Env_Road_Cobble_Moss_02c_PRE", root, new Vector3(1.2f, 0.25f, 0.7f), Quaternion.Euler(4, 50, 6), 0.7f, 1);
                Block(root, wood, new Vector3(-0.5f, 0.9f, 0.2f), new Vector3(0.1f, 1.7f, 0.1f), new Vector3(7, 0, 9)); // a pole with a rag, or a skull
                Skull(root, new Vector3(-0.63f, 1.78f, 0.31f), 10, 1.05f);
            }, true, 0.03f);
            var roots = Kit.Module("Wilds_Roots", root =>
            {
                Kit.Piece(Necro + "Nature/EA_Swamp_Root_04d_PRE", root, new Vector3(0, -0.15f, 0), Quaternion.Euler(0, 60, 0), 0.95f, 2);
                Kit.Piece(Necro + "Nature/EA_Environment_Nature_Root_2c_PRE", root, new Vector3(0.4f, -0.25f, -0.4f), Quaternion.Euler(0, -20, 0), 0.55f, 2);
            }, true, 0.03f);

            // model, room, light: colour, reach, strength, place (none = no light)
            var lit = new Dictionary<GameObject, (Tone? tone, float reach, float strength, Vector3 at, LampHabit? habit)>
            {
                [shrine] = (null, 9, 7, new Vector3(0, 1.7f, 0.8f), null), [scarecrow] = (Tone.Ember, 8, 6, new Vector3(-0.1f, 2.2f, 0.9f), LampHabit.Breathing),
                [circle] = (Tone.Ghost, 12, 12, new Vector3(0, 1.4f, 0), LampHabit.Breathing), [bogCircle] = (Tone.Bog, 12, 12, new Vector3(0, 1.4f, 0), LampHabit.Breathing),
                [witch] = (Tone.Bog, 11, 11, new Vector3(0, 1.5f, 0.3f), LampHabit.Nervous), [charred] = (Tone.Ember, 11, 9, new Vector3(-0.2f, 0.8f, 0.4f), LampHabit.Nervous)
            };
            var room = new Dictionary<GameObject, float>
            {
                [statue] = 0.9f, [fallen] = 1.6f, [cairn] = 0.8f, [standing] = 1.9f, [cart] = 2.1f, [camp] = 2.6f, [totem] = 0.8f, [shrine] = 0.9f, [well] = 1.6f, [logs] = 1.4f, [fenceModules[0]] = 1.8f,
                [fenceModules[2]] = 2.2f, [pumpkins] = 1.6f, [scarecrow] = 1.1f, [gibbet] = 1.8f, [ribs] = 3.6f, [bones] = 0.9f, [circle] = 3.4f, [bogCircle] = 3.4f, [witch] = 1.7f, [wagonCamp] = 3,
                [arch] = 2.8f, [charred] = 2.4f, [mounds] = 2.6f, [roots] = 3
            };
            // What is found in each kind of forest, and how often.
            var found = new Dictionary<Biome, (GameObject model, float share)[]>
            {
                [Biome.Broadleaf] = new[] { (logs, 0.13f), (camp, 0.14f), (cart, 0.1f), (shrine, 0.13f), (cairn, 0.12f), (statue, 0.1f), (fenceModules[0], 0.1f), (well, 0.09f), (roots, 0.05f), (totem, 0.04f) },
                [Biome.Pine] = new[] { (statue, 0.32f), (cairn, 0.2f), (logs, 0.13f), (standing, 0.13f), (totem, 0.12f), (circle, 0.1f) },
                [Biome.Dead] = new[] { (gibbet, 0.26f), (bones, 0.2f), (ribs, 0.12f), (totem, 0.16f), (mounds, 0.1f), (cart, 0.08f), (fallen, 0.08f) },
                [Biome.Swamp] = new[] { (roots, 0.18f), (witch, 0.12f), (bogCircle, 0.12f), (bones, 0.17f), (gibbet, 0.11f), (fallen, 0.12f), (totem, 0.11f), (ribs, 0.07f) },
                [Biome.Meadow] = new[] { (pumpkins, 0.36f), (scarecrow, 0.2f), (fenceModules[0], 0.12f), (fenceModules[2], 0.14f), (cart, 0.07f), (well, 0.06f), (wagonCamp, 0.05f) },
                [Biome.Rocky] = new[] { (cairn, 0.32f), (standing, 0.26f), (camp, 0.1f), (bones, 0.12f), (ribs, 0.08f), (mounds, 0.12f) },
                [Biome.Thicket] = new[] { (roots, 0.2f), (totem, 0.18f), (statue, 0.17f), (fallen, 0.12f), (witch, 0.1f), (wagonCamp, 0.1f), (bones, 0.08f), (arch, 0.05f) },
                [Biome.Burnt] = new[] { (charred, 0.36f), (bones, 0.2f), (cart, 0.12f), (fenceModules[2], 0.1f), (ribs, 0.12f), (gibbet, 0.1f) },
                [Biome.Graves] = new[] { (statue, 0.26f), (mounds, 0.2f), (fallen, 0.12f), (fenceModules[2], 0.13f), (bones, 0.1f), (circle, 0.09f), (shrine, 0.1f) },
                [Biome.Ruined] = new[] { (arch, 0.3f), (statue, 0.24f), (fallen, 0.16f), (standing, 0.12f), (circle, 0.1f), (roots, 0.08f) }
            };
            int done = 0;
            for (int tries = 0; tries < 16000 && done < target; tries++)
            {
                var p = Beside(3.9f, 25, out _);
                var mix = found[BiomeAt(p.x, p.y)];
                float roll = Random.value;
                var model = mix[0].model;
                foreach (var m in mix) if ((roll -= m.share) < 0) { model = m.model; break; }
                float radius = room[model];
                if (!Free(p, radius, 0.38f, out float ground)) continue;
                float centre = Kit.GroundAt(p.x, p.y);
                bool watching = model == statue || model == scarecrow || model == shrine || model == gibbet; // these all face the road
                var t = Kit.Place(model, group, new Vector3(p.x, Mathf.Lerp(ground, centre, 0.6f) - 0.06f, p.y), FacePath(p) + Some(watching ? 14 : 180), Random.Range(0.85f, model == statue ? 1.45f : 1.2f));
                t.Rotate(Some(5), 0, Some(5));
                if (model == camp && Random.value < 0.6f)
                {
                    var fire = t.TransformPoint(new Vector3(0, 0.3f, 0.6f));
                    Kit.Flame(t, fire, 0.32f);
                    Kit.PointLight(group, fire + Vector3.up * 0.7f, 14, 14);
                }
                else if (lit.TryGetValue(model, out var l)) Kit.PointLight(group, t.TransformPoint(l.at), l.reach, l.strength, l.tone, l.habit);
                Used.Add(new Vector3(p.x, p.y, radius + 1));
                if (radius > 2.3f)
                {
                    Kit.Clearings.Add(new Vector3(p.x, p.y, radius * 0.7f));
                    OpenTowardsPath(p, radius);
                }
                done++;
            }
            return done;
        }

        /// A skull, roughly: cranium, jaw and two dark eyes. Looks along its own z.
        static void Skull(Transform root, Vector3 at, float yaw, float size)
        {
            var head = Kit.Group("Skull", root);
            head.localPosition = at;
            head.localRotation = Quaternion.Euler(8, yaw, 4);
            head.localScale = Vector3.one * size;
            Block(head, bone, new Vector3(0, 0.03f, -0.02f), new Vector3(0.19f, 0.17f, 0.23f));
            Block(head, bone, new Vector3(0, -0.075f, 0.055f), new Vector3(0.12f, 0.08f, 0.11f), new Vector3(8, 0, 0));
            foreach (int side in new[] { -1, 1 }) Block(head, dark, new Vector3(side * 0.045f, 0.02f, 0.094f), new Vector3(0.05f, 0.05f, 0.02f), new Vector3(0, 0, side * 12));
        }

        // ---------------------------------------------------------------- bog pools

        /// Black pools in the wet stretches, with stones and dead wood in them. Lights and sky shine back from them.
        static int Pools(Transform group, int target)
        {
            var water = AssetDatabase.LoadAssetAtPath<Material>(Kit.Generated + "/Materials/Water.mat");
            int done = 0;
            for (int tries = 0; tries < 5000 && done < target; tries++)
            {
                float radius = Random.Range(2.2f, 5.5f);
                var p = Beside(radius + 4.6f, 24, out _);
                var biome = BiomeAt(p.x, p.y);
                if (Random.value > (biome == Biome.Swamp ? 1 : biome == Biome.Thicket ? 0.12f : 0.02f) || !Free(p, radius + 1.2f, 0.16f, out float ground)) continue;
                float level = ground - 0.12f;
                if (PathDistance(p.x, p.y, out int near) < radius + 4 || level > PathHeights[near] - 0.05f) continue;
                Kit.Flatten(p, radius * 0.62f, radius * 0.6f, level - 0.45f);
                Physics.SyncTransforms();
                var pool = Kit.Group("Pool", group, new Vector3(p.x, level, p.y));
                pool.gameObject.AddComponent<MeshFilter>().sharedMesh = Sheet("Pool_" + done, radius);
                var renderer = pool.gameObject.AddComponent<MeshRenderer>();
                renderer.sharedMaterial = water;
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                renderer.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
                renderer.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
                Used.Add(new Vector3(p.x, p.y, radius * 0.9f));
                Kit.Clearings.Add(new Vector3(p.x, p.y, radius * 0.75f));
                if (Random.value < 0.3f) Kit.PointLight(group, new Vector3(p.x, level + 0.9f, p.y), 9, 7, Random.value < 0.7f ? Tone.Bog : Tone.Ghost, LampHabit.Ghost); // something glows down there
                done++;
            }
            return done;
        }

        /// An uneven disc of still water. The data are those Water.shader needs.
        static Mesh Sheet(string name, float radius)
        {
            const int rim = 22;
            var points = new Vector3[rim + 1];
            float seed = Random.value * 90;
            for (int i = 0; i < rim; i++)
            {
                var way = Quaternion.Euler(0, i * 360f / rim, 0) * Vector3.forward;
                points[i + 1] = way * (radius * (0.72f + 0.5f * Mathf.PerlinNoise(seed + way.x * 1.3f + 2, seed + way.z * 1.3f + 2)));
            }
            var triangles = new List<int>();
            for (int i = 0; i < rim; i++) triangles.AddRange(new[] { 0, i + 1, (i + 1) % rim + 1 });
            var mesh = new Mesh
            {
                name = name, vertices = points, triangles = triangles.ToArray(), normals = Enumerable.Repeat(Vector3.up, rim + 1).ToArray(), tangents = Enumerable.Repeat(new Vector4(1, 0, 0, 1), rim + 1).ToArray(),
                uv = points.Select(q => new Vector2(q.x, q.z)).ToArray(), colors = Enumerable.Repeat(new Color(0, 0.04f, 0, 0.94f), rim + 1).ToArray()
            };
            mesh.RecalculateBounds();
            AssetDatabase.CreateAsset(mesh, Kit.Generated + "/Meshes/" + name + ".asset");
            return mesh;
        }

        // ---------------------------------------------------------------- what the road is made of

        /// Remains of older roads: cobbles near the ruins and graves, flat stones in the rocks, logs across the mud. They lie in the road, not on it, and nothing can bump into them.
        static int Paving(Transform group)
        {
            GameObject Stones(string name, string piece, float sink, float scale, int level) => Kit.Module(name, root => Kit.Piece(Necro + piece, root, Vector3.down * sink, Quaternion.identity, scale, level), false, 0.02f);
            var cobble = Stones("Road_Cobble", "Roads/EA01_Env_Road_Cobble_Moss_02a_PRE", 0.32f, 0.62f, 1);
            var flat = Stones("Road_FlatStones", "Roads/EA_Swamp_Stones_04c_PRE", 0.12f, 0.55f, 2);
            var loose = Stones("Road_LooseStones", "Halloween/Ground/EA01_Env_Road_Cobble_Moss_06b_PRE", 0.3f, 0.6f, 1);
            // Logs laid across the mud long ago: black, sunken, of every length, and some are gone.
            var rot = new Material(wood) { enableInstancing = true };
            rot.SetColor("_BaseColor", wood.GetColor("_BaseColor") * new Color(0.34f, 0.31f, 0.27f, 1));
            AssetDatabase.CreateAsset(rot, Kit.Generated + "/Materials/Wilds_RottenWood.mat");
            var logs = Enumerable.Range(0, 5).Select(n => Kit.Module("Road_Logs_" + n, root =>
            {
                for (float z = -1.7f; z < 1.7f;)
                {
                    float width = Random.Range(0.16f, 0.34f);
                    if (Random.value < 0.68f) Block(root, rot, new Vector3(Some(0.7f), -0.05f + Some(0.03f), z), new Vector3(Random.Range(1.3f, 3.8f), 0.16f, width), new Vector3(Some(9), Some(11), Some(2.5f)));
                    z += width + Random.Range(0.04f, 0.4f);
                }
            }, false, 0.02f)).ToArray();
            int done = 0;
            for (float at = first + 6; at < last - 6;)
            {
                int i = (int)at;
                var biome = BiomeAt(Route[i].x, Route[i].y);
                var kind = biome == Biome.Ruined ? Any(cobble, cobble, loose) : biome == Biome.Graves ? Any(cobble, loose) : biome == Biome.Rocky ? Any(flat, loose) : biome == Biome.Swamp ? Any(logs) : biome == Biome.Pine ? flat : null;
                if (kind == null || Bridges.Any(b => Mathf.Abs(b.RouteIndex - i) < b.HalfSpan / 2 + 4) || Noise(Route[i].x, Route[i].y, 0.03f, 970) < (biome == Biome.Swamp ? 0.47f : 0.36f)) { at += 3; continue; }
                bool log = biome == Biome.Swamp;
                var way = PathDirection(i);
                var p = Route[i] + new Vector2(way.y, -way.x) * Some(log ? 0.6f : 1.1f);
                var normal = Kit.Ground.terrainData.GetInterpolatedNormal(p.x / Size.x, p.y / Size.z);
                var t = Kit.Place(kind, group, new Vector3(p.x, Kit.GroundAt(p.x, p.y), p.y), 0, log ? Random.Range(0.85f, 1.1f) : Random.Range(0.75f, 1.1f));
                t.rotation = Quaternion.FromToRotation(Vector3.up, normal) * Quaternion.Euler(0, Mathf.Atan2(way.x, way.y) * Mathf.Rad2Deg + (log ? Some(9) + (Random.value < 0.5f ? 180 : 0) : Random.Range(0, 360f)), 0);
                done++;
                at += log ? Random.Range(1.8f, 3.4f) : Random.Range(1.6f, 6);
            }
            return done;
        }
    }
}
