using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace ProtectTheKing
{
    /// What lies and grows beside the roads, close enough to look at: mushrooms, branches, bones, flowers, milestones and lost things.
    /// Only drawn, never touched. The places are worked out once by RoadsideBuilder.
    public sealed class RoadsideThings : ScriptableObject
    {
        public Mesh[] meshes;
        public Material look;
        [Tooltip("Where each square of 16 m begins in the list, one more at the end")] public int[] begins;
        public int across;
        [Tooltip("xyz place, w: kind + turn / 7 (0..1)")] public Vector4[] spots;
        [Tooltip("Size and how the ground leans there")] public Vector3[] stands;
    }

    [DefaultExecutionOrder(500)]
    sealed class Roadside : MonoBehaviour
    {
        const float Square = 16, Far = 30, FarSmall = 21;
        static RoadsideThings all;
        Matrix4x4[][] ready;
        int[] counts;
        RenderParams[] looks;
        Vector3 drawnFrom = Vector3.one * 1e6f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Watch() { UnityEngine.SceneManagement.SceneManager.sceneLoaded -= Loaded; UnityEngine.SceneManagement.SceneManager.sceneLoaded += Loaded; Loaded(default, default); }
        static void Loaded(UnityEngine.SceneManagement.Scene scene, UnityEngine.SceneManagement.LoadSceneMode mode)
        {
            if (Terrain.activeTerrain == null || FindFirstObjectByType<Roadside>() != null) return;
            if (all == null) all = Resources.Load<RoadsideThings>("Roadside");
            if (all != null && all.look != null) new GameObject("Roadside").AddComponent<Roadside>();
        }

        void Awake()
        {
            ready = new Matrix4x4[all.meshes.Length][]; counts = new int[ready.Length]; looks = new RenderParams[ready.Length];
            for (int i = 0; i < ready.Length; i++) { ready[i] = new Matrix4x4[24]; looks[i] = new RenderParams(all.look) { shadowCastingMode = ShadowCastingMode.Off, receiveShadows = false, worldBounds = new Bounds(Vector3.zero, Vector3.one * 5000) }; }
        }

        void LateUpdate()
        {
            var eye = Camera.main;
            if (eye == null) return;
            var from = eye.transform.position;
            // Only chosen anew after a few steps; the rest is one draw for each kind.
            if ((from - drawnFrom).sqrMagnitude > 4) Choose(from);
            for (int i = 0; i < counts.Length; i++) if (counts[i] > 0) Graphics.RenderMeshInstanced(looks[i], all.meshes[i], 0, ready[i], counts[i]);
        }

        void Choose(Vector3 from)
        {
            drawnFrom = from;
            Array.Clear(counts, 0, counts.Length);
            float near = QualitySettings.GetQualityLevel() == 0 ? 0.65f : 1;
            int x0 = Mathf.Max(0, (int)((from.x - Far) / Square)), x1 = Mathf.Min(all.across - 1, (int)((from.x + Far) / Square)), z0 = Mathf.Max(0, (int)((from.z - Far) / Square)), z1 = Mathf.Min(all.across - 1, (int)((from.z + Far) / Square));
            for (int z = z0; z <= z1; z++)
                for (int x = x0; x <= x1; x++)
                    for (int k = all.begins[z * all.across + x]; k < all.begins[z * all.across + x + 1]; k++)
                    {
                        var s = all.spots[k];
                        int kind = Mathf.Clamp((int)s.w, 0, counts.Length - 1);
                        float dx = s.x - from.x, dz = s.z - from.z, d = dx * dx + dz * dz, far = (all.stands[k].x * all.meshes[kind].bounds.size.y > 0.3f ? Far : FarSmall) * near;
                        if (d > far * far) continue;
                        if (counts[kind] == ready[kind].Length) Array.Resize(ref ready[kind], counts[kind] * 2);
                        var stand = all.stands[k];
                        var up = new Vector3(stand.y, 1, stand.z);
                        // They sink into the ground towards the edge, instead of popping up.
                        float grown = Mathf.Clamp01((far - Mathf.Sqrt(d)) / 4 + 0.05f);
                        ready[kind][counts[kind]++] = Matrix4x4.TRS(new Vector3(s.x, s.y, s.z), Quaternion.FromToRotation(Vector3.up, up) * Quaternion.Euler(0, (s.w - (int)s.w) * 7 * 360, 0), Vector3.one * (stand.x * grown));
                    }
        }
    }
}
