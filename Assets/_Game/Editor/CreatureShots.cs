using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;

namespace ProtectTheKing.EditorTools
{
    /// Renders the walking dead in all their poses to Temp, to check how they look. Works in a scene of its own and leaves the open one alone.
    static class CreatureShots
    {
        const int W = 260, H = 330, Columns = 7;

        struct Shot { public int variant; public uint fate; public CreatureMove move; public float time, speed, hidden; public bool buried, moves; public float yaw; }

        static Shot Walk(int variant, uint fate, float speed, float yaw) => new Shot { variant = variant, fate = fate, time = 1.7f + fate * 0.13f, speed = speed, yaw = yaw };
        static Shot Move(int variant, uint fate, CreatureMove move, float time, float yaw, bool buried = false) => new Shot { variant = variant, fate = fate, move = move, time = time, moves = true, yaw = yaw, buried = buried };

        [BridgeCommand("creatureshots")]
        public static string Zombies()
        {
            var shots = new Shot[Columns * 6];
            int n = 0;
            for (int i = 0; i < 10; i++) shots[n++] = Walk(i, (uint)(i * 7 + 3), i % 5 == 4 ? 0.8f : i % 4 == 3 ? 0 : 1.2f, i % 2 == 0 ? 25 : -30);
            for (int i = 0; i < 4; i++) shots[n++] = Walk(i, (uint)(i * 5 + 40), i == 3 ? 1.2f : 4.8f, 80);
            foreach (float t in new[] { 0.5f, 1, 1.4f, 1.8f, 2.2f, 2.6f, 3.1f }) shots[n++] = Move(0, 9, CreatureMove.Emerge, t, 35, true);
            foreach (float t in new[] { 0.35f, 0.68f, 0.9f }) shots[n++] = Move(1, 4, CreatureMove.Attack, t, 60);
            foreach (float t in new[] { 0.45f, 0.7f }) shots[n++] = Move(2, 5, CreatureMove.Attack, t, 60);
            foreach (float t in new[] { 0.8f, 1.15f }) shots[n++] = Move(2, 6, CreatureMove.Heavy, t, 60);
            foreach (float t in new[] { 0.5f, 0.9f, 1.3f, 1.9f }) shots[n++] = Move(5, 12, CreatureMove.Die, t, 60);
            foreach (float t in new[] { 0.9f, 1.9f }) shots[n++] = Move(3, 31, CreatureMove.Die, t, 60);
            shots[n++] = Move(3, 31, CreatureMove.Return, 1.7f, 60);
            shots[n++] = Move(4, 2, CreatureMove.Attack, 0.66f, 55); shots[n++] = Move(4, 2, CreatureMove.Emerge, 0.7f, 35, true); shots[n++] = Move(4, 2, CreatureMove.Die, 1.9f, 55);
            shots[n++] = Move(0, 21, CreatureMove.Hit, 0.18f, 40); shots[n++] = Move(3, 22, CreatureMove.Scream, 0.8f, 20);
            shots[n++] = Walk(3, 77, 1.1f, 180); shots[n] = Walk(1, 78, 1.1f, 200);
            return Render(shots, "Temp/ptk_zombies.png");
        }

        /// All of them close, front and side.
        [BridgeCommand("creatureheads")]
        public static string Heads()
        {
            var shots = new Shot[Columns * 2];
            for (int i = 0; i < shots.Length; i++) shots[i] = Walk(i % 10, (uint)(i + 50), 0, i < 10 ? 15 : -50);
            return Render(shots, "Temp/ptk_heads.png", true);
        }

        static string Render(Shot[] shots, string file, bool close = false)
        {
            var scene = EditorSceneManager.NewPreviewScene();
            var target = new RenderTexture(W, H, 24);
            int rows = (shots.Length + Columns - 1) / Columns, most = 0, least = 0;
            var sheet = new Texture2D(W * Columns, H * rows, TextureFormat.RGB24, false);
            var before = new System.Collections.Generic.Dictionary<string, Mesh>(CreatureBody.Meshes);
            CreatureBody.Meshes.Clear();
            var palette = CreatureBody.MakePalette(out var textures);
            bool fog = RenderSettings.fog;
            try
            {
                GameObject Put(string name, params Type[] parts) { var go = new GameObject(name, parts); EditorSceneManager.MoveGameObjectToScene(go, scene); return go; }
                var camera = Put("Eye", typeof(Camera)).GetComponent<Camera>();
                camera.scene = scene; camera.enabled = false; camera.targetTexture = target; camera.fieldOfView = close ? 17 : 34; camera.nearClipPlane = 0.05f; camera.farClipPlane = 60;
                camera.clearFlags = CameraClearFlags.SolidColor; camera.backgroundColor = new Color(0.2f, 0.23f, 0.27f);
                camera.GetUniversalAdditionalCameraData().renderPostProcessing = false;
                foreach (var (turn, strong) in new[] { (Quaternion.Euler(38, 150, 0), 2.1f), (Quaternion.Euler(20, -60, 0), 0.9f) })
                {
                    var light = Put("Light", typeof(Light)).GetComponent<Light>();
                    light.type = LightType.Directional; light.intensity = strong; light.transform.rotation = turn;
                }
                var ground = GameObject.CreatePrimitive(PrimitiveType.Cube);
                EditorSceneManager.MoveGameObjectToScene(ground, scene);
                ground.transform.localScale = new Vector3(12, 0.1f, 12); ground.transform.position = Vector3.down * 0.05f;
                var earth = new Material(Shader.Find("Universal Render Pipeline/Simple Lit")); earth.SetColor("_BaseColor", new Color(0.17f, 0.15f, 0.12f));
                ground.GetComponent<Renderer>().sharedMaterial = earth;
                Unsupported.SetRenderSettingsUseFogNoDirty(false);
                for (int i = 0; i < shots.Length; i++)
                {
                    var shot = shots[i];
                    var go = Put("Dead");
                    var body = go.AddComponent<CreatureBody>();
                    body.Setup(Kind.Zombie, shot.variant);
                    body.Build(palette);
                    go.transform.rotation = Quaternion.Euler(0, 180 + shot.yaw, 0);
                    var now = new CreatureNow { looks = true, target = new Vector3(0.1f, 1.4f, shot.moves ? 1.3f : 5), mood = CreatureMood.Hunt, time = -1, near = true, velocity = new Vector3(0, 0, shot.speed) };
                    const float dt = 1 / 60f;
                    body.Rehearse(dt, now, shot.buried, shot.fate);
                    float warm = shot.moves ? shot.move == CreatureMove.Return ? 3 : 0.5f : shot.time;
                    for (float t = 0; t < warm; t += dt)
                    {
                        go.transform.position += go.transform.forward * (shot.speed * dt);
                        if (shot.move == CreatureMove.Return) { now.move = CreatureMove.Die; now.time = t; now.dead = Mathf.Clamp01(t / body.Length(CreatureMove.Die)); }
                        body.Rehearse(dt, now, shot.buried, 0);
                    }
                    if (shot.moves)
                        for (float t = 0; t < shot.time; t += dt)
                        {
                            now.move = shot.move; now.time = t; now.dead = shot.move == CreatureMove.Die ? Mathf.Clamp01(t / body.Length(CreatureMove.Die)) : 0;
                            body.Rehearse(dt, now, shot.buried, 0);
                        }
                    if (!close && !shot.moves && i % 5 == 2) go.GetComponentInChildren<SkinnedMeshRenderer>().sharedMesh = CreatureBody.Meshes["Zombie " + shot.variant + " Far"]; // some as they look from afar
                    most = Mathf.Max(most, CreatureBody.Meshes["Zombie " + shot.variant].vertexCount); least = Mathf.Max(least, CreatureBody.Meshes["Zombie " + shot.variant + " Far"].vertexCount);
                    var look = close ? body.Head + Vector3.up * 0.03f : go.transform.position + Vector3.up * 0.85f;
                    camera.transform.position = look + new Vector3(0, close ? 0.05f : 0.6f, -(close ? 2.2f : 3.9f));
                    camera.transform.LookAt(look);
                    ground.transform.position = go.transform.position + Vector3.down * 0.05f;
                    camera.Render();
                    if (i == 0) camera.Render(); // the first picture is not complete
                    RenderTexture.active = target;
                    sheet.ReadPixels(new Rect(0, 0, W, H), i % Columns * W, (rows - 1 - i / Columns) * H);
                    RenderTexture.active = null;
                    Object.DestroyImmediate(go);
                }
                sheet.Apply();
                File.WriteAllBytes(file, sheet.EncodeToPNG());
                Object.DestroyImmediate(earth);
            }
            finally
            {
                Unsupported.SetRenderSettingsUseFogNoDirty(fog);
                RenderTexture.active = null;
                EditorSceneManager.ClosePreviewScene(scene);
                foreach (var mesh in CreatureBody.Meshes.Values) Object.DestroyImmediate(mesh);
                CreatureBody.Meshes.Clear();
                foreach (var pair in before) CreatureBody.Meshes[pair.Key] = pair.Value;
                foreach (var one in palette) Object.DestroyImmediate(one);
                foreach (var one in textures) Object.DestroyImmediate(one);
                Object.DestroyImmediate(target);
                Object.DestroyImmediate(sheet);
            }
            return "saved " + file + ", at most " + most + " points near and " + least + " far";
        }
    }
}
