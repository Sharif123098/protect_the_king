using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using static ProtectTheKing.EditorTools.WorldLayout;

namespace ProtectTheKing.EditorTools
{
    /// Checks on the open World scene: can the route be walked, and how fast does it draw.
    static class WorldChecks
    {
        [BridgeCommand("walk")]
        public static string Walk()
        {
            var player = GameObject.FindWithTag("Player");
            if (Kit.Ground == null) Kit.Ground = Terrain.activeTerrain; // forgotten when scripts are compiled
            if (player != null) player.SetActive(false); // It would count as an obstacle at the start.
            try { return WalkRoute(); }
            finally { if (player != null) player.SetActive(true); }
        }

        static string WalkRoute()
        {
            Physics.SyncTransforms();
            var log = new StringBuilder();
            int blocked = 0, steep = 0;
            float previous = float.NaN, worst = 0;
            var route = Route;
            for (int i = 0; i < route.Count; i++)
            {
                if (Ways.Any(w => w.From == i)) previous = float.NaN; // another way begins
                var p = route[i];
                float ground = Kit.Ground.SampleHeight(new Vector3(p.x, 0, p.y));
                if (!Physics.Raycast(new Vector3(p.x, ground + 5, p.y), Vector3.down, out var hit, 12)) { log.AppendLine("no floor at " + p); continue; }
                var foot = hit.point + Vector3.up * 0.35f;
                // The path is 5 m wide, so it counts as open if there is room anywhere across its middle.
                var dir = PathDirection(i);
                var side = new Vector3(dir.y, 0, -dir.x);
                bool open = new[] { 0f, 0.8f, -0.8f, 1.6f, -1.6f }.Any(s =>
                    !Physics.CheckCapsule(foot + side * s + Vector3.up * 0.4f, foot + side * s + Vector3.up * 1.6f, 0.4f));
                if (!open)
                {
                    blocked++;
                    log.AppendLine("blocked at " + p + " by " + string.Join(", ", Physics.OverlapCapsule(foot + Vector3.up * 0.4f, foot + Vector3.up * 1.6f, 0.4f).Select(c => c.name)));
                }
                if (i > 0 && !float.IsNaN(previous))
                {
                    float slope = Mathf.Atan2(Mathf.Abs(hit.point.y - previous), Vector2.Distance(p, route[i - 1])) * Mathf.Rad2Deg;
                    worst = Mathf.Max(worst, slope);
                    if (slope > 40) { steep++; log.AppendLine("steep " + slope.ToString("0") + " degrees at " + p); }
                }
                previous = hit.point.y;
            }
            return "walk: " + route.Count + " points, blocked " + blocked + ", too steep " + steep + ", steepest " + worst.ToString("0") + " degrees\n" + log;
        }

        /// Remembers the saved game, before a test play.
        [BridgeCommand("keepsave")]
        public static string KeepSave()
        {
            UnityEditor.SessionState.SetString("kept.ptk.save", PlayerPrefs.GetString("ptk.save", ""));
            foreach (string key in Counts) UnityEditor.SessionState.SetInt("kept." + key, PlayerPrefs.GetInt(key, int.MinValue));
            return "kept: " + PlayerPrefs.GetString("ptk.save", "nothing");
        }

        /// What a test play has changed in the saved game is put back as KeepSave found it.
        [BridgeCommand("backsave")]
        public static string BackSave()
        {
            string save = UnityEditor.SessionState.GetString("kept.ptk.save", "none");
            if (save == "none") return "ERROR nothing was kept";
            if (save == "") PlayerPrefs.DeleteKey("ptk.save"); else PlayerPrefs.SetString("ptk.save", save);
            foreach (string key in Counts) { int n = UnityEditor.SessionState.GetInt("kept." + key, int.MinValue); if (n == int.MinValue) PlayerPrefs.DeleteKey(key); else PlayerPrefs.SetInt(key, n); }
            PlayerPrefs.Save();
            return "back again";
        }
        static readonly string[] Counts = { "ptk.relics", "ptk.best", "ptk.won", "ptk.bestscore" };

        /// Can the king and his men walk every road from end to end on the baked ground?
        [BridgeCommand("ways")]
        public static string WalkWays()
        {
            var surface = Object.FindFirstObjectByType<Unity.AI.Navigation.NavMeshSurface>();
            if (surface == null || surface.navMeshData == null) return "ERROR no walkable ground in the scene";
            if (Kit.Ground == null) Kit.Ground = Terrain.activeTerrain;
            var loaded = UnityEngine.AI.NavMesh.AddNavMeshData(surface.navMeshData);
            try { return EscortGround.Report(); }
            finally { loaded.Remove(); }
        }

        /// Would the king's carriage scrape along something? Sweeps its box over the way as it lies in the escort.
        [BridgeCommand("cartway")]
        public static string CartWay()
        {
            var path = Object.FindFirstObjectByType<RoyalPath>();
            var cart = Object.FindFirstObjectByType<Cart>();
            if (path == null || cart == null) return "ERROR no escort in the scene";
            Physics.SyncTransforms();
            var names = new Dictionary<string, int>();
            var log = new StringBuilder();
            int touched = 0, counted = 0, swept = 0;
            var done = new HashSet<Vector3>();
            float middle = (CartBody.Tail + CartBody.Nose) * 0.5f, length = CartBody.Nose - CartBody.Tail;
            foreach (Road road in System.Enum.GetValues(typeof(Road)))
            {
                path.Use(road);
                for (int i = 28; i < path.Count - 11; i++) if (done.Add(path[i])) { swept++; Sweep(i, road); }
            }
            path.Use(Road.Forest);
            void Sweep(int i, Road road)
            {
                var way = path.Direction(i);
                float rise = (path[i + 1].y - path[i - 1].y) / Mathf.Max(1, Vector2.Distance(new Vector2(path[i + 1].x, path[i + 1].z), new Vector2(path[i - 1].x, path[i - 1].z)));
                var lie = Quaternion.LookRotation(new Vector3(way.x, rise, way.z));
                var hits = Physics.OverlapBox(path[i] + lie * new Vector3(0, 2.05f, middle), new Vector3(1.15f, 1.15f, length * 0.5f), lie, ~0, QueryTriggerInteraction.Ignore).Where(c => !(c is TerrainCollider) && !(c is CharacterController)).ToArray();
                if (hits.Length == 0) return;
                touched++;
                foreach (var c in hits) names[c.name] = names.TryGetValue(c.name, out int n) ? n + 1 : 1;
                if (touched <= 40) log.AppendLine(road + " " + i + " " + path[i] + ": " + string.Join(", ", hits.Select(c => c.transform.parent != null ? c.transform.parent.name + "/" + c.name : c.name).Distinct().Take(4)));
            }
            // Trees belong to the terrain, which the sweep leaves out: their trunks are measured one by one.
            var data = Terrain.activeTerrain.terrainData;
            var trunks = data.treePrototypes.Select(p => p.prefab != null ? p.prefab.GetComponentInChildren<CapsuleCollider>() : null).ToArray();
            int grazed = 0;
            float least = 99;
            foreach (var tree in data.treeInstances)
            {
                var foot = Vector3.Scale(tree.position, data.size) + Terrain.activeTerrain.transform.position;
                if (PathDistance(foot.x, foot.z, out int at) > 6 || CastleDistance(foot.x, foot.z) < 0) continue;
                var trunk = trunks[tree.prototypeIndex];
                float room = PathDistance(foot.x, foot.z, out _) - (trunk != null ? trunk.radius * tree.widthScale : 0.1f);
                counted++;
                least = Mathf.Min(least, room);
                if (room > 1.25f) continue;
                grazed++;
                if (grazed <= 15) log.AppendLine("tree " + data.treePrototypes[tree.prototypeIndex].prefab.name + " at " + at + " " + foot + " leaves " + room.ToString("0.00"));
            }
            log.Insert(0, "trees within 6 m: " + counted + ", too near " + grazed + ", least room beside the middle of the road " + least.ToString("0.0") + " m\n");
            return "cartway: " + swept + " points, touched " + touched + "\n" + string.Join(", ", names.OrderByDescending(n => n.Value).Take(25).Select(n => n.Key + " " + n.Value)) + "\n" + log;
        }

        /// Draws 1080p frames without a pause at 16 places along the route, as a running game does.
        /// Only nearby lamps are on, as NightLights does while playing.
        [BridgeCommand("speed")]
        public static string Speed() => Measure(false);

        /// The same with the patches of mist, which are drawn only while playing.
        [BridgeCommand("speedmist")]
        public static string SpeedWithMist() => Measure(true);

        static string Measure(bool misty)
        {
            var mist = Object.FindFirstObjectByType<MistField>();
            var camera = new GameObject("Speed Camera") { hideFlags = HideFlags.HideAndDontSave }.AddComponent<Camera>();
            var target = new RenderTexture(1920, 1080, 24);
            var pixel = new Texture2D(1, 1, TextureFormat.RGB24, false);
            var times = new List<(double ms, int index)>();
            void Mist(UnityEngine.Rendering.ScriptableRenderContext context, Camera c) { if (c == camera) mist.DrawFor(c, 0); }
            if (misty) UnityEngine.Rendering.RenderPipelineManager.beginCameraRendering += Mist;
            float fog = RenderSettings.fogDensity;
            var lamps = Object.FindObjectsByType<Light>(FindObjectsInactive.Exclude, FindObjectsSortMode.None).Where(l => l.type == LightType.Point && l.enabled).ToList();
            try
            {
                camera.enabled = false;
                camera.fieldOfView = 65;
                camera.nearClipPlane = 0.1f;
                RenderSettings.fogDensity = fog * 0.7f; // A clear moment: more to draw than usual.
                camera.farClipPlane = FogWeather.DistanceAt(RenderSettings.fogDensity) + 25;
                camera.targetTexture = target;
                camera.GetUniversalAdditionalCameraData().renderPostProcessing = true;
                const int places = 16, frames = 40, warmUp = 12;
                for (int pass = 0; pass < 2; pass++) // The first pass only warms up shaders and textures.
                    for (int place = 0; place < places; place++)
                    {
                        int i = place * (Route.Count - 12) / (places - 1);
                        var d = PathDirection(i);
                        var forward = new Vector3(d.x, 0, d.y);
                        var start = new Vector3(Route[i].x, PathHeights[i] + 1.7f, Route[i].y);
                        foreach (var l in lamps) l.enabled = (l.transform.position - start).sqrMagnitude < 55 * 55;
                        var watch = new Stopwatch();
                        for (int f = 0; f < warmUp + frames; f++)
                        {
                            camera.transform.SetPositionAndRotation(start + forward * (f * 0.06f), Quaternion.LookRotation(forward));
                            camera.Render();
                            if (f != warmUp - 1 && f != warmUp + frames - 1) continue;
                            RenderTexture.active = target;
                            pixel.ReadPixels(new Rect(0, 0, 1, 1), 0, 0); // Waits for the graphics card.
                            RenderTexture.active = null;
                            if (f == warmUp - 1) watch.Start();
                        }
                        if (pass == 1) times.Add((watch.Elapsed.TotalMilliseconds / frames, i));
                    }
            }
            finally
            {
                if (misty) UnityEngine.Rendering.RenderPipelineManager.beginCameraRendering -= Mist;
                RenderSettings.fogDensity = fog;
                foreach (var l in lamps) l.enabled = true;
                RenderTexture.active = null;
                camera.targetTexture = null;
                Object.DestroyImmediate(camera.gameObject);
                Object.DestroyImmediate(target);
                Object.DestroyImmediate(pixel);
            }
            return "speed at 1080p: average " + times.Average(t => t.ms).ToString("0.0") + " ms, slowest place " + times.Max(t => t.ms).ToString("0.0") + " ms\nby place: " +
                   string.Join(" ", times.Select(t => t.index + "=" + t.ms.ToString("0.0")));
        }
    }
}
