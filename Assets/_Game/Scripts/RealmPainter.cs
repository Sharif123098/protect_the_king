using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace ProtectTheKing
{
    /// Draws what grows in the realms: on the very trunks of the trees that ForestRenderer leaves out for it, so everybody walks round it as before.
    /// One draw for each kind; only what lies before the eye and is not hidden by the fog.
    [DefaultExecutionOrder(500)]
    public sealed class RealmPainter : MonoBehaviour
    {
        const float Near = 17, Step = 3, Glows = 9;

        struct Plant { public Matrix4x4 stand; public Vector3 at; public float size; public Growth kind; }

        static readonly Dictionary<Realm, List<Plant>> grown = new Dictionary<Realm, List<Plant>>();
        static bool vaulted;
        static string drawn = "";
        public static string Drawn => drawn;

        Mesh[] shapes;
        Material solid, vault, air;
        Mesh motes;
        readonly Matrix4x4[][] ready = new Matrix4x4[RealmShape.Count * 2][];
        readonly int[] counts = new int[RealmShape.Count * 2];
        readonly List<Plant> around = new List<Plant>();
        readonly List<GameObject> roofs = new List<GameObject>();
        readonly List<NightLights.FarGlow> glows = new List<NightLights.FarGlow>();
        readonly Plane[] planes = new Plane[6];
        Vector3 chosenFrom = Vector3.one * 1e6f;
        Realm aired;
        readonly HashSet<Realm> asked = new HashSet<Realm>();

        /// The forest is being sorted anew.
        internal static void Begin() { grown.Clear(); vaulted = false; }

        static float Chance(Vector3 at, float which) => Mathf.Repeat(Mathf.Sin(at.x * 12.9898f + at.z * 78.233f + which * 37.719f) * 43758.5453f, 1);

        /// A tree or bush of the forest: true if something else stands there.
        internal static bool Takes(Vector3 at, bool trunk, float wide, float high, float turn)
        {
            var realm = Realms.At(at, out float away);
            if (realm == null || !realm.Changes || away > Realms.SomeTrees) return false;
            if (Chance(at, 1) < Mathf.InverseLerp(Realms.AllTrees, Realms.SomeTrees, away)) return false;
            float dice = Chance(at, 2);
            Growth kind;
            float w = Mathf.Clamp(wide, 0.4f, 1.35f), h = Mathf.Clamp(high, 0.4f, 1.4f) * Mathf.Lerp(0.85f, 1.2f, Chance(at, 3));
            if (trunk)
            {
                kind = away < 4.5f || dice < 0.5f ? realm.Slim : realm.Wide;
                if (kind == Growth.Column) h = Mathf.Lerp(0.95f, 1.1f, Chance(at, 3)); // these carry the roof
                else if (away < 8) h = Mathf.Max(h, 0.95f); // no cap or crown in the riders' faces
            }
            else
            {
                if (dice > 0.72f) return true; // some spots stay bare
                w = h = Mathf.Lerp(0.65f, 1.5f, Chance(at, 4));
                kind = realm.Low[dice < 0.32f ? 0 : 1];
                if (kind == Growth.Fissure || kind == Growth.Rift || kind == Growth.SlimePool) h = 1;
            }
            var stand = Quaternion.Euler(0, turn * Mathf.Rad2Deg, 0);
            if (!trunk && Terrain.activeTerrain != null) // what is low lies on the slope
            {
                var land = Terrain.activeTerrain; var data = land.terrainData; var p = at - land.transform.position;
                stand = Quaternion.FromToRotation(Vector3.up, data.GetInterpolatedNormal(p.x / data.size.x, p.z / data.size.z)) * stand;
            }
            Add(realm, kind, at, stand, new Vector3(w, h, w));
            return true;
        }

        static void Add(Realm realm, Growth kind, Vector3 at, Quaternion stand, Vector3 size)
        {
            if (!grown.TryGetValue(realm, out var list)) grown[realm] = list = new List<Plant>();
            list.Add(new Plant { stand = Matrix4x4.TRS(at, stand, size), at = at, size = (Tall(kind) ? 7 : 1.6f) * Mathf.Max(size.x, size.y), kind = kind });
        }

        /// Which of them stand on the trunks of trees, see Realms.
        static readonly bool[] tall = Heights();
        static bool[] Heights() { var some = new bool[RealmShape.Count]; foreach (var realm in Realms.All) if (realm.Changes) some[(int)realm.Wide] = some[(int)realm.Slim] = true; return some; }
        static bool Tall(Growth kind) => tall[(int)kind];

        void Start()
        {
            var stuff = Resources.Load<Material>("RealmStuff"); // saved, with instancing: a build throws away what no saved material uses, and a phone would draw nothing
            var floats = Resources.Load<Shader>("RealmMotes");
            if (stuff == null || floats == null) { Debug.LogError("The shaders of the realms are missing"); enabled = false; return; }
            solid = new Material(stuff) { name = "Realm", enableInstancing = true, hideFlags = HideFlags.HideAndDontSave };
            solid.SetTexture("_GrainMap", Grain.Map);
            vault = new Material(solid) { name = "Realm Vault", hideFlags = HideFlags.HideAndDontSave };
            vault.SetFloat("_Cull", 0); vault.SetFloat("_Glow", 1.3f);
            air = new Material(floats) { name = "Realm Air", hideFlags = HideFlags.HideAndDontSave };
            shapes = new Mesh[RealmShape.Count * 2];
            for (int i = 0; i < ready.Length; i++) ready[i] = new Matrix4x4[32];
            motes = RealmShape.Motes(140);
            for (int i = 0; i < Glows; i++) glows.Add(new NightLights.FarGlow());
            Roofs();
        }

        void Roofs()
        {
            var land = Terrain.activeTerrain;
            if (land == null || RoyalPath.Instance == null) return;
            foreach (var realm in Realms.All)
            {
                if (!realm.Roofed) continue;
                var mesh = RealmShape.Vault(realm, RoyalPath.Instance.Everything, land, out var hooks);
                var roof = new GameObject("Vault of " + realm.Kind);
                roof.transform.SetParent(transform, false);
                roof.AddComponent<MeshFilter>().sharedMesh = mesh;
                var look = roof.AddComponent<MeshRenderer>();
                look.sharedMaterial = vault; look.shadowCastingMode = ShadowCastingMode.Off; look.receiveShadows = false; look.lightProbeUsage = LightProbeUsage.Off; look.reflectionProbeUsage = ReflectionProbeUsage.Off;
                roofs.Add(roof);
                if (vaulted) continue;
                // Crystals and stones hang down from it, but not into anybody's face.
                foreach (var at in hooks)
                {
                    float dice = Chance(at, 6), big = Mathf.Lerp(0.35f, 1.05f, Chance(at, 7) * Chance(at, 10));
                    Add(realm, dice < 0.55f ? Growth.Spike : Growth.Cluster, at, Quaternion.Euler(180 + 14 * (Chance(at, 8) - 0.5f), dice * 900, 0), Vector3.one * (dice < 0.55f ? big * 2.1f : big * 0.8f));
                }
            }
            vaulted = true;
        }

        void OnDestroy()
        {
            foreach (var one in glows) NightLights.Far.Remove(one);
            foreach (var roof in roofs) if (roof != null) Destroy(roof.GetComponent<MeshFilter>().sharedMesh);
            if (shapes != null) foreach (var shape in shapes) if (shape != null) Destroy(shape);
            Destroy(motes); Destroy(solid); Destroy(vault); Destroy(air);
        }

        void LateUpdate()
        {
            var eye = Camera.main;
            if (eye == null) return;
            var from = eye.transform.position;
            if ((from - chosenFrom).sqrMagnitude > Step * Step) Choose(from);
            // One shape in a frame, long before the fog lets anybody see it.
            if (wanted.Count > 0) { int k = wanted.Dequeue(); if (shapes[k] == null) shapes[k] = RealmShape.Make((Growth)(k / 2), k % 2 == 1); }
            Draw(eye);
        }

        readonly Queue<int> wanted = new Queue<int>();
        void Want(Growth kind) { for (int k = (int)kind * 2 + 1; k >= (int)kind * 2; k--) if (shapes[k] == null && !wanted.Contains(k)) wanted.Enqueue(k); }

        /// Everything within reach, chosen anew after a few steps.
        void Choose(Vector3 from)
        {
            chosenFrom = from;
            around.Clear();
            float far = 78;
            foreach (var (realm, list) in grown)
            {
                if (realm.Around.SqrDistance(new Vector3(from.x, realm.Around.center.y, from.z)) > far * far) continue; // its box is wider than its trees
                if (!asked.Contains(realm)) { asked.Add(realm); if (realm.Roofed) { Want(Growth.Spike); Want(Growth.Cluster); } Want(realm.Wide); Want(realm.Slim); foreach (var low in realm.Low) Want(low); }
                foreach (var plant in list) { float dx = plant.at.x - from.x, dz = plant.at.z - from.z; if (dx * dx + dz * dz < far * far) around.Add(plant); }
            }
            Shine(from);
        }

        /// The nearest of the great glowing ones throw a little of their light into the fog.
        void Shine(Vector3 from)
        {
            foreach (var one in glows) NightLights.Far.Remove(one);
            if (Realms.Here == null || !Realms.Here.Changes) return;
            var here = Realms.Here;
            int n = 0;
            foreach (var plant in around)
            {
                if (n == glows.Count) break;
                if (plant.kind != here.Shines || (plant.at - from).sqrMagnitude > 28 * 28 || Chance(plant.at, 9) > 0.45f) continue;
                var one = glows[n++];
                bool hangs = plant.stand.m11 < 0;
                one.place = plant.at + Vector3.up * (hangs ? -1.2f : here.GleamHigh * plant.stand.m11); one.radius = 4.5f; one.bright = 0.13f; one.colour = here.Gleam;
                NightLights.Far.Add(one);
            }
        }

        void Draw(Camera eye)
        {
            Array.Clear(counts, 0, counts.Length);
            int all = 0;
            if (around.Count > 0)
            {
                var from = eye.transform.position;
                float far = FogWeather.VisibleDistance + 5;
                GeometryUtility.CalculateFrustumPlanes(eye, planes);
                foreach (var plant in around)
                {
                    float dx = plant.at.x - from.x, dz = plant.at.z - from.z, d = dx * dx + dz * dz, reach = plant.size < 3 ? Mathf.Min(far, 30) : far;
                    if (d > reach * reach) continue;
                    // The two sides of the view are enough; hardly anything stands above or below it.
                    if (planes[0].GetDistanceToPoint(plant.at) < -plant.size || planes[1].GetDistanceToPoint(plant.at) < -plant.size || planes[4].GetDistanceToPoint(plant.at) < -plant.size) continue;
                    int k = (int)plant.kind * 2 + (d > Near * Near ? 1 : 0);
                    if (counts[k] == ready[k].Length) Array.Resize(ref ready[k], counts[k] * 2);
                    ready[k][counts[k]++] = plant.stand;
                    all++;
                }
                var box = new Bounds(from, Vector3.one * 400);
                var look = new RenderParams(solid) { shadowCastingMode = ShadowCastingMode.Off, receiveShadows = false, worldBounds = box };
                for (int k = 0; k < counts.Length; k++) if (shapes[k] != null) for (int at = 0; at < counts[k]; at += 500) Graphics.RenderMeshInstanced(look, shapes[k], 0, ready[k], Mathf.Min(500, counts[k] - at), at);
            }
            var here = Realms.Here;
            if (here != null && here.MoteShare > 0 && Realms.Share > 0.15f)
            {
                if (aired != here) { aired = here; air.SetFloat("_Size", here.MoteSize); air.SetFloat("_Rise", here.MoteRise); air.SetFloat("_Share", here.MoteShare); }
                air.SetColor("_Tint", here.Motes * (Realms.Share * Realms.Flare));
                Graphics.RenderMesh(new RenderParams(air) { shadowCastingMode = ShadowCastingMode.Off, receiveShadows = false, worldBounds = new Bounds(eye.transform.position, Vector3.one * 30) }, motes, 0, Matrix4x4.identity);
            }
#if UNITY_EDITOR
            if (Time.frameCount % 30 == 0) drawn = "drawn " + all + " of " + around.Count + " near, points " + Points();
#endif
        }

        long Points() { long sum = 0; for (int k = 0; k < counts.Length; k++) if (shapes[k] != null) sum += counts[k] * (long)shapes[k].vertexCount; return sum; }

        /// Draws once more for a picture that is taken outside of the frame.
        internal static void DrawAgain() { var one = FindFirstObjectByType<RealmPainter>(); if (one != null && one.enabled && Camera.main != null) { one.Choose(Camera.main.transform.position); one.Draw(Camera.main); } }

        /// For tests.
        public static string Tell()
        {
            var words = new System.Text.StringBuilder(drawn);
            foreach (var (realm, list) in grown) words.Append(", ").Append(realm.Kind).Append(' ').Append(list.Count);
            return words.ToString();
        }
    }
}
