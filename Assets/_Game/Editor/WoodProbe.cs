using System.Linq;
using System.Text;
using UnityEngine;

namespace ProtectTheKing.EditorTools
{
    /// For the places of Realms and the woods of Woods: where along all roads there is room, and what the forest is made of.
    static class WoodProbe
    {
        /// Every tenth point of all roads: how many trunks stand near the next 72 points, how near water, yards and built things are, how the road bends and climbs.
        [BridgeCommand("realmsites")]
        public static string Sites()
        {
            const int many = 72;
            var path = Object.FindFirstObjectByType<RoyalPath>();
            var land = Terrain.activeTerrain;
            if (path == null || land == null) return "ERROR open the world first";
            var data = land.terrainData; var all = path.Everything;
            var trunk = data.treePrototypes.Select(p => p.prefab != null && (p.prefab.name.Contains("Snag") || p.prefab.name.Contains("Tree_") && !p.prefab.name.Contains("Root"))).ToArray();
            var trees = data.treeInstances.Where(t => trunk[t.prototypeIndex]).Select(t => Vector3.Scale(t.position, data.size) + land.transform.position).GroupBy(p => new Vector2Int((int)(p.x / 30), (int)(p.z / 30))).ToDictionary(g => g.Key, g => g.ToArray());
            Physics.SyncTransforms();
            var hits = new Collider[64];
            var each = new (int trees, float water, float yard, int built)[all.Length];
            for (int i = 0; i < all.Length; i += 5)
            {
                var p = all[i]; int n = 0;
                for (int x = (int)(p.x / 30) - 1; x <= (int)(p.x / 30) + 1; x++) for (int z = (int)(p.z / 30) - 1; z <= (int)(p.z / 30) + 1; z++)
                    if (trees.TryGetValue(new Vector2Int(x, z), out var some)) foreach (var t in some) if ((t.x - p.x) * (t.x - p.x) + (t.z - p.z) * (t.z - p.z) < 625) n++;
                int found = Physics.OverlapSphereNonAlloc(p, 16, hits, ~0, QueryTriggerInteraction.Ignore), built = 0;
                for (int k = 0; k < found; k++) if (!(hits[k] is TerrainCollider) && hits[k].bounds.size.y > 1.6f && !hits[k].name.Contains("Lamp")) built++;
                each[i] = (n, Mathf.Min(WorldLayout.WaterDistance(p.x, p.z), WorldLayout.RiverDistance(p.x, p.z, out _, out _)), WorldLayout.YardDistance(p.x, p.z), built);
            }
            var words = new StringBuilder();
            for (int i = 0; i + many < all.Length; i += 10)
            {
                bool one = true; float low = 9999, high = 0, turn = 0;
                for (int k = 1; k <= many; k++) { var d = all[i + k] - all[i + k - 1]; if (d.x * d.x + d.z * d.z > 36) one = false; low = Mathf.Min(low, all[i + k].y); high = Mathf.Max(high, all[i + k].y); }
                if (!one) continue;
                for (int k = 8; k + 8 <= many; k += 8) turn += Vector2.Angle(Flat(all[i + k] - all[i + k - 8]), Flat(all[i + k + 8] - all[i + k]));
                var part = Enumerable.Range(i, many).Where(k => k % 5 == 0).Select(k => each[k]).ToArray();
                words.Append(i).Append(' ').Append(part.Average(p => p.trees).ToString("0")).Append(' ').Append(part.Min(p => p.trees)).Append(' ').Append(part.Min(p => p.water).ToString("0")).Append(' ').Append(part.Min(p => p.yard).ToString("0")).Append(' ').Append(part.Sum(p => p.built))
                    .Append(' ').Append(turn.ToString("0")).Append(' ').Append((high - low).ToString("0")).Append(' ').Append(WorldLayout.BiomeAt(all[i + 36].x, all[i + 36].z)).Append('\n');
            }
            System.IO.File.WriteAllText("Temp/ptk_sites.txt", words.ToString());
            return "written, " + words.Length;
        }
        static Vector2 Flat(Vector3 v) => new Vector2(v.x, v.z);

        /// What the forest and the ground are made of, and what each model costs.
        [BridgeCommand("forestcost")]
        public static string Forest()
        {
            var land = Terrain.activeTerrain; var words = new StringBuilder();
            var data = land.terrainData; var counts = new int[data.treePrototypes.Length];
            foreach (var t in data.treeInstances) counts[t.prototypeIndex]++;
            var models = (GameObject[])typeof(ForestRenderer).GetField("models", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).GetValue(land.GetComponent<ForestRenderer>());
            for (int m = 0; m < models.Length; m++) words.Append(m).Append(' ').Append(models[m].name).Append(" x").Append(counts[m]).Append(": ").Append(string.Join(" / ", models[m].GetComponent<LODGroup>().GetLODs().Select(l => l.renderers[0].GetComponent<MeshFilter>().sharedMesh).Select(s => s.vertexCount + " points " + s.triangles.Length / 3 + " triangles, " + s.bounds.size.ToString("0.0")))).Append(", ").Append(models[m].GetComponentInChildren<Renderer>().sharedMaterial.shader.name).Append('\n');
            var stuff = land.materialTemplate;
            foreach (var name in new[] { "_GroundTint", "_GroundWays", "_GroundKinds", "_GroundLitter" }) { var t = stuff.GetTexture(name); words.Append(name).Append(' ').Append(t.width).Append('x').Append(t.height).Append(' ').Append(t.graphicsFormat).Append(", steps ").Append(t.mipmapCount).Append(", readable ").Append(t.isReadable).Append(", ").Append(UnityEditor.AssetDatabase.GetAssetPath(t)).Append('\n'); }
            words.Append("sun shadows ").Append(RenderSettings.sun != null ? RenderSettings.sun.shadows.ToString() : "none").Append(", colours ").Append(data.treeInstances.Select(t => t.prototypeIndex + "/" + t.color).Distinct().Count());
            return words.ToString();
        }
    }
}
