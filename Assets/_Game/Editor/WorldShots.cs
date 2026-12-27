using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using static ProtectTheKing.EditorTools.WorldLayout;

namespace ProtectTheKing.EditorTools
{
    /// Renders a sheet of views of the open world to Temp, to check how it looks.
    static class WorldShots
    {
        const int W = 480, H = 270;

        static (Vector3, Vector3) Along(float index, float up = 0.4f, float turn = 0)
        {
            int i = Mathf.Clamp(Mathf.RoundToInt(index), 0, Route.Count - 1);
            var d = Quaternion.Euler(0, turn, 0) * new Vector3(PathDirection(i).x, 0, PathDirection(i).y);
            var p = new Vector3(Route[i].x, PathHeights[i] + 1.7f, Route[i].y);
            return (p, p + d * 10 + Vector3.up * up);
        }

        /// From height metres above the ground at a, looking at the ground at b plus up.
        static (Vector3, Vector3) Look(float ax, float height, float az, float bx, float up, float bz) =>
            (new Vector3(ax, Kit.GroundAt(ax, az) + height, az), new Vector3(bx, Kit.GroundAt(bx, bz) + up, bz));

        static int PathIndex(Vector3 p) { PathDistance(p.x, p.z, out int i); return i; }

        static string Target(string name) => (Application.isBatchMode ? "../" : "Temp/") + "ptk_" + name + ".png";

        /// What the player sees, evenly along the whole path, in the real night light: each row of three in another mood, with the fog and mist of the place.
        [BridgeCommand("shots")]
        public static string Shots() => InTheNight(() => Render(Enumerable.Range(0, 24).Select(i => Along(6 + i * (Route.Count - 22) / 23f)).ToArray(), Target("path"), true));

        /// The same between those places, looking a little to the side, where the forest and its oddments are.
        [BridgeCommand("shots2")]
        public static string MoreShots() => InTheNight(() => Render(Enumerable.Range(0, 24).Select(i => Along(6 + (i + 0.5f) * (Route.Count - 22) / 24f, 0.4f, i % 2 == 0 ? 38 : -38)).ToArray(), Target("side"), true));

        /// Pictures of any places, for checks. Temp/ptk_looks.txt: first line "night" or "bright", then one view in each line: "road n point turn" (as one walks there, from the far end) or "x height z  x height z" (eye and target, over the ground).
        [BridgeCommand("looks")]
        public static string Looks()
        {
            if (Kit.Ground == null) Kit.Ground = Terrain.activeTerrain;
            var lines = File.ReadAllLines("Temp/ptk_looks.txt").Where(l => l.Trim() != "").ToArray();
            float F(string s) => float.Parse(s, System.Globalization.CultureInfo.InvariantCulture);
            var views = lines.Skip(1).Select(l => l.Split(new[] { ' ' }, System.StringSplitOptions.RemoveEmptyEntries)).Select(p =>
                p[0] == "road" ? Along(Roads[(int)F(p[1])][Mathf.Clamp((int)F(p[2]), 0, Roads[(int)F(p[1])].Length - 1)], 0.4f, F(p[3])) : Look(F(p[0]), F(p[1]), F(p[2]), F(p[3]), F(p[4]), F(p[5]))).ToArray();
            if (lines[0].Trim() == "night") return InTheNight(() => Render(views, Target("looks"), true));
            var sun = RenderSettings.sun;
            float light = sun.intensity, fog = RenderSettings.fogDensity;
            Color sky = RenderSettings.ambientSkyColor, side = RenderSettings.ambientEquatorColor, low = RenderSettings.ambientGroundColor;
            try
            {
                sun.intensity = 5;
                RenderSettings.ambientSkyColor = RenderSettings.ambientEquatorColor = RenderSettings.ambientGroundColor = new Color(0.5f, 0.55f, 0.65f);
                RenderSettings.fogDensity = 0.0012f;
                return Render(views, Target("looks"));
            }
            finally
            {
                sun.intensity = light;
                RenderSettings.fogDensity = fog;
                (RenderSettings.ambientSkyColor, RenderSettings.ambientEquatorColor, RenderSettings.ambientGroundColor) = (sky, side, low);
            }
        }

        /// The moods and the lamps change the scene's light, so everything is put back afterwards.
        static string InTheNight(System.Func<string> render)
        {
            Color sky = RenderSettings.ambientSkyColor, side = RenderSettings.ambientEquatorColor, low = RenderSettings.ambientGroundColor, fog = RenderSettings.fogColor;
            float density = RenderSettings.fogDensity;
            var moon = RenderSettings.sun;
            var moonColour = moon.color;
            float moonLight = moon.intensity;
            var lamps = Object.FindObjectsByType<Light>(FindObjectsInactive.Exclude, FindObjectsSortMode.None).Where(l => l.type == LightType.Point).Select(l => (light: l, own: l.intensity)).ToArray();
            try
            {
                foreach (var l in lamps) l.light.intensity = l.own * Night.LampBoost;
                return render();
            }
            finally
            {
                foreach (var l in lamps) l.light.intensity = l.own;
                NightMoods.Hide();
                (RenderSettings.ambientSkyColor, RenderSettings.ambientEquatorColor, RenderSettings.ambientGroundColor) = (sky, side, low);
                (RenderSettings.fogColor, RenderSettings.fogDensity) = (fog, density);
                (moon.color, moon.intensity) = (moonColour, moonLight);
            }
        }

        /// Close-ups and overviews under extra light. For batch runs on a test copy.
        public static void Details()
        {
            RenderSettings.sun.intensity = 5;
            RenderSettings.ambientSkyColor = RenderSettings.ambientEquatorColor = RenderSettings.ambientGroundColor = new Color(0.5f, 0.55f, 0.65f);
            RenderSettings.fogDensity = 0.0012f;
            int bridge = Bridges[0].RouteIndex;
            Render(new[]
            {
                Look(300, 330, 60, 800, 0, 800), Look(1000, 300, 700, 1500, 0, 1500), Look(1100, 70, 1130, 960, 0, 1290), Look(1010, 4, 1180, 985, 10, 1283),
                Look(858, 4, 797, 784, 6, 845), Look(1185, 12, 985, 1152, 8, 1038), Look(1640, 5, 1310, 1705, 14, 1391), Look(840, 40, 640, 980, 0, 640),
                Along(bridge - 14, -1), Along(Bridges[1].RouteIndex - 14, -1), Along(Bridges[2].RouteIndex - 14, -1), Look(470, 45, 560, 700, 0, 900)
            }, Target("nature"));
            Render(new[]
            {
                Look(400, 150, 120, 440, 0, 340), Look(560, 60, 190, 430, 0, 340), Look(430, 1.7f, 322, 405, 3, 345), Look(452, 2, 300, 432, 2, 345), Look(345, 9, 322, 305, 1, 342), Look(500, 9, 338, 540, 1, 310),
                Along(48), Along(62), Look(575, 14, 500, 540, 3, 455), Look(1350, 90, 1480, 1560, 0, 1690), Along(NearestIndex(OuterGate.Position) - 22, 6), Along(NearestIndex(OuterGate.Position) + 10, 3),
                Along(NearestIndex(InnerGate.Position) - 14, 4), Along(NearestIndex(KeepDoor.Position) - 22, 8), Along(NearestIndex(KeepDoor.Position) + 4, 1), Look(1500, 50, 1620, 1600, 5, 1730), Look(1660, 45, 1800, 1600, 5, 1700), Look(1480, 30, 1700, 1520, 0, 1610)
            }, Target("places"));

            // One view of every place beside the path, seen from the path's side.
            var views = new List<(Vector3, Vector3)>();
            var seen = new List<Vector3>();
            foreach (var name in new[] { "World/Wilds" })
                foreach (var r in GameObject.Find(name).GetComponentsInChildren<MeshRenderer>().OrderBy(r => PathIndex(r.bounds.center)))
                {
                    var b = r.bounds;
                    if (name.EndsWith("Rocks") ? b.size.y < 9 || b.size.x > 45 : b.size.magnitude < 1.5f) continue;
                    if (seen.Any(c => Vector3.Distance(c, b.center) < 22) || views.Count >= 42) continue;
                    seen.Add(b.center);
                    var path = Route[PathIndex(b.center)];
                    var away = new Vector3(path.x - b.center.x, 0, path.y - b.center.z);
                    if (away.magnitude < 4) away = new Vector3(PathDirection(PathIndex(b.center)).x, 0, PathDirection(PathIndex(b.center)).y) * -1;
                    var eye = b.center + away.normalized * Mathf.Clamp(b.extents.magnitude * 1.8f, 7, 14);
                    eye.y = Mathf.Max(Kit.GroundAt(eye.x, eye.z) + 2, b.center.y + 1);
                    Debug.Log("PTK place " + views.Count + " " + r.name + " " + b.center);
                    views.Add((eye, b.center));
                }
            Render(views.ToArray(), Target("landmarks"));
        }

        static string Render((Vector3 position, Vector3 target)[] views, string file, bool night = false)
        {
            var moods = Object.FindFirstObjectByType<NightMoods>();
            var weather = Object.FindFirstObjectByType<FogWeather>();
            var mist = Object.FindFirstObjectByType<MistField>();
            var camera = new GameObject("Shot Camera") { hideFlags = HideFlags.HideAndDontSave }.AddComponent<Camera>();
            var target = new RenderTexture(W, H, 24);
            int rows = (views.Length + 2) / 3, shown = 0;
            void Mist(UnityEngine.Rendering.ScriptableRenderContext context, Camera c) { if (c == camera) mist.DrawFor(c, shown * 7); }
            if (night) UnityEngine.Rendering.RenderPipelineManager.beginCameraRendering += Mist;
            var sheet = new Texture2D(W * 3, H * rows, TextureFormat.RGB24, false);
            try
            {
                camera.enabled = false;
                camera.fieldOfView = 65;
                camera.nearClipPlane = 0.1f;
                camera.farClipPlane = RenderSettings.fogDensity < 0.005f ? 1800 : FogWeather.DistanceAt(RenderSettings.fogDensity) + 25;
                camera.targetTexture = target;
                camera.GetUniversalAdditionalCameraData().renderPostProcessing = true;
                for (int i = 0; i < views.Length; i++)
                {
                    camera.transform.position = views[i].position;
                    camera.transform.LookAt(views[i].target);
                    if (night)
                    {
                        shown = i;
                        moods.Show((NightMood)(i / 3 % 6));
                        RenderSettings.fogDensity = weather.DensityFor(views[i].position, out var shade);
                        RenderSettings.fogColor = shade;
                        camera.farClipPlane = FogWeather.DistanceAt(RenderSettings.fogDensity) + 25;
                    }
                    var watch = System.Diagnostics.Stopwatch.StartNew();
                    camera.Render();
                    RenderTexture.active = target;
                    sheet.ReadPixels(new Rect(0, 0, W, H), i % 3 * W, (rows - 1 - i / 3) * H); // Waits for the GPU to finish.
                    RenderTexture.active = null;
                    Debug.Log("PTK view " + i + " took " + watch.ElapsedMilliseconds + " ms");
                }
                sheet.Apply();
                System.IO.File.WriteAllBytes(file, sheet.EncodeToPNG());
            }
            finally
            {
                if (night) UnityEngine.Rendering.RenderPipelineManager.beginCameraRendering -= Mist;
                RenderTexture.active = null;
                camera.targetTexture = null;
                Object.DestroyImmediate(camera.gameObject);
                Object.DestroyImmediate(target);
                Object.DestroyImmediate(sheet);
            }
            return "saved " + file;
        }
    }
}
