using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using static ProtectTheKing.EditorTools.WorldLayout;

namespace ProtectTheKing.EditorTools
{
    /// Menu: Tools > Protect The King > Rebuild World. Recreates World.unity from scratch.
    public static class WorldBuilder
    {
        public const string ScenePath = "Assets/_Game/Scenes/World.unity";

        [MenuItem("Tools/Protect The King/Rebuild World (replaces World scene)")]
        static void RebuildFromMenu()
        {
            if (!EditorUtility.DisplayDialog("Rebuild World", "This recreates World.unity and replaces any changes you made in that scene by hand.", "Rebuild", "Cancel")) return;
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) Debug.Log(Build());
        }

        [BridgeCommand("build")]
        static string Build()
        {
            for (int i = 0; i < SceneManager.sceneCount; i++)
            {
                var open = SceneManager.GetSceneAt(i);
                // A never-saved scene holding only our World object is a leftover of a failed build.
                bool leftover = open.path == "" && open.rootCount == 1 && open.GetRootGameObjects()[0].name == "World";
                if (open.isDirty && !leftover) return "ERROR unsaved changes in " + open.name;
            }

            var watch = System.Diagnostics.Stopwatch.StartNew();
            var log = new StringBuilder();
            void Step(string name) { log.AppendLine(name + " done at " + watch.ElapsedMilliseconds + " ms"); }

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            Kit.Reset();
            var world = new GameObject("World").transform;
            var terrain = TerrainBuilder.Build(world);
            Step("Terrain");
            void Part(string name, System.Action<Transform> build)
            {
                build(Kit.Group(name, world));
                TerrainBuilder.CheckShape(terrain.terrainData, name);
                Physics.SyncTransforms(); // so later parts can feel for what already stands there
                Step(name);
            }
            Part("Water", WaterBuilder.Build);
            Part("Village", VillageBuilder.Build);
            Part("Castle", CastleBuilder.Build);
            Part("Landmarks A", LandmarkBuilderA.Build);
            Part("Landmarks B", LandmarkBuilderB.Build);
            RoadLights.Reset();
            Part("Places", PlaceBuilder.Build);
            Part("Sights", PlaceBuilder.Sights);
            Part("Rocks", RockBuilder.Build);
            Part("Wilds", WildsBuilder.Build);
            OpenViews();
            Part("Forest", parent => ForestBuilder.Build(terrain, parent));
            BuildLighting();
            BuildPlayer();
            log.AppendLine(EscortBuilder.Fill());
            Night.Apply(); // after the men: it also dims their own faint light

            Kit.EnsureFolder(Path.GetDirectoryName(ScenePath).Replace('\\', '/'));
            EditorSceneManager.SaveScene(scene, ScenePath);
            Kit.SaveGenerated();
            if (EditorBuildSettings.scenes.All(s => s.path != ScenePath))
                EditorBuildSettings.scenes = EditorBuildSettings.scenes.Append(new EditorBuildSettingsScene(ScenePath, true)).ToArray();
            Step("Saved");
            for (int i = 0; i < world.childCount; i++)
            {
                var filters = world.GetChild(i).GetComponentsInChildren<MeshFilter>().Where(f => f.sharedMesh).ToArray();
                log.AppendLine("  " + world.GetChild(i).name + ": " + filters.Length + " renderers, " + filters.Sum(f => (long)f.sharedMesh.triangles.Length / 3) + " triangles, " + world.GetChild(i).GetComponentsInChildren<Light>().Length + " lights");
            }
            log.AppendLine("all roads ~" + Route.Count * 2 + " m, trees and plants " + terrain.terrainData.treeInstanceCount +
                           ", renderers " + Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None).Length +
                           ", lamps " + Kit.Lights.Count + ", bridges " + Bridges.Count);
            long triangles = Object.FindObjectsByType<MeshFilter>(FindObjectsSortMode.None).Where(f => f.sharedMesh)
                .Sum(f => Enumerable.Range(0, f.sharedMesh.subMeshCount).Sum(i => (long)f.sharedMesh.GetIndexCount(i) / 3));
            log.AppendLine("triangles in buildings and props " + triangles);
            return log.ToString();
        }

        /// The menu is opened instead, so that the world's file may change underneath.
        [BridgeCommand("openmenu")]
        static string OpenMenu()
        {
            for (int i = 0; i < SceneManager.sceneCount; i++)
                if (SceneManager.GetSceneAt(i).isDirty) return "ERROR unsaved changes in " + SceneManager.GetSceneAt(i).name;
            EditorSceneManager.OpenScene("Assets/_Game/Scenes/Menu.unity");
            return "menu open";
        }

        [BridgeCommand("open")]
        static string Open()
        {
            for (int i = 0; i < SceneManager.sceneCount; i++)
                if (SceneManager.GetSceneAt(i).isDirty) return "ERROR unsaved changes in " + SceneManager.GetSceneAt(i).name;
            EditorSceneManager.OpenScene(ScenePath);
            Kit.Ground = Terrain.activeTerrain;
            var view = SceneView.lastActiveSceneView;
            if (view != null)
            {
                view.sceneViewState.showFog = true; // FogWeather thins it from high up, so the map stays visible.
                view.LookAt(new Vector3(700, 60, 700), Quaternion.Euler(32, 35, 0), 420);
            }
            return "opened " + ScenePath;
        }

        /// Command line entry points (Unity -batchmode -executeMethod ...).
        public static void BatchBuildAndShots()
        {
            string result = Build();
            Debug.Log("PTK " + result);
            if (result.StartsWith("ERROR")) { EditorApplication.Exit(1); return; }
            BatchShots();
        }

        public static void BatchShots()
        {
            ShaderUtil.allowAsyncCompilation = false;
            EditorSceneManager.OpenScene(ScenePath);
            Kit.Ground = Terrain.activeTerrain;
            Debug.Log("PTK " + WorldChecks.Walk().Replace("\n", "\nPTK "));
            Debug.Log("PTK " + WorldChecks.Speed());
            Debug.Log("PTK graphics " + SystemInfo.graphicsDeviceType + " " + WorldShots.Shots());
            WorldShots.Details();
            EditorApplication.Exit(0);
        }

        /// Keeps trees out of the line of sight from the path to waterfalls near it.
        static void OpenViews()
        {
            foreach (var river in Rivers)
                foreach (int f in river.Falls)
                {
                    var foot = river.Points[Mathf.Min(f + 2, river.Points.Length - 1)];
                    var fall = new Vector2(foot.x, foot.z);
                    foreach (var way in Ways)
                    {
                        int near = Enumerable.Range(way.From, way.To - way.From + 1).OrderBy(i => (Route[i] - fall).sqrMagnitude).First();
                        if (Vector2.Distance(Route[near], fall) > 135) continue;
                        foreach (int i in new[] { near - 9, near + 2 })
                        {
                            var from = Route[Mathf.Clamp(i, way.From, way.To)];
                            float length = Vector2.Distance(from, fall);
                            for (float d = 4; d < length; d += 5)
                            {
                                var p = Vector2.Lerp(from, fall, d / length);
                                Kit.Clearings.Add(new Vector3(p.x, p.y, 3.5f + 6 * d / length));
                            }
                        }
                    }
                }
        }

        public const float FogDensity = 0.055f;

        /// SampleScene's sky, sinking into the fog at the horizon.
        static Material FoggySky()
        {
            var source = AssetDatabase.LoadAssetAtPath<Material>("Assets/SkySeries Freebie/CosmicCoolCloud_Eq.mat");
            var sky = new Material(Shader.Find("PTK/Foggy Sky"));
            sky.SetTexture("_Tex", source.GetTexture("_Tex"));
            AssetDatabase.CreateAsset(sky, Kit.Generated + "/Materials/FoggySky.mat");
            return sky;
        }

        /// A night so dark and foggy that the lamps have to show the way. Without them only faint shapes can be seen.
        /// The fog scatters what little moonlight there is, so the moon needs no shadows, which saves a lot of drawing.
        static void BuildLighting()
        {
            var root = new GameObject("Lighting").transform;
            var moon = Kit.Group("Moon", root).gameObject.AddComponent<Light>();
            moon.type = LightType.Directional;
            moon.color = new Color(0.533f, 0.6f, 0.733f);
            moon.shadows = LightShadows.None;
            moon.transform.rotation = Quaternion.Euler(35, -35, 0);

            RenderSettings.sun = moon;
            RenderSettings.skybox = FoggySky();
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogDensity = FogDensity;

            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(profile, Kit.Generated + "/WorldVolume.asset");
            profile.Add<Tonemapping>().mode.Override(TonemappingMode.Neutral);
            var bloom = profile.Add<Bloom>();
            bloom.threshold.Override(1);
            bloom.intensity.Override(0.5f);
            bloom.clamp.Override(12); // no single dot may light up half the screen
            bloom.scatter.Override(0.6f);
            bloom.downscale.Override(BloomDownscaleMode.Quarter);
            foreach (var component in profile.components) AssetDatabase.AddObjectToAsset(component, profile);
            var volume = Kit.Group("Global Volume", root).gameObject.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.sharedProfile = profile;

            root.gameObject.AddComponent<FogWeather>().Assign(FogZones.Concat(FarFog()).ToArray(), FogDensity, RenderSettings.fogColor);
            var (mist, quad) = WaterBuilder.MistAssets();
            root.gameObject.AddComponent<MistField>().Assign(WaterBuilder.MistBanks(), mist, quad);
            var lamps = Kit.Lights.Where(l => l != null).ToArray();
            root.gameObject.AddComponent<NightLights>().Assign(lamps, lamps.Select(l => Kit.Habits[l].habit).ToArray(), lamps.Select(l => Kit.Habits[l].pace).ToArray(), GlowMaterial(), quad);
            root.gameObject.AddComponent<NightMoods>().Assign(moon);
        }

        static Material GlowMaterial()
        {
            var glow = new Material(Shader.Find("ProtectTheKing/Lamp Glow")) { enableInstancing = true };
            AssetDatabase.CreateAsset(glow, Kit.Generated + "/Materials/LampGlow.mat");
            return glow;
        }

        static void BuildPlayer()
        {
            var player = new GameObject("Player") { tag = "Player" };
            var ahead = PathDirection(4);
            player.transform.position = new Vector3(Route[4].x, Kit.GroundAt(Route[4].x, Route[4].y) + 1.1f, Route[4].y);
            player.transform.rotation = Quaternion.LookRotation(new Vector3(ahead.x, 0, ahead.y));
            var controller = player.AddComponent<CharacterController>();
            controller.height = 2;
            controller.radius = 0.4f;
            var eye = new GameObject("Camera") { tag = "MainCamera" };
            eye.transform.SetParent(player.transform, false);
            eye.transform.localPosition = Vector3.up * 0.7f;
            var camera = eye.AddComponent<Camera>();
            camera.nearClipPlane = 0.1f;
            camera.farClipPlane = 90;
            camera.fieldOfView = 65;
            camera.GetUniversalAdditionalCameraData().renderPostProcessing = true;
            eye.AddComponent<AudioListener>();
            player.AddComponent<PlayerMovement>().playerCamera = camera;
        }
    }
}
