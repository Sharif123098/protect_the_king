using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace ProtectTheKing.EditorTools
{
    /// Measures the art packs' prefabs and renders contact sheets. Reads only; writes to Temp.
    static class PrefabProbe
    {
        const string Fantasy = "Assets/Mega Fantasy Props Pack/Prefabs";
        const string Nature = "Assets/EmaceArt/NecroPOLY Dark Corners/Prefabs/Assets/Nature";
        const string Terrain = "Assets/TerrainSampleAssets/Prefabs";
        const string Roads = "Assets/EmaceArt/NecroPOLY Dark Corners/Prefabs/Assets/Roads";
        const string Lanterns = "Assets/Laterns and candles/Prefabs";
        const int Cell = 160, Columns = 10;

        [BridgeCommand("probe")]
        static string Probe()
        {
            string[] skip = { "/Bricks/", "/Books/", "/On Table/", "/Cutting boards/", "/Candels/", "/Beds/", "/Wall Canvas/" };
            var paths = AssetDatabase.FindAssets("t:Prefab", new[] { Fantasy, Nature, Terrain, Roads, Lanterns })
                .Select(AssetDatabase.GUIDToAssetPath).Distinct()
                .Where(p => !skip.Any(p.Contains)).OrderBy(p => p).ToList();

            var csv = new StringBuilder("index\tpath\tsizeX\tsizeY\tsizeZ\tminX\tminY\tminZ\ttris\trenderers\tmaterials\tcolliders\tlods\tlights\n");
            var scene = EditorSceneManager.NewPreviewScene();
            var target = new RenderTexture(Cell, Cell, 24);
            Texture2D sheet = null;
            int sheetNumber = 0, perSheet = Columns * 8;
            try
            {
                var camera = new GameObject("cam").AddComponent<Camera>();
                EditorSceneManager.MoveGameObjectToScene(camera.gameObject, scene);
                camera.scene = scene;
                camera.targetTexture = target;
                camera.clearFlags = CameraClearFlags.SolidColor;
                camera.backgroundColor = new Color(0.45f, 0.55f, 0.65f);
                camera.fieldOfView = 30;
                var light = new GameObject("sun").AddComponent<Light>();
                EditorSceneManager.MoveGameObjectToScene(light.gameObject, scene);
                light.type = LightType.Directional;
                light.intensity = 1.5f;
                light.transform.rotation = Quaternion.Euler(45, 30, 0);

                for (int i = 0; i < paths.Count; i++)
                {
                    if (i % perSheet == 0) { Save(sheet, sheetNumber++); sheet = new Texture2D(Cell * Columns, Cell * 8, TextureFormat.RGB24, false); }
                    var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(paths[i]);
                    var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
                    go.transform.position = Vector3.zero;
                    var renderers = go.GetComponentsInChildren<Renderer>().Where(r => !(r is ParticleSystemRenderer)).ToArray();
                    if (renderers.Length > 0)
                    {
                        var b = renderers[0].bounds;
                        foreach (var r in renderers) b.Encapsulate(r.bounds);
                        long tris = go.GetComponentsInChildren<MeshFilter>().Where(f => f.sharedMesh)
                            .Sum(f => Enumerable.Range(0, f.sharedMesh.subMeshCount).Sum(s => (long)f.sharedMesh.GetIndexCount(s) / 3));
                        var mats = renderers.SelectMany(r => r.sharedMaterials).Distinct().Count();
                        csv.AppendLine(string.Join("\t", i, paths[i], F(b.size.x), F(b.size.y), F(b.size.z), F(b.min.x), F(b.min.y), F(b.min.z),
                            tris, renderers.Length, mats, go.GetComponentsInChildren<Collider>().Length,
                            go.GetComponentsInChildren<LODGroup>().Length, go.GetComponentsInChildren<Light>().Length));

                        float distance = b.extents.magnitude / Mathf.Sin(15 * Mathf.Deg2Rad);
                        camera.transform.rotation = Quaternion.Euler(20, 215, 0);
                        camera.transform.position = b.center - camera.transform.forward * distance;
                        camera.nearClipPlane = Mathf.Max(0.01f, distance * 0.05f);
                        camera.farClipPlane = distance * 3;
                        camera.Render();
                        RenderTexture.active = target;
                        int slot = i % perSheet;
                        sheet.ReadPixels(new Rect(0, 0, Cell, Cell), slot % Columns * Cell, (7 - slot / Columns) * Cell);
                        RenderTexture.active = null;
                    }
                    Object.DestroyImmediate(go);
                }
                Save(sheet, sheetNumber);
            }
            finally
            {
                RenderTexture.active = null;
                EditorSceneManager.ClosePreviewScene(scene);
                Object.DestroyImmediate(target);
            }
            File.WriteAllText("Temp/ptk_probe.tsv", csv.ToString());
            return paths.Count + " prefabs measured, " + sheetNumber + " sheets";
        }

        static string F(float v) => v.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture);

        static void Save(Texture2D sheet, int number)
        {
            if (sheet == null) return;
            sheet.Apply();
            File.WriteAllBytes("Temp/ptk_sheet" + number + ".png", sheet.EncodeToPNG());
            Object.DestroyImmediate(sheet);
        }
    }
}
