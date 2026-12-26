using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Unity.Profiling;
using Unity.Profiling.LowLevel;
using Unity.Profiling.LowLevel.Unsafe;

namespace ProtectTheKing.EditorTools
{
    /// What the parts of the game cost while a play runs: "cost on" begins to count, "cost off" tells the mean of a frame.
    static class PlayCost
    {
        static readonly string[] whole = { "BehaviourUpdate", "LateBehaviourUpdate", "FixedBehaviourUpdate", "Physics.Simulate", "Physics.Processing", "NavMeshManager", "UGUI.Rendering.UpdateBatches", "PostLateUpdate.PlayerUpdateCanvases", "RenderPipelineManager.DoRenderLoop_Internal()", "ParticleSystem.Update", "AudioManager.Update", "Animators.Update", "MeshSkinning.Update", "CoroutinesDelayedCalls",
            "GC Allocated In Frame", "Batches Count", "SetPass Calls Count", "Triangles Count", "Shadow Casters Count" };
        static readonly List<(string name, ProfilerRecorder count)> open = new List<(string, ProfilerRecorder)>();

        public static string Do(bool on)
        {
            if (on) { Begin(); return "counting " + open.Count; }
            var words = new System.Text.StringBuilder("a frame costs:");
            foreach (var (name, value, time) in open.Select(o => (o.name, Mean(o.count), o.count.UnitType == ProfilerMarkerDataUnit.TimeNanoseconds)).OrderByDescending(o => o.Item3 ? o.Item2 : 1e15 + o.Item2))
                if (value > (time ? 20000 : 0)) words.Append("\n     ").Append(time ? (value / 1e6).ToString("0.000", CultureInfo.InvariantCulture) + " ms" : value.ToString("0", CultureInfo.InvariantCulture)).Append("  ").Append(name);
            foreach (var o in open) o.count.Dispose();
            open.Clear();
            return words.ToString();
        }

        static void Begin()
        {
            foreach (var o in open) o.count.Dispose();
            open.Clear();
            var all = new List<ProfilerRecorderHandle>();
            ProfilerRecorderHandle.GetAvailable(all);
            var mine = new HashSet<string>(typeof(King).Assembly.GetTypes().Select(t => t.Name));
            foreach (var handle in all)
            {
                var about = ProfilerRecorderHandle.GetDescription(handle);
                int dot = about.Name.IndexOf('.');
                bool ours = about.Name.EndsWith("Update()") && dot > 0 && mine.Contains(about.Name.Substring(0, dot));
                if (!ours && !whole.Contains(about.Name)) continue;
                open.Add((about.Name, new ProfilerRecorder(handle, 600, ProfilerRecorderOptions.Default | ProfilerRecorderOptions.SumAllSamplesInFrame)));
                open[open.Count - 1].count.Start();
            }
        }

        static double Mean(ProfilerRecorder count)
        {
            if (count.Count == 0) return 0;
            double sum = 0;
            for (int i = 0; i < count.Count; i++) sum += count.GetSample(i).Value;
            return sum / count.Count;
        }
    }
}

namespace ProtectTheKing.EditorTools
{
    /// Whose triangles the camera of the player sees right now, by the names of the objects.
    static class PlayTriangles
    {
        public static string Do()
        {
            var eye = UnityEngine.Camera.main;
            var planes = UnityEngine.GeometryUtility.CalculateFrustumPlanes(eye);
            var sums = new Dictionary<string, (long tris, int many, float far)>();
            foreach (var r in UnityEngine.Object.FindObjectsByType<UnityEngine.Renderer>(UnityEngine.FindObjectsSortMode.None))
            {
                if (!r.enabled || r.forceRenderingOff || !UnityEngine.GeometryUtility.TestPlanesAABB(planes, r.bounds)) continue;
                var mesh = r is UnityEngine.SkinnedMeshRenderer skin ? skin.sharedMesh : r.TryGetComponent<UnityEngine.MeshFilter>(out var filter) ? filter.sharedMesh : null;
                if (mesh == null) continue;
                long n = 0;
                for (int i = 0; i < mesh.subMeshCount; i++) n += mesh.GetIndexCount(i) / 3;
                string key = new string(r.name.TakeWhile(c => !char.IsDigit(c)).ToArray());
                sums.TryGetValue(key, out var s);
                sums[key] = (s.tris + n, s.many + 1, UnityEngine.Mathf.Max(s.far, UnityEngine.Mathf.Sqrt(r.bounds.SqrDistance(eye.transform.position))));
            }
            // The forest, as drawn for the player's camera alone.
            var wood = UnityEngine.Object.FindFirstObjectByType<ForestRenderer>();
            const System.Reflection.BindingFlags inner = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public;
            wood.GetType().GetMethod("Draw", inner).Invoke(wood, new object[] { default(UnityEngine.Rendering.ScriptableRenderContext), eye });
            var batches = (System.Array)wood.GetType().GetField("batches", inner).GetValue(wood);
            for (int i = 0; i < batches.Length; i++)
            {
                object b = batches.GetValue(i);
                int many = (int)b.GetType().GetField("count", inner).GetValue(b);
                if (many == 0) continue;
                var mesh = (UnityEngine.Mesh)b.GetType().GetField("mesh", inner).GetValue(b);
                string key = "Forest " + mesh.name + " level " + i % 6 / 2;
                sums.TryGetValue(key, out var s);
                sums[key] = (s.tris + many * (long)mesh.GetIndexCount(0) / 3, s.many + many, 0);
            }
            return "sum " + sums.Values.Sum(s => s.tris) + ", far " + eye.farClipPlane + ", in view:" + string.Join("", sums.OrderByDescending(s => s.Value.tris).Take(24).Select(s => "\n     " + s.Value.tris + "  " + s.Key + " x" + s.Value.many + ", farthest " + s.Value.far.ToString("0") + " m"));
        }
    }
}
