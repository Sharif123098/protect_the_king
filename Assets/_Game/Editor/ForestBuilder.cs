using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using static ProtectTheKing.EditorTools.WorldLayout;

namespace ProtectTheKing.EditorTools
{
    /// The wild forest: trees in families, thickets, glades, lone giants, fallen trunks, reeds, undergrowth, and a few lamps.
    /// Runs last, so it can grow around everything that is already standing.
    static class ForestBuilder
    {
        const string Nature = "Assets/EmaceArt/NecroPOLY Dark Corners/Prefabs/Assets/Nature/";
        const string Plants = "Assets/TerrainSampleAssets/Prefabs/";

        // Everything the terrain can plant, in prototype order.
        const int Oak = 0, Tall = 1, Lush = 2, Twisted = 3, Skeleton = 4, BigLeaf = 5, Leaf = 6, Bush = 7, RootMat = 8, Clump = 9, Reed = 10, Stubs = 11, Shrub = 12, ReedRow = 13, HangingRoot = 14, Fruit = 15;
        static readonly float[] Lean = { 6, 5, 6, 11, 9, 0, 0, 0, 0, 0, 7, 0, 0, 0, 8, 0 };
        /// Room each plant keeps to its neighbours, in metres at scale 1.
        static readonly float[] Room = { 1.5f, 1.4f, 1.7f, 1.6f, 3.4f, 1.6f, 0.9f, 1.3f, 2, 0.9f, 0.22f, 0.6f, 0.45f, 0.7f, 1.7f, 1.2f };

        // (kind, share) for each biome. Lush, Skeleton, RootMat, HangingRoot and Fruit are heavy models, so they stay rare.
        static readonly Dictionary<Biome, (int kind, float share)[]> TreeMix = new Dictionary<Biome, (int, float)[]>
        {
            [Biome.Broadleaf] = new[] { (Oak, 0.6f), (Tall, 0.24f), (Lush, 0.11f), (Twisted, 0.05f) },
            [Biome.Pine] = new[] { (Tall, 0.85f), (Oak, 0.08f), (Twisted, 0.07f) },
            [Biome.Dead] = new[] { (Twisted, 0.7f), (Tall, 0.16f), (Oak, 0.1f), (Skeleton, 0.04f) },
            [Biome.Swamp] = new[] { (Twisted, 0.38f), (Oak, 0.34f), (Tall, 0.2f), (Lush, 0.06f), (Skeleton, 0.02f) },
            [Biome.Meadow] = new[] { (Oak, 0.56f), (Lush, 0.2f), (Tall, 0.18f), (Twisted, 0.06f) },
            [Biome.Rocky] = new[] { (Tall, 0.46f), (Twisted, 0.3f), (Oak, 0.23f), (Skeleton, 0.01f) }
        };
        static readonly Dictionary<Biome, (int kind, float share)[]> PlantMix = new Dictionary<Biome, (int, float)[]>
        {
            [Biome.Broadleaf] = new[] { (Shrub, 0.3f), (Leaf, 0.03f), (Shrub, 0.27f), (Bush, 0.17f), (BigLeaf, 0.14f), (Stubs, 0.09f) },
            [Biome.Pine] = new[] { (Stubs, 0.34f), (Shrub, 0.33f), (Leaf, 0.03f), (Shrub, 0.18f), (Bush, 0.12f) },
            [Biome.Dead] = new[] { (Leaf, 0.04f), (Stubs, 0.5f), (Shrub, 0.41f), (RootMat, 0.05f) },
            [Biome.Swamp] = new[] { (Reed, 0.42f), (Clump, 0.14f), (BigLeaf, 0.15f), (Leaf, 0.03f), (Clump, 0.13f), (ReedRow, 0.08f), (HangingRoot, 0.03f), (Fruit, 0.02f) },
            [Biome.Meadow] = new[] { (Shrub, 0.55f), (Bush, 0.3f), (Leaf, 0.03f), (Shrub, 0.12f) },
            [Biome.Rocky] = new[] { (Shrub, 0.44f), (Leaf, 0.03f), (Shrub, 0.27f), (Bush, 0.16f), (Stubs, 0.1f) }
        };

        static Terrain ground;
        static List<TreeInstance> planted;
        static List<Vector3> bare;      // Circles (x, z, radius) where the canopy is open: under giants and where trees fell.
        const float HashCell = 4, WidestRoom = 3.6f;
        static List<Vector3>[] taken;   // Spatial hash of x, z, room.
        static int hashSize, first, last; // first..last: path points between the village and the castle

        public static void Build(Terrain terrain, Transform parent)
        {
            Random.InitState(90417);
            ground = terrain;
            planted = new List<TreeInstance>(70000);
            bare = new List<Vector3>();
            hashSize = Mathf.CeilToInt(Size.x / HashCell);
            taken = new List<Vector3>[hashSize * hashSize];
            bool InForest(int i) => VillageDistance(Route[i].x, Route[i].y) > 12 && CastleDistance(Route[i].x, Route[i].y) > 14;
            first = Enumerable.Range(0, Route.Count).First(InForest);
            last = Enumerable.Range(0, Route.Count).Last(InForest);

            Physics.SyncTransforms(); // so OpenGround sees everything built before
            BuildLamps(parent);
            BuildFallenTrees(parent);
            Physics.SyncTransforms();
            BuildTrees(terrain);
            BuildUndergrowth(terrain);
            terrain.Flush();
            taken = null;
            planted = null;
        }

        // ---------------------------------------------------------------- trees

        static void BuildTrees(Terrain terrain)
        {
            var prefabs = new[]
            {
                TreePrefab("Trees/EA_Environment_Nature_Tree_3a_PRE", 0.55f, 6, 0.075f),
                TreePrefab("Trees/EA_Environment_Nature_Tree_3c_PRE", 0.55f, 6, 0.075f),
                TreePrefab("Trees/EA_Environment_Nature_Tree_4a_PRE", 0.55f, 6, 0.075f),
                TreePrefab("Trees/EA_Nature_Tree_12d_PRE", 0.6f, 4, 0.065f),
                TreePrefab("Trees/EA03_Environment_Nature_Tree_1b_PRE", 1.6f, 6, 0.09f),
                TreePrefab("EA_Swamp_Leaf_01b_PRE", 0, 0, 0.05f),
                TreePrefab("EA_Swamp_Leaf_01a_PRE", 0, 0, 0.05f),
                TreePrefab("EA_Swamp_Grass_02e_PRE", 1.1f, 2.4f, 0.05f),
                TreePrefab("EA_Swamp_Root_03c_PRE", 0, 0, 0.08f),
                TreePrefab("EA_Swamp_Grass_01f_PRE", 0, 0, 0.06f),
                TreePrefab("EA_Swamp_Grass_01a_PRE", 0, 0, 0.05f),
                TreePrefab("EA_Swamp_Grass_01h_PRE", 0, 0, 0.05f),
                TreePrefab("EA_Swamp_Grass_02a_PRE", 0, 0, 0.05f),
                TreePrefab("EA_Swamp_Grass_01j_PRE", 0, 0, 0.05f),
                TreePrefab("EA_Environment_Nature_Root_2c_PRE", 0, 0, 0.08f),
                TreePrefab("EA_Swamp_LeafFruits_01a_PRE", 0, 0, 0.06f)
            };
            // ForestRenderer draws these; the terrain itself only gets invisible stand-ins with the same collision.
            terrain.terrainData.treePrototypes = prefabs.Select(p => new TreePrototype { prefab = CollisionOnly(p) }).ToArray();
            terrain.terrainData.RefreshPrototypes();

            PlantInsideWalls();
            PlantGiants(75);
            Grow(0, 45, 15500);   // what the player walks through
            Grow(45, 110, 14500);
            Grow(110, 190, 6000);
            Grow(190, 2000, 4000);
            int trees = planted.Count;
            PlantShores(3200);
            GrowPlants(17000);

            terrain.terrainData.SetTreeInstances(planted.ToArray(), true);
            terrain.gameObject.AddComponent<ForestRenderer>().Assign(prefabs, Lean);
            Debug.Log("Forest: " + trees + " trees, " + (planted.Count - trees) + " big plants");
        }

        /// How much the forest likes a place: near 0 in glades, above 1 in thickets.
        static float Density(float x, float z, Biome biome)
        {
            float broad = Noise(x, z, 0.006f, 800), middle = Noise(x, z, 0.021f, 810), fine = Noise(x, z, 0.06f, 820);
            float d = Smooth(-0.32f, 0.42f, (broad - 0.5f) * 1.1f + (middle - 0.5f) * 1.7f + (fine - 0.5f) * 0.9f) * 0.65f + 0.35f;
            if (Noise(x, z, 0.027f, 830) < 0.27f) d *= 0.15f; // small glade
            if (Noise(x, z, 0.034f, 840) > 0.66f) d = Mathf.Max(d, 0.4f) * 1.9f; // sudden thicket
            switch (biome)
            {
                case Biome.Pine: return d * 1.05f;
                case Biome.Dead: return d * 0.9f;
                case Biome.Swamp: return d * 0.9f;
                case Biome.Meadow: return d * 0.45f;
                case Biome.Rocky: return d * 0.85f;
                default: return d;
            }
        }

        /// Families of trees: a parent somewhere, its children of mixed ages around it, never twice the same shape.
        static void Grow(float from, float to, int target)
        {
            target += planted.Count;
            for (int tries = 0; tries < 700000 && planted.Count < target; tries++)
            {
                float x = Random.Range(8, Size.x - 8), z = Random.Range(8, Size.z - 8), path = PathDistance(x, z, out _);
                if (path < from || path >= to) continue;
                var biome = BiomeAt(x, z);
                float density = Density(x, z, biome) * (1 - 0.5f * Smooth(45, 110, path));
                bool ridge = Ridge(x, z, out float ridgeAngle);
                if (Random.value > (ridge ? Mathf.Max(0.5f, density) : density)) continue;

                int kind = Pick(TreeMix[biome]);
                bool slim = kind == Tall && (biome == Biome.Pine || biome == Biome.Rocky); // conifer-like shape
                float roll = Random.value, age = roll < 0.22f ? Random.Range(0.42f, 0.7f) : roll < 0.78f ? Random.Range(0.8f, 1.12f) : Random.Range(1.12f, 1.42f);
                int count = kind == Skeleton ? 1 : 1 + Mathf.Min(30, Mathf.FloorToInt(-Mathf.Log(1 - Random.value * 0.999f) * (density > 1 ? 11 : 6)));
                float spread = Random.Range(2.6f, 5) + Mathf.Sqrt(count) * Random.Range(0.8f, 2.3f), stretch = Random.Range(1, 2.4f), angle = Random.value * Mathf.PI * 2;
                if (ridge) { angle = ridgeAngle; stretch = Random.Range(2.5f, 5); count += 3; } // a line of trees along the crest
                float cos = Mathf.Cos(angle), sin = Mathf.Sin(angle);

                for (int i = 0; i < count; i++)
                {
                    float cx = x, cz = z;
                    if (i > 0)
                    {
                        float along = Gauss() * spread * Mathf.Sqrt(stretch), across = Gauss() * spread / Mathf.Sqrt(stretch);
                        cx += cos * along - sin * across;
                        cz += sin * along + cos * across;
                        if (!ridge && Random.value > 0.3f + Density(cx, cz, biome)) continue;
                    }
                    int own = i > 0 && Random.value < 0.15f ? Pick(TreeMix[biome]) : kind;
                    if (own == Skeleton && i > 0) own = Twisted;
                    float scale = i == 0 ? age * 1.1f : Random.value < 0.24f ? Random.Range(0.28f, 0.5f) : age * Random.Range(0.6f, 1.15f);
                    if (own == Skeleton) scale = Random.Range(0.7f, 1.05f);
                    TryTree(own, cx, cz, Mathf.Clamp(scale, 0.28f, 1.55f), slim && own == Tall, density > 1 ? 0.8f : 1);
                }
            }
        }

        /// Lone giants on bare ground, with saplings waiting around them.
        static void PlantGiants(int target)
        {
            for (int tries = 0, done = 0; tries < 4000 && done < target; tries++)
            {
                var p = Route[Random.Range(first, last + 1)] + Random.insideUnitCircle * 95;
                float path = PathDistance(p.x, p.y, out _), radius = Random.Range(6, 13f);
                if (path < 5 || bare.Any(b => Vector2.Distance(new Vector2(b.x, b.y), p) < b.z + radius)) continue;
                var biome = BiomeAt(p.x, p.y);
                int kind = biome == Biome.Dead ? (Random.value < 0.4f && path > 12 ? Skeleton : Twisted) : Random.value < 0.45f ? Oak : Random.value < 0.6f ? Lush : Tall;
                if (!TryTree(kind, p.x, p.y, kind == Skeleton ? Random.Range(0.95f, 1.2f) : Random.Range(1.5f, 1.9f), false)) continue;
                bare.Add(new Vector3(p.x, p.y, radius));
                for (int i = Random.Range(1, 10); i > 0; i--)
                {
                    var s = p + Random.insideUnitCircle.normalized * radius * Random.Range(0.4f, 1.1f);
                    TryTree(kind == Skeleton || kind == Lush ? Oak : kind, s.x, s.y, Random.Range(0.22f, 0.42f), false, 1, true);
                }
                done++;
            }
        }

        static bool TryTree(int kind, float x, float z, float scale, bool slim, float crowding = 1, bool underGiant = false)
        {
            if (!Allowed(x, z, out float path) || WaterDistance(x, z) < 1.5f) return false;
            // The forest closes in on the path in some stretches and keeps well away in others.
            if (path < 3.6f + 4 * Smooth(0.52f, 0.78f, Noise(x, z, 0.017f, 850)) || kind == Skeleton && path < 11) return false;
            if (kind == Lush && scale > 1.2f && path < 4.5f) return false;
            float steep = Steepness(x, z);
            if (steep > 28 && Random.value < Smooth(28, 37, steep) * 0.96f) return false;
            if (!underGiant)
                foreach (var b in bare) if ((b.x - x) * (b.x - x) + (b.y - z) * (b.y - z) < b.z * b.z) return false;
            float room = Mathf.Min(WidestRoom, Room[kind] * (0.25f + 0.75f * scale) * crowding * (slim ? 0.85f : 1));
            if (!Fits(x, z, room) || !OpenGround(x, z)) return false;
            if (path < 130 && Physics.CheckSphere(new Vector3(x, Kit.GroundAt(x, z) + 2.4f, z), 0.9f, ~0, QueryTriggerInteraction.Ignore)) return false;
            Add(kind, x, z, scale * (slim ? Random.Range(0.55f, 0.72f) : Random.Range(0.88f, 1.14f)), scale * (slim ? Random.Range(1, 1.3f) : Random.Range(0.86f, 1.14f)), room);
            return true;
        }

        /// Orchard and garden trees in the village, and a few old ones in the castle, wherever there is open ground.
        static void PlantInsideWalls()
        {
            var orchards = new List<Vector2>();
            for (int tries = 0, done = 0; tries < 5000 && done < 85; tries++)
            {
                // Two or three neglected orchards; everything else stands alone.
                bool orchard = orchards.Count > 0 && Random.value < 0.4f;
                var p = orchard ? orchards[Random.Range(0, orchards.Count)] + Random.insideUnitCircle * 15 : new Vector2(Random.Range(272, 598f), Random.Range(178, 482f));
                float path = PathDistance(p.x, p.y, out _);
                if (VillageDistance(p.x, p.y) > -6 || LaneDistance(p.x, p.y) < 4.5f || path < 6 || Vector2.Distance(p, Village) < 25 || Kit.InClearing(p.x, p.y)) continue;
                if (!Fits(p.x, p.y, orchard ? 1.9f : 3.4f) || !OpenAround(p.x, p.y)) continue;
                float scale = orchard ? Random.Range(0.36f, 0.56f) : Random.Range(0.5f, 1.05f);
                Add(orchard ? Oak : Random.value < 0.5f ? Oak : Random.value < 0.4f ? Lush : Tall, p.x, p.y, scale * Random.Range(0.95f, 1.2f), scale, orchard ? 1.9f : 3.4f);
                if (!orchard && orchards.Count < 3) orchards.Add(p);
                done++;
            }
            for (int tries = 0, done = 0; tries < 2500 && done < 18; tries++)
            {
                var p = new Vector2(Random.Range(1425, 1712f), Random.Range(1560, 1838f));
                if (CastleDistance(p.x, p.y) > -8 || PathDistance(p.x, p.y, out _) < 9 || Kit.InClearing(p.x, p.y) || !Fits(p.x, p.y, 3.5f) || !OpenAround(p.x, p.y)) continue;
                float scale = Random.Range(0.45f, 1);
                Add(Random.value < 0.4f ? Twisted : Oak, p.x, p.y, scale, scale, 3.5f);
                done++;
            }
        }

        // ---------------------------------------------------------------- big plants

        /// Bushes, big leaves, stubs and roots in small patches, thinning out away from the path.
        static void GrowPlants(int target)
        {
            target += planted.Count;
            for (int tries = 0; tries < 300000 && planted.Count < target; tries++)
            {
                float reach = Random.value;
                var p = Route[Random.Range(first, last + 1)] + Random.insideUnitCircle.normalized * (3 + 42 * reach * reach);
                if (Noise(p.x, p.y, 0.04f, 860) < Random.Range(0.2f, 0.5f)) continue; // a few gaps between the patches
                int kind = Pick(PlantMix[BiomeAt(p.x, p.y)]);
                bool heavy = kind == RootMat || kind == HangingRoot || kind == Fruit;
                float spread = Random.Range(0.9f, 3.4f);
                for (int i = heavy ? 1 : Random.Range(1, 9); i > 0; i--)
                    TryPlant(kind, p.x + Gauss() * spread, p.y + Gauss() * spread, 1.5f);
            }
        }

        /// Reeds and swamp plants in clumps along rivers and lakes, with long empty banks between them.
        static void PlantShores(int target)
        {
            target += planted.Count;
            for (int tries = 0; tries < 60000 && planted.Count < target; tries++)
            {
                Vector2 p;
                if (Random.value < 0.35f)
                {
                    var lake = Lakes[Random.value < 0.65f ? 0 : 1];
                    p = new Vector2(lake.Centre.x, lake.Centre.z) + Random.insideUnitCircle * lake.Radius * 1.5f;
                }
                else
                {
                    var river = Rivers[Random.Range(0, Rivers.Length)];
                    int i = Random.Range(0, river.Points.Length);
                    p = new Vector2(river.Points[i].x, river.Points[i].z) + Random.insideUnitCircle.normalized * (river.HalfWidths[i] + Random.Range(-1, 3.5f));
                }
                float water = WaterDistance(p.x, p.y);
                if (water < -1 || water > 4 || PathDistance(p.x, p.y, out _) > 120 || Noise(p.x, p.y, 0.03f, 870) < 0.47f) continue;
                int kind = Random.value < 0.68f ? Reed : Random.value < 0.45f ? Clump : Random.value < 0.6f ? ReedRow : BigLeaf;
                float spread = Random.Range(0.5f, 1.9f);
                for (int i = kind == Reed ? Random.Range(4, 20) : Random.Range(1, 4); i > 0; i--)
                {
                    float x = p.x + Gauss() * spread, z = p.y + Gauss() * spread;
                    if (WaterDistance(x, z) < 4) TryPlant(kind, x, z, -1);
                }
            }
        }

        static void TryPlant(int kind, float x, float z, float waterMargin)
        {
            if (!Allowed(x, z, out float path) || path < (kind == Bush || kind == RootMat || kind == BigLeaf || kind == HangingRoot ? 5.5f : 3.7f)) return;
            if (WaterDistance(x, z) < waterMargin || Steepness(x, z) > 36) return;
            float scale = kind == BigLeaf ? Random.Range(0.35f, 0.9f) : kind == Reed ? Random.Range(0.4f, 1.05f) : kind == Clump ? Random.Range(0.3f, 0.75f) : kind == Bush ? Random.Range(0.3f, 1) :
                kind == Shrub ? Random.Range(0.45f, 1.7f) : kind == RootMat ? Random.Range(0.5f, 0.9f) : Random.Range(0.45f, 1.1f);
            float room = Room[kind] * scale;
            if (!Fits(x, z, room) || !OpenGround(x, z)) return;
            Add(kind, x, z, scale * (kind == Reed ? Random.Range(0.35f, 0.6f) : Random.Range(0.85f, 1.2f)), scale * Random.Range(0.75f, 1.2f), room);
        }

        // ---------------------------------------------------------------- where things may stand

        /// Rules for everything that grows wild. The walls keep an uneven strip free of trees.
        static bool Allowed(float x, float z, out float path)
        {
            path = 0;
            if (EdgeDistance(x, z) < 8) return false;
            path = PathDistance(x, z, out _);
            if (path < 3.6f) return false;
            float strip = 6 + 9 * Noise(x, z, 0.04f, 880);
            if (Inside(x, z, Village, 220) && VillageDistance(x, z) < strip || Inside(x, z, Castle, 220) && CastleDistance(x, z) < strip + 4) return false;
            return !Kit.InClearing(x, z);
        }

        static bool Inside(float x, float z, Vector2 centre, float half) => Mathf.Abs(x - centre.x) < half && Mathf.Abs(z - centre.y) < half;
        static float Steepness(float x, float z) => ground.terrainData.GetSteepness(x / Size.x, z / Size.z);

        /// True on a crest; angle is the direction it runs in.
        static bool Ridge(float x, float z, out float angle)
        {
            float here = Kit.GroundAt(x, z), highest = float.MinValue, lowest = float.MaxValue;
            angle = 0;
            for (int i = 0; i < 8; i++)
            {
                float a = (i + Random.value) * Mathf.PI / 8, dx = Mathf.Cos(a) * 14, dz = Mathf.Sin(a) * 14, mean = (Kit.GroundAt(x + dx, z + dz) + Kit.GroundAt(x - dx, z - dz)) / 2;
                if (mean > highest) { highest = mean; angle = a; }
                lowest = Mathf.Min(lowest, mean);
            }
            return here - lowest > 2.6f && here - highest < 1.6f;
        }

        static bool Fits(float x, float z, float room)
        {
            int reach = Mathf.CeilToInt((room + WidestRoom) / HashCell), hx = (int)(x / HashCell), hz = (int)(z / HashCell);
            for (int cz = Mathf.Max(0, hz - reach); cz <= Mathf.Min(hashSize - 1, hz + reach); cz++)
                for (int cx = Mathf.Max(0, hx - reach); cx <= Mathf.Min(hashSize - 1, hx + reach); cx++)
                {
                    var list = taken[cz * hashSize + cx];
                    if (list == null) continue;
                    foreach (var t in list)
                    {
                        float dx = t.x - x, dz = t.y - z, gap = t.z + room;
                        if (dx * dx + dz * dz < gap * gap) return false;
                    }
                }
            return true;
        }

        static void Take(float x, float z, float room)
        {
            int i = Mathf.Clamp((int)(z / HashCell), 0, hashSize - 1) * hashSize + Mathf.Clamp((int)(x / HashCell), 0, hashSize - 1);
            (taken[i] ?? (taken[i] = new List<Vector3>())).Add(new Vector3(x, z, room));
        }

        static void Add(int kind, float x, float z, float width, float height, float room)
        {
            Take(x, z, room);
            planted.Add(new TreeInstance
            {
                prototypeIndex = kind,
                position = new Vector3(x / Size.x, 0, z / Size.z),
                widthScale = width,
                heightScale = height,
                rotation = Random.Range(0, Mathf.PI * 2),
                color = Color.white,
                lightmapColor = Color.white
            });
        }

        static int Pick((int kind, float share)[] mix)
        {
            float roll = Random.value;
            foreach (var m in mix) if ((roll -= m.share) < 0) return m.kind;
            return mix[0].kind;
        }

        static float Gauss() => Mathf.Sqrt(-2 * Mathf.Log(1 - Random.value * 0.9999f)) * Mathf.Cos(Random.value * Mathf.PI * 2);

        /// False when a building, rock or prop stands on this spot.
        static bool OpenGround(float x, float z) =>
            !Physics.Raycast(new Vector3(x, Size.y, z), Vector3.down, out var hit, Size.y * 2, ~0, QueryTriggerInteraction.Ignore) || hit.collider is TerrainCollider;

        static bool OpenAround(float x, float z)
        {
            for (int i = 0; i < 8; i++)
            {
                var ring = Quaternion.Euler(0, i * 45, 0) * Vector3.forward;
                if (!OpenGround(x + ring.x * 3.5f, z + ring.z * 3.5f) || !OpenGround(x + ring.x * 1.7f, z + ring.z * 1.7f)) return false;
            }
            return OpenGround(x, z);
        }

        static GameObject CollisionOnly(GameObject model)
        {
            var go = new GameObject(model.name + "_Collision");
            var dot = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Object.DestroyImmediate(dot.GetComponent<Collider>());
            dot.transform.SetParent(go.transform, false);
            dot.transform.localScale = Vector3.one * 0.001f;
            var renderer = dot.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = model.GetComponentInChildren<MeshRenderer>().sharedMaterial;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            var group = go.AddComponent<LODGroup>();
            group.SetLODs(new[] { new LOD(0.99f, new Renderer[] { renderer }) });
            group.RecalculateBounds();
            if (model.TryGetComponent<CapsuleCollider>(out var from))
            {
                var capsule = go.AddComponent<CapsuleCollider>();
                capsule.radius = from.radius;
                capsule.height = from.height;
                capsule.center = from.center;
            }
            var prefab = PrefabUtility.SaveAsPrefabAsset(go, Kit.Generated + "/Prefabs/" + go.name + ".prefab");
            Object.DestroyImmediate(go);
            return prefab;
        }

        /// A cheaper copy of a pack plant: instanced material, simple trunk collider, earlier LOD switches.
        static GameObject TreePrefab(string path, float colliderRadius, float colliderHeight, float cull)
        {
            var go = new GameObject(System.IO.Path.GetFileName(path).Replace("_PRE", ""));
            Kit.Put(Nature + path, go.transform, Vector3.zero);
            foreach (var c in go.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(c);
            // Terrain trees need the LODGroup on the root; the pack keeps it on a child.
            var packGroup = go.GetComponentInChildren<LODGroup>();
            if (packGroup == null) throw new System.InvalidOperationException(path + " has no LODGroup");
            var lods = packGroup.GetLODs();
            Object.DestroyImmediate(packGroup);
            var group = go.AddComponent<LODGroup>();
            float[] switches = { 0.45f, 0.18f, cull };
            for (int i = 0; i < lods.Length; i++)
            {
                lods[i].screenRelativeTransitionHeight = switches[Mathf.Min(i, 2)];
                foreach (var r in lods[i].renderers)
                {
                    r.sharedMaterials = r.sharedMaterials.Select(Kit.InstancedCopy).ToArray();
                    r.shadowCastingMode = i < 2 && colliderHeight > 3 ? ShadowCastingMode.On : ShadowCastingMode.Off;
                    r.lightProbeUsage = LightProbeUsage.Off;
                    r.reflectionProbeUsage = ReflectionProbeUsage.Off;
                }
            }
            group.SetLODs(lods);
            group.RecalculateBounds();
            if (colliderRadius > 0)
            {
                var capsule = go.AddComponent<CapsuleCollider>();
                capsule.radius = colliderRadius;
                capsule.height = colliderHeight;
                capsule.center = Vector3.up * (colliderHeight / 2 - 0.3f);
            }
            var prefab = PrefabUtility.SaveAsPrefabAsset(go, Kit.Generated + "/Prefabs/" + go.name + ".prefab");
            Object.DestroyImmediate(go);
            return prefab;
        }

        // ---------------------------------------------------------------- fallen trees and stumps

        static void BuildFallenTrees(Transform parent)
        {
            var group = Kit.Group("Fallen Trees", parent);
            // All of them lie along local z, centred on the origin.
            var trunk = Kit.Module("Forest_Trunk", root => Kit.Put("Miscellaneous/tree", root, Vector3.zero, 90));
            var mossy = Kit.Module("Forest_MossyTrunk", root =>
            {
                Kit.Put("Miscellaneous/half_tree.001", root, Vector3.zero);
                PutNature("EA_Swamp_Grass_02b_PRE", root, new Vector3(0, 0.22f, 2.4f), Quaternion.Euler(0, 80, 0), 0.55f);
                PutNature("EA_Swamp_Grass_02b_PRE", root, new Vector3(0.1f, 0.2f, -3.3f), Quaternion.Euler(0, 105, 0), 0.4f);
            });
            var split = Kit.Module("Forest_SplitTrunk", root =>
            {
                Kit.Put("Miscellaneous/half_tree", root, new Vector3(0, 0, 0.4f), 4);
                Kit.Put("Miscellaneous/half_tree", root, new Vector3(0.5f, -0.05f, 4.9f), -9, 0.7f);
            });
            var stump = Kit.Module("Forest_Stump", root => Kit.Put("Miscellaneous/trunk", root, Vector3.zero));
            // Whole trees torn down by a storm: one still green, one long dead.
            var green = Kit.Module("Forest_WindfallGreen", root => PutNature("Trees/EA_Environment_Nature_Tree_3c_PRE", root, new Vector3(0, 0.35f, -8), Quaternion.Euler(79, 0, 0), 0.95f));
            var dead = Kit.Module("Forest_WindfallDead", root => PutNature("Trees/EA_Nature_Tree_12d_PRE", root, new Vector3(3, 0.7f, -5), Quaternion.Euler(88, 0, 0), 1));

            // Trunks reaching into the path from one side; the other side stays free.
            int done = 0;
            for (int tries = 0; tries < 600 && done < 6; tries++)
            {
                int i = Random.Range(first + 10, last - 10);
                if (PathHalfWidth(i) < 2.35f) continue;
                var dir = PathDirection(i);
                var side = new Vector2(dir.y, -dir.x) * (Random.value < 0.5f ? 1 : -1);
                var axis = Rotate(side, Random.Range(-38, 38f));
                var model = Random.value < 0.6f ? trunk : mossy;
                float half = model == trunk ? 4.9f : 6, scale = Random.Range(0.75f, 1.05f);
                if (!Lay(group, model, Route[i] + side * 2.85f + axis * (half * scale), axis, half * scale, scale, 0.42f, 2.75f, 0.9f)) continue;
                var foot = Route[i] + side * 2.85f + axis * (half * scale * 2 + Random.Range(1.1f, 2.2f));
                Stump(group, stump, foot);
                bare.Add(new Vector3(foot.x, foot.y, Random.Range(4, 8f)));
                done++;
            }

            // Others anywhere in the woods, each in the gap it tore.
            done = 0;
            for (int tries = 0; tries < 900 && done < 13; tries++)
            {
                var p = Route[Random.Range(first, last + 1)] + Random.insideUnitCircle.normalized * Random.Range(6, 42f);
                float roll = Random.value, scale = Random.Range(0.8f, 1.25f), angle = Random.Range(0, 360f);
                var model = roll < 0.22f ? green : roll < 0.42f ? dead : roll < 0.62f ? trunk : roll < 0.82f ? mossy : split;
                bool whole = model == green || model == dead;
                float half = model == green ? 8.2f : model == trunk ? 4.9f : model == dead ? 5.2f : model == split ? 5.2f : 6;
                if (whole && (PathDistance(p.x, p.y, out _) < 16 || Steepness(p.x, p.y) > 14)) continue;
                if (!Lay(group, model, p, Rotate(Vector2.up, angle), half * scale, scale, whole ? 0 : 0.4f, 3.4f, whole ? 1.1f : 0.8f)) continue;
                bare.Add(new Vector3(p.x, p.y, whole ? 9 : Random.Range(3.5f, 7)));
                done++;
            }

            // Natural bridges over the streams, away from the path.
            done = 0;
            for (int tries = 0; tries < 900 && done < 4; tries++)
            {
                var river = Rivers[Random.Range(0, Rivers.Length)];
                int i = Random.Range(3, river.Points.Length - 3);
                if (river.HalfWidths[i] > 5.8f || river.Falls.Any(f => Mathf.Abs(f - i) < 5)) continue;
                var centre = new Vector2(river.Points[i].x, river.Points[i].z);
                float path = PathDistance(centre.x, centre.y, out _), scale = (river.HalfWidths[i] * 1.3f + 1.4f) / 6;
                if (path < 14 || path > 75 || EdgeDistance(centre.x, centre.y) < 30 || Kit.InClearing(centre.x, centre.y)) continue;
                Vector3 flow = river.Points[i + 1] - river.Points[i - 1];
                var axis = Rotate(new Vector2(-flow.z, flow.x).normalized, Random.Range(-9, 9f));
                if (Lay(group, mossy, centre, axis, 6 * scale, scale, 0.3f, 8, 99)) done++;
            }

            done = 0;
            for (int tries = 0; tries < 300 && done < 9; tries++)
            {
                var p = Route[Random.Range(first, last + 1)] + Random.insideUnitCircle.normalized * Random.Range(4.5f, 24);
                if (Stump(group, stump, p)) done++;
            }
        }

        /// Lays a trunk so that it rests on the ground along its whole length. False if it does not fit there.
        static bool Lay(Transform group, GameObject model, Vector2 centre, Vector2 axis, float half, float scale, float lift, float pathMargin, float mostAir)
        {
            bool bridge = mostAir > 50;
            Vector2 a = centre - axis * half, b = centre + axis * half;
            float ha = Kit.GroundAt(a.x, a.y), hb = Kit.GroundAt(b.x, b.y), raise = 0, air = 0;
            if (Mathf.Abs(ha - hb) > half * (bridge ? 0.25f : 0.8f)) return false;
            for (int s = 0; s <= 8; s++)
            {
                var p = Vector2.Lerp(a, b, s / 8f);
                float gap = Mathf.Lerp(ha, hb, s / 8f) - Kit.GroundAt(p.x, p.y);
                raise = Mathf.Max(raise, -gap);
                air = Mathf.Max(air, gap);
                if (PathDistance(p.x, p.y, out _) < pathMargin || EdgeDistance(p.x, p.y) < 10 || Kit.InClearing(p.x, p.y) || !bridge && WaterDistance(p.x, p.y) < 1) return false;
                if (VillageDistance(p.x, p.y) < 7 || CastleDistance(p.x, p.y) < 10 || !Fits(p.x, p.y, 0.7f)) return false;
                if (!bridge && !OpenGround(p.x, p.y)) return false;
            }
            if (raise + air > mostAir || raise > 0.9f) return false;
            var position = new Vector3(centre.x, (ha + hb) / 2 + raise * 0.8f + lift * scale, centre.y);
            var log = Kit.Place(model, group, position, 0, scale);
            log.rotation = Quaternion.LookRotation(new Vector3(b.x - a.x, hb - ha, b.y - a.y));
            for (float t = -half; t <= half; t += 1.5f) Take(centre.x + axis.x * t, centre.y + axis.y * t, 0.8f);
            return true;
        }

        static bool Stump(Transform group, GameObject stump, Vector2 p)
        {
            if (!Allowed(p.x, p.y, out _) || WaterDistance(p.x, p.y) < 1.5f || Steepness(p.x, p.y) > 25 || !Fits(p.x, p.y, 0.8f) || !OpenGround(p.x, p.y)) return false;
            Kit.Place(stump, group, new Vector3(p.x, Kit.GroundAt(p.x, p.y) - 0.2f, p.y), Random.Range(0, 360f), Random.Range(0.75f, 1.5f))
                .Rotate(Random.Range(-7, 7f), 0, Random.Range(-7, 7f));
            Take(p.x, p.y, 0.8f);
            return true;
        }

        static Vector2 Rotate(Vector2 v, float degrees)
        {
            float a = degrees * Mathf.Deg2Rad;
            return new Vector2(v.x * Mathf.Cos(a) - v.y * Mathf.Sin(a), v.x * Mathf.Sin(a) + v.y * Mathf.Cos(a));
        }

        /// A piece of the nature pack with only its most detailed version, ready to be merged.
        static void PutNature(string piece, Transform root, Vector3 position, Quaternion rotation, float scale)
        {
            var t = Kit.Put(Nature + piece, root, position, 0, scale);
            t.rotation = rotation;
            var lods = t.GetComponentInChildren<LODGroup>().GetLODs();
            foreach (var r in lods.Skip(1).SelectMany(l => l.renderers))
                if (r != null && !lods[0].renderers.Contains(r)) Object.DestroyImmediate(r.GetComponent<MeshFilter>());
        }

        // ---------------------------------------------------------------- lamps

        /// Lights that lead through the fog. The gaps differ, but the glow of the next one is nearly always just in sight.
        static void BuildLamps(Transform parent)
        {
            var group = Kit.Group("Path Lamps", parent);
            var wood = Kit.Load("Fences/big_fence").GetComponentInChildren<MeshRenderer>().sharedMaterial;
            // A lantern left on a stump, and a fire basket on three poles.
            var stump = Kit.Module("Forest_StumpLantern", root =>
            {
                Kit.Put("Miscellaneous/trunk", root, Vector3.down * 0.15f);
                Box(root, wood, new Vector3(0.05f, 0.74f, 0), new Vector3(0.26f, 0.05f, 0.26f), Quaternion.identity);
                Box(root, wood, new Vector3(0.05f, 1.12f, 0), new Vector3(0.28f, 0.06f, 0.28f), Quaternion.identity);
                foreach (float x in new[] { -0.1f, 0.1f })
                    foreach (float z in new[] { -0.1f, 0.1f }) Box(root, wood, new Vector3(0.05f + x, 0.93f, z), new Vector3(0.03f, 0.36f, 0.03f), Quaternion.identity);
                Kit.Flame(root, new Vector3(0.05f, 0.9f, 0), 0.15f);
            }, true, 0.02f);
            var brazier = Kit.Module("Forest_Brazier", root =>
            {
                for (int i = 0; i < 3; i++)
                {
                    var turn = Quaternion.Euler(0, i * 120 + 20, 0);
                    Box(root, wood, turn * new Vector3(0, 0.62f, 0.16f), new Vector3(0.09f, 1.5f, 0.09f), turn * Quaternion.Euler(-14, 0, 0));
                    Box(root, wood, turn * new Vector3(0, 1.22f, 0.24f), new Vector3(0.5f, 0.22f, 0.05f), turn * Quaternion.Euler(18, 0, 0));
                }
                Kit.Flame(root, new Vector3(0, 1.42f, 0), 0.34f);
            }, true, 0.02f);

            var others = Kit.Lights.Where(l => l != null && l.range > 8).Select(l => new Vector2(l.transform.position.x, l.transform.position.z)).ToList();
            float metres = Vector2.Distance(Route[first], Route[first + 1]);
            int lamps = 0;
            for (float at = first + 4; at < last - 3;)
            {
                int wanted = (int)at;
                bool placed = false;
                // Some other light already shows the way here.
                if (others.Any(o => Vector2.Distance(o, Route[wanted]) < 11)) placed = true;
                for (int tries = 0; tries < 90 && !placed; tries++)
                {
                    int i = Mathf.Clamp(wanted + Mathf.RoundToInt(Random.Range(-1, 1f) * (2 + tries * 0.12f)), first, last);
                    var dir = PathDirection(i);
                    var side = new Vector2(dir.y, -dir.x) * (Random.value < 0.5f ? 1 : -1);
                    bool hard = tries > 45; // a tight spot: take what there is
                    var p = Route[i] + side * Random.Range(2.9f, hard ? 7.5f : 4.3f);
                    if (PathDistance(p.x, p.y, out _) < 2.8f || WaterDistance(p.x, p.y) < 1.5f || Steepness(p.x, p.y) > (hard ? 45 : 32) || !OpenGround(p.x, p.y)) continue;
                    if (Bridges.Any(b => Mathf.Abs(b.RouteIndex - i) < b.HalfSpan / 2 + 3)) continue;
                    if (Physics.CheckSphere(new Vector3(p.x, Kit.GroundAt(p.x, p.y) + 1.6f, p.y), hard ? 0.5f : 0.8f, ~0, QueryTriggerInteraction.Ignore)) continue;
                    var foot = new Vector3(p.x, Kit.GroundAt(p.x, p.y), p.y);
                    float yaw = Mathf.Atan2(-side.x, -side.y) * Mathf.Rad2Deg - 90 + Random.Range(-28, 28f), kind = Random.value;
                    if (kind < 0.58f) Kit.Lamp(group, foot + Vector3.down * 0.1f, yaw).Rotate(Random.Range(-5, 5f), 0, Random.Range(-6, 3f)); // old posts no longer stand straight
                    else
                    {
                        bool low = kind < 0.8f;
                        var t = Kit.Place(low ? stump : brazier, group, foot, yaw, Random.Range(0.9f, 1.15f));
                        Kit.PointLight(t, foot + Vector3.up * (low ? 1.25f : 1.8f), low ? 14 : 19, low ? 15 : 26);
                    }
                    Take(p.x, p.y, 0.9f);
                    others.Add(p);
                    lamps++;
                    placed = true;
                }
                at += placed ? (Random.value < 0.15f ? Random.Range(9, 13f) : Random.Range(13, 19f)) * 2 / metres : 2;
            }

            // The longest stretch of path without any light, as a check.
            float dark = 0, longest = 0;
            for (int i = first; i < last; i++)
            {
                dark = others.Any(o => Vector2.Distance(o, Route[i]) < 12) ? 0 : dark + Vector2.Distance(Route[i], Route[i + 1]);
                longest = Mathf.Max(longest, dark);
            }
            Debug.Log("Path lamps: " + lamps + ", longest dark stretch " + longest.ToString("0") + " m");
        }

        static void Box(Transform parent, Material material, Vector3 at, Vector3 size, Quaternion turn)
        {
            var box = GameObject.CreatePrimitive(PrimitiveType.Cube).transform;
            Object.DestroyImmediate(box.GetComponent<Collider>());
            box.SetParent(parent, false);
            box.localPosition = at;
            box.localRotation = turn;
            box.localScale = size;
            box.GetComponent<MeshRenderer>().sharedMaterial = material;
        }

        // ---------------------------------------------------------------- undergrowth

        static readonly string[] Undergrowth = { "Grass_A", "GrassDry_C", "Fern_A", "Fern_C", "Bush_A", "Bush_B", "Plant_B" };
        /// Chance per square metre of each plant above, in the thick of a patch.
        static readonly Dictionary<Biome, float[]> Cover = new Dictionary<Biome, float[]>
        {
            [Biome.Broadleaf] = new[] { 0.62f, 0.02f, 0.26f, 0.24f, 0.09f, 0.06f, 0.05f },
            [Biome.Pine] = new[] { 0.2f, 0.06f, 0.42f, 0.3f, 0.03f, 0, 0 },
            [Biome.Dead] = new[] { 0.07f, 0.5f, 0.02f, 0.07f, 0, 0.04f, 0 },
            [Biome.Swamp] = new[] { 0.55f, 0.16f, 0.08f, 0.42f, 0.03f, 0.06f, 0.24f },
            [Biome.Meadow] = new[] { 0.92f, 0.38f, 0.04f, 0.05f, 0.05f, 0.07f, 0.2f },
            [Biome.Rocky] = new[] { 0.26f, 0.28f, 0.05f, 0.12f, 0.05f, 0.08f, 0 }
        };

        static void BuildUndergrowth(Terrain terrain)
        {
            var data = terrain.terrainData;
            data.SetDetailScatterMode(DetailScatterMode.InstanceCountMode);
            data.detailPrototypes = Undergrowth.Select(n => new DetailPrototype
            {
                prototype = PlantPrefab(n),
                usePrototypeMesh = true,
                useInstancing = true,
                renderMode = DetailRenderMode.VertexLit,
                healthyColor = Color.white,
                dryColor = Color.white,
                minWidth = n == "Grass_A" ? 1.3f : 0.8f, maxWidth = n == "Grass_A" ? 2.5f : 1.9f,
                minHeight = n == "Grass_A" ? 1 : 0.7f, maxHeight = n == "Grass_A" ? 2.1f : 1.8f,
                noiseSpread = 0.2f
            }).ToArray();

            int res = data.detailResolution, kinds = Undergrowth.Length, heightRes = data.heightmapResolution;
            var maps = Undergrowth.Select(_ => new int[res, res]).ToArray();
            var heights = data.GetHeights(0, 0, heightRes, heightRes);
            var walled = new bool[res, res]; // grass inside the walls: still has to be tested for buildings
            Parallel.For(0, res, iz =>
            {
                var random = new System.Random(iz * 7919 + 13);
                float Roll() => (float)random.NextDouble();
                for (int ix = 0; ix < res; ix++)
                {
                    float x = (ix + 0.5f) * Size.x / res, z = (iz + 0.5f) * Size.z / res;
                    if (EdgeDistance(x, z) < 8) continue;
                    float path = PathDistance(x, z, out _);
                    float village = Inside(x, z, Village, 190) ? VillageDistance(x, z) : 99, castle = Inside(x, z, Castle, 170) ? CastleDistance(x, z) : 99;
                    if (village < 1 || castle < 1)
                    {
                        if (path < 3.8f || village < 1 && (LaneDistance(x, z) < 2.8f || Vector2.Distance(new Vector2(x, z), Village) < 21)) continue;
                        float tufts = Smooth(0.42f, 0.66f, Noise(x, z, 0.08f, 900));
                        if (Roll() > tufts * (village < 1 ? 0.42f : 0.2f)) continue;
                        walled[iz, ix] = true;
                        maps[Roll() < 0.86f ? 0 : Roll() < 0.6f ? 1 : 4][iz, ix] = 1;
                        continue;
                    }
                    if (path < 2.9f || path > 48 || Kit.InClearing(x, z, 2) || WaterDistance(x, z) < 0.8f) continue;
                    // Grass creeps onto the edge of the trodden path here and there.
                    if (path < 3.8f && Noise(x, z, 0.15f, 905) < 0.56f) continue;
                    int hx = Mathf.Clamp((int)(x / Size.x * (heightRes - 1)), 1, heightRes - 2), hz = Mathf.Clamp((int)(z / Size.z * (heightRes - 1)), 1, heightRes - 2);
                    float sx = heights[hz, hx + 1] - heights[hz, hx - 1], sz = heights[hz + 1, hx] - heights[hz - 1, hx];
                    float slope = Mathf.Sqrt(sx * sx + sz * sz) * Size.y / (2 * Size.x / (heightRes - 1));
                    if (slope > 0.85f) continue; // bare rock

                    float gaps = Smooth(0.2f, 0.4f, Noise(x, z, 0.033f, 910)) * Smooth(0.2f, 0.42f, Noise(x, z, 0.13f, 915));
                    float fade = gaps * (1 - 0.6f * Smooth(24, 48, path));
                    if (fade < 0.02f) continue;
                    var cover = Cover[BiomeAt(x, z)];
                    for (int k = 0; k < kinds; k++)
                    {
                        if (cover[k] <= 0 || k > 1 && path < 3.8f) continue;
                        // Each kind has its own patches.
                        float patch = k == 0 ? 1 : Smooth(0.4f, 0.58f, Noise(x, z, 0.06f + 0.017f * k, 920 + k * 17));
                        if (Roll() < cover[k] * 1.35f * patch * fade) maps[k][iz, ix] = 1;
                    }
                }
            });
            for (int iz = 0; iz < res; iz++)
                for (int ix = 0; ix < res; ix++)
                    if (walled[iz, ix] && !OpenGround((ix + 0.5f) * Size.x / res, (iz + 0.5f) * Size.z / res))
                        foreach (var map in maps) map[iz, ix] = 0;
            for (int i = 0; i < maps.Length; i++) data.SetDetailLayer(0, 0, i, maps[i]);
        }

        static GameObject PlantPrefab(string name)
        {
            var go = Object.Instantiate(Kit.Load(Plants + name));
            go.name = name;
            foreach (var r in go.GetComponentsInChildren<Renderer>())
            {
                r.sharedMaterials = r.sharedMaterials.Select(Kit.InstancedCopy).ToArray();
                r.shadowCastingMode = ShadowCastingMode.Off;
            }
            var prefab = PrefabUtility.SaveAsPrefabAsset(go, Kit.Generated + "/Prefabs/" + name + ".prefab");
            Object.DestroyImmediate(go);
            return prefab;
        }
    }
}
