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

        struct Shot { public int variant; public uint fate; public CreatureMove move; public float time, speed, hidden; public bool buried, moves; public float yaw; public Kind? kind; public Manner manner; public bool struck; public Hurt hurt; public BodyPart part; public Vector3 way; public float hard; public Weapon weapon; public Kind Is => kind ?? Kind.Zombie; }

        static Shot Walk(int variant, uint fate, float speed, float yaw) => new Shot { variant = variant, fate = fate, time = 1.7f + fate * 0.13f, speed = speed, yaw = yaw };
        static Shot Move(int variant, uint fate, CreatureMove move, float time, float yaw, bool buried = false) => new Shot { variant = variant, fate = fate, move = move, time = time, moves = true, yaw = yaw, buried = buried };

        [BridgeCommand("creatureshots")]
        public static string Zombies()
        {
            var shots = new Shot[Columns * 6];
            int n = 0;
            for (int i = 0; i < 10; i++) shots[n++] = Walk(i, (uint)(i * 7 + 3), i % 4 == 3 ? 0 : 1.2f, i % 2 == 0 ? 25 : -30);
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

        /// What they do in their lairs.
        [BridgeCommand("creaturelife")]
        public static string Life()
        {
            var shots = new Shot[Columns * 6];
            int n = 0;
            void One(Kind kind, int variant, Manner manner, float time, float yaw) => shots[n++] = new Shot { kind = kind, variant = variant, fate = (uint)(n * 7 + 3), manner = manner, time = time, yaw = yaw };
            foreach (var m in new[] { Manner.Stand, Manner.Sit, Manner.Sleep, Manner.Feed, Manner.Dig, Manner.Scratch, Manner.Squat }) One(Kind.Thief, n % 3, m, 1.6f + n * 0.37f, 40);
            foreach (var m in new[] { Manner.Stand, Manner.Sit, Manner.Sleep, Manner.Feed, Manner.Dig, Manner.Scratch, Manner.Lean }) One(Kind.Stalker, n % 2, m, 1.6f + n * 0.37f, 45);
            foreach (var m in new[] { Manner.Stand, Manner.Sit, Manner.Sleep, Manner.Feed, Manner.Dig, Manner.Scratch, Manner.Lean }) One(Kind.Zombie, n % 4, m, 1.6f + n * 0.37f, 45);
            One(Kind.Zombie, 4, Manner.Feed, 2, 40); One(Kind.Zombie, 6, Manner.Sit, 3, 80); One(Kind.Zombie, 7, Manner.Weep, 3, 0); One(Kind.Zombie, 8, Manner.Sleep, 3, -60);
            One(Kind.Wraith, 0, Manner.Weep, 3, 40); One(Kind.Wraith, 0, Manner.Stand, 3, 0); One(Kind.Rootfiend, 0, Manner.None, 2, 30);
            One(Kind.Zombie, 1, Manner.Dig, 2.2f, 90); One(Kind.Zombie, 2, Manner.Sit, 2.2f, 30); One(Kind.Zombie, 3, Manner.Lean, 2.2f, -40); One(Kind.Zombie, 5, Manner.Feed, 2.6f, 90); One(Kind.Thief, 1, Manner.Feed, 2.6f, 90); One(Kind.Stalker, 1, Manner.Feed, 2.4f, 90); One(Kind.Thief, 0, Manner.Sleep, 3, -50);
            while (n < shots.Length) One(Kind.Zombie, n % 10, (Manner)(1 + n % 8), 2 + n * 0.1f, 20);
            return Render(shots, "Temp/ptk_life.png");
        }

        /// The robbers: every look from the front, from behind and from the side, and what only they do.
        [BridgeCommand("thiefshots")]
        public static string Robbers()
        {
            var shots = new Shot[Columns * 7];
            int n = 0;
            void One(int look, float speed, float yaw, Manner manner = Manner.None) => shots[n++] = new Shot { kind = Kind.Thief, variant = look, fate = (uint)(n * 7 + 3), time = 1.7f + n * 0.31f, speed = speed, yaw = yaw, manner = manner };
            for (int i = 0; i < ThiefRig.Looks; i++) One(i, 0, 20);
            for (int i = 0; i < ThiefRig.Looks; i++) One(i, 4.2f, 80);
            for (int i = 0; i < 5; i++) One(i, 1.4f, 200);
            foreach (float yaw in new[] { 30f, 90, 200 }) { One(1, 1.15f, yaw, Manner.Tug); One(4, 0, yaw, Manner.Wrench); }
            foreach (var m in new[] { Manner.Weep, Manner.Sit, Manner.Squat, Manner.Lean }) One(2, 0, 40, m);
            foreach (float t in new[] { 0.35f, 0.6f, 0.75f, 0.95f }) { shots[n] = Move(0, 5, CreatureMove.Attack, t, 60); shots[n++].kind = Kind.Thief; }
            while (n < shots.Length) { shots[n] = Move(4, 6, CreatureMove.Heavy, 0.3f + 0.15f * (n - 43), 60); shots[n++].kind = Kind.Thief; }
            return Render(shots, "Temp/ptk_thieves.png");
        }

        /// How blows throw them: each part, 0.1 s after the hit, and how they lie in the end.
        [BridgeCommand("creatureblows")]
        public static string Blows()
        {
            var shots = new Shot[Columns * 7];
            int n = 0;
            Vector3 back = Vector3.back, side = new Vector3(0.9f, 0, -0.4f), ahead = Vector3.forward;
            void Hit(Kind kind, BodyPart part, Vector3 way, float hard, Weapon weapon, float time = 0.12f, CreatureMove move = CreatureMove.Hit) => shots[n++] = new Shot { kind = kind, variant = n % 2, fate = (uint)(n * 5 + 1), struck = true, part = part, way = way, hard = hard, weapon = weapon, time = time, move = move, moves = true, yaw = 45 };
            foreach (var kind in new[] { Kind.Zombie, Kind.Thief, Kind.Stalker })
                for (int p = 0; p < 7; p++) Hit(kind, (BodyPart)p, p % 3 == 2 ? side : back, p == 1 || p == 0 ? 1.8f : 1.1f, p == 1 ? Weapon.Gun : Weapon.Sword);
            Hit(Kind.Rootfiend, BodyPart.Chest, back, 1.6f, Weapon.Gun); Hit(Kind.Rootfiend, BodyPart.ArmL, side, 1.6f, Weapon.Sword); Hit(Kind.Wraith, BodyPart.Head, back, 1.2f, Weapon.Sword); Hit(Kind.Wraith, BodyPart.Chest, side, 1.8f, Weapon.Gun);
            Hit(Kind.Zombie, BodyPart.Chest, back, 1.8f, Weapon.Gun, 0.9f, CreatureMove.Down); Hit(Kind.Thief, BodyPart.Chest, back, 1.8f, Weapon.Gun, 0.8f, CreatureMove.Down); Hit(Kind.Stalker, BodyPart.LegL, back, 1.8f, Weapon.Gun, 1.1f, CreatureMove.Down);
            foreach (float t in new[] { 0.3f, 0.6f, 2 }) Hit(Kind.Zombie, BodyPart.Chest, back, 2, Weapon.Gun, t, CreatureMove.Die);
            foreach (float t in new[] { 0.7f, 2 }) Hit(Kind.Zombie, BodyPart.LegR, ahead, 0.9f, Weapon.Sword, t, CreatureMove.Die);
            foreach (float t in new[] { 0.5f, 2 }) Hit(Kind.Zombie, BodyPart.Head, ahead, 1.2f, Weapon.Sword, t, CreatureMove.Die);
            foreach (float t in new[] { 0.3f, 0.6f, 1.5f }) Hit(Kind.Thief, BodyPart.Chest, back, 1.8f, Weapon.Gun, t, CreatureMove.Die);
            foreach (float t in new[] { 0.5f, 1.5f }) Hit(Kind.Thief, BodyPart.Head, new Vector3(0, -0.7f, 0.7f), 0.8f, Weapon.Sword, t, CreatureMove.Die);
            foreach (float t in new[] { 0.7f, 2.4f }) Hit(Kind.Stalker, BodyPart.Chest, back, 1.9f, Weapon.Gun, t, CreatureMove.Die);
            foreach (float t in new[] { 0.7f, 1.6f, 3 }) Hit(Kind.Stalker, BodyPart.Belly, ahead, 1, Weapon.Sword, t, CreatureMove.Die);
            foreach (float t in new[] { 1, 2.4f }) Hit(Kind.Rootfiend, BodyPart.Chest, back, 1, Weapon.Sword, t, CreatureMove.Die);
            foreach (float t in new[] { 0.5f, 1.2f }) Hit(Kind.Wraith, BodyPart.Chest, back, 1, Weapon.Sword, t, CreatureMove.Die);
            return Render(shots, "Temp/ptk_blows.png");
        }

        /// The blows from the wind-up to the end, a row for each. Two pictures: beasts, and the rest with the great ones.
        [BridgeCommand("creaturemoves")]
        public static string Moves()
        {
            string Sheet(string file, params (Kind, CreatureMove, float)[] rows)
            {
                var shots = new Shot[Columns * rows.Length];
                for (int i = 0; i < shots.Length; i++)
                {
                    var (kind, move, length) = rows[i / Columns];
                    shots[i] = Move(i / Columns % 3, (uint)(i / Columns * 5 + 3), move, length * (0.12f + 0.135f * (i % Columns)), 62);
                    shots[i].kind = kind;
                    if (move == CreatureMove.Die) { shots[i].struck = true; shots[i].part = BodyPart.LegR; shots[i].way = Vector3.back; shots[i].hard = 1.2f; shots[i].weapon = Weapon.Sword; }
                }
                return Render(shots, file);
            }
            return Sheet("Temp/ptk_moves1.png", (Kind.Thief, CreatureMove.Low, 1.35f), (Kind.Thief, CreatureMove.Long, 1.75f), (Kind.Thief, CreatureMove.Daze, 1.7f), (Kind.Stalker, CreatureMove.Low, 1.35f), (Kind.Stalker, CreatureMove.Long, 1.75f), (Kind.Stalker, CreatureMove.Hold, 2.5f), (Kind.Stalker, CreatureMove.Daze, 1.7f), (Kind.Stalker, CreatureMove.Die, 2.5f))
                + "; " + Sheet("Temp/ptk_moves2.png", (Kind.Zombie, CreatureMove.Low, 1.35f), (Kind.Zombie, CreatureMove.Long, 1.75f), (Kind.Zombie, CreatureMove.Hold, 2.5f), (Kind.Zombie, CreatureMove.Hurl, 1.8f), (Kind.Zombie, CreatureMove.Great, 2.7f), (Kind.Zombie, CreatureMove.Doom, 3.1f), (Kind.Zombie, CreatureMove.Daze, 1.7f), (Kind.Zombie, CreatureMove.Die, 1.9f))
                + "; " + Sheet("Temp/ptk_moves3.png", (Kind.Rootfiend, CreatureMove.Low, 2), (Kind.Rootfiend, CreatureMove.Hurl, 2.5f), (Kind.Rootfiend, CreatureMove.Doom, 3.6f), (Kind.Wraith, CreatureMove.Low, 1.6f), (Kind.Wraith, CreatureMove.Daze, 1.6f), (Kind.Stalker, CreatureMove.Great, 2.7f), (Kind.Stalker, CreatureMove.Doom, 3.1f), (Kind.Thief, CreatureMove.Doom, 3.1f));
        }

        /// What each pain looks like, from before and from the side.
        [BridgeCommand("creaturehurts")]
        public static string Hurts()
        {
            var shots = new Shot[Columns * 3];
            for (int i = 0; i < shots.Length; i++) shots[i] = new Shot { kind = i < Columns * 2 ? Kind.Thief : Kind.Zombie, variant = i % 7, fate = (uint)(i + 3), time = 1.2f, yaw = i / Columns == 1 ? 75 : 20, hurt = (Hurt)(1 + i % 7) };
            return Render(shots, "Temp/ptk_hurts.png");
        }

        /// All of them close, front and side.
        [BridgeCommand("creatureheads")]
        public static string Heads()
        {
            var shots = new Shot[Columns * 2];
            for (int i = 0; i < shots.Length; i++) shots[i] = Walk(i % 10, (uint)(i + 50), 0, i < 10 ? 15 : -50);
            return Render(shots, "Temp/ptk_heads.png", true);
        }

        /// The faces of the robbers, from before and from the side.
        [BridgeCommand("thiefheads")]
        public static string Mugs()
        {
            var shots = new Shot[Columns * 4];
            for (int i = 0; i < shots.Length; i++) shots[i] = new Shot { kind = Kind.Thief, variant = i % 12, fate = (uint)(i + 50), time = 2, yaw = i < 12 ? 15 : i < 24 ? -60 : 150 };
            return Render(shots, "Temp/ptk_mugs.png", true);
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
                    body.Setup(shot.Is, shot.variant);
                    body.Build(palette);
                    go.transform.rotation = Quaternion.Euler(0, 180 + shot.yaw, 0);
                    var now = new CreatureNow { looks = true, target = new Vector3(0.1f, 1.4f, shot.moves ? 1.3f : 5), mood = shot.manner != Manner.None ? CreatureMood.Lurk : CreatureMood.Hunt, manner = shot.manner, mannered = shot.manner != Manner.None ? 1 : 0, time = -1, near = true, velocity = new Vector3(0, 0, shot.speed) };
                    const float dt = 1 / 60f;
                    body.Rehearse(dt, now, shot.buried, shot.fate);
                    float warm = shot.moves ? shot.move == CreatureMove.Return ? 3 : 0.5f : shot.time;
                    for (float t = 0; t < warm; t += dt)
                    {
                        go.transform.position += go.transform.forward * (shot.speed * dt);
                        if (shot.move == CreatureMove.Return) { now.move = CreatureMove.Die; now.time = t; now.dead = Mathf.Clamp01(t / body.Length(CreatureMove.Die)); }
                        body.Rehearse(dt, now, shot.buried, 0);
                    }
                    if (shot.struck) body.RehearseBlow(shot.part, new Vector3(shot.part == BodyPart.ArmL ? -0.25f : shot.part == BodyPart.ArmR ? 0.25f : 0.08f, 0.3f, 0), shot.way.normalized, shot.hard, shot.weapon);
                    if (shot.hurt != Hurt.None) { body.RehearseHurt(shot.hurt, 1.5f); for (float t = 0; t < 0.6f; t += dt) body.Rehearse(dt, now, false, 0); }
                    if (shot.moves)
                        for (float t = 0; t < shot.time; t += dt)
                        {
                            now.move = shot.move; now.time = t; now.dead = shot.move == CreatureMove.Die ? Mathf.Clamp01(t / body.Length(CreatureMove.Die)) : 0;
                            body.Rehearse(dt, now, shot.buried, 0);
                        }
                    if (!close && !shot.moves && i % 5 == 2) go.GetComponentInChildren<SkinnedMeshRenderer>().sharedMesh = CreatureBody.Meshes[shot.Is + " " + shot.variant + " Far"]; // some as they look from afar
                    most = Mathf.Max(most, CreatureBody.Meshes[shot.Is + " " + shot.variant].vertexCount); least = Mathf.Max(least, CreatureBody.Meshes[shot.Is + " " + shot.variant + " Far"].vertexCount);
                    bool tall = shot.Is == Kind.Stalker || shot.Is == Kind.Rootfiend || shot.Is == Kind.Wraith;
                    var look = close ? body.Head + Vector3.up * 0.03f : go.transform.position + Vector3.up * (tall ? 1.3f : 0.85f);
                    camera.transform.position = look + new Vector3(0, close ? 0.05f : 0.6f, -(close ? 2.2f : tall ? 6 : 3.9f));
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
