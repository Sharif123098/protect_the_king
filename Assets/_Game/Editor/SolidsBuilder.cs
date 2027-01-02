using System.Linq;
using UnityEditor;
using UnityEngine;

namespace ProtectTheKing.EditorTools
{
    /// Measures the outlines of everything hard that grows or lies in the forest, see Solids. To be run again when models of the forest have changed.
    static class SolidsBuilder
    {
        const string Path = "Assets/_Game/Resources/Solids.asset";
        // Numbers of the terrain's models, see ForestBuilder.
        static readonly int[] trees = { 0, 1, 2, 3, 4, 27, 28 }, lying = { 8, 14, 18, 24, 25, 26 };
        static readonly Growth[] soft =
        {
            Growth.Fissure, Growth.Puffs, Growth.OpenGrave, Growth.BlossomBush, Growth.SeaGrass, Growth.Anemones, Growth.Reeds, Growth.SlimePool, Growth.FloatRock, Growth.HoverStones, Growth.Rift, Growth.SpearField,
            Growth.FloatLantern, Growth.Fern, Growth.Thorns, Growth.Sedge, Growth.Thicket, Growth.GoldBush, Growth.Brush, Growth.YoungFir, Growth.Hazel, Growth.Drape, Growth.Candles
        };

        [BridgeCommand("solids")]
        static string Build()
        {
            var forest = Object.FindFirstObjectByType<ForestRenderer>();
            if (forest == null) return "open the world first";
            var models = forest.Models;
            var all = AssetDatabase.LoadAssetAtPath<Solids>(Path);
            if (all == null) { all = ScriptableObject.CreateInstance<Solids>(); AssetDatabase.CreateAsset(all, Path); }
            all.models = models.Select((m, i) =>
            {
                bool tree = trees.Contains(i);
                if (!tree && !lying.Contains(i)) return default;
                var drawn = m.GetComponent<LODGroup>().GetLODs()[0].renderers[0];
                return Measure(drawn.GetComponent<MeshFilter>().sharedMesh, m.transform.worldToLocalMatrix * drawn.transform.localToWorldMatrix, tree, false);
            }).ToArray();
            all.growths = Enumerable.Range(0, RealmShape.Count).Select(i =>
            {
                if (soft.Contains((Growth)i)) return default;
                var mesh = RealmShape.Make((Growth)i, false);
                var outline = Measure(mesh, Matrix4x4.identity, mesh.bounds.max.y > 3, true);
                Object.DestroyImmediate(mesh);
                return outline;
            }).ToArray();
            EditorUtility.SetDirty(all);
            AssetDatabase.SaveAssets();
            string Tell(string name, Solids.Outline o) => name + " top " + o.top.ToString("0.0") + " reach " + string.Join(" ", new[] { 0, 2, 4, 8 }.Select(h => o.reach.Skip(h * Solids.Round).Take(Solids.Round).Average().ToString("0.00")));
            return "saved " + Path + "\n" + string.Join("\n", all.models.Select((o, i) => o.reach == null ? null : Tell(i + " " + models[i].name, o)).Concat(all.growths.Select((o, i) => o.reach == null ? null : Tell(((Growth)i).ToString(), o))).Where(t => t != null));
        }

        /// upright: a trunk that goes on above. leafy: branches may hang down around it, so the innermost wood counts.
        static Solids.Outline Measure(Mesh mesh, Matrix4x4 stands, bool upright, bool leafy)
        {
            const int High = Solids.High, Round = Solids.Round;
            var points = mesh.vertices.Select(stands.MultiplyPoint3x4).ToArray();
            var corners = mesh.triangles;
            var outline = new Solids.Outline { reach = new float[High * Round], top = upright ? 99 : points.Max(p => p.y) };
            if (!upright) outline.middle = new Vector2((points.Min(p => p.x) + points.Max(p => p.x)) / 2, (points.Min(p => p.z) + points.Max(p => p.z)) / 2);
            bool inner = upright && leafy;
            if (inner) for (int i = 0; i < outline.reach.Length; i++) outline.reach[i] = float.MaxValue;
            for (int t = 0; t < corners.Length; t += 3)
            {
                Vector3 a = points[corners[t]], b = points[corners[t + 1]], c = points[corners[t + 2]];
                if (Mathf.Min(a.y, b.y, c.y) > High * Solids.Slice || Mathf.Max(a.y, b.y, c.y) < -0.1f) continue;
                int parts = Mathf.Clamp(Mathf.CeilToInt(Mathf.Max((a - b).magnitude, (b - c).magnitude, (c - a).magnitude) / 0.05f), 1, 60);
                for (int i = 0; i <= parts; i++)
                    for (int j = 0; j <= parts - i; j++)
                    {
                        Vector3 p = a + (b - a) * (i / (float)parts) + (c - a) * (j / (float)parts);
                        int h = Mathf.FloorToInt(p.y / Solids.Slice);
                        if (h < 0 || h >= High) continue;
                        float x = p.x - outline.middle.x, z = p.z - outline.middle.y, far = Mathf.Sqrt(x * x + z * z);
                        int k = h * Round + (Mathf.RoundToInt(Mathf.Atan2(x, z) / (Mathf.PI * 2) * Round) + Round) % Round;
                        outline.reach[k] = inner ? Mathf.Min(outline.reach[k], far < 0.04f ? float.MaxValue : far) : Mathf.Max(outline.reach[k], Mathf.Min(far, upright ? 1.7f : 2.6f));
                    }
            }
            if (inner) for (int i = 0; i < outline.reach.Length; i++) outline.reach[i] = outline.reach[i] > 1.6f ? 0 : outline.reach[i];
            // What is hollow below a root is not for anybody to lie in: each step is at least as wide as the one above it.
            for (int h = High - 2; h >= 0; h--) for (int k = 0; k < Round; k++) outline.reach[h * Round + k] = Mathf.Max(outline.reach[h * Round + k], outline.reach[(h + 1) * Round + k]);
            return outline;
        }
    }
}
