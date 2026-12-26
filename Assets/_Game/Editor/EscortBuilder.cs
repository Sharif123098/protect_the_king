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
        /// Name, duty, and where he starts: metres to the right of the king and ahead of him.
        static readonly (string name, Duty duty, float right, float ahead)[] Squad =
        {
            ("Aldric", Duty.Shield, -1.5f, 0.6f), ("Bram", Duty.Shield, 1.5f, 0.6f), ("Osric", Duty.Banner, 0.9f, 4.4f),
            ("Cedric", Duty.Torch, -1.3f, 3), ("Doran", Duty.Torch, 1.2f, -2.8f),
            ("Edmund", Duty.Outer, -6, 5), ("Falk", Duty.Outer, 6, 6), ("Garrick", Duty.Outer, -6, -5), ("Hale", Duty.Outer, 6, -4),
            ("Ivo", Duty.Scout, -1.5f, 11), ("Jarek", Duty.Scout, 1.6f, 13),
            ("Konrad", Duty.Archer, -2.2f, -4), ("Leofric", Duty.Archer, 2.2f, -4.6f), ("Merek", Duty.Gunner, -2.4f, 2.8f), ("Norbert", Duty.Gunner, 2.4f, 3.4f),
            ("Oswin", Duty.Axeman, -2, -1.6f), ("Penn", Duty.Axeman, 2, -1.2f), ("Quentin", Duty.Rider, -1.6f, 16), ("Roland", Duty.Rider, 1.4f, -9)
        };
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
            if (!result.StartsWith("ERROR")) EditorSceneManager.SaveScene(scene);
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
        public static string Populate(GameObject player, NavMeshData ground, Vector3[] points, bool realWorld)
        {
            var escort = new GameObject(RootName).transform;
            var surface = escort.gameObject.AddComponent<NavMeshSurface>();
            surface.navMeshData = ground;
            var path = escort.gameObject.AddComponent<RoyalPath>();
            path.Assign(points);
            if (realWorld) path.AssignGoing(points.Select(p => Going(BiomeAt(p.x, p.z)) + 0.1f * (Noise(p.x, p.z, 0.05f, 77) - 0.5f)).ToArray());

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
            for (int i = 0; i < Squad.Length; i++)
            {
                var (name, duty, right, ahead) = Squad[i];
                var guard = Person(name, Role.Guard, i, On(kingAt, right, ahead), Way(points, kingAt), duty);
                guard.AddComponent<Guard>().Setup(name, i, duty);
                guard.AddComponent<Life>().Setup(Who.Guard, duty == Duty.Rider ? 160 : duty == Duty.Axeman ? 130 : duty == Duty.Archer || duty == Duty.Gunner ? 85 : 100);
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
            cart.Build(palette, Mathf.Max(kingAt + 20, points.Length - 28));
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
            string creatures = CreatureBuilder.Fill(escort, points, realWorld);
            loaded.Remove();

            foreach (var mesh in ProtectTheKing.Figure.Meshes.Values.Distinct())
                AssetDatabase.CreateAsset(mesh, Looks + "/" + mesh.name + ".asset");
            foreach (var guid in AssetDatabase.FindAssets("", new[] { EscortGround.Folder })) AssetDatabase.SaveAssetIfDirty(new GUID(guid));

            if (!player.TryGetComponent<Commander>(out var commander)) commander = player.AddComponent<Commander>();
            commander.Assign(player.GetComponentInChildren<Camera>());
            if (!player.TryGetComponent<Life>(out var life)) life = player.AddComponent<Life>();
            life.Setup(Who.Commander, 150);
            new GameObject(ScreenName).AddComponent<CommandScreen>();
            escort.gameObject.AddComponent<Journey>();
            escort.gameObject.AddComponent<Rescue>();
            return "king, " + Squad.Length + " guards and " + dummies + " training dummies placed, " + creatures;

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
