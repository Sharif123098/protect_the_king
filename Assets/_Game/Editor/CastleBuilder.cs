using System.Collections.Generic;
using UnityEngine;
using static ProtectTheKing.EditorTools.WorldLayout;

namespace ProtectTheKing.EditorTools
{
    /// The king's hilltop fortress, grown over centuries: a crooked outer wall, a crowded lower ward, an inner wall,
    /// the upper ward with chapel and great hall, and the keep with the throne room.
    /// Everything is built once in local coordinates (path along +z where it has one) and then turned into place.
    static class CastleBuilder
    {
        const string Walls = "Castle walls/", Battlement = Walls + "Short/wall_short.001", LowWall = Walls + "Short/wall_short.002", Stone = Walls + "stone_wall";
        const string Foot = Walls + "stone_half_wall_bottom.001", Block = Walls + "stone_quarter_wall", Arch = Walls + "stone_half_gate";
        const string Granite = "Miscellaneous/granite_panel", Carpet = "Miscellaneous/carpet", Deck = "Platforms/platform.005";
        const string Trees = "Assets/EmaceArt/NecroPOLY Dark Corners/Prefabs/Assets/Nature/Trees/EA_Environment_Nature_Tree_3", Plants = "Assets/TerrainSampleAssets/Prefabs/";
        const float KeepX = 27, KeepDepth = 42;
        static readonly Vector3 East = Vector3.right, North = Vector3.forward, Up = Vector3.up;
        static Transform lights;
        static GameObject firePillar, beacon;

        /// A place and direction in the world; At turns local metres (x right, z along the path) into world positions.
        struct Frame
        {
            public Vector3 Origin; public float Yaw;
            public Frame(Vector2 at, float y, float yaw) { Origin = new Vector3(at.x, y, at.y); Yaw = yaw; }
            public Vector3 At(float x, float y, float z) => Origin + Quaternion.Euler(0, Yaw, 0) * new Vector3(x, y, z);
        }

        static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
        static float Yaw(Vector2 direction) => Mathf.Atan2(direction.x, direction.y) * Mathf.Rad2Deg;
        static void Light(Vector3 at, float range, float intensity) => Kit.PointLight(lights, at, range, intensity);

        public static void Build(Transform parent)
        {
            Random.InitState(1377);
            lights = Kit.Group("Castle Lights", parent);
            firePillar = Kit.Module("Castle_FirePillar", r =>
            {
                Kit.Put("Columns/Stone/stone_column.001", r, V(0, -0.35f, 0)).localScale = V(1.3f, 0.385f, 1.3f);
                Kit.Put(Granite, r, Up * 1.55f, 0, 0.65f);
                Kit.Flame(r, Up * 2.05f, 0.5f);
            }, true, 0.008f);
            beacon = Kit.Module("Castle_Beacon", r =>
            {
                Kit.Straight(Block, r, Vector3.zero, East, 1, 3);
                Kit.Put(Granite, r, Up * 3.1f, 0, 1.2f);
                Kit.Flame(r, Up * 4.1f, 1.1f);
            }, false, 0.004f);

            // The wards come first: they level the ground that the walls then stand on.
            LowerBuildings(Kit.Group("Lower Ward", parent));
            UpperBuildings(Kit.Group("Upper Ward", parent));
            Defences(Kit.Group("Walls", parent));
            OuterGatehouse(parent);
            InnerGatehouse(parent);
            Keep(parent);

            for (float x = 1420; x < 1720; x += 27)
                for (float z = 1555; z < 1845; z += 27)
                    if (CastleDistance(x, z) < -8) Kit.Clearings.Add(V(x, z, 21));
        }

        // ---------- Small parts ----------

        /// Torch merged with the wall it hangs on; its light, if any, is added separately.
        static void Torch(Transform root, Vector3 foot)
        {
            Kit.Put("Miscellaneous/torch", root, foot, 0, 1.3f);
            Kit.Flame(root, foot + Up * 1.25f, 0.2f);
        }

        /// Narrow lit window on a wall face.
        static void Window(Transform root, Vector3 face, Vector3 outward, float height = 1.6f)
        {
            var slit = Kit.GlowBlock(root, face);
            slit.rotation = Quaternion.LookRotation(outward);
            slit.localScale = V(0.38f, height, 0.24f);
        }

        /// A carpet hung on a wall. Turn 0 faces -z.
        static void Banner(Transform root, Vector3 centre, float scale, float turn = 0) =>
            Kit.Put(Carpet, root, centre, 0, scale).rotation = Quaternion.Euler(-90, turn, 0);

        /// Fallen, half-sunk stones between two distances from a point.
        static void Rubble(Transform root, Vector3 centre, float near, float far, int count)
        {
            for (int i = 0; i < count; i++)
            {
                var side = Quaternion.Euler(0, Random.Range(0, 360), 0) * North * Random.Range(near, far);
                var stone = Kit.Put(Block, root, centre + side - Up * 0.25f, 0, Random.Range(0.2f, 0.45f));
                stone.rotation = Quaternion.Euler(Random.Range(-35, 35), Random.Range(0, 360), Random.Range(-35, 35));
            }
        }

        /// Pack trees hold several detail levels on top of each other; only the best one may be merged.
        static void Tree(Transform root, Vector3 position, string kind, float scale)
        {
            var tree = Kit.Put(Trees + kind + "_PRE", root, position, Random.Range(0, 360), scale);
            var group = tree.GetComponentInChildren<LODGroup>();
            if (group == null) return;
            var levels = group.GetLODs();
            for (int i = 1; i < levels.Length; i++)
                foreach (var renderer in levels[i].renderers)
                    if (renderer != null && System.Array.IndexOf(levels[0].renderers, renderer) < 0)
                        Object.DestroyImmediate(renderer.GetComponent<MeshFilter>());
        }

        /// Lowest ground around a point, so that nothing standing there floats.
        static float LowestGround(Vector2 p, float around)
        {
            float low = Kit.GroundAt(p.x, p.y);
            for (int i = 0; i < 8; i++)
            {
                float a = i * Mathf.PI / 4;
                low = Mathf.Min(low, Kit.GroundAt(p.x + Mathf.Cos(a) * around, p.y + Mathf.Sin(a) * around));
            }
            return low;
        }

        /// Places a module on level ground; where the hill slopes, the spot is levelled first.
        static Frame Stand(Transform parent, GameObject module, float x, float z, float radius, float yaw, float scale = 1)
        {
            float y = Kit.GroundAt(x, z), uneven = 0;
            for (int i = 0; i < 8; i++)
            {
                float a = i * Mathf.PI / 4;
                uneven = Mathf.Max(uneven, Mathf.Abs(Kit.GroundAt(x + Mathf.Cos(a) * radius, z + Mathf.Sin(a) * radius) - y));
            }
            if (uneven > 0.08f) y = Kit.Flatten(new Vector2(x, z), radius, 3);
            var frame = new Frame(new Vector2(x, z), y, yaw);
            Kit.Place(module, parent, frame.Origin, yaw, scale);
            return frame;
        }

        /// A house whose door looks to the king's path, more or less.
        static void House(Transform parent, GameObject house, float x, float z, float radius, float turn)
        {
            PathDistance(x, z, out int i);
            Stand(parent, house, x, z, radius, Yaw(Route[i] - new Vector2(x, z)) + turn);
        }

        /// A spot beside the path, a number of 2 m steps after a gate. Side: metres to the right (below 0 left).
        static Vector3 Beside(Gate gate, int steps, float side, out float yaw)
        {
            int i = NearestIndex(gate.Position) + steps;
            var d = PathDirection(i);
            var p = Route[i] + new Vector2(d.y, -d.x) * side;
            yaw = Yaw(d) + (side > 0 ? 180 : 0); // A lamp's arm then hangs towards the path.
            return V(p.x, Kit.GroundAt(p.x, p.y), p.y);
        }

        static void PathLamp(Transform parent, Gate gate, int steps, float side) => Kit.Lamp(parent, Beside(gate, steps, side, out float yaw), yaw);

        static void PathFire(Transform parent, Gate gate, int steps, float side, bool light = true)
        {
            var p = Beside(gate, steps, side, out float yaw);
            Kit.Place(firePillar, parent, p, yaw);
            if (light) Light(p + Up * 2.8f, 16, 15);
        }

        static void Fire(Transform parent, float x, float z, bool light = true)
        {
            var p = V(x, Kit.GroundAt(x, z), z);
            Kit.Place(firePillar, parent, p, x * 7);
            if (light) Light(p + Up * 2.8f, 16, 15);
        }

        // ---------- Walls and towers ----------

        /// Battlements over which one can look: their stones reach to the chest, the gaps between them to the belt. The pieces of the pack are higher than a man.
        /// A rail that nobody sees keeps bodies from going over the edge (see Kit.Rail).
        static void Parapet(Transform root, Vector3 centre, Vector3 along, float stretch = 1, string piece = Battlement)
        {
            Kit.Straight(piece, root, centre, along, stretch).localScale = V(stretch, 0.43f, 0.65f);
            Kit.Rail(centre, along, 6 * stretch);
        }

        /// Makes the walls and towers that stand in the world anew, without building the world: every wall that uses them changes with them.
        [BridgeCommand("parapets")]
        static string Parapets()
        {
            if (UnityEditor.EditorApplication.isPlaying) return "ERROR during play mode";
            var temporary = new GameObject("Temporary").transform;
            var luck = Random.state;
            Random.InitState(1377);
            Kit.Ground = Terrain.activeTerrain;
            Kit.BeginReshape("Castle_Wall", "Castle_InnerWall", "Castle_Tower", "Castle_Gatehouse", "Castle_InnerGate");
            try
            {
                lights = Kit.Group("Castle Lights", temporary);
                beacon = Kit.Existing("Castle_Beacon");
                Defences(temporary);
                OuterGatehouse(temporary);
                InnerGatehouse(temporary);
            }
            finally { Random.state = luck; Object.DestroyImmediate(temporary.gameObject); told = Kit.EndReshape(); }
            var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            if (!scene.isDirty) UnityEditor.SceneManagement.EditorSceneManager.OpenScene(scene.path); // it still holds the old shapes
            else told += "; the scene has unsaved changes and was not opened again";
            return told;
        }
        static string told;

        /// Straight wall around the origin, looking to -z, with a foundation 3 m deep. Some battlements are worn away.
        static void Segment(Transform root, int pieces, int rows, bool lookout)
        {
            for (int i = 0; i < pieces; i++)
            {
                var p = East * ((i - (pieces - 1) / 2f) * 6);
                bool middle = lookout && i == pieces / 2;
                Kit.Straight(Foot, root, p - Up * 3, East);
                for (int r = 0; r < rows; r++) Kit.Straight(middle && r == 0 ? Walls + "stone_wall_detailed" : Stone, root, p + Up * (r * 6), East);
                if (middle) Kit.Put(Walls + "Wall passage/wall_passage.002", root, p + Up * (rows * 6));
                else Parapet(root, p + V(0, rows * 6 - 0.02f, -0.92f), East, 1, Random.value < 0.75f ? Battlement : LowWall);
            }
        }

        /// Round tower from quarter pieces: radius 8 (large) or 5, with a battlement ring and a foundation.
        internal static void Tower(Transform root, Vector3 centre, bool large, int floors, bool battlements = true, int gap = -1)
        {
            string wall = Walls + (large ? "Tower/tower" : "Tower/tower_small");
            for (int q = 0; q < 4; q++)
            {
                Kit.Put(Walls + (large ? "Tower/tower.007" : "Tower/tower_small.002"), root, centre - Up * 3, q * 90);
                for (int f = 0; f < floors; f++)
                    Kit.Put(large && f == floors - 1 ? Walls + "Tower/Windows/tower_window.001" : wall, root, centre + Up * (f * 6), q * 90);
                Kit.Put(Walls + "Tower/tower_floor", root, centre + Up * (floors * 6), q * 90, large ? 1 : 0.64f);
            }
            if (!battlements) return;
            float apothem = large ? 7.4f : 4.6f;
            for (int i = 0; i < 8; i++)
            {
                if (i == gap) continue; // a stair arrives there
                var outward = Quaternion.Euler(0, i * 45, 0) * North;
                Parapet(root, centre + outward * apothem + Up * (floors * 6), Vector3.Cross(Up, outward), apothem * 0.86f / 6);
            }
        }

        static GameObject TowerModule(string name, bool large, int floors) => Kit.Module(name, r =>
        {
            Tower(r, Vector3.zero, large, floors);
            float face = large ? 7.95f : 4.95f;
            for (int i = 0; i < 4; i++)
            {
                var d = Quaternion.Euler(0, i * 90, 0) * North;
                if (i != 1) Window(r, d * face + Up * ((floors - 1 - i % 2) * 6 - 2.6f), d);
            }
        }, true, 0.01f);

        static void Defences(Transform parent)
        {
            int[] sizes = { 5, 3, 2, 1 };
            var outer = new GameObject[4];
            var inner = new GameObject[4];
            for (int i = 0; i < 4; i++)
            {
                int n = sizes[i];
                outer[i] = Kit.Module("Castle_Wall" + n * 6, r => Segment(r, n, 2, false), true, 0.01f);
                inner[i] = Kit.Module("Castle_InnerWall" + n * 6, r => Segment(r, n, 1, false), true, 0.01f);
            }
            var lookout = Kit.Module("Castle_WallLookout", r => Segment(r, 5, 2, true), true, 0.01f);
            GameObject small = TowerModule("Castle_TowerSmall", false, 3), slim = TowerModule("Castle_TowerSlim", false, 4), squat = TowerModule("Castle_TowerSquat", true, 3),
                big = TowerModule("Castle_TowerBig", true, 4), tall = TowerModule("Castle_TowerTall", true, 5);

            // Half fallen: whole up to the wall walk, ragged above.
            var ruin = Kit.Module("Castle_TowerRuin", r =>
            {
                for (int q = 0; q < 4; q++)
                {
                    Kit.Put(Walls + "Tower/tower.007", r, -Up * 3, q * 90);
                    Kit.Put(Walls + "Tower/tower", r, Vector3.zero, q * 90);
                    Kit.Put(Walls + (q == 3 ? "Tower/tower_destroyed" : "Tower/tower"), r, Up * 6, q * 90);
                    if (q < 2) Kit.Put(Walls + "Tower/tower_floor", r, Up * 12, q * 90);
                }
                Kit.Put(Walls + "Tower/tower_destroyed", r, Up * 12, 0);
                Kit.Put(Walls + "Tower/tower", r, Up * 12, 90);
                Kit.Put(Walls + "Tower/tower_destroyed", r, Up * 18, 90);
                Rubble(r, Vector3.zero, 8.4f, 11, 11);
            }, true, 0.01f);

            // A stone tower that got a wooden fighting top with a pitched roof.
            var wooden = Kit.Module("Castle_TowerWooden", r =>
            {
                Tower(r, Vector3.zero, false, 3, false);
                for (int x = -1; x <= 1; x += 2)
                {
                    for (int z = 0; z < 3; z++) Kit.Put(Deck, r, V(x * 3.05f, 18.3f, -6 + z * 4));
                    foreach (float z in new[] { -5.7f, 5.7f })
                    {
                        Kit.Put("Walls/wood_wall.009", r, V(x * 2.95f, 18.3f, z)).localScale = V(0.96f, 0.36f, 1);
                        Kit.Put("Walls/wood_wall.012", r, V(z, 18.3f, x * 2.9f), 90).localScale = V(0.93f, 0.36f, 1);
                    }
                    foreach (float z in new[] { -5.7f, 0, 5.7f }) Kit.Put("Columns/wood_column.001", r, V(x * 5.7f, 18.3f, z));
                    var slope = Quaternion.Euler(-34, x < 0 ? 0 : 180, 0);
                    for (int row = 0; row < 2; row++)
                        foreach (float across in new[] { -3.05f, 3.05f })
                            Kit.Put(Deck, r, V(across, 21.3f, x * 6.6f) + slope * North * (row * 4)).rotation = slope;
                }
                Window(r, V(0, 14, -4.95f), -North);
            }, true, 0.01f);

            // 12 m of wall that was breached and closed again with planks and props.
            var damaged = Kit.Module("Castle_WallDamaged", r =>
            {
                foreach (float x in new[] { -3f, 3 }) { Kit.Straight(Foot, r, V(x, -3, 0), East); Kit.Straight(Stone, r, V(x, 0, 0), East); }
                Kit.Straight(Walls + "stone_half_wall", r, V(-4.8f, 6, 0), East, 1, 2.4f);
                Kit.Straight(Block, r, V(4.5f, 6, 0), East, 1, 3);
                Kit.Put("Walls/wood_wall.012", r, V(-0.6f, 6, -0.7f), 0).rotation = Quaternion.Euler(0, 0, -2);
                Kit.Put("Walls/wood_wall.009", r, V(-0.9f, 9.2f, -0.5f)).localScale = V(0.92f, 0.6f, 1);
                Kit.Put("Walls/wood_wall.010", r, V(4.4f, 8.9f, -0.6f)).localScale = V(0.56f, 0.62f, 1);
                foreach (float x in new[] { -2.4f, 0.7f, 3.6f })
                {
                    var prop = Kit.Put("Columns/wood_column.005", r, V(x, -0.4f, 5.2f));
                    prop.rotation = Quaternion.Euler(-26 - x, x * 2, 0);
                    prop.localScale = V(0.6f, 1.6f, 0.6f);
                }
                Kit.Put("Miscellaneous/Pile of planks/pile_of_planks", r, V(-4, 0, 4), 70);
                Rubble(r, V(1, 0, -4.4f), 0.5f, 2.6f, 7);
                Rubble(r, V(5, 0, 4), 0.3f, 1.8f, 4);
            }, true, 0.01f);

            // Two flights beside the wall, with a landing between them, up to the 12 m wall walk.
            var stairs = Kit.Module("Castle_WallStairs", r =>
            {
                const float z = 2.84f;
                void Base(float x, float y, float width, float height) =>
                    Kit.Straight(Stone, r, V(x, y, z), East, width / 6).localScale = V(width / 6, height / 6, 1.35f);
                Kit.Put("Stairs/stone_stairs", r, V(-9, 0, z), 90);
                Base(-4.5f, 0, 3, 2.5f);
                Base(0, 0, 6, 6);
                Base(6, 0, 6, 6);
                Kit.Put("Stairs/stone_stairs", r, V(0, 6, z), 90);
                Base(4.5f, 6, 3, 2.5f);
                Base(7.5f, 6, 3, 6);
            });

            // How far each edge of the wall is lower than the full 12 m: every century built to its own measure.
            float[] lower = { 0.4f, 0, 1.7f, 0.6f, 1.2f, 0, 2, 0.8f, 0.3f, 1.5f };
            var o = CastleOutline;
            for (int e = 0; e < 10; e++) // The last edge, 10 to 0, belongs to the gatehouse.
            {
                if (e != 9) { Fill(parent, outer, lookout, o[e], o[e + 1], lower[e]); continue; }
                float length = Vector2.Distance(o[9], o[10]);
                Vector2 along = (o[10] - o[9]) / length, breach = o[9] + along * 53;
                Fill(parent, outer, lookout, o[9], breach - along * 6, lower[9]);
                Fill(parent, outer, lookout, breach + along * 6, o[10], lower[9]);
                Kit.Place(damaged, parent, V(breach.x, LowestGround(breach, 1.5f), breach.y), WallYaw(along));
            }
            void OnEdge(GameObject prefab, int e, float t, float scale = 1) => Standing(prefab, Vector2.Lerp(o[e], o[(e + 1) % 11], t), scale);
            void Standing(GameObject prefab, Vector2 at, float scale)
            {
                float reach = (prefab == small || prefab == slim || prefab == wooden ? 5 : 8) * scale, y = LowestGround(at, reach * 0.9f);
                Kit.Place(prefab, parent, V(at.x, y, at.y), Random.Range(0, 360), scale);
                Kit.Clearings.Add(V(at.x, at.y, reach + 5));
                if (prefab == tall) Kit.Place(beacon, parent, V(at.x, y + 30 * scale, at.y), Random.Range(0, 360));
            }
            var corners = new[] { wooden, tall, small, big, squat, slim, big, squat, tall, ruin, squat };
            float[] scales = { 1.15f, 1, 1.12f, 1.05f, 0.92f, 1.2f, 0.9f, 1.08f, 0.93f, 1, 0.8f };
            for (int i = 0; i < 11; i++) Standing(corners[i], o[i], scales[i]);
            OnEdge(small, 0, 0.31f); OnEdge(slim, 1, 0.3f, 0.95f); OnEdge(small, 1, 0.7f, 1.1f); OnEdge(squat, 2, 0.57f, 0.8f); OnEdge(small, 3, 0.36f, 0.95f);
            OnEdge(wooden, 4, 0.66f, 1.05f); OnEdge(small, 5, 0.29f); OnEdge(slim, 5, 0.75f, 1.05f); OnEdge(small, 6, 0.55f, 1.15f); OnEdge(big, 7, 0.34f, 0.85f);
            OnEdge(small, 8, 0.63f, 1.08f); OnEdge(small, 9, 0.2f, 0.96f);

            void Stairs(int e, float t)
            {
                Vector2 along = (o[e + 1] - o[e]).normalized, p = Vector2.Lerp(o[e], o[e + 1], t);
                Kit.Place(stairs, parent, V(p.x, LowestGround(p, 1.5f) - lower[e], p.y), WallYaw(along));
            }
            Stairs(3, 0.68f); Stairs(5, 0.52f); Stairs(7, 0.7f);

            // The inner wall, walked backwards so that it looks down on the lower ward. Its towers at the gate belong to the gatehouse.
            var n5 = InnerWall;
            Fill(parent, inner, inner[0], n5[4], n5[3], 0.3f);
            Fill(parent, inner, inner[0], n5[3], n5[2], 0);
            Fill(parent, inner, inner[0], n5[1], n5[0], 0.8f);
            Standing(slim, n5[3], 1);
            Standing(small, Vector2.Lerp(n5[3], n5[4], 0.4f), 0.8f);
            Standing(small, Vector2.Lerp(n5[0], n5[1], 0.56f), 0.9f);
            var up = Kit.Module("Castle_InnerStairs", r => Kit.Put("Stairs/stone_stairs", r, V(0, 0, 7.1f), 180));
            foreach (var (a, b, t, drop) in new[] { (n5[1], n5[0], 0.2f, 0.8f), (n5[3], n5[2], 0.45f, 0f) })
            {
                var p = Vector2.Lerp(a, b, t);
                Kit.Place(up, parent, V(p.x, LowestGround(p, 1.5f) - drop, p.y), WallYaw((b - a).normalized));
            }
        }

        /// Turns the wall modules so that their +x runs along the wall and their outside looks to the right of it.
        static float WallYaw(Vector2 along) => Mathf.Atan2(-along.y, along.x) * Mathf.Rad2Deg;

        /// Fills a line with wall pieces of mixed length, short ones where the ground slopes, stretched slightly to fit.
        static void Fill(Transform parent, GameObject[] pieces, GameObject special, Vector2 from, Vector2 to, float lower)
        {
            float[] lengths = { 30, 18, 12, 6 };
            float length = Vector2.Distance(from, to), used = 0;
            var along = (to - from) / length;
            float Lowest(float a, float b, out float highest)
            {
                float low = float.MaxValue;
                highest = float.MinValue;
                for (float s = a; s <= b + 0.01f; s += (b - a) / 6)
                {
                    var p = from + along * s;
                    low = Mathf.Min(low, LowestGround(p, 1.3f));
                    highest = Mathf.Max(highest, Kit.GroundAt(p.x, p.y));
                }
                return low;
            }
            var chosen = new List<int>();
            while (length - used > 3.5f)
            {
                int i = Random.Range(0, 3);
                while (i < 3 && (used + lengths[i] > length + 1 || Lowest(used, used + lengths[i], out float high) < high - 1.1f)) i++;
                chosen.Add(i);
                used += lengths[i];
            }
            float stretch = length / used, at = 0;
            foreach (int i in chosen)
            {
                float next = at + lengths[i] * stretch;
                var p = from + along * ((at + next) / 2);
                var piece = Kit.Place(i == 0 && Random.value < 0.5f ? special : pieces[i], parent, V(p.x, Lowest(at, next, out _) - lower, p.y), WallYaw(along));
                piece.localScale = V(stretch, 1, 1);
                for (float s = at; s < next; s += 14) Kit.Clearings.Add(V(from.x + along.x * s, from.y + along.y * s, 11));
                at = next;
            }
        }

        // ---------- Gatehouses ----------

        /// Deep passage with a broad old tower on the left and a thin newer one on the right, 48 m wide with its walls.
        static void OuterGatehouse(Transform parent)
        {
            var frame = new Frame(OuterGate.Position, LowerWard, Yaw(OuterGate.Direction));
            var module = Kit.Module("Castle_Gatehouse", root =>
            {
                foreach (int s in new[] { -1, 1 })
                {
                    Kit.Straight(Arch, root, V(0, 0, s * 6), East);
                    for (int row = 1; row < 3; row++) Kit.Straight(Stone, root, V(0, row * 6, s * 6), East);
                    Parapet(root, V(0, 18, s * 6.9f), East, 1.8f);
                    for (int half = -1; half <= 1; half += 2)
                    {
                        Kit.Straight(Foot, root, V(s * 4.2f, -3, half * 3.66f), North, 1.22f);
                        for (int row = 0; row < 3; row++) Kit.Straight(Stone, root, V(s * 4.2f, row * 6, half * 3.66f), North, 1.22f);
                        Parapet(root, V(s * 5.1f, 18, half * 3.2f), North, 1.06f);
                    }
                    Torch(root, V(s * 4.2f, 2.6f, -7.45f));
                    Torch(root, V(s * 4.2f, 2.6f, 7.45f));
                    Torch(root, V(s * 2.88f, 2.6f, 0));
                }
                for (int i = 0; i < 3; i++)
                    foreach (float y in new[] { 6.2f, 17.85f }) Kit.Put(Deck, root, V(0, y, -6 + i * 4));
                Kit.Put(Walls + "Wall passage/wall_passage.004", root, V(0, 17.95f, 0));
                Banner(root, V(0, 12.3f, -7.27f), 1.4f);

                Tower(root, V(-11.5f, 0, 0), true, 5, true, 7); // the wooden stair from the watch comes up there
                Tower(root, V(9.2f, 0, -0.8f), false, 4);
                foreach (float y in new[] { 9f, 15, 21 }) Window(root, V(-11.5f, y, -7.95f), -North);
                Window(root, V(9.2f, 15, -5.75f), -North);
                Window(root, V(-11.5f, 15, 7.95f), North);
                foreach (var (x, rows) in new[] { (-21f, 2), (15f, 3), (21f, 2) })
                {
                    Kit.Straight(Foot, root, V(x, -3, 0), East);
                    for (int row = 0; row < rows; row++) Kit.Straight(Stone, root, V(x, row * 6, 0), East);
                    Parapet(root, V(x, rows * 6 - 0.02f, -0.92f), East);
                }
            }, true, 0.008f);
            Kit.Place(module, parent, frame.Origin, frame.Yaw);
            Kit.Place(beacon, parent, frame.At(-11.5f, 30, 0), frame.Yaw + 25);
            Kit.Clearings.Add(V(OuterGate.Position.x, OuterGate.Position.y, 30));
            foreach (int s in new[] { -1, 1 })
            {
                Light(frame.At(s * 4.2f, 4, -7.6f), 15, 14);
                Light(frame.At(s * 4.2f, 4, 7.6f), 15, 14);
            }
            Light(frame.At(2.6f, 4, 0), 15, 14);
        }

        /// Gate between the wards; its two unequal towers are also the corners of the inner wall, 14 m to each side.
        static void InnerGatehouse(Transform parent)
        {
            var frame = new Frame(InnerGate.Position, UpperWard, Yaw(InnerGate.Direction));
            var module = Kit.Module("Castle_InnerGate", root =>
            {
                Kit.Straight(Arch, root, Vector3.zero, East);
                Kit.Straight(Stone, root, Up * 6, East);
                Kit.Put(Walls + "Wall passage/wall_passage.002", root, Up * 12);
                foreach (int s in new[] { -1, 1 })
                {
                    Kit.Straight(Foot, root, V(s * 6, -3, 0), East);
                    for (int row = 0; row < (s < 0 ? 2 : 1); row++) Kit.Straight(Stone, root, V(s * 6, row * 6, 0), East);
                    Parapet(root, V(s * 6, s < 0 ? 11.98f : 5.98f, -0.92f), East);
                    Torch(root, V(s * 4.4f, 2.6f, -1.35f));
                    Torch(root, V(s * 4.4f, 2.6f, 1.35f));
                }
                Tower(root, V(-14, 0, 0), true, 3);
                Tower(root, V(14, 0, 0), false, 4);
                Window(root, V(-14, 9, -7.95f), -North);
                Window(root, V(-14, 8, 7.95f), North);
                foreach (float y in new[] { 9f, 17 }) Window(root, V(14, y, -4.95f), -North);
                Banner(root, V(-6, 8, -1.26f), 0.9f);
            }, true, 0.01f);
            Kit.Place(module, parent, frame.Origin, frame.Yaw);
            Light(frame.At(-4.4f, 4, -1.8f), 15, 14);
            Light(frame.At(4.4f, 4, -1.8f), 15, 14);
            Light(frame.At(4.4f, 4, 1.8f), 15, 14);
        }

        // ---------- Keep ----------

        static void Keep(Transform parent)
        {
            var frame = new Frame(KeepDoor.Position, UpperWard, Yaw(KeepDoor.Direction));
            Kit.Place(Kit.Module("Castle_Keep", KeepShell, true, 0), parent, frame.Origin, frame.Yaw);
            Kit.Place(Kit.Module("Castle_ThroneRoom", ThroneRoom, true, 0.01f), parent, frame.Origin, frame.Yaw);
            Kit.Place(beacon, parent, frame.At(-KeepX, 42, 0), frame.Yaw);
            Kit.Place(beacon, parent, frame.At(KeepX, 36, KeepDepth), frame.Yaw + 40);

            foreach (int s in new[] { -1, 1 })
            {
                Light(frame.At(s * 4.2f, 4, -7.7f), 15, 14);
                Light(frame.At(s * 15, 6, 18), 20, 24);
            }
            Light(frame.At(2.6f, 4, -3), 15, 14);
            Light(frame.At(0, 7, 8), 22, 28);
            Light(frame.At(0, 7, 21), 22, 28);
            Light(frame.At(0, 5.5f, 32.5f), 22, 36);
            Light(frame.At(-38, 4, 4), 16, 14); // By the wing.
        }

        /// The door is at the origin and the hall lies behind it, along +z.
        static void KeepShell(Transform root)
        {
            void Wall(Vector3 centre, Vector3 along, Vector3 outward, int count, bool gate)
            {
                for (int i = 0; i < count; i++)
                {
                    var p = centre + along * ((i - (count - 1) / 2f) * 6);
                    // No buttresses on the back wall: the throne banners hang there.
                    string foot = gate && i == count / 2 ? Arch : i % 2 == 1 && outward != North ? Walls + "stone_wall_detailed" : Stone;
                    for (int row = 0; row < 4; row++) Kit.Straight(row == 0 ? foot : Stone, root, p + Up * (row * 6), along);
                    Kit.Straight(Battlement, root, p + outward * 0.78f + Up * 23.98f, along);
                    if (gate || i == 0 || i == count - 1) continue;
                    // The wing hides the lower left side.
                    if (outward != -East && Random.value < 0.7f) Window(root, p + outward * 1.2f + Up * Random.Range(8f, 15.5f), outward, 2.2f);
                    if (Random.value < 0.6f) Window(root, p + outward * 1.2f + Up * 21.6f, outward);
                }
            }
            const float middle = KeepDepth / 2;
            Wall(Vector3.zero, East, -North, 9, true);
            Wall(V(0, 0, KeepDepth), East, North, 9, false);
            Wall(V(-KeepX, 0, middle), North, -East, 7, false);
            Wall(V(KeepX, 0, middle), North, East, 7, false);

            // Ceiling of the throne room at 12 m and the roof at 24 m, both held by the walls.
            for (int x = -4; x <= 4; x++)
                for (int z = 0; z < 11; z++)
                    foreach (float y in new[] { 11.9f, 23.8f }) Kit.Put(Deck, root, V(x * 6.05f, y, -1 + z * 4));

            // Four corner towers from four different times.
            foreach (var (x, z, large, floors) in new[] { (-KeepX, 0f, true, 7), (KeepX, 0f, true, 5), (-KeepX, KeepDepth, false, 5), (KeepX, KeepDepth, true, 6) })
            {
                Tower(root, V(x, 0, z), large, floors);
                Vector3 front = z == 0 ? -North : North, side = x < 0 ? -East : East;
                float face = large ? 7.95f : 4.95f;
                for (int f = 1; f < floors; f++)
                {
                    if (Random.value < 0.75f) Window(root, V(x, f * 6 + 2.5f, z) + front * face, front, 2);
                    if (Random.value < 0.5f) Window(root, V(x, f * 6, z) + side * face, side, 2);
                }
            }
            // A turret on both sides of the entrance, the left one higher.
            Tower(root, V(-10, 0, 0), false, 6);
            Tower(root, V(10, 0, 0), false, 5);
            foreach (float y in new[] { 9f, 21, 32 }) Window(root, V(-10, y, -4.95f), -North, 2);
            foreach (float y in new[] { 15f, 26 }) Window(root, V(10, y, -4.95f), -North, 2);
            Banner(root, V(-17, 15, -1.25f), 1.1f);
            Window(root, V(17, 15, -1.2f), -North, 2.4f);
            Window(root, V(-17, 21, -1.2f), -North, 2);

            // Entrance porch, 12 m high, reaching 7 m out from the wall.
            foreach (int s in new[] { -1, 1 })
            {
                for (int row = 0; row < 2; row++) Kit.Straight(Stone, root, V(s * 4.2f, row * 6, -4.27f), North, 1.022f);
                Kit.Straight(Battlement, root, V(s * 4.98f, 11.98f, -3.8f), North, 0.867f);
                Torch(root, V(s * 4.2f, 2.6f, -7.48f));
                Torch(root, V(s * 2.88f, 2.6f, -3));
            }
            Kit.Straight(Arch, root, V(0, 0, -6), East);
            Kit.Straight(Stone, root, V(0, 6, -6), East);
            Kit.Straight(Battlement, root, V(0, 11.98f, -6.8f), East, 1.8f);
            foreach (float y in new[] { 6.2f, 11.8f }) Kit.Put(Deck, root, V(0, y, -5));
            Banner(root, V(0, 9, -7.27f), 0.95f);
            Banner(root, V(0, 18, -1.26f), 1.45f);

            // A lower wing added on the left (x -43 to -27, z 10 to 34) with a roof that leans on the keep, between stepped gables.
            for (int row = 0; row < 2; row++)
            {
                for (int i = 0; i < 4; i++) Kit.Straight(row == 0 && i == 2 ? Walls + "stone_wall_detailed" : Stone, root, V(-43, row * 6, 22 + (i - 1.5f) * 6.6f), North, 1.1f);
                foreach (float z in new[] { 10f, 34 })
                    for (int i = 0; i < 3; i++) Kit.Straight(Stone, root, V(-40.6f + i * 5.4f, row * 6, z), East, 0.9f);
            }
            foreach (float z in new[] { 10f, 34 })
                for (int step = 0; step < 3; step++)
                    for (int i = 0; i < 3 - step; i++) Kit.Straight(Foot, root, V(-29.8f - i * 5.6f, 12 + step * 3, z), East, 0.95f);
            var slope = Quaternion.Euler(-28, 90, 0);
            for (int row = 0; row < 5; row++)
                for (int i = 0; i < 4; i++)
                {
                    var roof = Kit.Put(Deck, root, V(-44.7f, 11.95f, 22 + (i - 1.5f) * 6.6f) + slope * North * (row * 4));
                    roof.rotation = slope;
                    roof.localScale = V(1.1f, 1, 1);
                }
            foreach (float z in new[] { 14f, 20.5f, 31 }) Window(root, V(-44.2f, 7.5f, z), -East, 2.4f);
            Window(root, V(-32, 13, 8.8f), -North, 2.4f);
            Banner(root, V(-38.5f, 7, 8.74f), 0.9f);
            Torch(root, V(-41.5f, 2.6f, 8.6f));

            // Buttresses lean against the right wall, which has been giving way for a century.
            foreach (var (z, lean, blocks) in new[] { (15f, 22f, 2), (28f, 15f, 4) })
            {
                var turn = Quaternion.Euler(0, 0, lean);
                float foot = KeepX + 2.4f + (blocks * 6 - 1) * Mathf.Sin(lean * Mathf.Deg2Rad);
                for (int i = 0; i < blocks; i++) Kit.Put(Walls + "stone_half_wall", root, V(foot, -1, z) + turn * Up * (i * 6)).rotation = turn;
            }
        }

        static void ThroneRoom(Transform root)
        {
            void Slab(float x, float y, float z, float sx, float sz) => Kit.Put(Granite, root, V(x, y, z)).localScale = V(sx / 2, 1, sz / 2);

            const float floor = 0.1f;
            for (int x = -4; x <= 4; x++)
                for (int z = 0; z < 7; z++) Slab(x * 6, floor - 0.16f, 3 + z * 6, 6, 6);
            for (int i = 0; i < 6; i++) Kit.Put(Carpet, root, V(0.04f, floor + 0.02f, 30.4f - i * 4.95f));

            // Dais: two steps of 22 cm. The path ends on it at z = 36, in front of the throne.
            for (int x = -1; x <= 1; x++) for (int z = 0; z < 2; z++) Slab(x * 4, 0.16f, 35 + z * 4, 4, 4);
            foreach (float x in new[] { -2f, 2 }) Slab(x, 0.38f, 38, 4, 6);
            Kit.Put(Carpet, root, V(0.04f, 0.34f, 34)).localScale = V(1, 1, 0.38f);
            Kit.Put(Carpet, root, V(0.04f, 0.56f, 36.1f)).localScale = V(1, 1, 0.4f);
            Kit.Put("Chairs/chair.001", root, V(0, 0.54f, 38.6f), 180, 2.2f);
            Banner(root, V(0, 6.6f, KeepDepth - 1.26f), 1.7f);

            foreach (int s in new[] { -1, 1 })
            {
                Banner(root, V(s * 7.5f, 6.4f, KeepDepth - 1.26f), 1.35f);
                Kit.Put("Chairs/chair.002", root, V(s * 2.7f, 0.54f, 38.8f), 180, 1.4f);
                Kit.Put("Storage/chest", root, V(s * 5, 0.32f, 39.6f), 180, 1.3f);
                for (int i = 0; i < 5; i++)
                {
                    float z = 9 + i * 6;
                    Kit.Put("Columns/Stone/stone_column", root, V(s * 9, 0, z), 0, 2.46f);
                    Kit.Put("Columns/Stone/stone_column.001", root, V(s * 18, 0, z), 0, 2.46f);
                    Torch(root, V(s * 8, 3.2f, z));
                }
                // A long feasting table on each side; the right one was left in a hurry.
                for (int i = 0; i < 4; i++) Kit.Put("Tables/table.003", root, V(s * 13.5f, floor, 13 + i * 3.4f), 0, 1.2f);
                for (int i = 0; i < 3; i++)
                    foreach (float side in new[] { -1.75f, 1.75f })
                        Kit.Put("Chairs/Benches/bench.002", root, V(s * 13.5f + side, floor, 13.7f + i * 4.4f), 90 + (s > 0 ? Random.Range(-14, 14) : 0), 0.9f);
                for (int i = 0; i < 2; i++) Kit.Put("Storage/gabinet", root, V(s * 25.7f, floor, 15 + i * 12), s < 0 ? 90 : 270, 1.2f);
            }
        }

        // ---------- Buildings ----------

        /// Stone hall, 32 x 20 m, with a pitched roof between stepped gables; the doorway is at +x.
        static void Hall(Transform r)
        {
            foreach (int s in new[] { -1, 1 })
            {
                for (int row = 0; row < 2; row++)
                {
                    for (int i = -2; i <= 2; i++)
                        Kit.Straight(row == 0 && i % 2 != 0 ? Walls + "stone_wall_detailed" : Stone, r, V(i * 5.52f, row * 6, s * 9), East, 0.92f);
                    for (int i = -1; i <= 1; i++)
                        Kit.Straight(s > 0 && row == 0 && i == 0 ? Arch : Stone, r, V(s * 15, row * 6, i * 6.8f), North, 6.8f / 6);
                }
                for (int i = -1; i <= 1; i++) Kit.Straight(Foot, r, V(s * 15, 12, i * 6.8f), North, 6.8f / 6);
                foreach (int i in new[] { -1, 1 }) Kit.Straight(Foot, r, V(s * 15, 15, i * 3), North);
                Kit.Straight(Block, r, V(s * 15, 18, 0), North, 1, 3);

                // Roof slope: three 4 m rows climbing at 28 degrees to a ridge at 17.6 m.
                var slope = Quaternion.Euler(-28, s < 0 ? 0 : 180, 0);
                for (int row = 0; row < 3; row++)
                    for (int i = -2; i <= 2; i++)
                        Kit.Put(Deck, r, V(i * 6, 11.95f, s * 10.6f) + slope * North * (row * 4)).rotation = slope;

                for (int i = -2; i <= 2; i += 2) Window(r, V(i * 5.52f, 6.5f, s * 10.2f), North * s, 3.2f);
                Window(r, V(16.2f, 10, s * 3), East, 2.4f);
                Torch(r, V(16.35f, 2.6f, s * 4));
            }
        }

        /// Stone base under a building, 1.6 m deep, so that no corner floats where the hill falls away.
        static void Plinth(Transform root, float width, float depth) =>
            Kit.Straight(Foot, root, V(0, -1.65f, 0), East, width / 6).localScale = V(width / 6, 1.6f / 3, depth / 2.4f);

        /// A house as one object with the middle of its footprint at the origin, on a stone base; the door faces +z.
        static GameObject HouseModule(string path, string name) => Kit.Module(name, root =>
        {
            var house = Kit.Put(path, root, Vector3.zero);
            var parts = house.GetComponentsInChildren<MeshRenderer>();
            var bounds = parts[0].bounds;
            foreach (var part in parts) bounds.Encapsulate(part.bounds);
            house.position = V(-bounds.center.x, 0, -bounds.center.z);
            Plinth(root, bounds.size.x - 1.2f, bounds.size.z - 1.2f);
        });

        /// Flat-roofed wooden shed around the origin, open to -z, with 6.1 m bays. The posts reach half a metre into the ground.
        internal static void Shed(Transform root, int bays)
        {
            for (int i = 0; i <= bays; i++)
                foreach (float z in new[] { -3.7f, 3.6f }) Kit.Put("Columns/wood_column.001", root, V((i - bays / 2f) * 6.05f, -0.6f, z)).localScale = V(1, 1.18f, 1);
            for (int i = 0; i < bays; i++)
            {
                float x = (i - (bays - 1) / 2f) * 6.05f;
                Kit.Put(Deck, root, V(x, 3.76f, -4));
                Kit.Put(Deck, root, V(x, 3.76f, 0));
                Kit.Put("Walls/wood_wall.017", root, V(x, -0.1f, 3.8f));
            }
        }

        static GameObject houseA, houseB, houseC, well, goods, barrels, oldTree;

        static void LowerBuildings(Transform parent)
        {
            houseA = HouseModule("Houses/House.001", "Castle_HouseA");
            houseB = HouseModule("Houses/house.002", "Castle_HouseB");
            houseC = HouseModule("Houses/house.003", "Castle_HouseC");
            well = Kit.Module("Castle_Well", r => Kit.Put("Miscellaneous/Wells/well.001", r, V(0.28f, -0.05f, 0)));
            goods = Kit.Module("Castle_Goods", r =>
            {
                Kit.Put("Miscellaneous/Boxes/box", r, V(-0.6f, 0, 0), 10);
                Kit.Put("Miscellaneous/Boxes/box.002", r, V(0.9f, 0, 0.3f), -12);
                Kit.Put("Miscellaneous/Boxes/box.004", r, V(-0.5f, 1, 0.1f), 25, 0.8f);
                Kit.Put("Miscellaneous/Barrels/barrel.003", r, V(2.2f, 0, -0.2f));
                Kit.Put("Miscellaneous/bag", r, V(1.2f, 0, -0.9f), 30);
            });
            barrels = Kit.Module("Castle_Barrels", r =>
            {
                Kit.Put("Miscellaneous/wagon", r, V(-1.4f, 0, 0.3f), 25);
                Kit.Put("Miscellaneous/Barrels/barrel.001", r, V(0.9f, 0, 0.6f));
                Kit.Put("Miscellaneous/Barrels/barrel.002", r, V(1.7f, 0, -0.6f), 70);
                Kit.Put("Miscellaneous/Barrels/barrel.004", r, V(0.4f, 0.55f, -1.7f), 40).rotation = Quaternion.Euler(90, 40, 0); // Tipped over.
                Kit.Put("Miscellaneous/basket", r, V(2.6f, 0, 0.5f));
            });
            oldTree = Kit.Module("Castle_OldTree", r => Tree(r, V(0, -0.15f, 0), "a", 0.62f));

            // Houses crowd south-east of the path and climb towards the inner wall.
            House(parent, houseB, 1503, 1591, 9.5f, 25);
            House(parent, houseA, 1520, 1578, 7, -65);
            House(parent, houseC, 1538, 1583, 9.5f, 12);
            House(parent, houseA, 1503, 1610, 7, -14);
            House(parent, houseC, 1518, 1604, 9.5f, 80);
            House(parent, houseB, 1530, 1623, 9.5f, -8);
            // North-west side.
            House(parent, houseC, 1461, 1614, 8.5f, 10);
            House(parent, houseA, 1478, 1625, 7, -28);
            House(parent, houseB, 1455, 1637, 8.5f, 75);
            House(parent, houseA, 1500, 1645, 7, 17);
            House(parent, houseB, 1518, 1660, 9.5f, 3);
            House(parent, houseA, 1503, 1677, 7, 72);
            House(parent, houseA, 1470, 1737, 8, 35);

            var barracks = Kit.Module("Castle_Barracks", r =>
            {
                foreach (int s in new[] { -1, 1 })
                {
                    var house = Kit.Put("Houses/House.001", r, V(s * 6.4f - 0.9f, 0, s * 0.7f));
                    house.localScale = V(1, 1.08f + s * 0.06f, 1);
                }
                Plinth(r, 25, 7);
                Kit.Put("Miscellaneous/rack_for_weapons", r, V(-3, 0, 5.4f), 6);
                Kit.Put("Chairs/Benches/bench.002", r, V(4, 0, 5.9f), -7);
            });
            Stand(parent, barracks, 1484, 1698, 14, 236);
            Yard(parent);

            var stable = Kit.Module("Castle_Stable", r =>
            {
                Shed(r, 3);
                foreach (float x in new[] { -3.02f, 3.02f })
                    for (int k = 0; k < 4; k++) Kit.Put("Fences/Small/fence.004", r, V(x, 0, 3.5f - k * 1.45f), 90);
                for (int i = 0; i < 3; i++) Kit.Put("Storage/crate", r, V((i - 1) * 6.05f + 0.7f, 0, 2.8f), i * 4); // Feeding troughs.
                Kit.Put("Miscellaneous/bucket", r, V(1.5f, 0, -2));
                Kit.Put("Miscellaneous/wagon", r, V(-6, 0, -6.4f), 70);
            });
            var spot = Stand(parent, stable, 1447, 1704, 11, 292);
            Light(spot.At(3, 3, -5), 14, 12);

            var smithy = Kit.Module("Castle_Smithy", r =>
            {
                Shed(r, 2);
                Kit.Put("Miscellaneous/furnace", r, V(-2, 0, 2.6f), 180, 1.2f);
                Kit.Flame(r, V(-2, 0.5f, 1.75f), 0.35f);
                Kit.Put("Miscellaneous/anvil", r, V(-1.5f, 0, -0.6f), 15);
                Kit.Put("Miscellaneous/trunk", r, V(0.8f, 0, -1));
                Kit.Put("Miscellaneous/firewood", r, V(2, 0, 2.7f));
                Kit.Put("Miscellaneous/rack_for_weapons", r, V(4.6f, 0, 2.9f), 180);
                Kit.Put("Miscellaneous/bucket", r, V(-3.6f, 0, -0.4f), 0, 1.3f);
            });
            spot = Stand(parent, smithy, 1481, 1645, 8, 318);
            Light(spot.At(-2, 2, 0), 14, 16);

            var stores = Kit.Module("Castle_Stores", r =>
            {
                Shed(r, 3);
                for (int i = 0; i < 6; i++)
                {
                    Kit.Put("Miscellaneous/Boxes/box.00" + (1 + i % 5), r, V(-7.5f + i * 1.6f, 0, 2.4f), Random.Range(-14, 14));
                    if (i < 4) Kit.Put("Miscellaneous/Barrels/barrel.00" + (1 + i), r, V(3.2f + i % 3 * 1.4f, 0, 2.7f - i / 3 * 1.5f), Random.Range(0, 360));
                }
                Kit.Put("Miscellaneous/spice_bag", r, V(6.6f, 0, 0.6f), 40);
            });
            Stand(parent, stores, 1468, 1718, 9, 218);

            // Things left around, half in the way.
            Stand(parent, well, 1489, 1632, 2, 40);
            Stand(parent, well, 1470, 1698, 2, 110);
            Stand(parent, goods, 1488, 1603, 2.5f, 35);
            Stand(parent, goods, 1519, 1591, 2.5f, 260);
            Stand(parent, barrels, 1513, 1620, 2.5f, 150);
            Stand(parent, barrels, 1465, 1691, 2.5f, 20);
            Stand(parent, goods, 1444, 1652, 2.5f, 95, 1.1f);
            Stand(parent, barrels, 1455, 1727, 2.5f, 300);
            Stand(parent, oldTree, 1486, 1664, 1, 0);
            Stand(parent, oldTree, 1459, 1746, 1, 130, 1.15f);
            Stand(parent, oldTree, 1541, 1605, 1, 220, 0.8f);

            PathLamp(parent, OuterGate, 9, 4.2f);
            PathLamp(parent, OuterGate, 14, -3.7f);
            PathLamp(parent, OuterGate, 23, 3.6f);
            PathLamp(parent, OuterGate, 34, -4.4f);
            Fire(parent, 1451, 1657);
            Fire(parent, 1476, 1679);
            Fire(parent, 1511, 1583);
            Fire(parent, 1462, 1703, false);
            Fire(parent, 1448, 1722);
        }

        /// Training yard: a crooked fence with gaps, practice dummies and racks.
        static void Yard(Transform parent)
        {
            var yard = Kit.Module("Castle_TrainingYard", r =>
            {
                void Fence(Vector3 from, float yaw, int count, int gap)
                {
                    for (int i = 0; i < count; i++)
                    {
                        if (i == gap || i == gap + 1) continue;
                        var along = Quaternion.Euler(0, yaw, 0) * East;
                        Kit.Put("Fences/Small/fence.00" + (2 + i % 2), r, from + along * (i * 1.45f) - Up * 0.05f, yaw + Random.Range(-4, 4));
                    }
                }
                Fence(V(-11, 0, -8), -4, 15, 6);
                Fence(V(-11, 0, 8), 86, 11, 9);
                Fence(V(-10, 0, 8.5f), 7, 9, 20);
                for (int i = 0; i < 4; i++)
                {
                    // Practice dummies: a sack on a post.
                    var dummy = V(-7 + i * 4.3f, -0.2f, -3 + i * i * 13 % 7);
                    var post = Kit.Put("Columns/wood_column.001", r, dummy, i * 20, 0.6f);
                    post.rotation = Quaternion.Euler(i == 2 ? 14 : 2, i * 50, 0);
                    if (i != 2) Kit.Put("Miscellaneous/bag", r, dummy + V(0, 0.95f, -0.25f), i * 9);
                }
                Kit.Put("Miscellaneous/rack_for_weapons", r, V(-4, 0, 6.6f), 190);
                Kit.Put("Miscellaneous/rack_for_weapons", r, V(0.4f, 0, 7.4f), 172);
                Kit.Put("Chairs/Benches/bench.002", r, V(9, 0, 1), 78);
                Kit.Put("Miscellaneous/bag", r, V(3, 0.2f, 1.6f)).rotation = Quaternion.Euler(80, 30, 0);
            });
            Stand(parent, yard, 1457, 1674, 13, 24);
        }

        static void UpperBuildings(Transform parent)
        {
            // Chapel west of the keep, with a bell tower that is not quite in line.
            var chapel = Kit.Module("Castle_Chapel", r =>
            {
                Hall(r);
                Tower(r, V(-13, 0, 13), false, 5);
                foreach (var d in new[] { East, -East, North, -North }) Window(r, V(-13, 27, 13) + d * 4.95f, d, 2.6f);
                for (int i = 0; i < 5; i++)
                    foreach (float z in new[] { -4f, 4 }) Kit.Put("Chairs/Benches/bench.002", r, V(-4 + i * 3.4f, 0, z), 90 + (i == 1 ? 13 : 0));
                Kit.Put("Tables/table.003", r, V(-11, 0, 0), 0, 1.2f);
                Banner(r, V(-13.75f, 6, 0), 1.3f, 270); // Behind the altar.
            }, true, 0.01f);
            var spot = Stand(parent, chapel, 1536, 1746, 18, 28, 0.94f);
            Light(spot.At(17, 4, 0), 16, 15);
            Light(spot.At(0, 5, 0), 18, 20);

            // Great hall in the east, with a stair turret and a lean-to kitchen.
            var hall = Kit.Module("Castle_GreatHall", r =>
            {
                Hall(r);
                for (int f = 0; f < 3; f++)
                    for (int q = 0; q < 4; q++) Kit.Put(Walls + "Tower/tower_small.001", r, V(15, f * 6, -11), q * 90);
                for (int q = 0; q < 4; q++) Kit.Put(Walls + "Tower/tower_floor", r, V(15, 18, -11), q * 90, 0.52f);
                for (int i = 0; i < 6; i++)
                {
                    var outward = Quaternion.Euler(0, i * 60, 0) * North;
                    Kit.Straight(Battlement, r, V(15, 18, -11) + outward * 3.4f, Vector3.Cross(Up, outward), 0.66f);
                }
                foreach (float z in new[] { -4f, 4 })
                    for (int i = 0; i < 4; i++)
                    {
                        Kit.Put("Tables/table.004", r, V(-6 + i * 4, 0, z), 90, 1.2f);
                        foreach (float b in new[] { -1.7f, 1.7f }) Kit.Put("Chairs/Benches/bench.002", r, V(-6 + i * 4, 0, z + b), 0, 0.85f);
                    }
                var roof = Quaternion.Euler(-24, 180, 0);
                for (int i = 0; i < 2; i++)
                {
                    float x = -9 + i * 6.05f;
                    for (int row = 0; row < 2; row++) Kit.Put(Deck, r, V(x, 3.6f, 17) + roof * North * (row * 4)).rotation = roof;
                    foreach (float side in new[] { -2.9f, 2.9f }) Kit.Put("Columns/wood_column.001", r, V(x + side, -0.1f, 16.6f));
                    Kit.Put("Miscellaneous/firewood", r, V(x, 0, 11.8f), i * 12);
                }
                Kit.Put("Miscellaneous/cauldron", r, V(-7, 0, 14.4f));
            }, true, 0.01f);
            spot = Stand(parent, hall, 1658, 1688, 18, 151);
            Light(spot.At(17, 4, 0), 16, 15);
            Light(spot.At(0, 5, 0), 18, 20);

            // Houses: a loose row in the south, a few behind the keep.
            House(parent, houseC, 1586, 1590, 8.5f, 18);
            House(parent, houseA, 1609, 1597, 7, -40);
            House(parent, houseB, 1632, 1607, 8.5f, 66);
            House(parent, houseA, 1578, 1633, 7, -20);
            House(parent, houseB, 1674, 1650, 8.5f, 30);
            House(parent, houseA, 1561, 1801, 7, 200);
            House(parent, houseC, 1587, 1812, 8.5f, 14);
            House(parent, houseB, 1642, 1802, 8.5f, -35);
            House(parent, houseA, 1511, 1787, 7, 110);

            // Remains of an older, smaller castle: a broken line across the southern part.
            var remainsA = Kit.Module("Castle_OldWallA", r =>
            {
                Kit.Straight(Stone, r, V(-6, -1.4f, 0), East);
                Kit.Straight(Block, r, V(-7.2f, 4.6f, 0), East, 1, 3);
                Kit.Straight(Foot, r, V(0, -0.3f, 0.1f), East);
                Kit.Straight(Block, r, V(4.6f, -1.2f, 0), East, 1, 3);
                Kit.Straight(Block, r, V(9.5f, -2, 0.2f), East, 1, 3).rotation = Quaternion.Euler(0, 8, 6);
                Rubble(r, V(5, 0, -1), 1, 4.5f, 9);
                for (int i = 0; i < 4; i++) Kit.Put(Plants + (i % 2 == 0 ? "Bush_B" : "Heather_A"), r, V(-8 + i * 5, 0, 1.9f - i % 3), i * 77, 1.5f + i * 0.2f);
            });
            var remainsB = Kit.Module("Castle_OldWallB", r =>
            {
                for (int q = 0; q < 3; q++) Kit.Put(Walls + (q == 1 ? "Tower/tower_small" : "Tower/tower_small_destroyed"), r, -Up * (q == 1 ? 0.6f : 2.5f), q * 90);
                Kit.Straight(Foot, r, V(7.5f, -0.9f, 0), East);
                Kit.Straight(Walls + "stone_half_wall", r, V(11.4f, -1.9f, 0), East, 1, 2.4f);
                Rubble(r, V(2, 0, -5), 1, 4, 8);
                Tree(r, V(0.6f, -0.1f, 0.4f), "c", 0.5f); // Grown up inside the old tower.
            });
            Stand(parent, remainsA, 1601, 1621, 3, 328);
            Stand(parent, remainsB, 1624, 1636, 3, 310);
            Stand(parent, remainsA, 1645, 1662, 3, 152, 0.8f);
            Stand(parent, remainsB, 1566, 1702, 3, 75, 0.85f);

            // Walled garden east of the keep, gone wild.
            var garden = Kit.Module("Castle_Garden", r =>
            {
                void Low(Vector3 p, Vector3 along) => Kit.Straight(LowWall, r, p - Up * 0.1f, along).localScale = V(1, 0.6f, 1);
                for (int i = -2; i <= 1; i++)
                {
                    if (i != 0) Low(V(i * 6 + 3, 0, -11), East);
                    if (i != -1) Low(V(i * 6 + 3, 0, 9), East);
                    if (i != 1) Low(V(12, 0, i * 5.8f + 2), North);
                    if (i != -2) Low(V(-12, 0, i * 5.8f + 1), North);
                }
                Tree(r, V(-6.5f, -0.1f, 4), "a", 0.6f);
                Tree(r, V(7, -0.1f, -4), "c", 0.48f);
                Kit.Put("Chairs/Benches/bench.001", r, V(-3, 0, 1.4f), 125);
                Kit.Put("Chairs/Benches/bench.001", r, V(5, 0, -0.8f), 20);
                for (int i = 0; i < 15; i++)
                    Kit.Put(Plants + (i % 3 == 0 ? "Heather_A" : i % 3 == 1 ? "Bush_B" : "Bush_A"), r, V(Random.Range(-10.5f, 10.5f), 0, Random.Range(-9.5f, 7.5f)), Random.Range(0, 360), Random.Range(1.2f, 2.3f));
            });
            Stand(parent, garden, 1678, 1758, 4, 62);

            // Graves behind the chapel: leaning slabs in broken rows.
            var graves = Kit.Module("Castle_Graves", r =>
            {
                for (int i = 0; i < 17; i++)
                {
                    float size = Random.Range(0.75f, 1.2f);
                    var p = V(i % 6 * 2.5f - 6 + Random.Range(-0.6f, 0.6f), 0.35f, i / 6 * 3.4f - 3.6f + Random.Range(-0.7f, 0.7f));
                    var slab = Kit.Put(Granite, r, p);
                    slab.rotation = Quaternion.Euler(-90 + Random.Range(-16, 16), Random.Range(-14, 14), 0);
                    slab.localScale = V(0.42f * size, 0.7f, 0.75f * size);
                }
                for (int i = 0; i < 6; i++) if (i != 2) Kit.Straight(LowWall, r, V(i < 3 ? -9 : 9.4f, -0.4f, i % 3 * 6 - 6), North).localScale = V(1, 0.5f, 1);
                Tree(r, V(-6.4f, -0.1f, 6.6f), "c", 0.6f);
            });
            Stand(parent, graves, 1540, 1780, 3, 14);

            Stand(parent, well, 1577, 1700, 2, 15);
            Stand(parent, well, 1625, 1812, 2, 70);
            Stand(parent, goods, 1595, 1604, 2.5f, 160);
            Stand(parent, barrels, 1631, 1662, 2.5f, 60);
            Stand(parent, goods, 1661, 1664, 2.5f, 10);
            Stand(parent, barrels, 1613, 1804, 2.5f, 210);
            Stand(parent, goods, 1541, 1719, 2.5f, 100);
            Stand(parent, oldTree, 1563, 1615, 1, 60, 1.2f);
            Stand(parent, oldTree, 1624, 1684, 1, 190, 1.35f);
            Stand(parent, oldTree, 1655, 1782, 1, 300, 0.9f);
            Stand(parent, oldTree, 1516, 1721, 1, 20);

            // Fires lead unevenly from the inner gate to the keep.
            PathFire(parent, InnerGate, 8, -4.6f);
            PathFire(parent, InnerGate, 14, 4.1f);
            PathFire(parent, InnerGate, 19, 5.2f, false);
            PathFire(parent, InnerGate, 25, -4.4f);
            PathFire(parent, InnerGate, 30, 4.8f);
            Fire(parent, 1598, 1610);
            Fire(parent, 1640, 1640);
            Fire(parent, 1665, 1745);
            Fire(parent, 1552, 1788);
            Fire(parent, 1619, 1796);
            Fire(parent, 1525, 1772, false);
        }
    }
}
