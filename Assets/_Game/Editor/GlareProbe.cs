using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace ProtectTheKing.EditorTools
{
    /// Looks for dots that are no number or far too bright, in the picture before the glow is laid over it. A computer's card forgives them,
    /// a phone's card smears them over half the screen. Plan word: glare, or glare name (then pictures show where: magenta = no number, red = too bright).
    static class GlareProbe
    {
        const int W = 960, H = 540;
        static Texture2D read;

        public static string Do(string name)
        {
            var eye = Camera.main;
            var more = eye.GetUniversalAdditionalCameraData();
            var target = RenderTexture.GetTemporary(W, H, 24, RenderTextureFormat.ARGBFloat, RenderTextureReadWrite.Linear);
            if (read == null) read = new Texture2D(W, H, TextureFormat.RGBAFloat, false, true);
            var (at, way, before, post) = (eye.transform.position, eye.transform.rotation, eye.targetTexture, more.renderPostProcessing);
            more.renderPostProcessing = false;
            eye.targetTexture = target;
            var words = new List<string>();
            for (int i = 0; i < 8; i++)
            {
                if (i > 0) eye.transform.rotation = Quaternion.Euler(i % 2 == 0 ? 12 : 38, way.eulerAngles.y + i * 45, 0); // the first look is the player's own
                Object.FindFirstObjectByType<MistField>()?.DrawFor(eye, Time.time);
                if (Adventures.Instance != null) Adventures.Instance.Draw();
                Wonders.DrawAgain(); RealmPainter.DrawAgain();
                eye.Render();
                RenderTexture.active = target;
                read.ReadPixels(new Rect(0, 0, W, H), 0, 0);
                RenderTexture.active = null;
                var dots = read.GetRawTextureData<Vector4>();
                int none = 0, below = 0, hot = 0, burning = 0; float most = 0; Vector2Int worst = default, first = default;
                for (int d = 0; d < dots.Length; d++)
                {
                    var c = dots[d];
                    float m = Mathf.Max(c.x, Mathf.Max(c.y, c.z));
                    if (float.IsNaN(c.x + c.y + c.z) || float.IsInfinity(c.x + c.y + c.z)) { if (none++ == 0) first = new Vector2Int(d % W, d / W); continue; }
                    if (Mathf.Min(c.x, Mathf.Min(c.y, c.z)) < -0.001f) below++;
                    if (m > 4) hot++;
                    if (m > 30) burning++;
                    if (m > most) { most = m; worst = new Vector2Int(d % W, d / W); }
                }
                words.Add("  " + i * 45 + ": none " + none + (none > 0 ? " at " + first : "") + ", below 0: " + below + ", >4: " + hot + ", >30: " + burning + ", most " + most.ToString("0.0") + " at " + worst);
                if (name != "" && (none > 0 || burning > 0)) Paint(dots, name + "_" + i);
            }
            eye.transform.SetPositionAndRotation(at, way);
            eye.targetTexture = before;
            more.renderPostProcessing = post;
            RenderTexture.ReleaseTemporary(target);
            return "glare at " + at.ToString("0") + "\n" + string.Join("\n", words);
        }

        /// Hangs one tiny dot of the greatest brightness before the eye, left of the middle: what a phone's card makes of a dot that is no number.
        public static void Spark(bool on)
        {
            var old = GameObject.Find("Glare Spark");
            if (old != null) Object.DestroyImmediate(old);
            if (!on) return;
            var spark = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Object.DestroyImmediate(spark.GetComponent<Collider>());
            spark.name = "Glare Spark";
            spark.transform.SetParent(Camera.main.transform, false);
            spark.transform.localPosition = new Vector3(-1.2f, 0.1f, 2);
            spark.transform.localScale = Vector3.one * 0.05f;
            var paint = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
            paint.SetColor("_BaseColor", new Color(60, 60, 60, 1));
            spark.GetComponent<Renderer>().sharedMaterial = paint;
        }

        static RenderTexture small, wide;
        static Texture2D tiny;
        static float until;
        static int caught, leaps;
        static Texture2D last;
        static string told = "";
        static readonly List<Vector2> halves = new List<Vector2>();

        /// steady 6: for so many seconds, how bright the left and the right half of the finished picture are, and how much that jumps from one picture to the next.
        public static void Watch(float seconds) { until = Time.time + seconds; halves.Clear(); told = ""; leaps = 0; }

        /// Every frame. Gives the outcome when the time is over.
        public static string Frame()
        {
            if (until == 0 || Camera.main == null) return null;
            const int w = 480, h = 270;
            if (small == null) { small = new RenderTexture(w, h, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB); wide = new RenderTexture(w, h, 24, RenderTextureFormat.DefaultHDR); tiny = new Texture2D(w, h, TextureFormat.RGB24, false); }
            var eye = Camera.main;
            var before = eye.targetTexture;
            eye.targetTexture = wide;
            Object.FindFirstObjectByType<MistField>()?.DrawFor(eye, Time.time);
            eye.Render();
            eye.targetTexture = before;
            Graphics.Blit(wide, small);
            RenderTexture.active = small;
            tiny.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            RenderTexture.active = null;
            var dots = tiny.GetRawTextureData<byte>();
            float left = 0, right = 0;
            for (int i = 0; i < dots.Length; i++) if (i / 3 % w < w / 2) left += dots[i]; else right += dots[i];
            var now = new Vector2(left, right) / (dots.Length / 2);
            var step = halves.Count > 0 ? now - halves[halves.Count - 1] : Vector2.zero;
            if (leaps < 5 && last != null && Mathf.Max(Mathf.Abs(step.x), Mathf.Abs(step.y)) > 3.5f) // a smaller leap: the picture before and after it
            {
                File.WriteAllBytes("Temp/ptk_leap_" + leaps + "a.png", last.EncodeToPNG());
                File.WriteAllBytes("Temp/ptk_leap_" + leaps++ + "b.png", tiny.EncodeToPNG());
                told += "; leap " + step.ToString("0.0") + " after " + Time.deltaTime.ToString("0.000") + " s at " + Time.timeSinceLevelLoad.ToString("0.0") + ", moon " + (RenderSettings.sun != null ? RenderSettings.sun.intensity : 0).ToString("0.00") + ", sky " + RenderSettings.ambientSkyColor.maxColorComponent.ToString("0.000") + ", fog " + RenderSettings.fogDensity.ToString("0.0000") + ", lamps " + Object.FindObjectsByType<Light>(FindObjectsSortMode.None).Count(l => l.enabled && l.intensity > 0.01f);
            }
            if (last == null) last = new Texture2D(w, h, TextureFormat.RGB24, false);
            last.LoadRawTextureData(dots); last.Apply();
            if (caught < 4 && halves.Count > 0 && Mathf.Max(now.x - halves[halves.Count - 1].x, now.y - halves[halves.Count - 1].y) > 12) // a flash: keep it, and what lay under it
            {
                File.WriteAllBytes("Temp/ptk_flash_" + caught + ".png", tiny.EncodeToPNG());
                File.WriteAllText("Temp/ptk_flash_" + caught++ + ".txt", now + " after " + halves[halves.Count - 1] + "\n" + Do("flash" + (caught - 1)));
            }
            halves.Add(now);
            if (Time.time < until) return null;
            until = 0;
            float jumpL = 0, jumpR = 0;
            for (int i = 1; i < halves.Count; i++) { jumpL = Mathf.Max(jumpL, Mathf.Abs(halves[i].x - halves[i - 1].x)); jumpR = Mathf.Max(jumpR, Mathf.Abs(halves[i].y - halves[i - 1].y)); }
            return "steady over " + halves.Count + " pictures: left " + halves.Min(v => v.x).ToString("0.0") + " to " + halves.Max(v => v.x).ToString("0.0") + ", jump " + jumpL.ToString("0.0") + "; right " + halves.Min(v => v.y).ToString("0.0") + " to " + halves.Max(v => v.y).ToString("0.0") + ", jump " + jumpR.ToString("0.0") + " (of 255)" + told;
        }

        static void Paint(Unity.Collections.NativeArray<Vector4> dots, string name)
        {
            var picture = new Texture2D(W, H, TextureFormat.RGB24, false);
            var all = new Color32[W * H];
            for (int d = 0; d < all.Length; d++)
            {
                var c = dots[d];
                float m = Mathf.Max(c.x, Mathf.Max(c.y, c.z));
                all[d] = float.IsNaN(c.x + c.y + c.z) || float.IsInfinity(c.x + c.y + c.z) ? new Color32(255, 0, 255, 255) : m > 30 ? new Color32(255, 0, 0, 255) : (Color32)new Color(Mathf.Sqrt(Mathf.Max(0, c.x)), Mathf.Sqrt(Mathf.Max(0, c.y)), Mathf.Sqrt(Mathf.Max(0, c.z)));
            }
            picture.SetPixels32(all);
            File.WriteAllBytes("Temp/ptk_glare_" + name + ".png", picture.EncodeToPNG());
            Object.DestroyImmediate(picture);
        }

        /// Gives the lost corners of the game's own saved meshes a direction, without building them anew.
        [BridgeCommand("mendnormals")]
        public static string MendAll()
        {
            int meshes = 0, corners = 0;
            foreach (var path in UnityEditor.AssetDatabase.FindAssets("t:Mesh", new[] { "Assets/_Game" }).Select(UnityEditor.AssetDatabase.GUIDToAssetPath).Distinct())
                foreach (var mesh in UnityEditor.AssetDatabase.LoadAllAssetsAtPath(path).OfType<Mesh>())
                {
                    var normals = mesh.normals;
                    if (normals.Length == 0) continue;
                    int lost = Shape.Mend(mesh.vertices, normals, mesh.triangles);
                    if (lost == 0) continue;
                    mesh.normals = normals;
                    UnityEditor.EditorUtility.SetDirty(mesh);
                    UnityEditor.AssetDatabase.SaveAssetIfDirty(mesh);
                    meshes++; corners += lost;
                }
            return "mended " + corners + " corners of " + meshes + " meshes";
        }

        /// Corners of all meshes in the world and in the game's own files that have no direction: their light comes out as no number.
        [BridgeCommand("lostnormals")]
        public static string Lost()
        {
            var meshes = UnityEditor.AssetDatabase.FindAssets("t:Mesh", new[] { "Assets" }).SelectMany(g => UnityEditor.AssetDatabase.LoadAllAssetsAtPath(UnityEditor.AssetDatabase.GUIDToAssetPath(g))).OfType<Mesh>()
                .Concat(Object.FindObjectsByType<MeshFilter>(FindObjectsInactive.Include).Select(f => f.sharedMesh)).Where(m => m != null).Distinct().ToList();
            var bad = new List<(string, int)>();
            foreach (var m in meshes)
            {
                if (!m.isReadable && !UnityEditor.EditorUtility.IsPersistent(m)) continue;
                var n = m.normals;
                int lost = n.Count(v => !(v.sqrMagnitude > 1e-4f));
                if (lost > 0) bad.Add((m.name + " (" + UnityEditor.AssetDatabase.GetAssetPath(m) + ") " + lost + " of " + n.Length, lost));
            }
            return meshes.Count + " meshes, " + bad.Count + " with lost corners\n" + string.Join("\n", bad.OrderByDescending(b => b.Item2).Take(60).Select(b => b.Item1));
        }
    }
}
