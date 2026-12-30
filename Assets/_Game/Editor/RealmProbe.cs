using System.Linq;
using System.Text;
using UnityEngine;

namespace ProtectTheKing.EditorTools
{
    /// Where along the roads there is room for another realm: enough trees that can turn into something else, no water, no buildings.
    static class RealmProbe
    {
        [BridgeCommand("realmspots")]
        public static string Spots() => Spots(900, 99999, 64);
        /// The first stretch behind the castle gate.
        [BridgeCommand("realmspotsnear")]
        public static string Near() => Spots(20, 330, 40);
        static string Spots(int first, int last, int many)
        {
            var path = Object.FindFirstObjectByType<RoyalPath>();
            var land = Terrain.activeTerrain;
            if (path == null || land == null) return "ERROR open the world first";
            var data = land.terrainData;
            var trunk = data.treePrototypes.Select(p => p.prefab != null && (p.prefab.name.Contains("Snag") || p.prefab.name.Contains("Tree_") && !p.prefab.name.Contains("Root"))).ToArray();
            var trees = data.treeInstances.Select(t => (at: Vector3.Scale(t.position, data.size) + land.transform.position, tall: trunk[t.prototypeIndex])).ToArray();
            var roads = System.Enum.GetValues(typeof(Road)).Cast<Road>().Select(r => new System.Collections.Generic.HashSet<Vector3>(path.PointsAlong(r))).ToArray();
            var way = path.PointsAlong(Road.Forest).Reverse().ToArray();
            var words = new StringBuilder();
            for (int i = first; i < last && i + many < way.Length; i += many / 2)
            {
                var line = Enumerable.Range(0, many + 1).Select(k => way[i + k]).ToArray();
                var some = line.Where((_, k) => k % 6 == 0).ToArray();
                int tall = 0, low = 0;
                foreach (var t in trees) if (some.Any(p => { float x = p.x - t.at.x, z = p.z - t.at.z; return x * x + z * z < 900; })) { if (t.tall) tall++; else low++; }
                float water = some.Min(p => Mathf.Min(WorldLayout.WaterDistance(p.x, p.z), WorldLayout.RiverDistance(p.x, p.z, out _, out _))), yard = some.Min(p => WorldLayout.YardDistance(p.x, p.z));
                float turn = 0;
                for (int k = 8; k + 8 < many + 1; k += 8) turn += Vector3.Angle(Flat(line[k] - line[k - 8]), Flat(line[k + 8] - line[k]));
                words.Append(i).Append(" (").Append(line[0].x.ToString("0")).Append(',').Append(line[0].z.ToString("0")).Append(")-(").Append(line[many].x.ToString("0")).Append(',').Append(line[many].z.ToString("0")).Append(") trees ").Append(tall).Append(" low ").Append(low)
                    .Append(" water ").Append(water.ToString("0")).Append(" yard ").Append(yard.ToString("0")).Append(" bend ").Append(turn.ToString("0")).Append(" y ").Append(line.Min(p => p.y).ToString("0")).Append('-').Append(line.Max(p => p.y).ToString("0"))
                    .Append(' ').Append(WorldLayout.BiomeAt(line[many / 2].x, line[many / 2].z)).Append(" roads ").Append(string.Concat(roads.Select((r, n) => r.Contains(line[many / 2]) ? n.ToString() : ""))).Append('\n');
            }
            return words.ToString();
        }
        /// The material that keeps the instanced variants of the shader in a build, see RealmPainter.
        [BridgeCommand("realmstuff")]
        public static string Stuff()
        {
            const string at = "Assets/_Game/Resources/RealmStuff.mat";
            var stuff = UnityEditor.AssetDatabase.LoadAssetAtPath<Material>(at);
            if (stuff == null) UnityEditor.AssetDatabase.CreateAsset(stuff = new Material(Shader.Find("ProtectTheKing/Realm")), at);
            stuff.enableInstancing = true;
            UnityEditor.EditorUtility.SetDirty(stuff);
            UnityEditor.AssetDatabase.SaveAssetIfDirty(stuff);
            return at + ", instancing " + stuff.enableInstancing;
        }

        static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0, v.z);
    }
}
