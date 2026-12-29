using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using Random = System.Random;

namespace ProtectTheKing.EditorTools
{
    /// Makes the scene of the main menu: a piece of the night road, the king's carriage, and every man of the pool as a figure without any will of his own.
    /// It uses the figures, materials and plants that the world has saved, so it has to run after "characters", and again whenever those are made anew.
    public static class MenuBuilder
    {
        const string ScenePath = "Assets/_Game/Scenes/Menu.unity", Looks = EscortGround.Folder + "/Figures", Own = EscortGround.Folder + "/Menu";
        const float Road = 2.2f, Glade = 14, GladeFront = 30, GladeBack = -18; // the wood stands around a glade that is much smaller than the field of the designer, and sinks out of the way there

        [MenuItem("Tools/Protect the King/Build Main Menu")]
        static void FromMenu()
        {
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) Debug.Log(Build());
        }

        /// Builds the scene beside the open one, saves and closes it. The open scene stays as it is.
        [BridgeCommand("menuscene")]
        public static string Build()
        {
            if (EditorApplication.isPlaying) return "ERROR during play mode";
            Material cloth = AssetDatabase.LoadAssetAtPath<Material>(Looks + "/Figure.mat"), glow = AssetDatabase.LoadAssetAtPath<Material>(Looks + "/FigureGlow.mat");
            if (cloth == null || glow == null) return "ERROR no figures saved yet, run \"characters\" first";
            for (int i = 0; i < SceneManager.sceneCount; i++) if (SceneManager.GetSceneAt(i).path == ScenePath) return "ERROR the menu scene is open, close it first";
            var saved = new Dictionary<string, Mesh>();
            foreach (var guid in AssetDatabase.FindAssets("t:Mesh", new[] { Looks }))
            {
                var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(AssetDatabase.GUIDToAssetPath(guid));
                if (mesh != null) Figure.Meshes[mesh.name] = saved[mesh.name] = mesh;
            }
            AssetDatabase.DeleteAsset(Own);
            Kit.EnsureFolder(Own);

            var open = SceneManager.GetActiveScene();
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            string result;
            try
            {
                SceneManager.SetActiveScene(scene); // light and fog belong to the active scene
                result = Fill(new[] { cloth, glow }, saved);
                if (!EditorSceneManager.SaveScene(scene, ScenePath)) result = "ERROR the menu scene could not be saved";
            }
            finally
            {
                if (open.IsValid()) SceneManager.SetActiveScene(open);
                EditorSceneManager.CloseScene(scene, true);
                foreach (var mesh in saved.Values) Figure.Meshes[mesh.name] = mesh;
                // The lamps of the open scene are the ones that count again.
                foreach (var lamps in Object.FindObjectsByType<NightLights>(FindObjectsSortMode.None)) if (lamps.enabled) { lamps.enabled = false; lamps.enabled = true; }
            }
            AssetDatabase.SaveAssets();
            return result;
        }

        static string Fill(Material[] palette, Dictionary<string, Mesh> saved)
        {
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.064f, 0.081f, 0.117f);
            RenderSettings.ambientEquatorColor = new Color(0.045f, 0.056f, 0.078f);
            RenderSettings.ambientGroundColor = new Color(0.021f, 0.025f, 0.033f);
            RenderSettings.reflectionIntensity = 0.04f;
            RenderSettings.skybox = null;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(0.052f, 0.065f, 0.087f);
            RenderSettings.fogDensity = 0.044f;

            var moon = new GameObject("Moon").AddComponent<Light>();
            moon.type = LightType.Directional;
            moon.color = new Color(0.533f, 0.6f, 0.733f);
            moon.intensity = 0.3f;
            moon.shadows = LightShadows.None;
            moon.transform.rotation = Quaternion.Euler(40, 150, 0);
            RenderSettings.sun = moon;

            var eye = new GameObject("Camera") { tag = "MainCamera" }.AddComponent<Camera>();
            eye.clearFlags = CameraClearFlags.SolidColor;
            eye.backgroundColor = RenderSettings.fogColor;
            eye.nearClipPlane = 0.2f;
            eye.farClipPlane = 70;
            eye.transform.SetPositionAndRotation(new Vector3(7, 3, 9), Quaternion.LookRotation(new Vector3(-7, -1.7f, -7.5f)));
            eye.GetUniversalAdditionalCameraData().renderPostProcessing = true;
            eye.gameObject.AddComponent<AudioListener>();
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(Kit.Generated + "/WorldVolume.asset");
            if (profile != null)
            {
                var volume = new GameObject("Global Volume").AddComponent<Volume>();
                volume.isGlobal = true;
                volume.sharedProfile = profile;
            }

            BuildGround();
            int plants = BuildForest(out var wood);

            // The carriage comes from the same hands as in the world, but nobody drives it here.
            var stage = new GameObject("Escort").transform;
            var cart = new GameObject("King's Cart").AddComponent<Cart>();
            cart.transform.SetParent(stage, false);
            cart.Build(palette, 0);
            var coachman = Body("Coachman", Role.Coachman, Duty.Shield, 0, cart.transform, palette);
            cart.Seat(coachman);
            foreach (var room in cart.GetComponentsInChildren<UnityEngine.AI.NavMeshObstacle>(true)) Object.DestroyImmediate(room);
            var carriage = cart.gameObject;
            Object.DestroyImmediate(cart);
            var lamps = carriage.GetComponentsInChildren<Light>(true).OrderByDescending(l => l.range).ToArray();
            for (int i = 1; i < lamps.Length; i++) Object.DestroyImmediate(lamps[i].gameObject); // one lamp is enough here
            lamps = lamps.Take(1).ToArray();
            foreach (var lamp in lamps) lamp.intensity = 4;

            var men = new List<MenuMan>();
            var usual = ArmyPlan.Usual();
            var called = new int[ArmyPlan.Kinds];
            for (int kind = 0; kind < ArmyPlan.Kinds; kind++)
                for (int k = 0; k < ArmyPlan.Most[kind]; k++)
                {
                    var duty = (Duty)kind;
                    int number = men.Count;
                    var figure = Body(ArmyPlan.NameOf(duty, k), Role.Guard, duty, number, stage, palette);
                    Horse horse = null;
                    if (duty == Duty.Rider)
                    {
                        horse = new GameObject("Horse").AddComponent<Horse>();
                        horse.transform.SetParent(figure.transform, false);
                        horse.Setup(number % 2 == 0 ? 0 : 1, true);
                        horse.Build(palette[0]);
                    }
                    if (duty == Duty.Torch) figure.gameObject.AddComponent<CarriedLight>().Setup(true); // the lanterns of the scouts only glow: every real light costs
                    if (duty == Duty.Hound) Hound.Make(figure.transform, k + 1, palette[0]).gameObject.AddComponent<MenuHound>();
                    var man = figure.gameObject.AddComponent<MenuMan>();
                    man.Assign(duty, k, figure, horse);
                    men.Add(man);
                    var places = usual.Where(p => p.duty == duty).ToArray();
                    if (k < places.Length) man.transform.localPosition = new Vector3(places[k].right, 0, places[k].ahead);
                    else man.gameObject.SetActive(false);
                }

            int made = Settle(stage, saved);

            var (mist, quad) = WaterBuilder.MistAssets();
            var fog = new GameObject("Mist").AddComponent<MenuMist>();
            fog.Assign(mist, quad);
            string glowAt = Kit.Generated + "/Materials/LampGlow.mat";
            var halo = AssetDatabase.LoadAssetAtPath<Material>(glowAt);
            if (halo == null) AssetDatabase.CreateAsset(halo = new Material(Shader.Find("ProtectTheKing/Lamp Glow")) { enableInstancing = true }, Own + "/LampGlow.mat");
            new GameObject("Night Lights").AddComponent<NightLights>().Assign(lamps, lamps.Select(l => LampHabit.Steady).ToArray(), lamps.Select(l => 1f).ToArray(), halo, quad);

            var lines = OrderMarker.GlowMaterial(Color.white);
            lines.name = "Menu Lines";
            lines.renderQueue = 3005;
            AssetDatabase.CreateAsset(lines, Own + "/MenuLines.mat");
            new GameObject("Menu").AddComponent<MenuScreen>().Assign(eye, men.ToArray(), coachman, moon, fog, lines, MenuFaces.Take(Own, palette), wood);
            return "menu: " + men.Count + " men, " + plants + " plants, " + made + " meshes added, " + lamps.Length + " lamp";
        }

        static Figure Body(string name, Role role, Duty duty, int variant, Transform parent, Material[] palette)
        {
            var figure = new GameObject(name).AddComponent<Figure>();
            figure.transform.SetParent(parent, false);
            figure.Setup(role, duty, variant);
            figure.Build(palette);
            return figure;
        }

        /// The carriage draws its meshes anew each time: takes the saved ones of the same name instead, and saves those that are missing.
        static int Settle(Transform stage, Dictionary<string, Mesh> saved)
        {
            int made = 0;
            var spare = new HashSet<Mesh>();
            Mesh Saved(Mesh mesh)
            {
                if (mesh == null || AssetDatabase.Contains(mesh)) return mesh;
                if (saved.TryGetValue(mesh.name, out var old)) { spare.Add(mesh); return old; }
                AssetDatabase.CreateAsset(mesh, Looks + "/" + mesh.name + ".asset");
                saved[mesh.name] = mesh;
                made++;
                return mesh;
            }
            foreach (var part in stage.GetComponentsInChildren<MeshFilter>(true)) part.sharedMesh = Saved(part.sharedMesh);
            foreach (var part in stage.GetComponentsInChildren<SkinnedMeshRenderer>(true)) part.sharedMesh = Saved(part.sharedMesh);
            // The plainer bodies for further away hang on the figures themselves.
            foreach (var mesh in Figure.Meshes.Values.Where(m => m != null).Distinct().ToArray()) if (!spare.Contains(mesh)) Saved(mesh);
            foreach (var mesh in spare) Object.DestroyImmediate(mesh);
            return made;
        }

        // ---- The piece of forest

        static float Noise(float x, float z, float size, float seed) => Mathf.PerlinNoise(x / size + seed, z / size + seed * 1.7f) - 0.5f;

        /// Flat where the men stand, so that nobody floats, and hilly in the fog around it.
        static float Height(float x, float z)
        {
            float off = new Vector2(Mathf.Max(0, Mathf.Abs(x) - ArmyPlan.Wide - 3), Mathf.Max(0, z - ArmyPlan.Front - 3, ArmyPlan.Back - 3 - z)).magnitude, away = Mathf.SmoothStep(0, 1, off / 14);
            float road = Mathf.Clamp01((Mathf.Abs(x) - Road) / 7); // the road goes on through the hills
            return away * road * (1.6f + 5 * Noise(x, z, 13, 31) + 1.6f * Noise(x, z, 5, 77));
        }

        static void BuildGround()
        {
            var across = new List<float>();
            for (float x = -46; x <= 46; x += 1.6f) if (Mathf.Abs(Mathf.Abs(x) - Road) > 0.7f) across.Add(x);
            foreach (float x in new[] { Road, 52f, 60, 72, 90 }) { across.Add(x); across.Add(-x); }
            across.Sort();
            // Close rows where the menu shows the road, wide ones further away: there it is flat, and only seen from above.
            var along = new List<float>();
            for (float z = -44; z <= 62; z += 1.6f) along.Add(z);
            for (float z = 66; z <= 116; z += 5) along.Add(z);
            for (float z = -48; z >= -118; z -= 5) along.Add(z);
            along.AddRange(new[] { 124f, 136, 156, -126, -138, -156 });
            along.Sort();
            int rows = along.Count - 1;
            var spots = new List<Vector3>();
            var uv = new List<Vector2>();
            List<int> grass = new List<int>(), mud = new List<int>();
            for (int k = 0; k <= rows; k++)
                for (int i = 0; i < across.Count; i++)
                {
                    float z = along[k], x = across[i];
                    if (Mathf.Abs(Mathf.Abs(x) - Road) < 0.01f) x += 1.3f * Noise(x * 9, z, 3.1f, 12); // its edges are ragged
                    spots.Add(new Vector3(x, Height(x, z), z));
                    uv.Add(new Vector2(x, z) / 3.4f);
                    if (k == rows || i == across.Count - 1) continue;
                    int a = k * across.Count + i, b = a + across.Count;
                    (across[i] >= -Road && across[i] < Road ? mud : grass).AddRange(new[] { a, b, a + 1, a + 1, b, b + 1 });
                }
            var mesh = new Mesh { name = "Menu Ground", subMeshCount = 2 };
            mesh.SetVertices(spots);
            mesh.SetUVs(0, uv);
            mesh.SetTriangles(grass, 0);
            mesh.SetTriangles(mud, 1);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            AssetDatabase.CreateAsset(mesh, Own + "/MenuGround.asset");
            var ground = new GameObject("Ground");
            ground.AddComponent<MeshFilter>().sharedMesh = mesh;
            var drawn = ground.AddComponent<MeshRenderer>();
            drawn.sharedMaterials = new[] { Earth("Grass_Soil", new Color(0.62f, 0.66f, 0.62f)), Earth("Muddy", new Color(0.66f, 0.62f, 0.58f)) };
            drawn.shadowCastingMode = ShadowCastingMode.Off;
            drawn.receiveShadows = false;
            drawn.lightProbeUsage = LightProbeUsage.Off;
            drawn.reflectionProbeUsage = ReflectionProbeUsage.Off;
        }

        static Material Earth(string layer, Color tint)
        {
            var source = AssetDatabase.LoadAssetAtPath<TerrainLayer>("Assets/TerrainSampleAssets/TerrainLayers/" + layer + "_TerrainLayer.terrainlayer");
            var earth = new Material(Shader.Find("Universal Render Pipeline/Simple Lit")) { name = "Menu " + layer };
            if (source != null) earth.SetTexture("_BaseMap", source.diffuseTexture);
            else tint *= new Color(0.3f, 0.28f, 0.22f);
            earth.SetColor("_BaseColor", tint);
            AssetDatabase.CreateAsset(earth, Own + "/" + earth.name + ".mat");
            return earth;
        }

        /// Trees and undergrowth of the world around the field. What the world has not made yet is left out.
        static int BuildForest(out Transform forest)
        {
            var wood = forest = new GameObject("Forest").transform;
            var random = new Random(4711);
            float Some(float low, float high) => Mathf.Lerp(low, high, (float)random.NextDouble());
            GameObject[] Find(params string[] names) => names.Select(n => AssetDatabase.LoadAssetAtPath<GameObject>(Kit.Generated + "/Prefabs/" + n + ".prefab")).Where(p => p != null).ToArray();
            GameObject[] trees = Find("EA_Environment_Nature_Tree_3a", "EA_Environment_Nature_Tree_3c", "EA_Environment_Nature_Tree_4a", "EA_Nature_Tree_12d", "Snag_Tall", "Snag_Broken"),
                rocks = Find("Rock_Boulder1", "Rock_Boulder3", "Forest_MossyTrunk", "Forest_Stump"), low = Find("Fern_A", "Fern_C", "Bush_A", "BushDry_A", "Heather_A"), tufts = Find("Grass_A", "GrassDry_C");
            var taken = new List<Vector3>(); // x, z, room
            int count = 0;
            void Plant(GameObject[] kinds, int many, float from, float to, float room, float least, float most)
            {
                for (int i = 0, tries = 0; kinds.Length > 0 && i < many && tries < many * 30; tries++)
                {
                    float x = Some(-40, 40), z = Some(-34, 50), off = Mathf.Max(Mathf.Abs(x) - Glade, z - GladeFront, GladeBack - z);
                    if (off < from || off > to || Mathf.Abs(x) < Road + 0.8f + room) continue;
                    if (taken.Any(t => (new Vector2(t.x, t.y) - new Vector2(x, z)).magnitude < t.z + room)) continue;
                    var prefab = kinds[random.Next(kinds.Length)];
                    var plant = (GameObject)Object.Instantiate(prefab, new Vector3(x, Height(x, z) - 0.05f, z), Quaternion.Euler(0, Some(0, 360), 0), wood);
                    plant.name = prefab.name;
                    plant.transform.localScale *= Some(least, most);
                    foreach (var solid in plant.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(solid);
                    foreach (var part in plant.GetComponentsInChildren<Renderer>(true)) { part.shadowCastingMode = ShadowCastingMode.Off; part.receiveShadows = false; }
                    if (room > 0.3f) taken.Add(new Vector3(x, z, room));
                    i++;
                    count++;
                }
            }
            Plant(trees, 30, 6, 24, 2.4f, 0.85f, 1.25f);
            Plant(rocks, 9, 3, 16, 1.6f, 0.7f, 1.2f);
            Plant(low, 40, 0.5f, 16, 0.5f, 0.8f, 1.3f);
            Plant(tufts, 60, -14, 8, 0, 0.8f, 1.3f);
            // The small things that also lie beside the roads.
            var things = AssetDatabase.LoadAssetAtPath<RoadsideThings>("Assets/_Game/Resources/Roadside.asset");
            for (int i = 0, tries = 0; things != null && i < 70 && tries < 2000; tries++)
            {
                float x = Some(-15, 15), z = Some(GladeBack, GladeFront + 4);
                if (Mathf.Abs(x) < Road + 0.5f || taken.Any(t => (new Vector2(t.x, t.y) - new Vector2(x, z)).magnitude < t.z)) continue;
                var mesh = things.meshes[random.Next((int)RoadsideShape.Kind.Milestone)];
                var thing = new GameObject(mesh.name);
                thing.transform.SetParent(wood, false);
                thing.transform.SetPositionAndRotation(new Vector3(x, Height(x, z) - 0.015f, z), Quaternion.Euler(0, Some(0, 360), 0));
                thing.transform.localScale = Vector3.one * Some(0.8f, 1.4f);
                thing.AddComponent<MeshFilter>().sharedMesh = mesh;
                var drawn = thing.AddComponent<MeshRenderer>();
                drawn.sharedMaterial = things.look; drawn.shadowCastingMode = ShadowCastingMode.Off; drawn.receiveShadows = false;
                i++; count++;
            }
            return count;
        }
    }
}
