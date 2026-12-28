using System.Collections.Generic;
using System.Linq;
using System.Text;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using static ProtectTheKing.EditorTools.WorldLayout;

namespace ProtectTheKing.EditorTools
{
    /// What is alive at the outer gate: portcullis and winch, the wooden watch on its roof with stairs, the guards before it and on it, and the strangers who knock.
    /// Everything hangs below "Escort", so the world itself stays as it is. EscortBuilder fills it; "gatehouse" does only this part anew in the scene that is there.
    static partial class GateBuilder
    {
        const string RootName = "Gatehouse Life", ScenePath = "Assets/_Game/Scenes/World.unity", Looks = "Assets/_Game/Characters/Figures";
        const float Floor = 20.6f, Rise = 5.15f, Left = 4.1f, Right = 9.9f, LaneA = 8.35f, LaneB = 9.35f, Axle = 0.95f, Lifted = 4.2f;

        static Transform root;
        static Material[] looks;
        static readonly StringBuilder told = new StringBuilder();
        static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

        [BridgeCommand("gatehouse")]
        public static string Anew()
        {
            if (EditorApplication.isPlaying) return "ERROR during play mode";
            for (int i = 0; i < SceneManager.sceneCount; i++) if (SceneManager.GetSceneAt(i).isDirty) return "ERROR unsaved changes in " + SceneManager.GetSceneAt(i).name;
            var scene = SceneManager.GetActiveScene();
            if (scene.path != ScenePath) scene = EditorSceneManager.OpenScene(ScenePath);
            var escort = scene.GetRootGameObjects().FirstOrDefault(g => g.name == "Escort");
            if (escort == null) return "ERROR no Escort in the scene";
            var palette = new[] { AssetDatabase.LoadAssetAtPath<Material>(Looks + "/Figure.mat"), AssetDatabase.LoadAssetAtPath<Material>(Looks + "/FigureGlow.mat") };
            if (palette.Any(m => m == null)) return "ERROR no palette, run characters first";

            // The figures keep the meshes they have; only those of this file are made anew.
            Kit.Ground = Terrain.activeTerrain;
            var old = new List<string>();
            Figure.Meshes.Clear();
            foreach (var guid in AssetDatabase.FindAssets("t:Mesh", new[] { Looks }))
            {
                string at = AssetDatabase.GUIDToAssetPath(guid);
                var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(at);
                if (mesh == null) continue;
                if (mesh.name.StartsWith("Gate ") && mesh.name != "Gate Leaf" || mesh.name.StartsWith("Tower ")) old.Add(at);
                else Figure.Meshes[mesh.name] = mesh;
            }
            var surface = escort.GetComponent<NavMeshSurface>();
            var loaded = NavMesh.AddNavMeshData(surface.navMeshData);
            string result;
            try { result = Fill(escort.transform, palette); }
            catch (System.Exception e) { loaded.Remove(); EditorSceneManager.OpenScene(ScenePath); return "ERROR nothing was changed: " + e; }
            loaded.Remove();
            foreach (string at in old) AssetDatabase.DeleteAsset(at); // only now, when the new ones are complete
            AssetDatabase.StartAssetEditing();
            try { foreach (var mesh in Figure.Meshes.Values.Distinct().ToArray()) if (mesh != null && !AssetDatabase.Contains(mesh)) AssetDatabase.CreateAsset(mesh, Looks + "/" + mesh.name + ".asset"); }
            finally { AssetDatabase.StopAssetEditing(); }
            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            return result;
        }

        public static string Fill(Transform escort, Material[] palette)
        {
            looks = palette;
            told.Clear();
            Physics.SyncTransforms();
            var old = escort.Find(RootName);
            if (old != null) Object.DestroyImmediate(old.gameObject);
            var gate = escort.GetComponentInChildren<CastleGate>(true);
            if (gate == null) return "gatehouse: no gate";
            foreach (string name in new[] { "Portcullis" }) { var part = gate.transform.Find(name); if (part != null) Object.DestroyImmediate(part.gameObject); }

            root = new GameObject(RootName).transform;
            root.SetParent(escort, false);
            root.SetPositionAndRotation(V(OuterGate.Position.x, LowerWard, OuterGate.Position.y), Quaternion.LookRotation(V(OuterGate.Direction.x, 0, OuterGate.Direction.y)));

            // Iron and winch.
            var iron = Thing("Portcullis", "Gate Portcullis", Portcullis, gate.transform, Vector3.zero);
            iron.position = root.TransformPoint(0, 0, -6);
            iron.localPosition = V(iron.localPosition.x, 0, iron.localPosition.z);
            var stand = Thing("Winch", "Gate Winch Stand", WinchStand, root, V(2.55f, Ground(2.55f, -1.5f, 0.3f), -1.5f));
            Wall(stand, V(0.18f, 0.6f, 0), V(0.5f, 1.2f, 1.95f));
            var turning = Thing("Axle", "Gate Winch", Winch, stand, V(0, Axle, 0));
            var chain = Thing("Chain", "Gate Chain", Chain, stand, V(0.02f, Axle, 0));
            gate.AssignIron(iron, turning, chain, Lifted);

            // The wooden watch.
            var tower = new GameObject("Watchtower").transform;
            tower.SetParent(root, false);
            float foot = Ground(2, LaneA, 1.5f), far = Mathf.Min(Ground(11, 9.8f, 1.5f), Ground(11, 7.9f, 1.5f));
            told.Append("ground at the stairs ").Append(foot.ToString("0.00")).Append(" to ").Append(far.ToString("0.00"));
            InTheWay(tower);
            Thing("Stairs", "Tower Stairs", () => Stairs(Mathf.Min(foot, far) - 0.5f), tower, Vector3.zero);
            Thing("Platform", "Tower Platform", Platform, tower, Vector3.zero);
            Walls(tower, foot);
            var block = new GameObject("Foot of the Stairs").AddComponent<NavMeshObstacle>();
            block.transform.SetParent(tower, false);
            block.shape = NavMeshObstacleShape.Box;
            block.center = V(7.1f, 1.2f, 8.9f);
            block.size = V(8.2f, 2.6f, 2.1f);
            block.carving = true;

            Transform Flame(string name, Transform parent, Vector3 at, float size) { var part = Thing(name, "Tower Flame", () => FigureBody.Glow("Tower Flame", false, false), parent, at, looks[1]); part.localScale = Vector3.one * size; return part; }
            Light Lamp(string name, Transform parent, Vector3 at, float range, float strength)
            {
                var lamp = new GameObject(name).AddComponent<Light>();
                lamp.transform.SetParent(parent, false);
                lamp.transform.localPosition = at;
                lamp.type = LightType.Point;
                lamp.shadows = LightShadows.None;
                lamp.color = new Color(1, 0.53f, 0.2f);
                lamp.range = range;
                lamp.intensity = strength;
                lamp.enabled = false;
                return lamp;
            }
            Flame("Brazier Flame", tower, V(4.45f, Floor + 0.72f, -8.8f), 2.1f);
            Flame("Brazier Flame 2", tower, V(4.33f, Floor + 0.7f, -8.68f), 1.5f);
            var fire = Lamp("Brazier Light", tower, V(4.2f, Floor + 1.75f, -8.6f), 10, 7);
            Flame("Stair Flame", tower, V(3.02f, 12.62f, 8.15f), 0.55f);
            var lamps = new[] { Lamp("Stair Light", tower, V(3.5f, 12.8f, 8.5f), 12, 6), Lamp("Door Light", tower, V(2.6f, 2.5f, 8.9f), 7, 4) };
            Flame("Door Flame", tower, V(2.72f, 2.32f, 8.98f), 0.55f);
            var pyre = new GameObject("Beacon Flames");
            pyre.transform.SetParent(tower, false);
            foreach (var (x, z, size) in new[] { (0f, 0f, 5.2f), (0.18f, 0.12f, 3.8f), (-0.17f, 0.08f, 3.5f), (0.02f, -0.2f, 3.9f) }) Flame("Flame", pyre.transform, V(-5.3f + x, Floor + 1.32f, -7.6f + z), size);
            var beacon = Lamp("Beacon Light", tower, V(-5.3f, Floor + 3, -7.9f), 48, 95);

            var torches = new GameObject[4];
            for (int i = 0; i < torches.Length; i++)
            {
                var one = Thing("Thrown Torch", "Tower Torch", Torch, tower, Vector3.zero);
                Flame("Flame", one, V(0, 0.03f, 0.36f), 1.2f);
                var glow = one.gameObject.AddComponent<Light>();
                glow.type = LightType.Point; glow.shadows = LightShadows.None; glow.color = new Color(1, 0.53f, 0.2f); glow.range = 15; glow.intensity = 0;
                one.gameObject.SetActive(false);
                torches[i] = one.gameObject;
            }

            var men = new TowerMan[2];
            var spots = new[]
            {
                new[] { V(-2.3f, Floor, -9.02f), V(-1.1f, Floor, -9.05f), V(-3.8f, Floor, -6.1f), V(1.9f, Floor, -9.0f), V(3.55f, Floor, -8.6f) },
                new[] { V(2.6f, Floor, -9.02f), V(1.6f, Floor, -9.05f), V(4.6f, Floor, -6.2f), V(-0.9f, Floor, -9.0f), V(3.6f, Floor, -8.35f) }
            };
            for (int i = 0; i < 2; i++)
            {
                var man = Man(i == 0 ? "Ansgar" : "Ruprecht", Role.Guard, Duty.Archer, FigureBody.Own + 11 + i * 3, tower, spots[i][0], V(0, 0, -1));
                men[i] = man.AddComponent<TowerMan>();
            }
            men[0].Setup("Ansgar", spots[0], men[1]);
            men[1].Setup("Ruprecht", spots[1], men[0]);

            // Shapes at the edge of the wood.
            var beasts = new Transform[9];
            for (int i = 0; i < beasts.Length; i++) { beasts[i] = i < 7 ? Thing("Beast", "Tower Beast", Beast, tower, Vector3.zero) : Thing("Shape", "Tower Shape", Shade, tower, Vector3.zero); beasts[i].gameObject.SetActive(false); }

            var up = new[]
            {
                V(1.9f, foot, LaneA), V(Left, foot + 0.05f, LaneA), V(Right, Rise, LaneA), V(10.5f, Rise, LaneA), V(10.5f, Rise, LaneB), V(Right, Rise, LaneB), V(Left, Rise * 2, LaneB), V(3.5f, Rise * 2, LaneB), V(3.5f, Rise * 2, LaneA),
                V(Left, Rise * 2, LaneA), V(Right, Rise * 3, LaneA), V(10.5f, Rise * 3, LaneA), V(10.5f, Rise * 3, LaneB), V(Right, Rise * 3, LaneB), V(Left, Floor, LaneB), V(3.6f, Floor, LaneB), V(3.6f, Floor, -4.7f), V(3, Floor, -6.4f)
            };
            var watch = tower.gameObject.AddComponent<Tower>();
            watch.Assign(up, V(0.4f, Floor, -9.15f), V(-3.75f, Floor, -9.2f), V(4.4f, Floor, -8.75f), V(-4.95f, Floor, -7.6f), fire, beacon, pyre, torches, men);
            watch.AssignBeasts(beasts);
            watch.AssignLamps(lamps);

            // The road outside, from the gate outwards.
            var points = EscortGround.PathOnGround().Take(Main).ToArray();
            int at = 0;
            for (int i = 1; i < points.Length; i++) if ((points[i] - root.position).sqrMagnitude < (points[at] - root.position).sqrMagnitude) at = i;
            bool forth = root.InverseTransformPoint(points[at - 6]).z < 0;
            var road = new List<Vector3>();
            for (int i = 4; i < 64; i++) { int k = forth ? at - i : at + i; if (k >= 0 && k < points.Length) road.Add(points[k]); }

            // Guards: one at the winch, two before the gate, two on their beat along the road.
            var folk = new GameObject("Gate Guards").transform;
            folk.SetParent(root, false);
            var keeper = Guard_("Gotthard", Duty.Axeman, 17, false, new[] { Walk(V(1.9f, 0, 0.9f), 1.2f) }, new[] { root.TransformPoint(-1.4f, 0, 1.6f) }, folk, false, true);
            Guard_("Barthel", Duty.Outer, 13, false, new[] { Walk(V(3.5f, 0, -9.7f), 1.5f) }, new[] { root.TransformPoint(2, 0, -30) }, folk, true, false);
            Guard_("Jost", Duty.Halberd, 16, false, new[] { Walk(V(-3.4f, 0, -10.1f), 1.5f) }, new[] { root.TransformPoint(-3, 0, -30) }, folk, true, false);
            for (int man = 0; man < 2; man++)
            {
                int side = man * 2 - 1;
                var way = new List<Vector3>();
                void Step(int i, float off)
                {
                    if (i >= road.Count - 1) return;
                    Vector3 ahead = Walker.Flat(road[i + 1] - road[i]).normalized, wish = road[i] + V(ahead.z, 0, -ahead.x) * (off * side);
                    if (NavMesh.SamplePosition(wish, out var hit, 4, NavMesh.AllAreas)) way.Add(hit.position);
                }
                foreach (int i in man == 0 ? new[] { 5, 11, 18, 26 } : new[] { 8, 15, 23, 31 }) Step(i, 3.6f + i % 3);
                foreach (int i in man == 0 ? new[] { 23, 14, 7 } : new[] { 27, 19, 11 }) Step(i, 7.5f + i % 4);
                if (way.Count < 3) { told.Append(", NO BEAT"); continue; }
                Guard_(man == 0 ? "Till" : "Kunz", Duty.Torch, 14 + man, true, way.ToArray(), way.Select(p => p + (p - Nearest(road, p))).ToArray(), folk, true, false);
            }

            // Who knocks. They sleep until it is their turn.
            var kinds = new[] { (Role.Worker, 2), (Role.Villager, 1), (Role.Peasant, 3), (Role.Peasant, 5), (Role.Elder, 0), (Role.Healer, 0) };
            var strangers = new Figure[kinds.Length];
            for (int i = 0; i < kinds.Length; i++)
            {
                var one = Man("Stranger " + (i + 1), kinds[i].Item1, Duty.Shield, kinds[i].Item2, folk, root.InverseTransformPoint(road[20]), V(0, 0, 1));
                one.AddComponent<NavMeshAgent>().enabled = false;
                one.AddComponent<Walker>();
                one.SetActive(false);
                strangers[i] = one.GetComponent<Figure>();
            }
            var lantern = Lamp("Stranger's Lantern", folk, Vector3.zero, 9, 3);
            lantern.color = new Color(1, 0.6f, 0.28f);
            root.gameObject.AddComponent<GateLife>().Assign(keeper, stand, Axle, strangers, lantern, road.ToArray());
            RoundTowers(tower);
            Feast(escort);
            return "gatehouse: " + told + ", road outside " + road.Count + " points";
        }

        static Vector3 Nearest(List<Vector3> road, Vector3 p) { Vector3 best = road[0]; foreach (var one in road) if ((one - p).sqrMagnitude < (best - p).sqrMagnitude) best = one; return best; }

        /// What stood here before the stairs came. It is moved aside when it is only a place of somebody, and told in any case.
        static void InTheWay(Transform tower)
        {
            foreach (var one in Physics.OverlapBox(tower.TransformPoint(7, 2.5f, 8.85f), V(4.1f, 2, 0.95f), tower.rotation, ~0, QueryTriggerInteraction.Ignore))
                if (!(one is TerrainCollider)) told.Append(", IN THE WAY ").Append(one.name);
            foreach (var one in Object.FindObjectsByType<Townsman>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                Vector3 at = tower.InverseTransformPoint(one.transform.position);
                if (at.x > 1.5f && at.x < 11.6f && at.z > 7.4f && at.z < 10.6f && at.y < 3) told.Append(", STANDS THERE ").Append(one.name);
            }
        }

        /// Height of the ground as seen from the gate.
        static float Ground(float x, float z, float up)
        {
            Vector3 at = root.TransformPoint(x, up, z);
            if (Physics.Raycast(at + Vector3.up * 0.6f, Vector3.down, out var hit, 6, ~0, QueryTriggerInteraction.Ignore)) return hit.point.y - root.position.y;
            return Terrain.activeTerrain != null ? Terrain.activeTerrain.SampleHeight(at) + Terrain.activeTerrain.transform.position.y - root.position.y : 0;
        }

        static Vector3 Walk(Vector3 local, float slack)
        {
            Vector3 at = root.TransformPoint(local);
            if (NavMesh.SamplePosition(at, out var hit, slack, NavMesh.AllAreas)) return hit.position;
            told.Append(", NO GROUND at ").Append(local);
            return at;
        }

        static GameObject Man(string name, Role role, Duty duty, int variant, Transform parent, Vector3 local, Vector3 look)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = local;
            go.transform.localRotation = Quaternion.LookRotation(look);
            var figure = go.AddComponent<Figure>();
            figure.Setup(role, duty, variant);
            figure.Build(looks);
            return go;
        }

        static Sentry Guard_(string name, Duty duty, int which, bool rounds, Vector3[] places, Vector3[] towards, Transform parent, bool outside, bool keeper)
        {
            var go = Man("Castle Guard " + name, Role.Guard, duty, FigureBody.Own + which, parent, parent.InverseTransformPoint(places[0]), Vector3.forward);
            go.transform.rotation = Quaternion.LookRotation(Walker.Flat(towards[0] - places[0]));
            go.AddComponent<NavMeshAgent>().enabled = false;
            go.AddComponent<Walker>();
            go.AddComponent<Life>().Setup(Who.Guard, 120);
            var one = go.AddComponent<Sentry>();
            one.Setup(name, duty, rounds, places, towards);
            one.Station(outside, keeper);
            if (duty == Duty.Torch) go.AddComponent<CarriedLight>().Setup(true);
            return one;
        }

        static Transform Thing(string name, string key, System.Func<Mesh> draw, Transform parent, Vector3 at, Material look = null)
        {
            if (!Figure.Meshes.TryGetValue(key, out var mesh) || mesh == null) { mesh = draw(); mesh.name = key; Figure.Meshes[key] = mesh; }
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = at;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var skin = go.AddComponent<MeshRenderer>();
            skin.sharedMaterial = look != null ? look : looks[0];
            if (look != null) skin.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return go.transform;
        }

        static void Wall(Transform on, Vector3 middle, Vector3 size, Quaternion? turn = null)
        {
            var go = new GameObject("Wall");
            go.transform.SetParent(on, false);
            go.transform.localPosition = middle;
            go.transform.localRotation = turn ?? Quaternion.identity;
            go.AddComponent<BoxCollider>().size = size;
        }

        // ---------------------------------------------------------------- What holds the commander

        static void Walls(Transform tower, float foot)
        {
            var on = new GameObject("Walls").transform;
            on.SetParent(tower, false);
            float slope = Mathf.Atan2(Rise, Right - Left) * Mathf.Rad2Deg, long_ = new Vector2(Rise, Right - Left).magnitude;
            for (int k = 0; k < 4; k++)
            {
                int way = k % 2 == 0 ? 1 : -1;
                float z = k % 2 == 0 ? LaneA : LaneB, y = Rise * (k + 0.5f);
                var turn = Quaternion.Euler(0, 0, slope * way);
                Wall(on, V((Left + Right) / 2, y, z) + turn * V(0, -0.1f, 0), V(long_ + 0.1f, 0.2f, 1), turn);
                foreach (float side in new[] { -0.49f, 0.49f }) Wall(on, V((Left + Right) / 2, y, z + side) + Vector3.up * 0.7f, V(long_, 1, 0.07f), turn);
            }
            for (int k = 1; k <= 4; k++)
            {
                bool right = k % 2 == 1;
                float x = right ? 10.5f : 3.5f, out_ = right ? 11.12f : 2.88f, y = Rise * k;
                Wall(on, V(x, y - 0.1f, 8.85f), V(1.24f, 0.2f, 2.04f));
                Wall(on, V(out_, y + 0.6f, 8.85f), V(0.08f, 1.2f, 2.04f));
                Wall(on, V(x, y + 0.6f, 9.88f), V(1.24f, 1.2f, 0.08f));
                if (k < 4) Wall(on, V(x, y + 0.6f, 7.82f), V(1.24f, 1.2f, 0.08f));
            }
            // The walkway over the roof, and the platform.
            Wall(on, V(3.62f, Floor - 0.1f, 1.7f), V(1.2f, 0.2f, 12.4f));
            Wall(on, V(3.0f, Floor + 0.6f, -0.25f), V(0.08f, 1.2f, 8.4f)); // between them goes the bridge to the round tower
            Wall(on, V(3.0f, Floor + 0.6f, 6.55f), V(0.08f, 1.2f, 2.6f));
            Wall(on, V(4.24f, Floor + 0.6f, 1.7f), V(0.08f, 1.2f, 12.3f));
            Wall(on, V(0.4f, Floor - 0.1f, -7), V(9.6f, 0.2f, 5.24f));
            Wall(on, V(0.4f, Floor + 0.55f, -9.62f), V(9.7f, 1.1f, 0.12f));
            Wall(on, V(-4.42f, Floor + 0.55f, -7), V(0.12f, 1.1f, 5.3f));
            Wall(on, V(5.22f, Floor + 0.55f, -7), V(0.12f, 1.1f, 5.3f));
            Wall(on, V(-0.7f, Floor + 0.55f, -4.38f), V(7.45f, 1.1f, 0.12f));
            Wall(on, V(4.72f, Floor + 0.55f, -4.38f), V(1, 1.1f, 0.12f));
            // Nobody jumps over the parapet from bench or brazier. These stop only bodies: rays and arrows pass (layer Ignore Raycast).
            foreach (var (middle, size) in new[] { (V(0.4f, Floor + 1.95f, -9.62f), V(9.7f, 1.7f, 0.12f)), (V(-4.42f, Floor + 1.95f, -7), V(0.12f, 1.7f, 5.3f)), (V(5.22f, Floor + 1.95f, -7), V(0.12f, 1.7f, 5.3f)), (V(-0.7f, Floor + 1.95f, -4.38f), V(7.45f, 1.7f, 0.12f)), (V(4.72f, Floor + 1.95f, -4.38f), V(1, 1.7f, 0.12f)) })
            {
                Wall(on, middle, size);
                on.GetChild(on.childCount - 1).gameObject.layer = 2;
            }
            // The boarded foot of the stairs, with the door at its end.
            float low = foot - 0.4f;
            Wall(on, V(7.03f, low + 1.45f, 9.38f), V(8.2f, 2.9f, 0.98f));
            Wall(on, V(3.6f, low + 1.4f, 7.84f), V(1.3f, 2.8f, 0.08f));
            // Things on the platform.
            Wall(on, V(4.45f, Floor + 0.4f, -8.8f), V(0.62f, 0.8f, 0.62f));
            Wall(on, V(0.4f, Floor + 0.6f, -9.3f), V(0.3f, 1.2f, 0.3f));
            Wall(on, V(4.7f, Floor + 0.25f, -5.15f), V(0.8f, 0.5f, 0.7f));
            Wall(on, V(-1.9f, Floor + 0.3f, -4.75f), V(1.5f, 0.6f, 0.5f));
        }

        // ---------------------------------------------------------------- How it looks

        static float Odd(int i) => (i * 37 % 11 - 5) * 0.012f;
        static Ink Plank(int i) => i * 7 % 5 == 1 ? Ink.Bark : i * 5 % 13 == 2 ? Ink.Umber : Ink.Wood;

        static Mesh Portcullis()
        {
            var s = new Shape(true);
            float Half(float y) => y < 3.2f ? 1.86f : Mathf.Lerp(1.86f, 1.35f, Mathf.InverseLerp(3.2f, 4.8f, y));
            for (int i = -5; i <= 5; i++)
            {
                float x = i * 0.335f, top = Mathf.Abs(x) < 1.35f ? 4.8f : Mathf.Lerp(4.8f, 3.2f, Mathf.InverseLerp(1.35f, 1.86f, Mathf.Abs(x)));
                s.Box(V(x, top / 2 + 0.12f, 0), V(0.085f, top - 0.24f, 0.09f), Ink.Umber, null, Odd(i + 9));
                s.Rod(V(x, 0.26f, 0), V(x, 0.0f, 0), 0.05f, 0.006f, Ink.Iron, 4);
            }
            for (int j = 0; j < 8; j++)
            {
                float y = 0.42f + j * 0.6f, half = Half(y);
                s.Box(V(0, y, 0.055f), V(half * 2, 0.1f, 0.05f), Ink.Iron, null, Odd(j));
                for (int i = -5; i <= 5; i++) if (Mathf.Abs(i * 0.335f) < half) s.Ball(V(i * 0.335f, y, -0.05f), V(0.032f, 0.032f, 0.025f), Ink.Steel, -90, 5, 3);
            }
            s.Box(V(0, 4.72f, 0), V(2.7f, 0.18f, 0.16f), Ink.Umber);
            return s.Finish("Gate Portcullis", null);
        }

        static Mesh WinchStand()
        {
            var s = new Shape(true);
            foreach (float z in new[] { -0.86f, 0.86f })
            {
                s.Box(V(0, 0.55f, z), V(0.15f, 1.12f, 0.13f), Ink.Wood, null, 0.02f);
                s.Box(V(0.02f, 0.05f, z), V(0.78f, 0.11f, 0.17f), Ink.Bark);
                foreach (float x in new[] { -1, 1 }) s.Box(V(x * 0.17f, 0.36f, z), V(0.07f, 0.68f, 0.08f), Ink.Wood, Quaternion.Euler(0, 0, x * 28), -0.03f);
                s.Box(V(0, Axle + 0.02f, z), V(0.18f, 0.09f, 0.16f), Ink.Iron);
            }
            s.Box(V(0.3f, 0.06f, 0), V(0.13f, 0.12f, 1.6f), Ink.Bark, null, -0.02f);
            s.Rod(V(0.02f, 6.15f, -0.25f), V(0.02f, 6.15f, 0.25f), 0.1f, 0.1f, Ink.Iron, 9); // the wheel the chain runs over
            s.Box(V(0.16f, 0.8f, 0.72f), V(0.3f, 0.03f, 0.03f), Ink.Iron, Quaternion.Euler(0, 0, 24)); // the pawl
            return s.Finish("Gate Winch Stand", null);
        }

        /// Its bar goes round at the distance where the hands are.
        static Mesh Winch()
        {
            const float Crank = 0.27f;
            var s = new Shape(true);
            s.Rod(V(0, 0, -0.98f), V(0, 0, 0.98f), 0.045f, 0.045f, Ink.Iron, 7);
            s.Rod(V(0, 0, -0.13f), V(0, 0, 0.13f), 0.11f, 0.11f, Ink.Umber, 9);
            foreach (float z in new[] { -0.15f, 0.15f, -0.72f, 0.72f })
            {
                s.Box(V(Crank / 2, 0, z), V(Crank + 0.08f, 0.07f, 0.045f), Ink.Wood);
                if (Mathf.Abs(z) < 0.3f) s.Box(V(-0.12f, 0, z), V(0.25f, 0.06f, 0.045f), Ink.Wood, null, -0.04f);
            }
            foreach (float z in new[] { -1, 1 }) s.Rod(V(Crank, 0, z * 0.16f), V(Crank, 0, z * 0.74f), 0.024f, 0.024f, Ink.Wood, 6, 0.08f);
            // The toothed wheel at the end, which clacks.
            s.Rod(V(0, 0, 0.77f), V(0, 0, 0.8f), 0.19f, 0.19f, Ink.Iron, 12);
            for (int i = 0; i < 12; i++) { var turn = Quaternion.Euler(0, 0, i * 30); s.Box(turn * V(0.2f, 0, 0) + V(0, 0, 0.785f), V(0.05f, 0.035f, 0.03f), Ink.Steel, turn); }
            for (int i = 0; i < 4; i++) s.Rod(V(0, 0, -0.1f + i * 0.055f), V(0, 0, -0.06f + i * 0.055f), 0.135f, 0.135f, Ink.Iron, 9, i % 2 * 0.06f); // chain on the drum
            return s.Finish("Gate Winch", null);
        }

        static Mesh Chain()
        {
            var s = new Shape(false);
            for (int i = 0; i < 32; i++)
            {
                float y = 0.05f + i * 0.17f;
                var turn = Quaternion.Euler(0, i % 2 * 90, 0);
                foreach (float x in new[] { -0.035f, 0.035f }) s.Rod(V(0, y, 0) + turn * V(x, 0, 0), V(0, y + 0.17f, 0) + turn * V(x, 0, 0), 0.013f, 0.013f, Ink.Iron, 4, 0.05f);
                foreach (float up in new[] { 0f, 0.17f }) s.Box(V(0, y + up, 0), V(0.09f, 0.026f, 0.026f), Ink.Iron, turn, 0.05f);
            }
            return s.Finish("Gate Chain", null);
        }

        static Mesh Stairs(float low)
        {
            var s = new Shape(true);
            int n = 0;
            float run = Right - Left;
            void Post(float x, float z, float top) => s.Box(V(x, (low + top) / 2, z), V(0.15f, top - low, 0.15f), Plank(n++), null, Odd(n));
            foreach (float z in new[] { 7.88f, 8.85f, 9.82f })
            {
                foreach (float x in new[] { 2.93f, 4.1f }) Post(x, z, z < 8 && x > 3 ? Floor : Floor + 1.05f);
                foreach (float x in new[] { 9.9f, 11.07f }) Post(x, z, Rise * 3 + 1.05f);
                Post(7, z, z < 8 ? Rise * 2.5f - 0.2f : z > 9 ? Rise * 3.5f - 0.2f : Rise * 3 - 0.3f);
            }
            for (int k = 0; k < 4; k++)
            {
                int way = k % 2 == 0 ? 1 : -1;
                float z = k % 2 == 0 ? LaneA : LaneB, from = way > 0 ? Left : Right, y0 = Rise * k;
                const int Steps = 25;
                for (int i = 0; i < Steps; i++)
                {
                    float t = (i + 0.5f) / Steps;
                    s.Box(V(from + way * run * t, y0 + Rise * (i + 1) / Steps - 0.03f, z), V(run / Steps + 0.05f, 0.05f, 0.86f), Plank(n++), Quaternion.Euler(0, Odd(n) * 12, 0), Odd(n + 3));
                }
                var slope = Quaternion.Euler(0, 0, way * Mathf.Atan2(Rise, run) * Mathf.Rad2Deg);
                float length = new Vector2(run, Rise).magnitude;
                Vector3 middle = V((Left + Right) / 2, y0 + Rise / 2, z);
                foreach (float side in new[] { -0.45f, 0.45f })
                {
                    s.Box(middle + V(0, -0.12f, side), V(length, 0.24f, 0.07f), Ink.Bark, slope, Odd(n++));
                    s.Box(middle + V(0, 1.0f, side), V(length, 0.08f, 0.07f), Ink.Wood, slope, 0.03f);
                    for (int i = 1; i < 5; i++) { float x = from + way * run * i / 5; s.Box(V(x, y0 + Rise * i / 5 + 0.45f, z + side), V(0.07f, 1.1f, 0.06f), Ink.Wood, null, Odd(i + k)); }
                }
            }
            for (int k = 1; k <= 4; k++)
            {
                bool right = k % 2 == 1;
                float x0 = right ? 9.86f : 2.86f, y = Rise * k, out_ = right ? 11.07f : 2.93f, middle = x0 + 0.62f;
                for (int i = 0; i < 9; i++) s.Box(V(middle, y - 0.03f, 7.96f + i * 0.224f), V(1.28f, 0.06f, 0.212f), Plank(n++), null, Odd(n));
                foreach (float x in new[] { x0 + 0.1f, x0 + 1.14f }) s.Box(V(x, y - 0.14f, 8.85f), V(0.12f, 0.16f, 2.05f), Ink.Bark);
                foreach (float up in new[] { 0.55f, 1.0f })
                {
                    s.Box(V(out_, y + up, 8.85f), V(0.06f, 0.09f, 1.95f), Ink.Wood, null, Odd(k));
                    s.Box(V(middle, y + up, 9.84f), V(1.2f, 0.09f, 0.06f), Ink.Wood, null, Odd(k + 4));
                    if (k < 4) s.Box(V(middle, y + up, 7.86f), V(1.2f, 0.09f, 0.06f), Ink.Wood, null, Odd(k + 2));
                }
            }
            // Crossed braces on the outside, and beams into the wall.
            for (int k = 0; k < 3; k++)
                for (int way = -1; way <= 1; way += 2)
                    s.Box(V(10.48f, Rise * k + Rise / 2, 9.9f), V(0.09f, Rise * 1.02f, 0.05f), Ink.Umber, Quaternion.Euler(0, 0, way * 12.5f), Odd(k));
            foreach (float y in new[] { 4.9f, 10, 15.2f }) foreach (float x in new[] { 4.1f, 9.9f }) s.Box(V(x, y - 0.3f, 7.55f), V(0.14f, 0.16f, 0.75f), Ink.Bark);
            // Boards around the foot, and a door that stands open.
            for (int i = 0; i < 33; i++) s.Box(V(2.99f + i * 0.247f, (low + 2.5f) / 2, 9.9f), V(0.235f, 2.5f - low + i * 5 % 4 * 0.04f, 0.045f), Plank(n++), null, Odd(n));
            for (int i = 0; i < 33; i++) s.Box(V(2.99f + i * 0.247f, (low + 2.4f) / 2, 8.86f), V(0.235f, 2.4f - low, 0.04f), Plank(n++), null, Odd(n) - 0.03f);
            for (int i = 0; i < 4; i++) s.Box(V(2.92f, (low + 2.5f) / 2, 9.02f + i * 0.247f), V(0.045f, 2.5f - low, 0.235f), Plank(n++), null, Odd(n));
            s.Box(V(2.92f, 2.3f, LaneA), V(0.16f, 0.17f, 1.12f), Ink.Umber);
            var door = Quaternion.Euler(0, 24, 0);
            Vector3 hinge = V(2.86f, 0, 7.86f);
            for (int i = 0; i < 4; i++) s.Box(hinge + door * V(-0.12f - i * 0.215f, 1.12f, 0), V(0.205f, 2.05f, 0.05f), Plank(n++), door, Odd(n));
            foreach (float y in new[] { 0.45f, 1.8f }) s.Box(hinge + door * V(-0.42f, y, 0.035f), V(0.84f, 0.09f, 0.03f), Ink.Iron, door);
            // Lamps at the door and half way up.
            foreach (var at in new[] { V(2.72f, 2.3f, 8.98f), V(3.02f, 12.6f, 8.15f) }) { s.Rod(at + V(0, 0, 0), at + V(0, -0.09f, 0), 0.075f, 0.05f, Ink.Iron, 8); s.Rod(at + V(0, -0.05f, 0), at + V(at.x > 3 ? -0.09f : 0.2f, -0.12f, 0), 0.018f, 0.018f, Ink.Iron, 5); }
            // The walkway over the roof.
            for (int i = 0; i < 51; i++) s.Box(V(3.62f, Floor - 0.035f, 7.7f - i * 0.24f), V(1.2f, 0.06f, 0.228f), Plank(n++), Quaternion.Euler(0, Odd(n) * 9, 0), Odd(n));
            foreach (float x in new[] { 3.02f, 4.22f })
            {
                s.Box(V(x, Floor - 0.12f, 1.7f), V(0.09f, 0.14f, 12.3f), Ink.Bark);
                foreach (float up in new[] { 0.55f, 1.0f })
                    if (x > 4) s.Box(V(x, Floor + up, 1.7f), V(0.06f, 0.08f, 12.3f), Ink.Wood, null, Odd((int)(up * 9)));
                    else foreach (var (z, long_) in new[] { (-0.25f, 8.4f), (6.52f, 2.66f) }) s.Box(V(x, Floor + up, z), V(0.06f, 0.08f, long_), Ink.Wood, null, Odd((int)(up * 9))); // the bridge to the round tower begins between them
                foreach (float z in new[] { 5.2f, 2.8f, 0.4f, -2, -4.3f }) s.Box(V(x, (17.9f + Floor + 1.05f) / 2, z), V(0.11f, Floor + 1.05f - 17.9f, 0.11f), Plank(n++), null, Odd(n));
            }
            return s.Finish("Tower Stairs", null);
        }

        static Mesh Platform()
        {
            var s = new Shape(true);
            int n = 3;
            for (int i = 0; i < 22; i++) s.Box(V(0.4f, Floor - 0.035f, -9.5f + i * 0.238f), V(9.6f - i * 3 % 4 * 0.04f, 0.06f, 0.226f), Plank(n++), null, Odd(n));
            foreach (float x in new[] { -4.1f, -1.9f, 0.4f, 2.7f, 4.9f })
            {
                s.Box(V(x, Floor - 0.19f, -7), V(0.18f, 0.24f, 5.3f), Ink.Bark, null, Odd(n++));
                // Struts from the wall to the edge that hangs over the road.
                Vector3 a = V(x, 17.4f, -7.35f), b = V(x, Floor - 0.25f, -9.45f);
                s.Box((a + b) / 2, V(0.15f, (b - a).magnitude, 0.17f), Ink.Umber, Quaternion.FromToRotation(Vector3.up, b - a), Odd(n));
                s.Box(V(x, 18.9f, -4.6f), V(0.17f, 2.9f, 0.17f), Ink.Bark, null, Odd(n + 2));
            }
            // The parapet: upright boards of uneven height with gaps to look and shoot through.
            void Rail(Vector3 a, Vector3 b, bool gaps)
            {
                Vector3 way = (b - a).normalized;
                var turn = Quaternion.LookRotation(Vector3.Cross(way, Vector3.up));
                float length = (b - a).magnitude;
                int many = Mathf.RoundToInt(length / 0.24f);
                for (int i = 0; i < many; i++)
                {
                    float high = gaps && i % 9 > 5 ? 0.78f : 1.04f + n * 5 % 4 * 0.035f;
                    s.Box(a + way * ((i + 0.5f) * length / many) + Vector3.up * (high / 2 - 0.1f), V(length / many * 0.95f, high + 0.2f, 0.05f), Plank(n++), turn, Odd(n));
                }
                foreach (float y in new[] { 0.22f, 0.66f }) s.Box((a + b) / 2 + Vector3.up * y + turn * V(0, 0, 0.05f), V(length, 0.1f, 0.05f), Ink.Umber, turn);
            }
            float w = -4.42f, e = 5.22f, f = -9.62f, r = -4.38f;
            Rail(V(w, Floor, f), V(e, Floor, f), true);
            Rail(V(e, Floor, f), V(e, Floor, r), false);
            Rail(V(w, Floor, r), V(w, Floor, f), false);
            Rail(V(3.0f, Floor, r), V(w, Floor, r), false);
            Rail(V(e, Floor, r), V(4.24f, Floor, r), false);
            // Posts and roof.
            foreach (float x in new[] { w, 0.4f, e }) { foreach (float z in new[] { f, r }) s.Box(V(x, Floor + 1.35f, z), V(0.16f, 2.8f, 0.16f), Ink.Bark, null, Odd(n++)); s.Box(V(x, Floor + 3.35f, -7), V(0.13f, 1.35f, 0.13f), Ink.Bark); s.Box(V(x, Floor + 2.72f, -7), V(0.14f, 0.15f, 5.4f), Ink.Umber); }
            foreach (float z in new[] { f, r }) s.Box(V(0.4f, Floor + 2.72f, z), V(10, 0.16f, 0.16f), Ink.Umber);
            foreach (int side in new[] { -1, 1 })
            {
                var pitch = Quaternion.Euler(side * 25.5f, 0, 0);
                for (int row = 0; row < 9; row++)
                    for (int part = 0; part < 6; part++)
                    {
                        float down = 0.15f + row * 0.375f;
                        s.Box(V(-4.02f + part * 1.77f + Odd(n) * 2, Floor + 4.0f, -7) + pitch * V(0, 0.02f * (row % 2), side * down), V(1.74f, 0.05f, 0.42f), n * 3 % 7 == 1 ? Ink.Umber : Ink.Bark, pitch * Quaternion.Euler(side * -3, Odd(n) * 10, 0), Odd(n++) * 1.6f);
                    }
            }
            s.Rod(V(-4.9f, Floor + 4.03f, -7), V(5.7f, Floor + 4.03f, -7), 0.09f, 0.09f, Ink.Umber, 6);

            // Brazier.
            Vector3 fire = V(4.45f, Floor, -8.8f);
            for (int i = 0; i < 3; i++) { var turn = Quaternion.Euler(0, i * 120, 0); s.Rod(fire + turn * V(0, 0, 0.3f), fire + turn * V(0, 0.55f, 0.13f), 0.022f, 0.022f, Ink.Iron, 5); }
            s.Rod(fire + V(0, 0.48f, 0), fire + V(0, 0.74f, 0), 0.17f, 0.3f, Ink.Iron, 10);
            for (int i = 0; i < 7; i++) s.Rod(fire + Quaternion.Euler(0, i * 51, 0) * V(0, 0.7f, 0.2f), fire + Quaternion.Euler(0, i * 51 + 160, 0) * V(0, 0.8f, 0.08f), 0.04f, 0.035f, i % 2 == 0 ? Ink.Bark : Ink.EmberGlow, 5);
            // Torches to throw, in a basket beside it.
            Vector3 basket = V(4.72f, Floor, -7.95f);
            s.Rod(basket, basket + V(0, 0.42f, 0), 0.17f, 0.22f, Ink.Straw, 9, -0.06f);
            for (int i = 0; i < 6; i++) { var lean = Quaternion.Euler(i * 11 % 17 - 8, i * 60, 9); s.Rod(basket + V(0, 0.1f, 0), basket + lean * V(0, 0.78f, 0), 0.018f, 0.018f, Ink.Wood, 5); s.Rod(basket + lean * V(0, 0.7f, 0), basket + lean * V(0, 0.88f, 0), 0.04f, 0.035f, Ink.Rag, 6); }
            // The horn on its hook.
            Vector3 horn = V(-3.75f, Floor + 1.42f, -9.42f);
            s.Rod(horn + V(0, 1.25f, -0.1f), horn + V(-0.2f, 0.1f, 0), 0.008f, 0.008f, Ink.Leather, 4); s.Rod(horn + V(0, 1.25f, -0.1f), horn + V(0.22f, 0.16f, 0), 0.008f, 0.008f, Ink.Leather, 4);
            Vector3 last = horn + V(-0.3f, 0.12f, 0);
            for (int i = 1; i <= 6; i++) { float t = i / 6f; Vector3 next = horn + V(-0.3f + 0.62f * t, 0.12f - 0.34f * t * (1 - t) + 0.12f * t * t, 0); s.Rod(last, next, 0.014f + 0.07f * (t - 0.166f), 0.014f + 0.07f * t, i == 2 || i == 5 ? Ink.Gold : Ink.OldBone, 8); last = next; }
            // The spyglass on its stand.
            Vector3 glass = V(0.4f, Floor, -9.3f);
            for (int i = 0; i < 3; i++) s.Rod(glass + Quaternion.Euler(0, i * 120 + 60, 0) * V(0, 0, 0.28f), glass + V(0, 1.12f, 0), 0.022f, 0.018f, Ink.Wood, 5);
            Vector3 eye = glass + V(0, 1.2f, 0.32f), front = glass + V(0, 1.17f, -0.5f), part2 = Vector3.Lerp(eye, front, 0.45f), part3 = Vector3.Lerp(eye, front, 0.75f);
            s.Rod(eye, part2, 0.026f, 0.026f, Ink.Gold, 8); s.Rod(part2, part3, 0.035f, 0.035f, Ink.Leather, 8); s.Rod(part3, front, 0.044f, 0.044f, Ink.Gold, 8);
            // The beacon on its iron arm, outside.
            Vector3 pyre = V(-5.3f, Floor + 1.05f, -7.6f);
            s.Rod(V(-4.42f, Floor + 0.9f, -7.6f), pyre + V(0, -0.06f, 0), 0.045f, 0.045f, Ink.Iron, 6);
            s.Rod(V(-4.45f, Floor + 0.1f, -7.6f), pyre + V(0.15f, -0.08f, 0), 0.032f, 0.032f, Ink.Iron, 5);
            s.Rod(pyre, pyre + V(0, 0.09f, 0), 0.3f, 0.36f, Ink.Iron, 10);
            for (int i = 0; i < 10; i++) { var turn = Quaternion.Euler(0, i * 36, 0); s.Rod(pyre + turn * V(0, 0.02f, 0.33f), pyre + turn * V(0, 0.52f, 0.47f), 0.014f, 0.014f, Ink.Iron, 4); }
            for (int i = 0; i < 10; i++) { var turn = Quaternion.Euler(0, i * 36 + 18, 0); s.Box(pyre + turn * V(0, 0.5f, 0.45f), V(0.3f, 0.03f, 0.02f), Ink.Iron, turn); }
            for (int i = 0; i < 9; i++) s.Rod(pyre + Quaternion.Euler(0, i * 77, 0) * V(0, 0.12f + i * 0.035f, 0.3f), pyre + Quaternion.Euler(0, i * 77 + 170, 0) * V(0, 0.16f + i * 0.035f, 0.28f), 0.05f, 0.045f, i % 2 == 0 ? Ink.Wood : Ink.Bark, 6);
            // A chest, a bench, a shield against the wind, a rope.
            s.Box(V(4.7f, Floor + 0.23f, -5.15f), V(0.75f, 0.45f, 0.5f), Ink.Wood); s.Box(V(4.7f, Floor + 0.47f, -5.15f), V(0.79f, 0.07f, 0.54f), Ink.Umber); foreach (float x in new[] { 4.45f, 4.95f }) s.Box(V(x, Floor + 0.24f, -5.15f), V(0.06f, 0.5f, 0.56f), Ink.Iron);
            s.Box(V(-1.9f, Floor + 0.45f, -4.75f), V(1.5f, 0.06f, 0.36f), Ink.Wood); foreach (float x in new[] { -2.5f, -1.3f }) s.Box(V(x, Floor + 0.21f, -4.75f), V(0.08f, 0.43f, 0.32f), Ink.Bark);
            s.Rod(V(-1.6f, Floor + 0.48f, -4.72f), V(-1.6f, Floor + 0.6f, -4.72f), 0.045f, 0.05f, Ink.Leather, 8); s.Ball(V(-2.2f, Floor + 0.51f, -4.76f), V(0.1f, 0.055f, 0.08f), Ink.Straw);
            for (int i = 0; i < 4; i++) s.Rod(V(-3.7f, Floor + 0.03f + i * 0.05f, -4.9f), V(-3.7f, Floor + 0.075f + i * 0.05f, -4.9f), 0.24f - i * 0.012f, 0.24f - i * 0.012f, Ink.Rope, 12, i % 2 * 0.05f);
            // The king's colours, hanging outside.
            s.Cloth(V(0.4f, Floor - 0.1f, -9.72f), 1.5f, 2.6f, 5, 7, (u, v) => new Vector2(v > 0.99f ? -Mathf.Abs(u - 0.5f) * 0.6f : 0, Mathf.Sin(u * 6 + v * 3) * 0.05f * v), (u, v) => (Mathf.Abs(u - 0.5f) > 0.4f ? Ink.Gold : Mathf.Abs(u - 0.5f) + Mathf.Abs(v - 0.45f) * 1.6f < 0.2f ? Ink.Gold : Ink.Crimson, -0.1f * v));
            return s.Finish("Tower Platform", null);
        }

        static Mesh Torch()
        {
            var s = new Shape(false);
            s.Rod(V(0, 0, -0.3f), V(0, 0, 0.28f), 0.02f, 0.024f, Ink.Wood, 6);
            s.Rod(V(0, 0, 0.26f), V(0, 0, 0.42f), 0.05f, 0.04f, Ink.Rag, 7);
            return s.Finish("Tower Torch", null);
        }

        /// Something big and lean on four legs, seen from far away.
        static Mesh Beast()
        {
            var s = new Shape(false);
            s.Ball(V(0, 0.72f, 0.18f), V(0.19f, 0.24f, 0.34f), Ink.Night, -90, 8, 5);
            s.Ball(V(0, 0.68f, -0.3f), V(0.15f, 0.19f, 0.32f), Ink.Night, -90, 8, 5);
            s.Rod(V(0, 0.8f, 0.38f), V(0, 0.95f, 0.62f), 0.13f, 0.1f, Ink.Night, 7);
            s.Rod(V(0, 0.95f, 0.56f), V(0, 0.88f, 0.9f), 0.12f, 0.045f, Ink.Night, 7);
            foreach (float x in new[] { -1, 1 })
            {
                s.Rod(V(x * 0.08f, 1.02f, 0.58f), V(x * 0.1f, 1.18f, 0.55f), 0.04f, 0.005f, Ink.Night, 4);
                s.Rod(V(x * 0.12f, 0.65f, 0.3f), V(x * 0.12f, 0, 0.34f), 0.06f, 0.035f, Ink.Night, 5);
                s.Rod(V(x * 0.12f, 0.6f, -0.45f), V(x * 0.13f, 0.32f, -0.58f), 0.08f, 0.04f, Ink.Night, 5);
                s.Rod(V(x * 0.13f, 0.32f, -0.58f), V(x * 0.13f, 0, -0.5f), 0.04f, 0.035f, Ink.Night, 5);
            }
            s.Rod(V(0, 0.72f, -0.58f), V(0, 0.4f, -0.95f), 0.05f, 0.02f, Ink.Night, 5);
            return s.Finish("Tower Beast", null);
        }

        /// A man, nearly. Too tall, and the arms are too long.
        static Mesh Shade()
        {
            var s = new Shape(false);
            s.Rod(V(0, 0, 0), V(0, 1.35f, 0), 0.24f, 0.17f, Ink.Night, 8);
            s.Rod(V(0, 1.3f, 0), V(0, 1.8f, 0.03f), 0.17f, 0.24f, Ink.Night, 8);
            s.Ball(V(0, 2.02f, 0.08f), V(0.12f, 0.19f, 0.14f), Ink.Night, -90, 8, 5);
            foreach (float x in new[] { -1, 1 }) { s.Rod(V(x * 0.24f, 1.75f, 0), V(x * 0.33f, 1.1f, 0.05f), 0.07f, 0.045f, Ink.Night, 5); s.Rod(V(x * 0.33f, 1.1f, 0.05f), V(x * 0.3f, 0.5f, 0.12f), 0.045f, 0.03f, Ink.Night, 5); }
            return s.Finish("Tower Shape", null);
        }
    }
}
