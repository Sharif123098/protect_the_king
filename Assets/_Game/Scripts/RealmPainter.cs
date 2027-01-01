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
        const float Near = 17, Step = 3, Glows = 9, FarLow = 30, Shining = 27;

        struct Plant { public Matrix4x4 stand; public Vector3 at; public float size, off; public Growth kind; public Realm realm; }
        sealed class Nearer : IComparer<Plant> { public int Compare(Plant a, Plant b) => a.off.CompareTo(b.off); }
        static readonly Nearer nearer = new Nearer();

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
        readonly MaterialPropertyBlock[] drifting = new MaterialPropertyBlock[3];
        static readonly int Size = Shader.PropertyToID("_Size"), Rise = Shader.PropertyToID("_Rise"), Many = Shader.PropertyToID("_Share"), Tint = Shader.PropertyToID("_Tint");
        readonly HashSet<Realm> asked = new HashSet<Realm>();

        /// The forest is being sorted anew.
        internal static void Begin() { grown.Clear(); vaulted = false; }

        internal static float Chance(Vector3 at, float which) => Mathf.Repeat(Mathf.Sin(at.x * 12.9898f + at.z * 78.233f + which * 37.719f) * 43758.5453f, 1);

        /// How many of the trees at a place have turned into something else: all in the realm, then fewer and fewer, in groves and gaps, never up to a line.
        static float Turned(Realm realm, Vector3 at, float away, out float out01)
        {
            float groves = Mathf.PerlinNoise(at.x * 0.052f + 300, at.z * 0.052f + 300) - 0.5f;
            out01 = Mathf.InverseLerp(Realms.AllTrees, Mathf.Lerp(Realms.AllTrees, Realms.SomeTrees, realm.Reach), away + groves * Mathf.Lerp(0, 46, Mathf.InverseLerp(8, 60, away)));
            return Mathf.Pow(1 - out01, 2.6f);
        }

        /// Whether the plants of the jungle have given way at a place: dice 0 to 1.
        internal static bool Gone(Vector3 at, float dice) { var realm = Realms.At(at, out float away); return realm != null && realm.Changes && dice < Turned(realm, at, away, out _) * 1.3f; }

        /// A tree or bush of the forest: true if something else stands there.
        internal static bool Takes(Vector3 at, bool trunk, float wide, float high, float turn)
        {
            var realm = Realms.At(at, out float away);
            if (realm == null || !realm.Changes) return false;
            float many = Turned(realm, at, away, out float outside), one = Chance(at, 1), dice = Chance(at, 2);
            if (one >= many)
            {
                // The forest is still the old one, but at the foot of a tree here and there something small has come up that does not belong to it.
                if (trunk && outside < 1 && one < many + 0.13f * (1 - outside)) Sprout(realm, at, wide, turn, outside);
                return false;
            }
            Growth kind;
            float w = Mathf.Clamp(wide, 0.4f, 1.35f), h = Mathf.Clamp(high, 0.4f, 1.4f) * Mathf.Lerp(0.85f, 1.2f, Chance(at, 3));
            if (trunk)
            {
                float road = Mathf.Min(away, RealmGround.Road(at));
                kind = road < 4.5f || dice < Mathf.Lerp(0.5f, 0.75f, outside) ? realm.Slim : realm.Wide;
                if (realm.Roofed && away > 21) kind = realm.Wide; // nothing to carry out here
                float smaller = Mathf.Lerp(1, 0.6f, outside);
                if (kind == Growth.Column) h = Mathf.Lerp(0.95f, 1.1f, Chance(at, 3)); // these carry the roof
                else if (road < 8) h = Mathf.Max(h, 0.95f); // no cap or crown in the riders' faces
                else h *= smaller;
                w = Mathf.Max(0.4f, w * smaller);
            }
            else
            {
                if (dice > 0.72f) return true; // some spots stay bare
                w = h = Mathf.Lerp(0.65f, 1.5f, Chance(at, 4)) * Mathf.Lerp(1, 0.55f, outside);
                kind = realm.Low[dice < 0.32f ? 0 : 1];
                if (Flat(kind)) h = 1;
            }
            Add(realm, kind, at, Stand(at, turn, !trunk), new Vector3(w, h, w));
            return true;
        }

        static bool Flat(Growth kind) => kind == Growth.Fissure || kind == Growth.Rift || kind == Growth.SlimePool;

        static Quaternion Stand(Vector3 at, float turn, bool low)
        {
            var stand = Quaternion.Euler(0, turn * Mathf.Rad2Deg, 0);
            var land = Terrain.activeTerrain;
            if (!low || land == null) return stand; // what is low lies on the slope
            var data = land.terrainData; var p = at - land.transform.position;
            return Quaternion.FromToRotation(Vector3.up, data.GetInterpolatedNormal(p.x / data.size.x, p.z / data.size.z)) * stand;
        }

        static void Sprout(Realm realm, Vector3 at, float wide, float turn, float outside)
        {
            float a = Chance(at, 11) * 6.283f, size = Mathf.Lerp(0.62f, 0.34f, outside) * Mathf.Lerp(0.8f, 1.25f, Chance(at, 12));
            at += new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)) * (0.45f * wide + 0.75f * size);
            if (RealmGround.Road(at) < 3.5f) return;
            if (Terrain.activeTerrain != null) at.y = Terrain.activeTerrain.SampleHeight(at) + Terrain.activeTerrain.transform.position.y;
            var kind = realm.Low[Chance(at, 13) < 0.5f ? 0 : 1];
            Add(realm, kind, at, Stand(at, turn, true), new Vector3(size, Flat(kind) ? 1 : size, size));
        }

        static void Add(Realm realm, Growth kind, Vector3 at, Quaternion stand, Vector3 size)
        {
            if (!grown.TryGetValue(realm, out var list)) grown[realm] = list = new List<Plant>();
            list.Add(new Plant { stand = Matrix4x4.TRS(at, stand, size), at = at, size = (Tall(kind) ? 7 : 1.6f) * Mathf.Max(size.x, size.y), kind = kind, realm = realm });
        }

        /// Which of them stand on the trunks of trees, see Realms.
        static readonly bool[] tall = Heights();
        static bool[] Heights() { var some = new bool[RealmShape.Count]; foreach (var realm in Realms.Kinds) if (realm.Changes) some[(int)realm.Wide] = some[(int)realm.Slim] = true; return some; }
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
            NightLights.Far.Remove(dawn);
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
            Gleam(from);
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
                for (int i = 0; i < list.Count; i++) { var plant = list[i]; float dx = plant.at.x - from.x, dz = plant.at.z - from.z; plant.off = dx * dx + dz * dz; if (plant.off < far * far) around.Add(plant); }
            }
            around.Sort(nearer); // what is near is painted first, and hides the rest before it costs anything
            Shine(from);
        }

        /// The nearest of the great glowing ones throw a little of their light into the fog.
        void Shine(Vector3 from)
        {
            for (int i = 0; i < shining; i++) NightLights.Far.Remove(glows[i]);
            shining = 0; shinesTo = Shining;
            foreach (var plant in around)
            {
                if (plant.off > Shining * Shining) break; // they come in order
                if (plant.kind != plant.realm.Shines || Chance(plant.at, 9) > 0.45f) continue;
                if (shining == glows.Count) { shinesTo = Mathf.Sqrt(plant.off); break; } // the first that finds no place any more: up to there the others have faded out
                var one = glows[shining++];
                bool hangs = plant.stand.m11 < 0;
                one.place = plant.at + Vector3.up * (hangs ? -1.2f : plant.realm.GleamHigh * plant.stand.m11); one.radius = 4.5f; one.bright = 0; one.colour = plant.realm.Gleam;
                strong[shining - 1] = Mathf.Clamp01(Mathf.Abs(plant.stand.m11)) * plant.realm.Grip(plant.realm.Away(plant.at));
                NightLights.Far.Add(one);
            }
        }
        int shining;
        float shinesTo;
        readonly float[] strong = new float[(int)Glows];

        /// They grow brighter as one comes nearer: none is lit all at once. And far ahead the fog already has a little of the colour of the realm that comes next.
        void Gleam(Vector3 from)
        {
            for (int i = 0; i < shining; i++) { float dx = glows[i].place.x - from.x, dz = glows[i].place.z - from.z; glows[i].bright = 0.13f * strong[i] * Mathf.Clamp01((shinesTo - Mathf.Sqrt(dx * dx + dz * dz)) / 10); }
            Realm next = null;
            foreach (var realm in Realms.Near) if (realm.Airs > 0 && (next == null || Hint(realm) > Hint(next))) next = realm;
            float to = next == null ? 0 : Hint(next);
            if (next != hinted && dawn.bright > 0.0005f) { next = null; to = 0; } // the old one goes out first
            else if (next != null && hinted != next) { hinted = next; float big = next.Gleam.maxColorComponent > 0 ? 1 / next.Gleam.maxColorComponent : 1 / next.Fog.maxColorComponent; var c = next.Gleam.maxColorComponent > 0 ? next.Gleam : next.Fog; dawn.colour = new Color(c.r * big, c.g * big, c.b * big); }
            dawn.bright = Mathf.MoveTowards(dawn.bright, to, Time.deltaTime * 0.03f);
            if (hinted != null && dawn.bright > 0.0005f)
            {
                Vector3 best = hinted.Line[0]; float least = float.MaxValue;
                foreach (var p in hinted.Line) { float dx = p.x - from.x, dz = p.z - from.z, d = dx * dx + dz * dz; if (d < least) { least = d; best = p; } }
                Vector3 way = best + Vector3.up * 3 - from;
                dawn.place = from + Vector3.ClampMagnitude(way, FogWeather.VisibleDistance + 8);
                if (!dawns) { NightLights.Far.Insert(0, dawn); dawns = true; }
            }
            else if (dawns) { NightLights.Far.Remove(dawn); dawns = false; }
        }
        static float Hint(Realm realm) => realm.Torches < 0.5f ? 0 : 0.16f * Mathf.Clamp01(realm.Airs * 5) * Mathf.InverseLerp(22, 48, realm.Off); // a dark wood has no light to send
        readonly NightLights.FarGlow dawn = new NightLights.FarGlow { radius = 13 };
        Realm hinted;
        bool dawns;

        void Draw(Camera eye)
        {
            Array.Clear(counts, 0, counts.Length);
            int all = 0;
            if (around.Count > 0)
            {
                var from = eye.transform.position;
                float far = FogWeather.VisibleDistance + 5;
                GeometryUtility.CalculateFrustumPlanes(eye, planes);
                float low = Mathf.Min(far, FarLow), past = (far + Step) * (far + Step);
                for (int i = 0; i < around.Count; i++)
                {
                    var plant = around[i];
                    if (plant.off > past) break; // in order, so all the others are farther still
                    float dx = plant.at.x - from.x, dz = plant.at.z - from.z, d = dx * dx + dz * dz, reach = plant.size < 3 ? low : far;
                    if (d > reach * reach) continue;
                    // The two sides of the view are enough; hardly anything stands above or below it.
                    if (planes[0].GetDistanceToPoint(plant.at) < -plant.size || planes[1].GetDistanceToPoint(plant.at) < -plant.size || planes[4].GetDistanceToPoint(plant.at) < -plant.size) continue;
                    int k = (int)plant.kind * 2 + (d > Near * Near ? 1 : 0);
                    if (counts[k] == ready[k].Length) Array.Resize(ref ready[k], counts[k] * 2);
                    if (reach == low && d > (low - 7) * (low - 7)) // the low ones grow out of the ground as one comes nearer, instead of popping up
                    {
                        float grown = 0.05f + 0.95f * Mathf.SmoothStep(0, 1, (low - Mathf.Sqrt(d)) / 7);
                        ref var m = ref plant.stand;
                        m.m00 *= grown; m.m01 *= grown; m.m02 *= grown; m.m10 *= grown; m.m11 *= grown; m.m12 *= grown; m.m20 *= grown; m.m21 *= grown; m.m22 *= grown;
                    }
                    ready[k][counts[k]++] = plant.stand;
                    all++;
                }
                var box = new Bounds(from, Vector3.one * 400);
                var look = new RenderParams(solid) { shadowCastingMode = ShadowCastingMode.Off, receiveShadows = false, worldBounds = box };
                for (int k = 0; k < counts.Length; k++) if (shapes[k] != null) for (int at = 0; at < counts[k]; at += 500) Graphics.RenderMeshInstanced(look, shapes[k], 0, ready[k], Mathf.Min(500, counts[k] - at), at);
            }
            // First a few of them drift by, then more: that is how one hears of a realm before one sees it.
            int airs = 0;
            foreach (var realm in Realms.Near)
            {
                if (realm.MoteShare <= 0 || realm.Airs < 0.03f || airs == drifting.Length) continue;
                var own = drifting[airs++] ??= new MaterialPropertyBlock();
                own.SetFloat(Size, realm.MoteSize); own.SetFloat(Rise, realm.MoteRise); own.SetFloat(Many, realm.MoteShare * realm.Airs); own.SetColor(Tint, realm.Motes * (Mathf.Lerp(0.45f, 1, realm.Airs) * Realms.Flare));
                Graphics.RenderMesh(new RenderParams(air) { matProps = own, shadowCastingMode = ShadowCastingMode.Off, receiveShadows = false, worldBounds = new Bounds(eye.transform.position, Vector3.one * 30) }, motes, 0, Matrix4x4.identity);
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
