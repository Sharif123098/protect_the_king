using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using static ProtectTheKing.EditorTools.WorldLayout;
using K = ProtectTheKing.RoadsideShape.Kind;

namespace ProtectTheKing.EditorTools
{
    /// Strews the small things along all roads of the open World scene, each wood its own: Assets/_Game/Resources/Roadside.asset. The world itself stays as it is.
    static class RoadsideBuilder
    {
        const string Path = "Assets/_Game/Resources/Roadside.asset";
        const int Across = 125; // squares of 16 m

        static K[] Of(Biome b)
        {
            switch (b)
            {
                case Biome.Broadleaf: return new[] { K.LeafHeap, K.LeafHeap, K.FlyAgaric, K.BrownCaps, K.Branch, K.Fork, K.Stump, K.Ferns, K.WhiteFlowers, K.Root, K.Shelves, K.Pebbles };
                case Biome.Pine: return new[] { K.Cones, K.Cones, K.Cones, K.FlyAgaric, K.Branch, K.Ferns, K.Stump, K.Shelves, K.Root, K.Boulder, K.BrownCaps };
                case Biome.Dead: return new[] { K.Branch, K.Fork, K.Fork, K.Bones, K.Skull, K.Root, K.Stump, K.Pebbles, K.Shelves, K.Thistle };
                case Biome.Swamp: return new[] { K.Nettles, K.Nettles, K.Shelves, K.BrownCaps, K.Root, K.Fork, K.Ferns, K.Bones, K.BlueFlowers };
                case Biome.Meadow: return new[] { K.WhiteFlowers, K.WhiteFlowers, K.BlueFlowers, K.BlueFlowers, K.Thistle, K.Thistle, K.Pebbles, K.Boulder, K.Nettles };
                case Biome.Rocky: return new[] { K.Boulder, K.Boulder, K.Pebbles, K.Pebbles, K.Pebbles, K.Thistle, K.Fork, K.Skull, K.Cairn };
                case Biome.Thicket: return new[] { K.Ferns, K.Ferns, K.Nettles, K.LeafHeap, K.Branch, K.Shelves, K.BrownCaps, K.BlueFlowers, K.Root, K.Root };
                case Biome.Burnt: return new[] { K.Fork, K.Branch, K.Branch, K.Stump, K.Bones, K.Pebbles, K.Skull, K.Boulder };
                case Biome.Graves: return new[] { K.WhiteFlowers, K.LeafHeap, K.Skull, K.Bones, K.BrownCaps, K.Nettles, K.Pebbles, K.Cairn, K.Fork };
                default: return new[] { K.Boulder, K.Pebbles, K.Nettles, K.Thistle, K.Ferns, K.Arrows, K.LeafHeap, K.Root, K.BlueFlowers };
            }
        }
        static readonly K[] lost = { K.Wheel, K.Boot, K.Shield, K.Arrows, K.Bucket, K.Horseshoe, K.Cairn, K.Skull };

        [BridgeCommand("roadside")]
        public static string Build()
        {
            var land = Terrain.activeTerrain;
            var figure = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Game/Characters/Figures/Figure.mat");
            if (land == null || figure == null) return "ERROR no open world or no Figure.mat";
            Physics.SyncTransforms();
            var random = new System.Random(4711);
            float R(float a, float b) => a + (float)random.NextDouble() * (b - a);
            var put = new List<(Vector4 spot, Vector3 stand)>();
            var free = new Dictionary<long, List<Vector3>>();
            long Key(float x, float z) => (long)Mathf.FloorToInt(x / 4) << 32 ^ (uint)Mathf.FloorToInt(z / 4);
            int refused = 0;

            bool Lay(K kind, float x, float z, float size, float yaw, float room, float road)
            {
                if (x < 5 || z < 5 || x > Size.x - 5 || z > Size.z - 5 || PathDistance(x, z, out _) < road) return false;
                if (Mathf.Min(VillageDistance(x, z), CastleDistance(x, z)) < 4 || WaterDistance(x, z) < 0.8f) return false;
                float y = land.SampleHeight(new Vector3(x, 0, z)) + land.transform.position.y;
                for (int i = -1; i <= 1; i++) for (int j = -1; j <= 1; j++) if (free.TryGetValue(Key(x + i * 4, z + j * 4), out var there)) foreach (var o in there) if ((o.x - x) * (o.x - x) + (o.y - z) * (o.y - z) < (o.z + room) * (o.z + room)) return false;
                if (Physics.CheckSphere(new Vector3(x, y + 0.75f + room * 0.4f, z), 0.45f + room * 0.4f, ~0, QueryTriggerInteraction.Ignore)) { refused++; return false; }
                var n = land.terrainData.GetInterpolatedNormal((x - land.transform.position.x) / land.terrainData.size.x, (z - land.transform.position.z) / land.terrainData.size.z);
                if (n.y < 0.72f) return false;
                float upright = kind == K.Milestone || kind == K.Nettles || kind == K.Thistle || kind == K.WhiteFlowers || kind == K.BlueFlowers || kind == K.Stump || kind == K.Cairn ? 0.25f : 1;
                put.Add((new Vector4(x, y - 0.012f, z, (int)kind + Mathf.Clamp(yaw / 360 % 1 / 7, 0, 0.142f)), new Vector3(size, n.x / n.y * upright, n.z / n.y * upright)));
                if (!free.TryGetValue(Key(x, z), out var list)) free[Key(x, z)] = list = new List<Vector3>();
                list.Add(new Vector3(x, z, room));
                return true;
            }

            float walked = 0, mile = 90, find = 40;
            for (int i = 1; i < Route.Count; i++)
            {
                float step = Vector2.Distance(Route[i], Route[i - 1]);
                if (step > 6) continue; // another road begins
                walked += step;
                Vector2 at = Route[i], way = PathDirection(i), side = new Vector2(way.y, -way.x);
                float edge = PathHalfWidth(i) + 0.5f;
                // Some stretches are full, others nearly bare.
                float much = Mathf.Lerp(0.3f, 1.9f, Smooth(0.3f, 0.7f, Noise(at.x, at.y, 0.03f, 1800))) * step;
                for (float left = much; left > 0; left -= 1)
                {
                    if (left < 1 && random.NextDouble() > left) break;
                    float s = random.Next(2) == 0 ? 1 : -1, off = edge + 7.5f * Mathf.Pow(R(0, 1), 1.7f);
                    var p = at + side * (s * off) + way * R(-1, 1);
                    var kinds = Of(BiomeAt(p.x, p.y));
                    var kind = kinds[random.Next(kinds.Length)];
                    float size = R(0.9f, 1.6f);
                    if (!Lay(kind, p.x, p.y, size, R(0, 360), 0.3f, edge - 0.2f)) continue;
                    // What grows stands in company.
                    bool grows = kind <= K.BrownCaps || kind >= K.WhiteFlowers && kind <= K.Thistle || kind == K.Nettles || kind == K.Ferns || kind == K.Pebbles;
                    if (grows) for (int k = random.Next(5); k > 0; k--) Lay(kind, p.x + R(-1.6f, 1.6f), p.y + R(-1.6f, 1.6f), size * R(0.6f, 1), R(0, 360), 0.18f, edge - 0.2f);
                }
                if (walked > mile)
                {
                    float s = random.Next(2) == 0 ? 1 : -1; var p = at + side * (s * (edge + 0.5f));
                    if (Lay(K.Milestone, p.x, p.y, R(0.9f, 1.1f), Mathf.Atan2(-side.x * s, -side.y * s) * Mathf.Rad2Deg + 360, 0.35f, 1.6f)) mile = walked + R(210, 380);
                }
                if (walked > find) { var p = at + side * ((random.Next(2) == 0 ? 1 : -1) * (edge + R(0.1f, 2.4f))); if (Lay(lost[random.Next(lost.Length)], p.x, p.y, 1, R(0, 360), 0.4f, edge)) find = walked + R(45, 130); }
            }

            var things = AssetDatabase.LoadAssetAtPath<RoadsideThings>(Path);
            if (things == null) { things = ScriptableObject.CreateInstance<RoadsideThings>(); AssetDatabase.CreateAsset(things, Path); }
            foreach (var old in AssetDatabase.LoadAllAssetsAtPath(Path)) if (old != things && old != null) Object.DestroyImmediate(old, true);
            int Cell(Vector4 v) => Mathf.Clamp((int)(v.z / 16), 0, Across - 1) * Across + Mathf.Clamp((int)(v.x / 16), 0, Across - 1);
            var sorted = put.OrderBy(p => Cell(p.spot)).ToArray();
            things.across = Across;
            things.begins = new int[Across * Across + 1];
            foreach (var p in sorted) things.begins[Cell(p.spot) + 1]++;
            for (int i = 1; i < things.begins.Length; i++) things.begins[i] += things.begins[i - 1];
            things.spots = sorted.Select(p => p.spot).ToArray(); things.stands = sorted.Select(p => p.stand).ToArray();
            things.meshes = new Mesh[RoadsideShape.Count];
            string sizes = "";
            for (int i = 0; i < things.meshes.Length; i++) { var mesh = RoadsideShape.Make((K)i); sizes += " " + (K)i + " " + mesh.vertexCount; mesh.UploadMeshData(false); AssetDatabase.AddObjectToAsset(mesh, things); things.meshes[i] = mesh; }
            // A material of its own, because these are drawn many at once.
            var look = new Material(figure) { name = "Roadside", enableInstancing = true };
            AssetDatabase.AddObjectToAsset(look, things); things.look = look;
            EditorUtility.SetDirty(things); AssetDatabase.SaveAssets(); AssetDatabase.ImportAsset(Path);
            return put.Count + " things beside " + walked.ToString("F0") + " m of road, " + refused + " places taken;" + sizes;
        }

        /// Where the most different things lie together, one place for each wood: words for the play test that look at them.
        [BridgeCommand("roadsidespots")]
        static string Spots()
        {
            var things = AssetDatabase.LoadAssetAtPath<RoadsideThings>(Path);
            var best = new Dictionary<Biome, (int, int)>();
            var random = new System.Random(3);
            for (int t = 0; t < 400; t++)
            {
                int i = random.Next(2, Route.Count - 2); var p = Route[i];
                if (Vector2.Distance(Route[i], Route[i + 1]) > 6 || Mathf.Min(CastleDistance(p.x, p.y), VillageDistance(p.x, p.y)) < 30) continue;
                var ahead = PathDirection(i); var side = new Vector2(ahead.y, -ahead.x); var c = p + side * 5 + ahead * 3;
                var kinds = new HashSet<int>(); foreach (var s in things.spots) if ((s.x - c.x) * (s.x - c.x) + (s.z - c.y) * (s.z - c.y) < 12) kinds.Add((int)s.w);
                var b = BiomeAt(c.x, c.y);
                if (!best.TryGetValue(b, out var was) || was.Item1 < kinds.Count) best[b] = (kinds.Count, i);
            }
            return string.Join("\n", best.Select(e => { int i = e.Value.Item2; var p = Route[i]; var d = PathDirection(i); return $"gate world,{p.x:F1},{Terrain.activeTerrain.SampleHeight(new Vector3(p.x, 0, p.y)) + Terrain.activeTerrain.transform.position.y:F1},{p.y:F1},{Mathf.Atan2(d.x, d.y) * Mathf.Rad2Deg + 55:F0},22 # {e.Key} {e.Value.Item1}"; }));
        }

        /// All of them in a picture.
        [BridgeCommand("roadsideshots")]
        static string Shots() => FigureShots.Render("Temp/ptk_roadside.png", RoadsideShape.Count, 26, (i, put, eye, palette) =>
        {
            var go = put("Thing");
            var mesh = RoadsideShape.Make((K)i);
            go.AddComponent<MeshFilter>().sharedMesh = mesh; go.AddComponent<MeshRenderer>().sharedMaterial = palette[0];
            go.transform.rotation = Quaternion.Euler(0, 155, 0);
            float big = mesh.bounds.size.magnitude;
            FigureShots.Aim(eye, Vector3.up * mesh.bounds.center.y, big * 2.1f, big * 0.9f);
            return null;
        });
    }
}
