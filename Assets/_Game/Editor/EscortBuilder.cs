using System.Linq;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using static ProtectTheKing.EditorTools.WorldLayout;

namespace ProtectTheKing.EditorTools
{
    /// Puts the king, his guards, the training dummies and the commander's controls into the world.
    /// Runs in seconds and leaves the world itself alone.
    static class EscortBuilder
    {
        const string ScenePath = "Assets/_Game/Scenes/World.unity", RootName = "Escort", ScreenName = "Command Screen", Looks = EscortGround.Folder + "/Figures";
        /// Every man who could march, as many of each kind as the king has. The player picks his escort in the menu, and only those walk along.
        static System.Collections.Generic.List<ArmyPlan.Place> Squad()
        {
            var all = ArmyPlan.Usual().ToList();
            for (int k = 0; k < ArmyPlan.Kinds; k++)
                for (int n = all.Count(p => p.duty == (Duty)k); n < ArmyPlan.Most[k]; n++) all.Add(new ArmyPlan.Place((Duty)k, n % 2 == 0 ? -4 : 4, 12 + 2 * k));
            return all;
        }
        const int Start = 4; // where the player stands on the path

        [MenuItem("Tools/Protect the King/Place Characters")]
        static void FromMenu()
        {
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) Debug.Log(Place());
        }

        [BridgeCommand("characters")]
        public static string Place()
        {
            if (EditorApplication.isPlaying) return "ERROR during play mode";
            for (int i = 0; i < SceneManager.sceneCount; i++)
                if (SceneManager.GetSceneAt(i).isDirty) return "ERROR unsaved changes in " + SceneManager.GetSceneAt(i).name;
            var scene = SceneManager.GetActiveScene();
            if (scene.path != ScenePath) scene = EditorSceneManager.OpenScene(ScenePath);
            Kit.Ground = Terrain.activeTerrain;
            string result = Fill();
            if (!result.StartsWith("ERROR")) { EditorSceneManager.SaveScene(scene); WareBuilder.Build(); RoadsideBuilder.Build(); } // the wares are painted with the palette that was just made anew
            return result;
        }

        /// Fills the open scene. The caller saves it.
        public static string Fill()
        {
            var roots = SceneManager.GetActiveScene().GetRootGameObjects();
            var player = GameObject.FindWithTag("Player");
            if (player == null) player = roots.SelectMany(r => r.GetComponentsInChildren<PlayerMovement>(true)).Select(p => p.gameObject).FirstOrDefault();
            if (player == null) return "ERROR no player in the scene";
            player.SetActive(true); // a check that broke off may have left him switched off
            foreach (var root in roots)
                if (root.name == RootName || root.name == ScreenName) Object.DestroyImmediate(root);

            return Populate(player, EscortGround.Bake(), EscortGround.PathOnGround(), true);
        }

        /// Puts everyone on a walkable ground with a path.
        /// all: the points of all roads together in the real world, or one short path.
        public static string Populate(GameObject player, NavMeshData ground, Vector3[] all, bool realWorld)
        {
            var points = realWorld ? all.Take(Main).ToArray() : all; // the first road, along which everybody is placed
            var escort = new GameObject(RootName).transform;
            var surface = escort.gameObject.AddComponent<NavMeshSurface>();
            surface.navMeshData = ground;
            var path = escort.gameObject.AddComponent<RoyalPath>();
            path.Assign(all);
            if (realWorld) path.AssignRoads(Roads);
            if (realWorld) path.AssignGoing(all.Select(p => Going(BiomeAt(p.x, p.z)) + 0.1f * (Noise(p.x, p.z, 0.05f, 77) - 0.5f)).ToArray());

            var palette = MakeLooks();
            Sword.Build(player.GetComponentInChildren<Camera>().transform, palette[0]);
            Arsenal.Build(player.GetComponentInChildren<Camera>().transform);
            Vector3 On(int index, float right, float ahead)
            {
                var way = Way(points, index);
                var p = points[index] + way * ahead + new Vector3(way.z, 0, -way.x) * right;
                return NavMesh.SamplePosition(p, out var hit, 4, NavMesh.AllAreas) ? hit.position : p;
            }
            var loaded = NavMesh.AddNavMeshData(ground);
            const int kingAt = Start + 6;
            var king = Person("King", Role.King, 0, On(kingAt, 0, 0), Way(points, kingAt), Duty.Shield);
            king.AddComponent<King>();
            king.AddComponent<Life>().Setup(Who.King, 400);
            var squad = Squad();
            var called = new int[ArmyPlan.Kinds];
            for (int i = 0; i < squad.Count; i++)
            {
                var duty = squad[i].duty;
                string name = ArmyPlan.NameOf(duty, called[(int)duty]++);
                var guard = Person(name, Role.Guard, i, On(kingAt, squad[i].right, squad[i].ahead), Way(points, kingAt), duty);
                guard.AddComponent<Guard>().Setup(name, i, duty);
                guard.AddComponent<Life>().Setup(Who.Guard, duty == Duty.Rider ? 160 : duty == Duty.Axeman ? 130 : duty == Duty.Halberd ? 120 : duty == Duty.Archer || duty == Duty.Gunner || duty == Duty.Alchemist || duty == Duty.Drummer ? 85 : 100);
                if (duty == Duty.Hound) Hound.Make(guard.transform, called[(int)duty], palette[0]).gameObject.AddComponent<Hound>();
                if (duty == Duty.Rider)
                {
                    var horse = new GameObject("Horse").AddComponent<Horse>();
                    horse.transform.SetParent(guard.transform, false);
                    horse.Setup(i % 2 == 0 ? 0 : 1, true);
                    horse.Build(palette[0]);
                }
                if (duty == Duty.Torch || duty == Duty.Scout) guard.AddComponent<CarriedLight>().Setup(duty == Duty.Torch);
            }
            var cart = new GameObject("King's Cart").AddComponent<Cart>();
            cart.transform.SetParent(escort, false);
            cart.transform.SetPositionAndRotation(king.transform.position, king.transform.rotation);
            cart.Build(palette, Mathf.Min(27, points.Length - 21 - kingAt));
            cart.Seat(Figure("Coachman", Role.Coachman, 0, king.transform.position, king.transform.forward).GetComponent<Figure>());
            var volley = escort.gameObject.AddComponent<Volley>();
            volley.Build(palette);
            escort.gameObject.AddComponent<Happenings>().Build(palette, volley.Disc);
            // Straw men beside the first stretch of the path, to try orders on.
            int dummies = 0;
            foreach (int at in new[] { 22, 30 })
                foreach (float side in new[] { 6f, -6f, 8.5f, -8.5f })
                {
                    var spot = On(at, side, 0);
                    if (dummies > at / 24 || (realWorld && PathDistance(spot.x, spot.z, out _) < 4) || Physics.CheckCapsule(spot + Vector3.up * 0.7f, spot + Vector3.up * 1.7f, 0.6f, ~0, QueryTriggerInteraction.Ignore)) continue;
                    var dummy = Figure("Training Dummy", Role.Dummy, 0, spot, -Way(points, at));
                    dummy.AddComponent<Threat>().Setup("Training dummy", 100, false);
                    dummy.AddComponent<TrainingDummy>();
                    dummies++;
                }
            string creatures = CreatureBuilder.Fill(escort, all, realWorld);
            if (realWorld) creatures += ", " + TownBuilder.Fill(escort, points, palette) + ", " + GateBuilder.Fill(escort, palette) + ", " + LodgeBuilder.Fill(escort, palette);
            loaded.Remove();

            AssetDatabase.StartAssetEditing(); // all in one go, that is much faster
            try
            {
                foreach (var mesh in ProtectTheKing.Figure.Meshes.Values.Distinct())
                    AssetDatabase.CreateAsset(mesh, Looks + "/" + mesh.name + ".asset");
            }
            finally { AssetDatabase.StopAssetEditing(); }
            foreach (var guid in AssetDatabase.FindAssets("", new[] { EscortGround.Folder })) AssetDatabase.SaveAssetIfDirty(new GUID(guid));

            if (!player.TryGetComponent<Commander>(out var commander)) commander = player.AddComponent<Commander>();
            commander.Assign(player.GetComponentInChildren<Camera>());
            if (!player.TryGetComponent<Life>(out var life)) life = player.AddComponent<Life>();
            life.Setup(Who.Commander, 150);
            new GameObject(ScreenName).AddComponent<CommandScreen>();
            escort.gameObject.AddComponent<Journey>();
            escort.gameObject.AddComponent<Rescue>();
            return "king, " + squad.Count + " guards and " + dummies + " training dummies placed, " + creatures;

            GameObject Figure(string name, Role role, int variant, Vector3 at, Vector3 way, Duty duty = Duty.Shield)
            {
                var go = new GameObject(name);
                go.transform.SetParent(escort, false);
                go.transform.SetPositionAndRotation(at, Quaternion.LookRotation(way));
                var figure = go.AddComponent<Figure>();
                figure.Setup(role, duty, variant);
                figure.Build(palette);
                return go;
            }
            GameObject Person(string name, Role role, int variant, Vector3 at, Vector3 way, Duty duty)
            {
                var go = Figure(name, role, variant, at, way, duty);
                go.AddComponent<NavMeshAgent>().enabled = false; // Walker switches it on once the ground is loaded.
                go.AddComponent<Walker>();
                return go;
            }
        }

        /// How well one walks in a kind of forest: roots, mud, stones and ash make the feet slow.
        static float Going(Biome biome)
        {
            switch (biome)
            {
                case Biome.Swamp: return 0.76f;
                case Biome.Rocky: return 0.84f;
                case Biome.Thicket: case Biome.Ruined: return 0.88f;
                case Biome.Burnt: case Biome.Graves: return 0.93f;
                case Biome.Meadow: return 1.04f;
                default: return 0.98f;
            }
        }

        static Vector3 Way(Vector3[] points, int i)
        {
            var d = points[Mathf.Min(i + 2, points.Length - 1)] - points[Mathf.Max(i - 2, 0)];
            d.y = 0;
            return d.normalized;
        }

        static Material[] MakeLooks()
        {
            AssetDatabase.DeleteAsset(Looks);
            Kit.EnsureFolder(Looks);
            Figure.Meshes.Clear();
            var palette = Figure.MakePalette(out var texture);
            AssetDatabase.CreateAsset(texture, Looks + "/FigurePalette.asset");
            AssetDatabase.CreateAsset(palette[0], Looks + "/Figure.mat");
            AssetDatabase.CreateAsset(palette[1], Looks + "/FigureGlow.mat");
            return palette;
        }
    }
}
