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
    using Deed = ProtectTheKing.HouseDeed;
    using Haunt = ProtectTheKing.HouseHaunt;

    /// The outer wall of the castle as a house: two storeys of rooms behind the stones, stairs inside, and a roof that joins the wall walk.
    /// Everything hangs below "Escort". EscortBuilder fills it; "lodges" does only this part anew in the scene that is there.
    static partial class LodgeBuilder
    {
        const string RootName = "Wall Houses", ScenePath = "Assets/_Game/Scenes/World.unity", Looks = "Assets/_Game/Characters/Figures", Folder = "Assets/_Game/Characters/Lodges";
        const float Back = 2.15f, Deep = Room.Deep, Front = Deep + 0.35f, Sill = 0.12f, Steps = 1.3f; // from the middle of the wall to the rooms; depth of a room; the yard side; the floor over the ground; width of a stair

        /// Where the ground is level and nothing stands on the wall: edge of the outline, from and to in metres along it.
        static readonly (int edge, float from, float to)[] strips =
        {
            (0, 7, 18), (1, 9.5f, 20.2f), (1, 31, 54), (1, 65.6f, 79.5f), (2, 6, 41.5f), (2, 55.5f, 76), (3, 9.5f, 23.2f), (3, 34.8f, 72.5f), (4, 8.4f, 51.5f), (4, 64.5f, 81),
            (5, 7, 17), (6, 8.2f, 39), (6, 52.5f, 73.5f), (7, 9.6f, 19), (7, 35, 71.5f), (9, 23.5f, 45.5f), (9, 65, 76)
        };

        static Transform root;
        static Material[] looks;
        static Material painted, shine;
        static readonly StringBuilder told = new StringBuilder();
        static readonly List<Mesh> made = new List<Mesh>();
        static readonly List<HouseLife.Seat> seats = new List<HouseLife.Seat>();
        static readonly List<HouseLife.Place> places = new List<HouseLife.Place>();
        static readonly List<Vector3> doors = new List<Vector3>(), lampsAt = new List<Vector3>();
        static readonly List<Color> lampsLook = new List<Color>();
        static int corners;

        static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

        [BridgeCommand("lodges")]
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
            Kit.Ground = Terrain.activeTerrain;
            Figure.Meshes.Clear();
            foreach (var guid in AssetDatabase.FindAssets("t:Mesh", new[] { Looks })) { var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(AssetDatabase.GUIDToAssetPath(guid)); if (mesh != null) Figure.Meshes[mesh.name] = mesh; }
            var loaded = NavMesh.AddNavMeshData(escort.GetComponent<NavMeshSurface>().navMeshData);
            string result;
            try { result = Fill(escort.transform, palette); }
            catch (System.Exception e) { loaded.Remove(); EditorSceneManager.OpenScene(ScenePath); return "ERROR nothing was changed: " + e; }
            loaded.Remove();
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
            told.Clear(); made.Clear(); seats.Clear(); places.Clear(); doors.Clear(); lampsAt.Clear(); lampsLook.Clear(); corners = 0;
            var old = escort.Find(RootName);
            if (old != null) Object.DestroyImmediate(old.gameObject);
            if (!AssetDatabase.IsValidFolder(Folder)) AssetDatabase.CreateFolder("Assets/_Game/Characters", "Lodges");
            Physics.SyncTransforms();
            shine = AssetDatabase.LoadAssetAtPath<Material>(Looks + "/CastleShine.mat");
            const string at = Folder + "/Room.mat";
            painted = AssetDatabase.LoadAssetAtPath<Material>(at);
            if (painted == null) AssetDatabase.CreateAsset(painted = new Material(Shader.Find("ProtectTheKing/Room")), at);
            painted.SetTexture("_BaseMap", looks[0].GetTexture("_BaseMap"));
            painted.SetTexture("_GrainMap", Grain.Map);
            painted.SetFloat("_Strength", 1.3f);
            EditorUtility.SetDirty(painted);

            root = new GameObject(RootName).transform;
            root.SetParent(escort, false);
            root.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            Walks();
            for (int i = 0; i < strips.Length; i++) House(i);
            Lap();
            Yard();
            People();
            Save();
            return "lodges: " + strips.Length + " houses, places " + places.Count + ", seats " + seats.Count + ", corners " + corners + told;
        }

        /// The meshes keep their files, so that git and scene stay small.
        static void Save()
        {
            var wanted = new HashSet<string>();
            var kept = new Dictionary<Mesh, Mesh>();
            AssetDatabase.StartAssetEditing();
            try
            {
                foreach (var mesh in made)
                {
                    string at = Folder + "/" + mesh.name + ".asset";
                    MeshUtility.SetMeshCompression(mesh, ModelImporterMeshCompression.Medium);
                    wanted.Add(at);
                    var there = AssetDatabase.LoadAssetAtPath<Mesh>(at);
                    if (there == null) { AssetDatabase.CreateAsset(mesh, at); continue; }
                    string name = mesh.name; EditorUtility.CopySerialized(mesh, there); there.name = name; Renew(there, mesh); EditorUtility.SetDirty(there); kept[mesh] = there;
                }
                foreach (var guid in AssetDatabase.FindAssets("t:Mesh", new[] { Folder })) { string at = AssetDatabase.GUIDToAssetPath(guid); if (!wanted.Contains(at)) AssetDatabase.DeleteAsset(at); }
            }
            finally { AssetDatabase.StopAssetEditing(); }
            foreach (var one in root.GetComponentsInChildren<MeshFilter>(true)) if (one.sharedMesh != null && kept.TryGetValue(one.sharedMesh, out var there)) one.sharedMesh = there;
            foreach (var one in root.GetComponentsInChildren<MeshCollider>(true)) if (one.sharedMesh != null && kept.TryGetValue(one.sharedMesh, out var there)) one.sharedMesh = there;
        }

        /// With as many corners as before, the graphics card would keep the old ones.
        static void Renew(Mesh there, Mesh mesh)
        {
            there.SetVertices(mesh.vertices);
            if (mesh.colors32.Length > 0) there.colors32 = mesh.colors32;
            var four = new List<Vector4>(); var two = new List<Vector2>();
            bool wide = mesh.GetVertexAttributeDimension(UnityEngine.Rendering.VertexAttribute.TexCoord0) == 4;
            if (wide) { mesh.GetUVs(0, four); there.SetUVs(0, four); } else { mesh.GetUVs(0, two); if (two.Count > 0) there.SetUVs(0, two); }
            mesh.GetUVs(3, two); if (two.Count > 0) there.SetUVs(3, two);
            there.UploadMeshData(false);
        }

        // ---------------------------------------------------------------- Small helpers

        /// Blocks that hold bodies, joined to one mesh.
        sealed class Solids
        {
            readonly List<Vector3> spots = new List<Vector3>(); readonly List<int> tris = new List<int>();
            public bool Any => tris.Count > 0;
            public void Box(Vector3 middle, Vector3 size, Quaternion? turned = null)
            {
                if (size.x <= 0.01f || size.y <= 0.01f || size.z <= 0.01f) return;
                var turn = turned ?? Quaternion.identity;
                int first = spots.Count;
                for (int i = 0; i < 8; i++) spots.Add(middle + turn * Vector3.Scale(size / 2, V((i & 1) * 2 - 1, (i & 2) - 1, (i >> 2) * 2 - 1)));
                foreach (int k in new[] { 0, 2, 1, 1, 2, 3, 4, 5, 6, 5, 7, 6, 0, 1, 4, 1, 5, 4, 2, 6, 3, 3, 6, 7, 0, 4, 2, 2, 4, 6, 1, 3, 5, 3, 7, 5 }) tris.Add(first + k);
            }
            /// From corner to corner.
            public void Span(float x0, float x1, float y0, float y1, float z0, float z1) => Box(V((x0 + x1) / 2, (y0 + y1) / 2, (z0 + z1) / 2), V(x1 - x0, y1 - y0, z1 - z0));
            public Mesh Finish(string name) { var mesh = new Mesh { name = name }; mesh.SetVertices(spots); mesh.SetTriangles(tris, 0); mesh.RecalculateBounds(); return mesh; }
        }

        static void Hold(Solids solids, string name, Transform on, bool unseen)
        {
            if (!solids.Any) return;
            var go = new GameObject(unseen ? "Rails" : "Walls");
            go.transform.SetParent(on, false);
            if (unseen) go.layer = 2; // only bodies: rays and arrows pass
            var mesh = solids.Finish(name); made.Add(mesh);
            go.AddComponent<MeshCollider>().sharedMesh = mesh;
        }

        static Transform Thing(string name, Mesh mesh, Material look, Transform parent, Vector3 at)
        {
            if (!made.Contains(mesh)) made.Add(mesh); corners += mesh.vertexCount;
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = at;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var skin = go.AddComponent<MeshRenderer>();
            skin.sharedMaterial = look;
            skin.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return go.transform;
        }

        static float[] Cuts(float from, float to, float step, params float[] also)
        {
            var all = new List<float> { from, to };
            foreach (float a in also) if (a > from + 0.01f && a < to - 0.01f) all.Add(a);
            all.Sort();
            var result = new List<float>();
            for (int i = 0; i + 1 < all.Count; i++)
            {
                float room = all[i + 1] - all[i];
                if (room < 0.01f) continue;
                int parts = Mathf.Max(1, Mathf.RoundToInt(room / step));
                for (int k = 0; k < parts; k++) result.Add(all[i] + room * k / parts);
            }
            result.Add(to);
            return result.ToArray();
        }

        static float Noise(float a, float b) { float n = Mathf.Sin(a * 12.9898f + b * 78.233f) * 43758.5453f; return n - Mathf.Floor(n); }

        /// The light of the room's own lamps at a corner.
        static Color Light(Room r, Vector3 p, Vector3 n, Ink ink)
        {
            if (ink == Ink.EmberGlow) return new Color(2.3f, 1.9f, 1.5f, 0.9f);
            if (ink >= Ink.EmberGlow) return new Color(1.7f, 1.7f, 1.7f, 0.2f);
            Color sum = r.ambient * (1 + 0.18f * n.y);
            float flickers = 0, all = sum.grayscale;
            foreach (var (at, colour, strong, reach, fire) in r.lamps)
            {
                Vector3 way = at - p;
                float far = way.magnitude;
                if (far >= reach) continue;
                float window = 1 - far * far / (reach * reach), facing = far < 0.25f ? 1 : 0.28f + 0.72f * Mathf.Max(0, Vector3.Dot(n, way / far));
                float much = strong * 1.5f / (0.65f + far * far * 0.36f) * window * window * facing;
                sum += colour * much; flickers += colour.grayscale * much * fire; all += colour.grayscale * much;
            }
            sum.a = flickers / Mathf.Max(0.01f, all);
            return sum;
        }

        static Mesh Bake(Room r, string name)
        {
            System.Func<Vector3, Vector2> breath = null;
            if (r.sleepers.Count > 0) breath = p => { for (int i = 0; i < r.sleepers.Count; i++) if (r.sleepers[i].Contains(p)) return new Vector2(0.022f * Mathf.Clamp01((p.y - r.sleepers[i].min.y) * 5), i * 1.7f); return Vector2.zero; };
            return r.s.Lit(name, (p, n, ink) => Light(r, p, n, ink), breath);
        }

        /// Takes what lives in a room into the lists of the castle.
        static void Settle(Room r, Transform on, float wakes, bool inside, GameObject inner, GameObject panes, Vector3 middle)
        {
            int first = seats.Count;
            float turn = on.eulerAngles.y;
            foreach (var one in r.seats)
            {
                var seat = one;
                seat.at = on.TransformPoint(one.at); if (one.other != Vector3.zero) seat.other = on.TransformPoint(one.other);
                seat.yaw = one.yaw + turn; seat.place = (short)places.Count;
                seats.Add(seat);
            }
            places.Add(new HouseLife.Place { middle = on.TransformPoint(middle), wakes = wakes, inside = inside, haunt = r.haunt, first = (short)first, count = (short)r.seats.Count, inner = inner, panes = panes, food = r.food == Vector3.zero ? Vector3.zero : on.TransformPoint(r.food) });
            if (r.lamps.Count == 0) return;
            var best = r.lamps.OrderByDescending(l => l.strong).First();
            best.at.y = Mathf.Max(best.at.y, 2.7f); if (inside && inner != null) best.at.z = Mathf.Lerp(best.at.z, Deep / 2, 0.5f); // not in anybody's face
            lampsAt.Add(on.TransformPoint(best.at)); lampsLook.Add(Color.Lerp(best.colour, Color.white, 0.15f));
        }

        // ---------------------------------------------------------------- Who lives there

        static void People()
        {
            var on = new GameObject("House People").transform;
            on.SetParent(root, false);
            var folk = new List<Figure>(); var roles = new List<Role>(); var things = new List<MeshRenderer>();
            void Add(Role role, params int[] kinds)
            {
                foreach (int kind in kinds)
                {
                    var go = new GameObject("House " + role + " " + kind);
                    go.transform.SetParent(on, false);
                    var figure = go.AddComponent<Figure>();
                    figure.Setup(role, role == Role.Guard ? Duty.Archer : Duty.Shield, role == Role.Guard ? FigureBody.Own + kind : kind);
                    figure.Build(looks);
                    Vector3 fist = V(0, -Bone.Grip, 0);
                    foreach (var (bone, at) in new[] { (Bone.HandR, fist), (Bone.HandL, fist), (Bone.Chest, Vector3.zero) }) { var part = figure.Fit(Prop(1), looks[0], bone, at, Quaternion.identity).GetComponent<MeshRenderer>(); part.enabled = false; things.Add(part); }
                    folk.Add(figure); roles.Add(role);
                    go.SetActive(false);
                }
            }
            Add(Role.Villager, 2, 6, 8, 11, 12, 15, 18, 20, 21); Add(Role.Peasant, 1, 3, 5, 7, 10, 14, 16, 22, 26); Add(Role.Worker, 4, 9, 13, 17, 19, 23, 27);
            Add(Role.Child, 1, 2, 3, 4, 5, 6); Add(Role.Elder, 1, 3); Add(Role.Guard, 12, 15, 18, 21, 24); Add(Role.Lady, 1, 2); Add(Role.Healer, 1);
            var balls = new Transform[3];
            for (int i = 0; i < 3; i++) { int k = i; balls[i] = Thing("Juggled Ball", Part("Lodge Ball " + i, s => s.Ball(Vector3.zero, Vector3.one * 0.05f, k == 0 ? Ink.Crimson : k == 1 ? Ink.Gold : Ink.Blue, -90, 9, 6)), looks[0], on, Vector3.zero); }
            var props = new Mesh[17];
            for (int i = 1; i < props.Length; i++) props[i] = Prop(i);
            var life = on.gameObject.AddComponent<HouseLife>();
            life.Assign(seats.ToArray(), places.ToArray(), folk.ToArray(), roles.ToArray(), things.ToArray(), props, balls, doors.ToArray());
            life.Lamps(lampsAt.ToArray(), lampsLook.ToArray());
            told.Append(", people ").Append(folk.Count);
        }

        static readonly Dictionary<string, Mesh> parts = new Dictionary<string, Mesh>();
        static Mesh Part(string key, System.Action<Shape> draw)
        {
            var there = made.FirstOrDefault(m => m.name == key);
            if (there != null) return there;
            var s = new Shape(true); draw(s);
            var mesh = s.Finish(key, null); made.Add(mesh);
            return mesh;
        }

        /// What they hold. The hand is at 0, z is where the arm aims.
        static Mesh Prop(int which)
        {
            switch ((HouseLife.Prop)which)
            {
                case HouseLife.Prop.Spoon: return Part("Lodge Spoon", s => { s.Rod(V(0, 0, -0.04f), V(0, 0, 0.13f), 0.008f, 0.007f, Ink.Wood, 5); s.Ball(V(0, 0, 0.16f), V(0.024f, 0.01f, 0.034f), Ink.Wood, -90, 8, 4, 0.05f); s.Ball(V(0, 0.007f, 0.16f), V(0.018f, 0.007f, 0.026f), Ink.Rust, -90, 6, 3); });
                case HouseLife.Prop.Mug: return Figure.Meshes.TryGetValue("Gate Mug", out var mug) ? mug : Part("Lodge Mug", s => s.Rod(V(0, -0.08f, -0.06f), V(0, -0.08f, 0.07f), 0.05f, 0.046f, Ink.Wood, 8));
                case HouseLife.Prop.Fan: return Part("Lodge Fan", s => { for (int i = 0; i < 5; i++) { var t = Quaternion.Euler(0, (i - 2) * 15, 0); s.Box(t * V(0, 0.004f * i, 0.075f), V(0.058f, 0.003f, 0.092f), Ink.White, t); s.Box(t * V(0, 0.004f * i - 0.003f, 0.075f), V(0.05f, 0.003f, 0.084f), Ink.Crimson, t); s.Box(t * V(0, 0.004f * i + 0.002f, 0.09f), V(0.018f, 0.002f, 0.022f), i % 2 == 0 ? Ink.Crimson : Ink.Black, t); } });
                case HouseLife.Prop.Card: return Part("Lodge Card", s => { s.Box(V(0, 0, 0.06f), V(0.058f, 0.003f, 0.09f), Ink.White); s.Box(V(0, 0.002f, 0.06f), V(0.02f, 0.002f, 0.024f), Ink.Crimson, Quaternion.Euler(0, 45, 0)); });
                case HouseLife.Prop.Book: return Part("Lodge Book", s => { foreach (int a in new[] { -1, 1 }) { var t = Quaternion.Euler(0, 0, a * 12); var at = V(0.1f, 0.02f, 0.06f); s.Box(at + t * V(a * 0.075f, 0, 0), V(0.15f, 0.012f, 0.22f), Ink.DeepRed, t); s.Box(at + t * V(a * 0.07f, 0.014f, 0), V(0.135f, 0.02f, 0.2f), Ink.Bone, t, 0.08f); for (int i = 0; i < 6; i++) s.Box(at + t * V(a * 0.07f, 0.026f, -0.075f + i * 0.03f), V(0.1f, 0.002f, 0.006f), Ink.Umber, t); } });
                case HouseLife.Prop.Quill: return Part("Lodge Quill", s => { s.Rod(V(0, 0, 0.075f), V(0, 0.02f, -0.05f), 0.002f, 0.004f, Ink.Black, 4); s.Box(V(0, 0.045f, -0.13f), V(0.004f, 0.035f, 0.18f), Ink.White, Quaternion.Euler(14, 0, 0), 0.1f); });
                case HouseLife.Prop.Wool: return Part("Lodge Wool", s => { s.Rod(V(0, 0.01f, -0.02f), V(0.03f, 0.05f, 0.24f), 0.004f, 0.003f, Ink.Bone, 5); for (int i = 0; i < 5; i++) s.Box(V(0.03f, -0.03f - i * 0.055f, 0.09f - 0.012f * i), V(0.19f, 0.057f, 0.014f), i % 2 == 0 ? Ink.Crimson : Ink.White, Quaternion.Euler(-10, 0, 0)); });
                case HouseLife.Prop.Brush: return Part("Lodge Brush", s => { s.Rod(V(0, 0, -0.1f), V(0, 0, 0.13f), 0.006f, 0.007f, Ink.Wood, 5); s.Rod(V(0, 0, 0.13f), V(0, 0, 0.17f), 0.011f, 0.003f, Ink.Crimson, 6); });
                case HouseLife.Prop.Palette: return Part("Lodge Palette", s => { s.Rod(V(0.02f, 0.02f, 0.06f), V(0.02f, 0.034f, 0.06f), 0.15f, 0.15f, Ink.Wood, 12); var inks = new[] { Ink.Crimson, Ink.Gold, Ink.Blue, Ink.Moss, Ink.White, Ink.Violet }; for (int i = 0; i < 6; i++) s.Ball(V(0.02f, 0.036f, 0.06f) + Quaternion.Euler(0, i * 48 - 60, 0) * V(0, 0, 0.105f), V(0.024f, 0.01f, 0.024f), inks[i], 0, 6, 3, 0.1f); });
                case HouseLife.Prop.Rag: return Part("Lodge Rag", s => s.Ball(V(0, -0.02f, 0.03f), V(0.05f, 0.025f, 0.07f), Ink.White, -90, 7, 4));
                case HouseLife.Prop.Helmet: return Part("Lodge Helmet", s => { s.Ball(V(0.09f, 0.0f, 0.06f), V(0.12f, 0.14f, 0.13f), Ink.Steel, -10, 12, 6); s.Rod(V(0.09f, -0.03f, 0.06f), V(0.09f, -0.005f, 0.06f), 0.135f, 0.13f, Ink.Iron, 12); s.Box(V(0.09f, 0.0f, 0.195f), V(0.025f, 0.12f, 0.015f), Ink.Gold); });
                case HouseLife.Prop.Fiddle: return Borrow("Gate Fiddle"); case HouseLife.Prop.Bow: return Borrow("Gate Bow"); case HouseLife.Prop.Drum: return Borrow("Gate Drum"); case HouseLife.Prop.Flute: return Borrow("Gate Flute"); case HouseLife.Prop.Lute: return Borrow("Gate Lute");
            }
            return Prop(1);
        }
        static Mesh Borrow(string key) { if (Figure.Meshes.TryGetValue(key, out var mesh) && mesh != null) return mesh; told.Append(", NO ").Append(key); return Prop(1); }
    }
}
