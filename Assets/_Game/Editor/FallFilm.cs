using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;

namespace ProtectTheKing.EditorTools
{
    /// How struck creatures fall and get up again: a row for each blow, eight pictures. fallfilm: all; the numbers tell how long each took to lie still and how deep a limb went into the ground.
    static class FallFilm
    {
        const int W = 300, H = 200, Columns = 8;
        struct Row { public Kind kind; public int variant; public float speed, quick, every; public BodyPart part; public Vector3 way; public bool dies, trips; }

        [BridgeCommand("fallfilm")]
        public static string Do()
        {
            Vector3 back = new Vector3(0.1f, 0, -1), side = new Vector3(0.9f, 0, -0.3f), ahead = Vector3.forward;
            Row R(Kind kind, float speed, BodyPart part, Vector3 way, float quick, bool dies, float every = 0.16f, int variant = 0) => new Row { kind = kind, variant = variant, speed = speed, part = part, way = way, quick = quick, dies = dies, every = every };
            return Film("Temp/ptk_falls1.png", R(Kind.Zombie, 3, BodyPart.LegR, back, 4, false), R(Kind.Zombie, 1.2f, BodyPart.Head, back, 6, true), R(Kind.Zombie, 3, BodyPart.Chest, back, 6, true, 0.16f, 1), R(Kind.Zombie, 0, BodyPart.ArmL, side, 5, true, 0.16f, 3), R(Kind.Zombie, 1, BodyPart.Belly, ahead, 3, true, 0.16f, 2), R(Kind.Zombie, 0.6f, BodyPart.Head, back, 5, true, 0.16f, 4))
                + "\n" + Film("Temp/ptk_falls2.png", R(Kind.Thief, 4.3f, BodyPart.LegL, back, 4, false), R(Kind.Thief, 4.3f, BodyPart.Head, back, 6, true), R(Kind.Thief, 2, BodyPart.Chest, side, 6, true, 0.16f, 1), R(Kind.Stalker, 4.5f, BodyPart.LegR, back, 4, false), R(Kind.Stalker, 2, BodyPart.Head, back, 6, true, 0.18f), R(Kind.Stalker, 0, BodyPart.Chest, back, 5, true, 0.18f, 1));
        }

        /// A robber who runs at somebody and is struck on one part after the other: each has to bring him down in its own way.
        [BridgeCommand("tripfilm")]
        public static string Trips() => Film("Temp/ptk_trips.png", System.Array.ConvertAll(new[] { BodyPart.LegL, BodyPart.LegR, BodyPart.Head, BodyPart.Belly, BodyPart.ArmL, BodyPart.ArmR },
            part => new Row { kind = Kind.Thief, variant = (int)part, speed = 4, part = part, way = Vector3.back, quick = part == BodyPart.Head ? 4.4f : 3.4f, every = 0.13f, trips = true }));

        /// The way up, from the same falls.
        [BridgeCommand("risefilm")]
        public static string Rises()
        {
            Row R(Kind kind, float speed, BodyPart part, Vector3 way, float quick, int variant = 0) => new Row { kind = kind, variant = variant, speed = speed, part = part, way = way, quick = quick, every = -0.26f };
            return Film("Temp/ptk_rises.png", R(Kind.Zombie, 3, BodyPart.LegR, Vector3.back, 4), R(Kind.Zombie, 0, BodyPart.Chest, Vector3.back, 7, 1), R(Kind.Thief, 4.3f, BodyPart.LegL, Vector3.back, 4), R(Kind.Thief, 0, BodyPart.Chest, new Vector3(1, 0.4f, -0.3f), 8, 1), R(Kind.Stalker, 4.5f, BodyPart.LegR, Vector3.back, 4), R(Kind.Stalker, 0, BodyPart.Chest, Vector3.back, 6, 1));
        }

        static string Film(string file, params Row[] rows)
        {
            var scene = EditorSceneManager.NewPreviewScene();
            var target = new RenderTexture(W, H, 24);
            var sheet = new Texture2D(W * Columns, H * rows.Length, TextureFormat.RGB24, false);
            var before = new Dictionary<string, Mesh>(CreatureBody.Meshes);
            CreatureBody.Meshes.Clear();
            var palette = CreatureBody.MakePalette(out var textures);
            bool fog = RenderSettings.fog;
            var words = new StringBuilder("saved " + file);
            Tumble.Level = true;
            try
            {
                GameObject Put(string name, params Type[] parts) { var go = new GameObject(name, parts); EditorSceneManager.MoveGameObjectToScene(go, scene); return go; }
                var eye = Put("Eye", typeof(Camera)).GetComponent<Camera>();
                eye.scene = scene; eye.enabled = false; eye.targetTexture = target; eye.fieldOfView = 34; eye.nearClipPlane = 0.05f; eye.farClipPlane = 60;
                eye.clearFlags = CameraClearFlags.SolidColor; eye.backgroundColor = new Color(0.2f, 0.23f, 0.27f);
                eye.GetUniversalAdditionalCameraData().renderPostProcessing = false;
                foreach (var (turn, strong) in new[] { (Quaternion.Euler(38, 30, 0), 2.1f), (Quaternion.Euler(20, -70, 0), 0.9f) }) { var light = Put("Light", typeof(Light)).GetComponent<Light>(); light.type = LightType.Directional; light.intensity = strong; light.transform.rotation = turn; }
                var earth = new Material(Shader.Find("Universal Render Pipeline/Simple Lit")); earth.SetColor("_BaseColor", new Color(0.17f, 0.15f, 0.12f));
                var post = new Material(earth); post.SetColor("_BaseColor", new Color(0.4f, 0.36f, 0.3f));
                for (int i = -2; i < 20; i++) { var bar = GameObject.CreatePrimitive(PrimitiveType.Cube); EditorSceneManager.MoveGameObjectToScene(bar, scene); bar.transform.localScale = new Vector3(6, 0.1f, i % 2 == 0 ? 1 : 0.96f); bar.transform.position = new Vector3(0, -0.05f, i); bar.GetComponent<Renderer>().sharedMaterial = i % 2 == 0 ? earth : post; }
                Unsupported.SetRenderSettingsUseFogNoDirty(false);
                const float dt = 1 / 60f;
                for (int r = 0; r < rows.Length; r++)
                {
                    var row = rows[r];
                    var go = Put("Struck");
                    var body = go.AddComponent<CreatureBody>();
                    body.Setup(row.kind, row.variant);
                    body.Build(palette);
                    var now = new CreatureNow { looks = true, target = new Vector3(0, 1.4f, 6), mood = CreatureMood.Hunt, velocity = Vector3.forward * row.speed, time = -1, near = true };
                    body.Rehearse(dt, now, false, (uint)(r * 5 + 3));
                    for (float t = 0; t < 1.6f; t += dt) { go.transform.position += Vector3.forward * (row.speed * dt); body.Rehearse(dt, now, false, 0); }
                    go.transform.position = new Vector3(0, 0, 1); body.Rehearse(dt, now, false, 0);
                    for (float t = 0; t < 0.8f; t += dt) { go.transform.position += Vector3.forward * (row.speed * dt); body.Rehearse(dt, now, false, 0); }
                    float from = go.transform.position.z;
                    int leg = row.part >= BodyPart.LegL ? row.part - BodyPart.LegL : -1;
                    body.RehearseFall(Vector3.forward * row.speed, body.Spot(row.part), row.way.normalized, row.quick, row.dies, leg, leg >= 0 ? 0.35f : row.part == BodyPart.Head ? 0.05f : 0.15f);
                    if (row.trips) Creature.Trip(body, row.part, Vector3.forward * row.speed);
                    int shot = 0;
                    float lay = 0, rest = -1, deep = 0, rose = -1, all = 0;
                    bool rises = row.every < 0;
                    float every = Mathf.Abs(row.every);
                    for (float t = 0; (shot < Columns || rest < 0) && t < 9; t += dt)
                    {
                        if (shot >= Columns) { }
                        else if (rise(t)) { if (shot == 0 || t - lay >= every) { lay = t; Shoot(shot++, r); } }
                        else if (!rises && t >= shot * every) Shoot(shot++, r);
                        if (rose >= 0) { now.move = CreatureMove.Up; now.time = t - rose; now.velocity = Vector3.zero; if (now.time > body.Length(CreatureMove.Up)) now.time = -1; }
                        else go.transform.position += Vector3.forward * (row.speed * dt * (t < dt ? 1 : 0));
                        var watch = System.Diagnostics.Stopwatch.StartNew();
                        bool lies = body.RehearseSink(dt, now);
                        all += (float)watch.Elapsed.TotalMilliseconds;
                        if (lies && rest < 0)
                        {
                            rest = t;
                            foreach (var bone in body.GetComponentInChildren<SkinnedMeshRenderer>().bones) deep = Mathf.Min(deep, bone.position.y);
                            if (rises) { Vector3 middle = body.Middle; middle.y = 0; go.transform.SetPositionAndRotation(middle, Quaternion.LookRotation(body.Upward)); body.GetUp(); rose = t; now.target = new Vector3(0, 1.4f, 6); }
                        }
                        else if (rose >= 0 && t - rose > 0.6f) body.Rehearse(dt, now, false, 0);
                    }
                    words.Append("\n" + row.kind + " " + row.part + " at " + row.speed + " m/s: still after " + rest.ToString("0.00") + " s, " + (body.Middle.z - from).ToString("0.00") + " m on, lowest bone " + deep.ToString("0.000") + ", " + all.ToString("0.0") + " ms in all");
                    Object.DestroyImmediate(go);

                    bool rise(float t) => rises && rose >= 0;
                    void Shoot(int column, int line)
                    {
                        Vector3 look = body.Middle; look.y = row.kind == Kind.Stalker ? 1 : 0.75f;
                        eye.transform.position = look + new Vector3(row.kind == Kind.Stalker ? 7 : 5, 0.9f, 0.6f);
                        eye.transform.LookAt(look);
                        var skin = body.GetComponentInChildren<SkinnedMeshRenderer>();
                        var mesh = new Mesh();
                        skin.BakeMesh(mesh, true);
                        var still = Put("Still", typeof(MeshFilter), typeof(MeshRenderer));
                        still.transform.SetPositionAndRotation(skin.transform.position, skin.transform.rotation);
                        still.transform.localScale = skin.transform.lossyScale;
                        still.GetComponent<MeshFilter>().sharedMesh = mesh;
                        still.GetComponent<MeshRenderer>().sharedMaterial = skin.sharedMaterial;
                        skin.enabled = false;
                        eye.Render();
                        if (column == 0 && line == 0) eye.Render();
                        skin.enabled = true;
                        Object.DestroyImmediate(still); Object.DestroyImmediate(mesh);
                        RenderTexture.active = target;
                        sheet.ReadPixels(new Rect(0, 0, W, H), column * W, (rows.Length - 1 - line) * H);
                        RenderTexture.active = null;
                    }
                }
                sheet.Apply();
                File.WriteAllBytes(file, sheet.EncodeToPNG());
                Object.DestroyImmediate(earth); Object.DestroyImmediate(post);
            }
            finally
            {
                Tumble.Level = false;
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
            return words.ToString();
        }
    }
}
