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
        const string Plants = "Assets/TerrainSampleAssets/Prefabs/", Mounds = "../Halloween/Ground/";

        // Everything the terrain can plant, in prototype order.
        const int Oak = 0, Tall = 1, Lush = 2, Twisted = 3, Skeleton = 4, BigLeaf = 5, Leaf = 6, Bush = 7, RootMat = 8, Clump = 9, Reed = 10, Stubs = 11, Shrub = 12, ReedRow = 13, HangingRoot = 14, Fruit = 15,
            Ivy = 16, Branch = 17, Stones = 18, Litter = 19, LitterB = 20, MudRow = 21, Hump = 22, HumpB = 23, RootDirt = 24, BigRoot = 25, ArchRoot = 26, Snag = 27, SnagB = 28;
        static readonly float[] Lean = { 6, 5, 6, 11, 9, 0, 0, 0, 0, 0, 7, 0, 0, 0, 8, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 10, 15 };
        /// Room each plant keeps to its neighbours, in metres at scale 1.
        static readonly float[] Room = { 1.5f, 1.4f, 1.7f, 1.6f, 3.4f, 1.6f, 0.9f, 1.3f, 2, 0.9f, 0.22f, 0.6f, 0.45f, 0.7f, 1.7f, 1.2f, 0.2f, 1, 1.5f, 0.9f, 0.9f, 0.9f, 1.2f, 1.3f, 2.2f, 3.2f, 2.4f, 0.9f, 1 };

        // (kind, share) for each biome. Lush, Skeleton and all the roots are heavy models, so they stay rare.
        static readonly Dictionary<Biome, (int kind, float share)[]> TreeMix = new Dictionary<Biome, (int, float)[]>
        {
            [Biome.Broadleaf] = new[] { (Oak, 0.6f), (Tall, 0.22f), (Lush, 0.1f), (Twisted, 0.05f), (Snag, 0.03f) },
            [Biome.Pine] = new[] { (Tall, 0.87f), (Oak, 0.05f), (Snag, 0.05f), (SnagB, 0.03f) },
            [Biome.Dead] = new[] { (Twisted, 0.62f), (Snag, 0.14f), (SnagB, 0.12f), (Tall, 0.07f), (Skeleton, 0.05f) },
            [Biome.Swamp] = new[] { (Twisted, 0.42f), (Oak, 0.28f), (Tall, 0.12f), (Lush, 0.06f), (SnagB, 0.09f), (Skeleton, 0.03f) },
            [Biome.Meadow] = new[] { (Oak, 0.5f), (Lush, 0.24f), (Tall, 0.14f), (Twisted, 0.08f), (Snag, 0.04f) },
            [Biome.Rocky] = new[] { (Tall, 0.46f), (Twisted, 0.3f), (Oak, 0.18f), (SnagB, 0.05f), (Skeleton, 0.01f) },
            [Biome.Thicket] = new[] { (Oak, 0.4f), (Lush, 0.19f), (Tall, 0.23f), (Twisted, 0.16f), (SnagB, 0.02f) },
            [Biome.Burnt] = new[] { (Snag, 0.38f), (SnagB, 0.27f), (Twisted, 0.29f), (Skeleton, 0.06f) },
            [Biome.Graves] = new[] { (Twisted, 0.52f), (Tall, 0.2f), (Oak, 0.12f), (Snag, 0.09f), (Skeleton, 0.07f) },
            [Biome.Ruined] = new[] { (Oak, 0.4f), (Twisted, 0.28f), (Lush, 0.13f), (Tall, 0.15f), (Snag, 0.04f) }
        };
        static readonly Dictionary<Biome, (int kind, float share)[]> PlantMix = new Dictionary<Biome, (int, float)[]>
        {
            [Biome.Broadleaf] = new[] { (Shrub, 0.42f), (Leaf, 0.03f), (Bush, 0.15f), (BigLeaf, 0.12f), (Stubs, 0.08f), (Litter, 0.1f), (Branch, 0.07f), (HumpB, 0.03f) },
            [Biome.Pine] = new[] { (Stubs, 0.3f), (Shrub, 0.36f), (Branch, 0.12f), (Litter, 0.09f), (Stones, 0.05f), (Hump, 0.05f), (Bush, 0.03f) },
            [Biome.Dead] = new[] { (Stubs, 0.32f), (Shrub, 0.18f), (Branch, 0.16f), (Hump, 0.13f), (HumpB, 0.09f), (RootDirt, 0.04f), (RootMat, 0.05f), (ArchRoot, 0.03f) },
            [Biome.Swamp] = new[] { (Reed, 0.36f), (Clump, 0.2f), (BigLeaf, 0.13f), (MudRow, 0.1f), (ReedRow, 0.08f), (Branch, 0.05f), (HangingRoot, 0.03f), (ArchRoot, 0.03f), (Fruit, 0.02f) },
            [Biome.Meadow] = new[] { (Shrub, 0.62f), (Bush, 0.22f), (Leaf, 0.03f), (LitterB, 0.08f), (Stones, 0.05f) },
            [Biome.Rocky] = new[] { (Shrub, 0.4f), (Stones, 0.24f), (Bush, 0.1f), (Stubs, 0.1f), (LitterB, 0.12f), (Leaf, 0.04f) },
            [Biome.Thicket] = new[] { (Shrub, 0.22f), (BigLeaf, 0.24f), (Bush, 0.2f), (Clump, 0.08f), (Branch, 0.08f), (Leaf, 0.05f), (Litter, 0.05f), (BigRoot, 0.02f), (ArchRoot, 0.03f), (Fruit, 0.03f) },
            [Biome.Burnt] = new[] { (Stubs, 0.5f), (Hump, 0.18f), (Branch, 0.18f), (LitterB, 0.1f), (RootDirt, 0.04f) },
            [Biome.Graves] = new[] { (Shrub, 0.24f), (HumpB, 0.22f), (Hump, 0.15f), (Stubs, 0.18f), (Branch, 0.09f), (Litter, 0.08f), (RootMat, 0.04f) },
            [Biome.Ruined] = new[] { (Stones, 0.24f), (Shrub, 0.28f), (LitterB, 0.15f), (Bush, 0.12f), (BigLeaf, 0.08f), (Clump, 0.05f), (Branch, 0.05f), (BigRoot, 0.03f) }
        };
        /// Two colours of leaves and bark for each biome; one patch has the one, the next the other.
        static readonly Dictionary<Biome, (Color, Color)> Shades = new Dictionary<Biome, (Color, Color)>
        {
            [Biome.Broadleaf] = (new Color(1, 1, 1), new Color(1.35f, 0.9f, 0.5f)), [Biome.Pine] = (new Color(0.55f, 0.78f, 0.84f), new Color(0.75f, 0.9f, 0.72f)),
            [Biome.Dead] = (new Color(1.2f, 1, 0.88f), new Color(0.7f, 0.6f, 0.58f)), [Biome.Swamp] = (new Color(0.55f, 0.8f, 0.45f), new Color(0.85f, 0.92f, 0.42f)),
            [Biome.Meadow] = (new Color(1.35f, 1.05f, 0.45f), new Color(1.4f, 0.72f, 0.4f)), [Biome.Rocky] = (new Color(0.88f, 1, 1.15f), new Color(1, 1, 1)),
            [Biome.Thicket] = (new Color(0.6f, 1.08f, 0.5f), new Color(0.82f, 1.12f, 0.48f)), [Biome.Burnt] = (new Color(0.24f, 0.22f, 0.22f), new Color(0.42f, 0.33f, 0.29f)),
            [Biome.Graves] = (new Color(0.92f, 0.82f, 1.12f), new Color(1.38f, 1.32f, 1.36f)), [Biome.Ruined] = (new Color(0.78f, 1.08f, 0.95f), new Color(1.05f, 0.95f, 0.78f))
        };
        /// How big trees grow, compared with the usual, and how thick the forest is.
        static readonly Dictionary<Biome, (float size, float crowd)> Growth = new Dictionary<Biome, (float, float)>
        {
            [Biome.Broadleaf] = (1, 1), [Biome.Pine] = (1.16f, 1.15f), [Biome.Dead] = (0.85f, 0.9f), [Biome.Swamp] = (0.86f, 0.9f), [Biome.Meadow] = (0.95f, 0.42f),
            [Biome.Rocky] = (0.9f, 0.85f), [Biome.Thicket] = (1.12f, 1.55f), [Biome.Burnt] = (0.9f, 0.75f), [Biome.Graves] = (0.92f, 0.6f), [Biome.Ruined] = (1.05f, 0.75f)
        };

        static Terrain ground;
        static List<TreeInstance> planted;
        static List<Vector3> bare;      // Circles (x, z, radius) where the canopy is open: under giants and where trees fell.
        const float HashCell = 4, WidestRoom = 3.6f;
        static List<Vector3>[] taken;   // Spatial hash of x, z, room.
        static int hashSize;

        public static void Build(Terrain terrain, Transform parent)
        {
            Random.InitState(90417);
            ground = terrain;
            planted = new List<TreeInstance>(70000);
            bare = new List<Vector3>();
            hashSize = Mathf.CeilToInt(Size.x / HashCell);
            taken = new List<Vector3>[hashSize * hashSize];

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
                TreePrefab("EA_Swamp_LeafFruits_01a_PRE", 0, 0, 0.06f),
                TreePrefab("EA_Nature_Ivy_01a_PRE", 0, 0, 0.06f, 5.4f),
                TreePrefab("EA_Swamp_Grass_02b_PRE", 0, 0, 0.05f),
                TreePrefab("EA_Swamp_Stones_02a_PRE", 0, 0, 0.05f),
                TreePrefab("EA_Swamp_Grass_04a_PRE", 0, 0, 0.05f),
                TreePrefab("EA_Swamp_Grass_04c_PRE", 0, 0, 0.05f),
                TreePrefab("EA_Swamp_Grass_Mud_01i_PRE", 0, 0, 0.05f),
                TreePrefab(Mounds + "EA_Swamp_Grass_Hill_Dead_01a_PRE", 0, 0, 0.05f),
                TreePrefab(Mounds + "EA_Swamp_Grass_Hill_Dead_01c_PRE", 0, 0, 0.05f),
                TreePrefab(Mounds + "EA_Swamp_Dirt_Root_Half_04b_PRE", 0, 0, 0.08f),
                TreePrefab("EA_Nature_Tree_Root_1b_PRE", 0, 0, 0.08f),
                TreePrefab("EA_Swamp_Root_04d_PRE", 0, 0, 0.08f),
                SnagPrefab("Snag_Tall", 5.6f, 0.36f, 4),
                SnagPrefab("Snag_Broken", 5.1f, 0.5f, 11)
            };
            // ForestRenderer draws these; the terrain itself only gets invisible stand-ins with the same collision.
            terrain.terrainData.treePrototypes = prefabs.Select(p => new TreePrototype { prefab = CollisionOnly(p) }).ToArray();
            terrain.terrainData.RefreshPrototypes();

            PlantInsideWalls();
            PlantGiants(More(75));
            Grow(0, 45, More(17500));   // what the player walks through
            Understorey(More(4200));
            HangIvy(More(1500));
            Grow(45, 110, 15000);
            Grow(110, 2000, 3000); // nobody comes near enough to see them through the fog
            int trees = planted.Count;
            PlantShores(4200);
            GrowPlants(More(22000));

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
            return d * Growth[biome].crowd;
        }

        /// Families of trees: a parent somewhere, its children of mixed ages around it, never twice the same shape.
        static void Grow(float from, float to, int target)
        {
            target += planted.Count;
            for (int tries = 0; tries < 1500000 && planted.Count < target; tries++)
            {
                float x = Random.Range(8, Size.x - 8), z = Random.Range(8, Size.z - 8), path = PathDistance(x, z, out _);
                if (path < from || path >= to) continue;
                var biome = BiomeAt(x, z);
                float density = Density(x, z, biome) * (1 - 0.5f * Smooth(45, 110, path));
                bool ridge = Ridge(x, z, out float ridgeAngle);
                if (Random.value > (ridge ? Mathf.Max(0.5f, density) : density)) continue;

                int kind = Pick(TreeMix[biome]);
                bool slim = kind == Tall && (biome == Biome.Pine || biome == Biome.Rocky); // conifer-like shape
                float roll = Random.value, age = (roll < 0.22f ? Random.Range(0.42f, 0.7f) : roll < 0.78f ? Random.Range(0.8f, 1.12f) : Random.Range(1.12f, 1.42f)) * Growth[biome].size;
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

        /// The second storey: saplings and crooked little trees that fill the gaps between the big ones, so that the forest is a wall and not a park.
        static void Understorey(int target)
        {
            target += planted.Count;
            for (int tries = 0; tries < 600000 && planted.Count < target; tries++)
            {
                float reach = Random.value;
                var p = Route[AnyPoint()] + Random.insideUnitCircle.normalized * (4 + 30 * reach);
                var biome = BiomeAt(p.x, p.y);
                if (Random.value > Density(p.x, p.y, biome)) continue;
                int kind = Pick(TreeMix[biome]);
                if (kind == Skeleton || kind == Lush) kind = Oak;
                for (int i = Random.Range(1, 5); i > 0; i--)
                    TryTree(Random.value < 0.25f ? Twisted : kind, p.x + Gauss() * 2.2f, p.y + Gauss() * 2.2f, Random.Range(0.2f, 0.46f), false, 0.4f, true);
            }
        }

        /// Ivy and moss hang from the trees beside the road.
        static void HangIvy(int target)
        {
            int trees = planted.Count;
            target += trees;
            for (int tries = 0; tries < 300000 && planted.Count < target; tries++)
            {
                var tree = planted[Random.Range(0, trees)];
                if (tree.prototypeIndex > Skeleton || tree.heightScale < 0.75f) continue;
                var p = new Vector2(tree.position.x * Size.x, tree.position.z * Size.z);
                float path = PathDistance(p.x, p.y, out int i);
                if (path > 26 || path < 4) continue;
                var biome = BiomeAt(p.x, p.y);
                float share = biome == Biome.Thicket || biome == Biome.Swamp ? 1 : biome == Biome.Ruined || biome == Biome.Broadleaf ? 0.45f : biome == Biome.Dead || biome == Biome.Graves ? 0.2f : 0;
                if (Random.value > share || Steepness(p.x, p.y) > 14) continue;
                var at = p + (Random.value < 0.6f ? (Route[i] - p).normalized : Random.insideUnitCircle.normalized) * Random.Range(0.7f, 1.6f);
                float scale = Random.Range(0.75f, 1.15f);
                Add(Ivy, at.x, at.y, scale, scale * Random.Range(0.92f, 1.2f), 0.1f);
            }
        }

        /// Lone giants on bare ground, with saplings waiting around them.
        static void PlantGiants(int target)
        {
            for (int tries = 0, done = 0; tries < 12000 && done < target; tries++)
            {
                var p = Route[AnyPoint()] + Random.insideUnitCircle * 95;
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
            if (kind == Lush && scale > 1.2f && path < 4.5f || kind >= Snag && path < 4.4f) return false;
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
            for (int tries = 0; tries < 900000 && planted.Count < target; tries++)
            {
                float reach = Random.value;
                var p = Route[AnyPoint()] + Random.insideUnitCircle.normalized * (3 + 42 * reach * reach);
                if (Noise(p.x, p.y, 0.04f, 860) < Random.Range(0.2f, 0.5f)) continue; // a few gaps between the patches
                int kind = Pick(PlantMix[BiomeAt(p.x, p.y)]);
                bool heavy = kind == RootMat || kind == HangingRoot || kind == Fruit || kind >= RootDirt;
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
            if (!Allowed(x, z, out float path) || path < (kind == Bush || kind == RootMat || kind == BigLeaf || kind == HangingRoot || kind == RootDirt || kind == ArchRoot ? 5.5f : kind == BigRoot ? 9 : kind == Hump || kind == HumpB || kind == Stones ? 5 : 3.7f)) return;
            if (WaterDistance(x, z) < waterMargin || Steepness(x, z) > (kind >= Branch ? 22 : 36)) return;
            float scale = kind == BigLeaf ? Random.Range(0.35f, 0.9f) : kind == Reed ? Random.Range(0.4f, 1.05f) : kind == Clump ? Random.Range(0.3f, 0.75f) : kind == Bush ? Random.Range(0.3f, 1) :
                kind == Shrub ? Random.Range(0.45f, 1.7f) : kind == RootMat || kind == RootDirt ? Random.Range(0.5f, 0.9f) : kind == BigRoot || kind == ArchRoot ? Random.Range(0.4f, 0.75f) : kind == Branch ? Random.Range(0.5f, 1.4f) : Random.Range(0.45f, 1.1f);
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
            if (path < 3.6f || YardDistance(x, z) < -1.5f + 4 * Noise(x, z, 0.09f, 885)) return false;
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
            var shades = Shades[BiomeAt(x, z)];
            var shade = Noise(x, z, 0.028f, 960) < 0.5f ? shades.Item1 : shades.Item2;
            bool wild = VillageDistance(x, z) > 0 && CastleDistance(x, z) > 0;
            planted.Add(new TreeInstance
            {
                prototypeIndex = kind,
                position = new Vector3(x / Size.x, 0, z / Size.z),
                widthScale = width,
                heightScale = height,
                rotation = Random.Range(0, Mathf.PI * 2),
                color = wild ? (Color32)(shade * (170 / 255f)) : new Color32(255, 255, 255, 255), // see ForestRenderer: 170 = the model's own colour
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
        static GameObject TreePrefab(string path, float colliderRadius, float colliderHeight, float cull, float hang = 0)
        {
            var go = new GameObject(System.IO.Path.GetFileName(path).Replace("_PRE", ""));
            var model = path.StartsWith(Mounds) ? Nature.Replace("Nature/", "Halloween/Ground/") + path.Substring(Mounds.Length) : Nature + path;
            Kit.Put(model, go.transform, Vector3.up * hang);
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

        /// A dead trunk, broken off high up, with a few stumps of branches. Made here: no pack has one, and it costs almost nothing.
        static GameObject SnagPrefab(string name, float height, float girth, int seed)
        {
            var random = new System.Random(seed);
            float Some(float low, float high) => Mathf.Lerp(low, high, (float)random.NextDouble());
            var points = new List<Vector3>();
            var uv = new List<Vector2>();
            void Limb(Vector3 foot, Vector3 tip, float thick, float thin, int sides, bool jagged)
            {
                var along = Quaternion.FromToRotation(Vector3.up, tip - foot);
                var middle = Vector3.Lerp(foot, tip, 0.45f) + new Vector3(Some(-0.12f, 0.12f), 0, Some(-0.12f, 0.12f)) * height * 0.3f;
                var rings = new[] { (at: foot, r: thick * 1.5f), (at: Vector3.Lerp(foot, middle, 0.22f), r: thick), (at: middle, r: Mathf.Lerp(thick, thin, 0.5f)), (at: tip, r: thin) };
                var ends = Enumerable.Range(0, sides).Select(_ => jagged ? Some(-0.05f, 0.75f) : 0).ToArray();
                Vector3 P(int ring, int side) => rings[ring].at + along * (Quaternion.Euler(0, side * 360f / sides, 0) * Vector3.forward * rings[ring].r + Vector3.up * (ring == 3 ? ends[side % sides] : 0));
                void Face(Vector3 a, Vector3 b, Vector3 c, Vector2 ua, Vector2 ub, Vector2 uc) { points.AddRange(new[] { a, b, c }); uv.AddRange(new[] { ua, ub, uc }); }
                for (int ring = 0; ring < 3; ring++)
                    for (int s = 0; s < sides; s++)
                    {
                        float v0 = rings[ring].at.y * 0.35f, v1 = rings[ring + 1].at.y * 0.35f, u0 = s * 0.25f, u1 = u0 + 0.25f;
                        Face(P(ring, s), P(ring + 1, s + 1), P(ring + 1, s), new Vector2(u0, v0), new Vector2(u1, v1), new Vector2(u0, v1));
                        Face(P(ring, s), P(ring, s + 1), P(ring + 1, s + 1), new Vector2(u0, v0), new Vector2(u1, v0), new Vector2(u1, v1));
                    }
                // Rotten and hollow on top.
                for (int s = 0; s < sides; s++) Face(P(3, s), P(3, s + 1), tip - along * Vector3.up * 0.3f, Vector2.zero, Vector2.right * 0.2f, Vector2.up * 0.2f);
            }
            Limb(Vector3.down * 0.5f, new Vector3(Some(-0.5f, 0.5f), height - 0.8f, Some(-0.5f, 0.5f)), girth, girth * 0.5f, 6, true);
            for (int i = 0; i < 4; i++)
            {
                float y = height * Some(0.35f, 0.8f), length = Some(0.7f, 1.9f);
                var way = Quaternion.Euler(0, i * 95 + Some(0, 60), 0) * new Vector3(0, Some(0.2f, 0.9f), 1);
                Limb(new Vector3(0, y, 0), new Vector3(0, y, 0) + way * length, girth * 0.26f, 0.03f, 4, false);
            }
            var mesh = new Mesh { name = name, vertices = points.ToArray(), uv = uv.ToArray(), triangles = Enumerable.Range(0, points.Count).ToArray() };
            mesh.RecalculateNormals();
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            AssetDatabase.CreateAsset(mesh, Kit.Generated + "/Meshes/" + name + ".asset");

            var go = new GameObject(name);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = Kit.InstancedCopy(Kit.Load("Miscellaneous/tree").GetComponentInChildren<MeshRenderer>().sharedMaterials[0]);
            var group = go.AddComponent<LODGroup>();
            group.SetLODs(new[] { new LOD(0.07f, new Renderer[] { renderer }) });
            group.RecalculateBounds();
            var capsule = go.AddComponent<CapsuleCollider>();
            capsule.radius = girth;
            capsule.height = 4;
            capsule.center = Vector3.up * 1.7f;
            var prefab = PrefabUtility.SaveAsPrefabAsset(go, Kit.Generated + "/Prefabs/" + name + ".prefab");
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
            for (int tries = 0; tries < 1800 && done < 16; tries++)
            {
                int i = AnyPoint();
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
            for (int tries = 0; tries < 2700 && done < 33; tries++)
            {
                var p = Route[AnyPoint()] + Random.insideUnitCircle.normalized * Random.Range(6, 42f);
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
            for (int tries = 0; tries < 1500 && done < 7; tries++)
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
            for (int tries = 0; tries < 900 && done < 22; tries++)
            {
                var p = Route[AnyPoint()] + Random.insideUnitCircle.normalized * Random.Range(4.5f, 24);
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
                if (VillageDistance(p.x, p.y) < 7 || CastleDistance(p.x, p.y) < 10 || YardDistance(p.x, p.y) < 5 || !Fits(p.x, p.y, 0.7f)) return false;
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

        /// What burns beside the road in each stretch, and in which colours: (lamp, colour, share).
        static readonly Dictionary<Biome, (LampKind kind, Tone tone, float share)[]> LampMix = new Dictionary<Biome, (LampKind, Tone, float)[]>
        {
            [Biome.Broadleaf] = new[] { (LampKind.Post, Tone.Amber, 0.32f), (LampKind.Hook, Tone.Candle, 0.2f), (LampKind.Stump, Tone.Amber, 0.16f), (LampKind.Double, Tone.Amber, 0.1f), (LampKind.Candles, Tone.Candle, 0.12f), (LampKind.Brazier, Tone.Ember, 0.1f) },
            [Biome.Pine] = new[] { (LampKind.Hook, Tone.Moon, 0.24f), (LampKind.Post, Tone.Candle, 0.26f), (LampKind.Tall, Tone.Moon, 0.12f), (LampKind.Stump, Tone.Candle, 0.18f), (LampKind.Wisp, Tone.Moon, 0.1f), (LampKind.Brazier, Tone.Amber, 0.1f) },
            [Biome.Dead] = new[] { (LampKind.Cage, Tone.Ember, 0.26f), (LampKind.Crooked, Tone.Ember, 0.22f), (LampKind.Brazier, Tone.Ember, 0.18f), (LampKind.Candles, Tone.Violet, 0.12f), (LampKind.Post, Tone.Ember, 0.22f) },
            [Biome.Swamp] = new[] { (LampKind.Wisp, Tone.Bog, 0.36f), (LampKind.Hook, Tone.Bog, 0.24f), (LampKind.Cage, Tone.Bog, 0.14f), (LampKind.Post, Tone.Bog, 0.14f), (LampKind.Candles, Tone.Candle, 0.12f) },
            [Biome.Meadow] = new[] { (LampKind.Pumpkins, Tone.Ember, 0.34f), (LampKind.Pumpkin, Tone.Amber, 0.3f), (LampKind.Post, Tone.Amber, 0.2f), (LampKind.Hook, Tone.Candle, 0.16f) },
            [Biome.Rocky] = new[] { (LampKind.Brazier, Tone.Ember, 0.34f), (LampKind.Bowl, Tone.Amber, 0.24f), (LampKind.Hook, Tone.Candle, 0.24f), (LampKind.Wisp, Tone.Moon, 0.18f) },
            [Biome.Thicket] = new[] { (LampKind.Wisp, Tone.Ghost, 0.28f), (LampKind.Stump, Tone.Bog, 0.18f), (LampKind.Hook, Tone.Ghost, 0.2f), (LampKind.Pumpkin, Tone.Ember, 0.16f), (LampKind.Candles, Tone.Candle, 0.18f) },
            [Biome.Burnt] = new[] { (LampKind.Brazier, Tone.Ember, 0.5f), (LampKind.Cage, Tone.Ember, 0.2f), (LampKind.Bowl, Tone.Ember, 0.3f) },
            [Biome.Graves] = new[] { (LampKind.Street, Tone.Ghost, 0.24f), (LampKind.Crooked, Tone.Violet, 0.16f), (LampKind.Candles, Tone.Violet, 0.24f), (LampKind.Candles, Tone.Candle, 0.14f), (LampKind.Wisp, Tone.Ghost, 0.22f) },
            [Biome.Ruined] = new[] { (LampKind.Torch, Tone.Violet, 0.26f), (LampKind.Torch, Tone.Ghost, 0.22f), (LampKind.Bowl, Tone.Violet, 0.16f), (LampKind.Torch, Tone.Amber, 0.18f), (LampKind.Wisp, Tone.Violet, 0.08f), (LampKind.Candles, Tone.Moon, 0.1f) }
        };
        /// What people of each of the Ways have hung up besides: candles for the pilgrims, cold miners' lamps, watch fires, fishermen's lanterns, and the last lamps of the avenue.
        static readonly Dictionary<int, (LampKind kind, Tone tone, float share)[]> OwnLamps = new Dictionary<int, (LampKind, Tone, float)[]>
        {
            [3] = new[] { (LampKind.Street, Tone.Moon, 0.24f), (LampKind.Tall, Tone.Amber, 0.18f), (LampKind.Torch, Tone.Violet, 0.2f), (LampKind.Crooked, Tone.Candle, 0.16f), (LampKind.Bowl, Tone.Moon, 0.22f) },
            [4] = new[] { (LampKind.Candles, Tone.Candle, 0.44f), (LampKind.Hook, Tone.Candle, 0.26f), (LampKind.Post, Tone.Candle, 0.2f), (LampKind.Bowl, Tone.Candle, 0.1f) },
            [5] = new[] { (LampKind.Hook, Tone.Ghost, 0.4f), (LampKind.Post, Tone.Moon, 0.34f), (LampKind.Stump, Tone.Ghost, 0.16f), (LampKind.Brazier, Tone.Ember, 0.1f) },
            [6] = new[] { (LampKind.Brazier, Tone.Ember, 0.6f), (LampKind.Cage, Tone.Ember, 0.25f), (LampKind.Stump, Tone.Ember, 0.15f) },
            [7] = new[] { (LampKind.Hook, Tone.Bog, 0.4f), (LampKind.Post, Tone.Bog, 0.24f), (LampKind.Wisp, Tone.Bog, 0.24f), (LampKind.Stump, Tone.Candle, 0.12f) }
        };
        static bool Small(LampKind k) => k == LampKind.Candles || k == LampKind.Pumpkin || k == LampKind.Wisp || k == LampKind.Stump || k == LampKind.Bowl || k == LampKind.Hook || k == LampKind.Pumpkins;

        /// How dark each of the Ways is, 1 as the Forest road: the way in the east and the old war road have few lamps left.
        static readonly float[] Lonely = { 1, 0.8f, 1.1f, 1, 0.9f, 1.05f, 1.45f, 1 };

        /// Lights that lead through the fog, never evenly: a few small ones close together, then some lamps, then a long way with nothing
        /// but the torches of the guards. After each dark stretch a stronger light shows where the road goes on.
        static void BuildLamps(Transform parent)
        {
            var group = Kit.Group("Path Lamps", parent);
            var others = Kit.Lights.Where(l => l != null && l.range > 8).Select(l => new Vector2(l.transform.position.x, l.transform.position.z)).ToList();
            int lamps = 0, darks = 0;
            for (int way = 0; way < Ways.Count; way++)
            {
                var own = Open.Where(i => i >= Ways[way].From && i <= Ways[way].To).ToList();
                if (own.Count < 30) continue; // only a bend, the lamps of both roads shine there
                LampsAlong(own[0], own[own.Count - 1], way < Lonely.Length ? Lonely[way] : 1.6f, way);
            }
            Debug.Log("Path lamps: " + lamps + ", planned dark stretches " + darks);

            void LampsAlong(int first, int last, float lonely, int number)
            {
                float metres = Vector2.Distance(Route[first], Route[first + 1]);
                int left = 3, mode = 1; // mode 0 = cluster of small lights, 1 = lamps, 2 = dark
                float at0 = first;
                bool beacon = false;
                for (float at = first + 4; at < last - 3;)
                {
                    if (left-- <= 0)
                    {
                        float roll = Random.value;
                        mode = mode == 2 ? roll < 0.45f ? 0 : 1 : roll < 0.46f * lonely ? 2 : roll < 0.7f ? 0 : 1;
                        left = mode == 0 ? Random.Range(2, 5) : mode == 1 ? Random.Range(1, 4) : 0;
                        if (mode == 2)
                        {
                            at = Mathf.Max(at, at0 + Random.Range(36, 60f) * lonely / metres);
                            beacon = true;
                            darks++;
                            continue;
                        }
                    }
                    int wanted = (int)at;
                    bool placed = !beacon && others.Any(o => Vector2.Distance(o, Route[wanted]) < (mode == 0 ? 4 : 11)); // some other light already shows the way here
                    for (int tries = 0; tries < 90 && !placed; tries++)
                    {
                        int i = Mathf.Clamp(wanted + Mathf.RoundToInt(Random.Range(-1, 1f) * (2 + tries * 0.12f)), first, last);
                        var dir = PathDirection(i);
                        var side = new Vector2(dir.y, -dir.x) * (Random.value < 0.5f ? 1 : -1);
                        bool hard = tries > 45; // a tight spot: take what there is
                        var p = Route[i] + side * Random.Range(3.7f, hard ? 9 : mode == 0 ? 7.5f : 5.2f);
                        if (PathDistance(p.x, p.y, out _) < 3.6f || WaterDistance(p.x, p.y) < 1.5f || Steepness(p.x, p.y) > (hard ? 45 : 32) || !OpenGround(p.x, p.y)) continue;
                        if (Bridges.Any(b => Mathf.Abs(b.RouteIndex - i) < b.HalfSpan / 2 + 3)) continue;
                        if (Physics.CheckSphere(new Vector3(p.x, Kit.GroundAt(p.x, p.y) + 1.6f, p.y), hard ? 0.5f : 0.8f, ~0, QueryTriggerInteraction.Ignore)) continue;
                        var mix = Random.value < 0.6f && OwnLamps.TryGetValue(number, out var theirs) ? theirs : LampMix[BiomeAt(p.x, p.y)];
                        var pick = mix[0];
                        for (int again = 0; again < 14; again++)
                        {
                            float roll = Random.value;
                            foreach (var m in mix) if ((roll -= m.share) < 0) { pick = m; break; }
                            if (Small(pick.kind) == (mode == 0) && !beacon || beacon && !Small(pick.kind)) break;
                        }
                        float yaw = Mathf.Atan2(-side.x, -side.y) * Mathf.Rad2Deg - 90 + Random.Range(-28, 28f);
                        var foot = new Vector3(p.x, Kit.GroundAt(p.x, p.y) - 0.08f, p.y);
                        RoadLights.Place(pick.kind, pick.tone, group, foot, yaw, beacon ? 1.5f : Random.Range(0.6f, 1.2f));
                        Take(p.x, p.y, RoadLights.Room(pick.kind) + 0.2f);
                        others.Add(p);
                        lamps++;
                        placed = true;
                        beacon = false;
                    }
                    if (placed) at0 = at;
                    at += placed ? (mode == 0 ? Random.Range(4, 10f) : Random.Range(16, 33f) * lonely) / metres : 2;
                }

                // Stretches of the road without any light, as a check.
                float dark = 0, longest = 0;
                for (int i = first; i < last; i++)
                {
                    dark = others.Any(o => Vector2.Distance(o, Route[i]) < 12) ? 0 : dark + Vector2.Distance(Route[i], Route[i + 1]);
                    longest = Mathf.Max(longest, dark);
                }
                Debug.Log("Lamps from " + first + " to " + last + ": longest dark stretch " + longest.ToString("0") + " m");
            }
        }

        // ---------------------------------------------------------------- undergrowth

        static readonly string[] Undergrowth = { "Grass_A", "GrassDry_C", "Fern_A", "Fern_C", "Bush_A", "Bush_B", "Plant_B", "BushDry_A", "Heather_A" };
        /// Chance per square metre of each plant above, in the thick of a patch.
        static readonly Dictionary<Biome, float[]> Cover = new Dictionary<Biome, float[]>
        {
            [Biome.Broadleaf] = new[] { 0.62f, 0.02f, 0.3f, 0.26f, 0.1f, 0.06f, 0.05f, 0, 0 },
            [Biome.Pine] = new[] { 0.12f, 0.05f, 0.5f, 0.34f, 0.03f, 0, 0, 0, 0 },
            [Biome.Dead] = new[] { 0.05f, 0.55f, 0, 0.04f, 0, 0, 0, 0.12f, 0 },
            [Biome.Swamp] = new[] { 0.6f, 0.12f, 0.08f, 0.44f, 0.03f, 0.06f, 0.26f, 0, 0 },
            [Biome.Meadow] = new[] { 0.95f, 0.5f, 0.02f, 0.02f, 0.02f, 0.05f, 0.22f, 0.03f, 0.18f },
            [Biome.Rocky] = new[] { 0.22f, 0.3f, 0.03f, 0.08f, 0.04f, 0.05f, 0, 0.04f, 0.16f },
            [Biome.Thicket] = new[] { 0.5f, 0, 0.55f, 0.55f, 0.18f, 0.14f, 0.12f, 0, 0 },
            [Biome.Burnt] = new[] { 0, 0.16f, 0, 0, 0, 0, 0, 0.12f, 0 },
            [Biome.Graves] = new[] { 0.3f, 0.36f, 0.02f, 0.05f, 0, 0.04f, 0, 0.06f, 0.1f },
            [Biome.Ruined] = new[] { 0.5f, 0.12f, 0.2f, 0.2f, 0.05f, 0.1f, 0.06f, 0, 0.03f }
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
                    if (path < 2.9f || path > 48 || YardDistance(x, z) < -4 && Roll() < 0.8f || Kit.InClearing(x, z, 2) || WaterDistance(x, z) < 0.8f) continue;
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
