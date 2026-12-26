using System.IO; using System.Linq; using System.Text; using System.Globalization;
using UnityEditor; using UnityEditor.SceneManagement; using UnityEngine;
namespace ProtectTheKing.EditorTools
{
    static class WorldProbeTemp
    {
        const int Cell = 160, Columns = 12, Rows = 8;
        [BridgeCommand("probe2")]
        static string Probe()
        {
            const string N = "Assets/EmaceArt/NecroPOLY Dark Corners/Prefabs";
            var paths = AssetDatabase.FindAssets("t:Prefab", new[] { N, "Assets/(P&W)Temple_Edition/Prefabs/High_Detailed/Small_Objects", "Assets/(P&W)Temple_Edition/Prefabs/High_Detailed/Archs", "Assets/(P&W)Temple_Edition/Prefabs/High_Detailed/Rounded_Walls", "Assets/(P&W)Temple_Edition/Prefabs/High_Detailed/Walls", "Assets/(P&W)Temple_Edition/Prefabs/Unique", "Assets/(P&W)Temple_Edition/Prefabs/Basic/Beams", "Assets/TerrainSampleAssets/Prefabs", "Assets/Laterns and candles" })
                .Select(AssetDatabase.GUIDToAssetPath).Distinct().ToList();
            foreach (var m in new[] { "cage", "cauldron", "wagon", "basket", "anvil", "bucket", "cage", "sawing_wood", "granite_panel", "Vases/vase", "Candels/candle", "Candels/candle.003", "torch" }) paths.Add("Assets/Mega Fantasy Props Pack/Prefabs/Miscellaneous/" + m + ".prefab");
            var csv = new StringBuilder();
            var scene = EditorSceneManager.NewPreviewScene();
            var target = new RenderTexture(Cell, Cell, 24);
            Texture2D sheet = null; int number = 0;
            void Save() { if (sheet == null) return; sheet.Apply(); File.WriteAllBytes("Temp/ptk_w" + number++ + ".png", sheet.EncodeToPNG()); Object.DestroyImmediate(sheet); }
            string F(float v) => v.ToString("0.##", CultureInfo.InvariantCulture);
            var camera = new GameObject("cam").AddComponent<Camera>();
            EditorSceneManager.MoveGameObjectToScene(camera.gameObject, scene);
            camera.scene = scene; camera.targetTexture = target; camera.clearFlags = CameraClearFlags.SolidColor; camera.backgroundColor = new Color(0.45f, 0.55f, 0.65f); camera.fieldOfView = 30;
            var light = new GameObject("sun").AddComponent<Light>(); EditorSceneManager.MoveGameObjectToScene(light.gameObject, scene);
            light.type = LightType.Directional; light.intensity = 1.5f; light.transform.rotation = Quaternion.Euler(45, 30, 0);
            for (int i = 0; i < paths.Count; i++)
            {
                if (i % (Columns * Rows) == 0) { Save(); sheet = new Texture2D(Cell * Columns, Cell * Rows, TextureFormat.RGB24, false); }
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(paths[i]);
                if (prefab == null) { csv.AppendLine(i + "\tMISSING " + paths[i]); continue; }
                var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
                go.transform.position = Vector3.zero;
                var rs = go.GetComponentsInChildren<Renderer>().Where(r => !(r is ParticleSystemRenderer)).ToArray();
                if (rs.Length > 0)
                {
                    var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
                    var groups = go.GetComponentsInChildren<LODGroup>();
                    string T(System.Collections.Generic.IEnumerable<Renderer> all) => all.Where(r => r != null).Select(r => r.GetComponent<MeshFilter>()).Where(f => f && f.sharedMesh).Sum(f => f.sharedMesh.triangles.Length / 3).ToString();
                    csv.AppendLine(string.Join("\t", i, paths[i].Replace("Assets/EmaceArt/NecroPOLY Dark Corners/Prefabs/", "").Replace("Assets/(P&W)Temple_Edition/Prefabs/", "T:").Replace(".prefab", ""), "size " + F(b.size.x) + " " + F(b.size.y) + " " + F(b.size.z), "min " + F(b.min.x) + " " + F(b.min.y) + " " + F(b.min.z), "tris " + T(rs) + (groups.Length == 1 ? " lods " + string.Join("/", groups[0].GetLODs().Select(l => T(l.renderers))) : " groups " + groups.Length), "r" + rs.Length, string.Join(",", rs.SelectMany(r => r.sharedMaterials).Where(m => m).Select(m => m.name + ":" + m.shader.name.Split('/').Last() + (m.renderQueue > 2900 ? "(T)" : "")).Distinct().Take(6))));
                    float distance = b.extents.magnitude / Mathf.Sin(15 * Mathf.Deg2Rad);
                    camera.transform.rotation = Quaternion.Euler(15, 215, 0); camera.transform.position = b.center - camera.transform.forward * distance;
                    camera.nearClipPlane = Mathf.Max(0.01f, distance * 0.05f); camera.farClipPlane = distance * 3; camera.Render();
                    RenderTexture.active = target; int slot = i % (Columns * Rows);
                    sheet.ReadPixels(new Rect(0, 0, Cell, Cell), slot % Columns * Cell, (Rows - 1 - slot / Columns) * Cell); RenderTexture.active = null;
                }
                Object.DestroyImmediate(go);
            }
            Save();
            EditorSceneManager.ClosePreviewScene(scene); Object.DestroyImmediate(target);
            File.WriteAllText("Temp/ptk_w.tsv", csv.ToString());
            return paths.Count + " measured";
        }
    }
}
