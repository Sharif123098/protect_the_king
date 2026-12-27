using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;

namespace ProtectTheKing.EditorTools
{
    /// Film strips of horses and people who walk, turn, start and stop, to check how they move. Also measures how fast a standing foot slides over the ground.
    /// Works in a scene of its own.
    static partial class MotionShots
    {
        const int W = 300, H = 230, Columns = 8;
        const float Dt = 1 / 60f;

        /// How somebody goes at a time: metres per second, and degrees per second.
        delegate (float speed, float turn) Way(float t);

        /// One strip of eight pictures: from when, how far apart, how long it is measured, and from which side it is seen.
        struct Strip { public string name; public Way way; public float from, every, slope, angle; }

        static readonly Strip[] horses =
        {
            new Strip { name = "walk 1.9", way = _ => (1.9f, 0), from = 4, every = 0.12f, angle = 90 },
            new Strip { name = "walk 1.2 uphill", way = _ => (1.2f, 0), from = 4, every = 0.15f, slope = 0.22f, angle = 90 },
            new Strip { name = "trot 3.6", way = _ => (3.6f, 0), from = 4, every = 0.085f, angle = 90 },
            new Strip { name = "gallop 8.4", way = _ => (8.4f, 0), from = 4, every = 0.065f, angle = 90 },
            new Strip { name = "start and stop", way = t => (t < 3 ? 0 : t < 6 ? Mathf.Min(1.9f, (t - 3) * 3) : Mathf.Max(0, 1.9f - (t - 6) * 3), 0), from = 3, every = 0.5f, angle = 90 },
            new Strip { name = "turn while walking", way = t => (1.9f, t > 3 ? 40 : 0), from = 3, every = 0.3f, angle = 20 },
            new Strip { name = "turn on the spot", way = t => (0, t > 2 && t < 3 ? 110 : 0), from = 2, every = 0.45f, angle = 140 },
            new Strip { name = "stands", way = _ => (0, 0), from = 5, every = 3.1f, angle = 115 }
        };

        static readonly Strip[] people =
        {
            new Strip { name = "walk 1.9", way = _ => (1.9f, 0), from = 4, every = 0.09f, angle = 90 },
            new Strip { name = "walk 1.3", way = _ => (1.3f, 0), from = 4, every = 0.115f, angle = 90 },
            new Strip { name = "walk 2.4", way = _ => (2.4f, 0), from = 4, every = 0.08f, angle = 60 },
            new Strip { name = "uphill 1.4", way = _ => (1.4f, 0), from = 4, every = 0.09f, slope = 0.3f, angle = 90 },
            new Strip { name = "downhill 1.7", way = _ => (1.7f, 0), from = 4, every = 0.09f, slope = -0.3f, angle = 90 },
            new Strip { name = "jog 3.1", way = _ => (3.1f, 0), from = 4, every = 0.07f, angle = 90 },
            new Strip { name = "run 4.8", way = _ => (4.8f, 0), from = 4, every = 0.06f, angle = 90 },
            new Strip { name = "start and stop", way = t => (t < 3 ? 0 : t < 5 ? Mathf.Min(1.9f, (t - 3) * 6) : Mathf.Max(0, 1.9f - (t - 5) * 6), 0), from = 3, every = 0.32f, angle = 90 },
            new Strip { name = "turn on the spot", way = t => (0, t > 2 && t < 2.8f ? 170 : 0), from = 2, every = 0.22f, angle = 150 }
        };

        [BridgeCommand("horsefilm")]
        public static string Horses() => Film("Temp/ptk_horsefilm.png", horses, (put, palette, i) =>
        {
            var go = put("Rider");
            Figure figure = null;
            if (i != 7 && i != 4) { figure = go.AddComponent<Figure>(); figure.Setup(Role.Guard, Duty.Rider, 17); figure.Build(palette); }
            var child = put("Horse");
            child.transform.SetParent(go.transform, false);
            var horse = child.AddComponent<Horse>();
            horse.Setup(i % 4, figure != null);
            horse.Build(palette[0]);
            return (go.transform, dt => { horse.Rehearse(dt); if (figure != null) { figure.Sit(horse.Seat, true); figure.Rehearse(dt); } }, 4, horse.Stands, 5.4f, 1.25f);
        });

        [BridgeCommand("walkfilm")]
        public static string People() => Film("Temp/ptk_walkfilm.png", people, (put, palette, i) =>
        {
            var go = put("Man");
            var figure = go.AddComponent<Figure>();
            var duty = new[] { Duty.Shield, Duty.Scout, Duty.Outer, Duty.Axeman, Duty.Archer, Duty.Torch, Duty.Gunner, Duty.Shield, Duty.Banner }[i];
            figure.Setup(i == 1 ? Role.King : Role.Guard, duty, i);
            figure.Build(palette);
            return (go.transform, figure.Rehearse, 2, figure.Stands, 3.6f, 1);
        });

        [BridgeCommand("coachshots")]
        public static string Coachman() => Film("Temp/ptk_coach.png", new[] { new Strip { way = _ => (1.9f, 0), from = 2, every = 0.7f, angle = 150 }, new Strip { way = _ => (0, 0), from = 2, every = 1.3f, angle = 60 } }, (put, palette, i) =>
        {
            var go = put("Coachman");
            var figure = go.AddComponent<Figure>();
            figure.Setup(Role.Coachman, Duty.Shield, 0);
            figure.Build(palette);
            figure.Sit(new Vector3(0, 0.55f, 0), false);
            return (go.transform, figure.Rehearse, 0, null, 3, 0.95f);
        });

        delegate bool Stands(int foot, out Vector3 place);

        static string Film(string file, Strip[] strips, Func<Func<string, GameObject>, Material[], int, (Transform, Action<float>, int, Stands, float, float)> make)
        {
            var scene = EditorSceneManager.NewPreviewScene();
            var target = new RenderTexture(W, H, 24);
            var sheet = new Texture2D(W * Columns, H * strips.Length, TextureFormat.RGB24, false);
            var before = new Dictionary<string, Mesh>(Figure.Meshes);
            Figure.Meshes.Clear();
            var palette = Figure.MakePalette(out var texture);
            var made = new List<GameObject>();
            bool fog = RenderSettings.fog, async = ShaderUtil.allowAsyncCompilation;
            ShaderUtil.allowAsyncCompilation = false;
            var words = new StringBuilder("saved " + file);
            try
            {
                GameObject Put(string name) { var go = new GameObject(name); EditorSceneManager.MoveGameObjectToScene(go, scene); made.Add(go); return go; }
                var eye = Put("Eye").AddComponent<Camera>();
                eye.scene = scene; eye.enabled = false; eye.targetTexture = target; eye.nearClipPlane = 0.05f; eye.farClipPlane = 60; eye.fieldOfView = 34;
                eye.clearFlags = CameraClearFlags.SolidColor; eye.backgroundColor = new Color(0.2f, 0.23f, 0.27f);
                eye.GetUniversalAdditionalCameraData().renderPostProcessing = false;
                foreach (var (turn, strong) in new[] { (Quaternion.Euler(38, 30, 0), 1.7f), (Quaternion.Euler(20, -70, 0), 0.8f) })
                {
                    var light = Put("Light").AddComponent<Light>();
                    light.type = LightType.Directional; light.intensity = strong; light.transform.rotation = turn;
                }
                // Posts on the ground, half a metre apart, show whether a foot slides.
                var grey = new Material(palette[0]);
                for (int i = 0; i < 5; i++) { var post = GameObject.CreatePrimitive(PrimitiveType.Cube); EditorSceneManager.MoveGameObjectToScene(post, scene); post.name = "Post"; post.transform.localScale = new Vector3(3, 0.02f, 0.04f); post.GetComponent<Renderer>().sharedMaterial = grey; posts[i] = post.transform; }
                made.Clear();
                Unsupported.SetRenderSettingsUseFogNoDirty(false);
                for (int row = 0; row < strips.Length; row++)
                {
                    var strip = strips[row];
                    var (body, step, feet, stands, far, high) = make(Put, palette, row);
                    var was = new Vector3[4];
                    var stood = new bool[4];
                    float worst = 0, sum = 0, yaw = 0, sunk = 0;
                    int count = 0, shot = 0;
                    for (float t = 0; shot < Columns; t += Dt)
                    {
                        var (speed, turning) = strip.way(t);
                        yaw += turning * Dt;
                        body.rotation = Quaternion.Euler(0, yaw, 0);
                        body.position += body.forward * (speed * Dt) + Vector3.up * (speed * strip.slope * Dt);
                        step(Dt);
                        for (int f = 0; f < feet; f++)
                        {
                            bool now = stands(f, out var place);
                            if (now && stood[f] && t > 1.5f)
                            {
                                float slip = new Vector2(place.x - was[f].x, place.z - was[f].z).magnitude / Dt;
                                worst = Mathf.Max(worst, slip); sum += slip; count++;
                                sunk = Mathf.Max(sunk, Mathf.Abs(place.y - body.position.y - strip.slope * Vector3.Dot(place - body.position, body.forward)));
                            }
                            stood[f] = now; was[f] = place;
                        }
                        if (t < strip.from + shot * strip.every) continue;
                        Vector3 middle = body.position + Vector3.up * high;
                        eye.transform.position = middle + Quaternion.Euler(0, strip.angle, 0) * Vector3.forward * far + Vector3.up * 0.5f;
                        eye.transform.LookAt(middle);
                        for (int i = 0; i < 5; i++) { float z = Mathf.Round(body.position.z * 2) / 2 + (i - 2) * 0.5f; posts[i].position = new Vector3(body.position.x, body.position.y + (z - body.position.z) * strip.slope - 0.01f, z); posts[i].rotation = Quaternion.Euler(-Mathf.Atan(strip.slope) * Mathf.Rad2Deg, 0, 0); }
                        // Skinned meshes are only posed anew once in a frame of the Editor: draw what they look like now.
                        var frozen = new List<(SkinnedMeshRenderer, GameObject, Mesh)>();
                        foreach (var skin in made.Where(m => m != null).SelectMany(m => m.GetComponentsInChildren<SkinnedMeshRenderer>()).Distinct().Where(s => s.enabled).ToArray())
                        {
                            var mesh = new Mesh();
                            skin.BakeMesh(mesh, true);
                            var still = new GameObject("Still");
                            EditorSceneManager.MoveGameObjectToScene(still, scene);
                            still.transform.SetPositionAndRotation(skin.transform.position, skin.transform.rotation);
                            still.transform.localScale = skin.transform.lossyScale;
                            still.AddComponent<MeshFilter>().sharedMesh = mesh;
                            still.AddComponent<MeshRenderer>().sharedMaterial = skin.sharedMaterial;
                            skin.enabled = false;
                            frozen.Add((skin, still, mesh));
                        }
                        eye.Render();
                        foreach (var (skin, still, mesh) in frozen) { skin.enabled = true; Object.DestroyImmediate(still); Object.DestroyImmediate(mesh); }
                        RenderTexture.active = target;
                        sheet.ReadPixels(new Rect(0, 0, W, H), shot * W, (strips.Length - 1 - row) * H);
                        RenderTexture.active = null;
                        shot++;
                    }
                    if (feet > 0) words.Append("\n" + strip.name + ": a standing foot slides at most " + worst.ToString("0.000") + " m/s, on average " + (sum / Mathf.Max(1, count)).ToString("0.0000") + ", at most " + (sunk * 100).ToString("0.0") + " cm off the ground");
                    foreach (var go in made) if (go != null) Object.DestroyImmediate(go);
                    made.Clear();
                }
                Object.DestroyImmediate(grey);
                sheet.Apply();
                File.WriteAllBytes(file, sheet.EncodeToPNG());
                return words.ToString();
            }
            finally
            {
                ShaderUtil.allowAsyncCompilation = async;
                Unsupported.SetRenderSettingsUseFogNoDirty(fog);
                RenderTexture.active = null;
                EditorSceneManager.ClosePreviewScene(scene);
                foreach (var mesh in Figure.Meshes.Values) Object.DestroyImmediate(mesh);
                Figure.Meshes.Clear();
                foreach (var pair in before) Figure.Meshes[pair.Key] = pair.Value;
                foreach (var one in palette) Object.DestroyImmediate(one);
                Object.DestroyImmediate(texture);
                Object.DestroyImmediate(target);
                Object.DestroyImmediate(sheet);
            }
        }

        // ---- In the running game

        static readonly Dictionary<(Component, int), Vector3> stood = new Dictionary<(Component, int), Vector3>();
        static readonly List<float>[] slips = { new List<float>(), new List<float>() };
        static Component[] walkers;
        static int lastFrame;

        /// Measures in the running game how fast the standing feet near the camera slide over the ground.
        public static string Watch(bool on)
        {
            EditorApplication.update -= Look;
            if (on)
            {
                stood.Clear(); bad.Clear(); slips[0].Clear(); slips[1].Clear();
                walkers = new Component[0].Concat(Object.FindObjectsByType<Figure>(FindObjectsInactive.Exclude)).Concat(Object.FindObjectsByType<Horse>(FindObjectsInactive.Exclude)).ToArray();
                EditorApplication.update += Look;
                return "watching " + walkers.Length;
            }
            string Say(string who, List<float> all) { all.Sort(); return all.Count == 0 ? who + " none" : who + " " + all.Count + " feet, half below " + all[all.Count / 2].ToString("0.000") + ", 95% below " + all[(int)(all.Count * 0.95f)].ToString("0.000") + ", 99% below " + all[(int)(all.Count * 0.99f)].ToString("0.000") + ", worst " + all[all.Count - 1].ToString("0.00") + " m/s"; }
            return "slides: " + Say("people", slips[0]) + "; " + Say("horses", slips[1]) + "; over 0.3 m/s: " + string.Join(", ", bad.OrderByDescending(b => b.Value).Take(14).Select(b => b.Key + " " + b.Value));
        }

        static void Look()
        {
            if (!EditorApplication.isPlaying) { EditorApplication.update -= Look; return; }
            if (Time.frameCount == lastFrame || Camera.main == null) return;
            bool next = Time.frameCount == lastFrame + 1;
            lastFrame = Time.frameCount;
            var eye = Camera.main.transform.position;
            foreach (var one in walkers)
            {
                if (one == null || (one.transform.position - eye).sqrMagnitude > 400) continue;
                var figure = one as Figure;
                var horse = one as Horse;
                if (figure != null && (figure.CompareTag("Player") || one.GetComponentInChildren<Horse>() != null)) continue;
                for (int f = 0; f < (horse != null ? 4 : 2); f++)
                {
                    Vector3 place;
                    try { if (!(horse != null ? horse.Stands(f, out place) : figure.Stands(f, out place))) { stood.Remove((one, f)); continue; } } catch (Exception) { break; }
                    if (next && stood.TryGetValue((one, f), out var was))
                    {
                        float slip = new Vector2(place.x - was.x, place.z - was.z).magnitude / Mathf.Max(0.001f, Time.deltaTime);
                        slips[horse != null ? 1 : 0].Add(slip);
                        if (slip > 0.3f) { string why = figure == null ? "horse" : Why(figure, f, slip); bad.TryGetValue(why, out int times); bad[why] = times + 1; }
                    }
                    stood[(one, f)] = place;
                }
            }
        }

        static readonly Dictionary<string, int> bad = new Dictionary<string, int>(); // who slid, and how often
        /// In what kind of step a foot slides.
        static string Why(Figure one, int foot, float slip)
        {
            var bones = one.GetComponentInChildren<SkinnedMeshRenderer>().bones;
            int thigh = foot == 0 ? 11 : 14; // Bone.ThighL and ThighR
            Vector3 to = one.transform.InverseTransformPoint(bones[thigh + 2].position) - one.transform.InverseTransformPoint(bones[thigh].position);
            float bend = Vector3.Angle(bones[thigh + 1].position - bones[thigh].position, bones[thigh + 2].position - bones[thigh + 1].position);
            return (to.z > 0 ? "front" : "back") + (bend < 6 ? " stretched" : " bent") + (slip > 1.2f ? " fast " : " slow ") + one.State();
        }

        static readonly Transform[] posts = new Transform[5];
    }
}
