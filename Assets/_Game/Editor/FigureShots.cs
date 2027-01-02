using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;

namespace ProtectTheKing.EditorTools
{
    /// Renders soldiers, horses, the cart and the commander's weapons to Temp, to check how they look. Works in a scene of its own.
    static class FigureShots
    {
        const int W = 330, H = 330, Columns = 6;
        const float Dt = 1 / 60f;

        [BridgeCommand("figureshots")]
        public static string Soldiers() => Render("Temp/ptk_figures.png", 24, 34, (i, put, eye, palette) =>
        {
            Duty[] kinds = { Duty.Archer, Duty.Gunner, Duty.Axeman };
            var duty = kinds[i / 6 % 3];
            int k = i % 6;
            if (i >= 18) return Rider(k, put, eye, palette);
            var go = put(duty.ToString());
            var figure = go.AddComponent<Figure>();
            figure.Setup(Role.Guard, duty, 11 + i / 6 * 2 + k % 2);
            figure.Build(palette);
            go.transform.rotation = Quaternion.Euler(0, k == 2 ? 10 : k == 3 ? 100 : 145 + k * 20, 0);
            figure.LookAt(go.transform.position + go.transform.forward * 9 + Vector3.up * 1.3f);
            for (float t = 0; t < 1.4f; t += Dt) { if (k < 2) go.transform.position += go.transform.forward * (1.6f * k * Dt); else figure.SetStance(Stance.Wary); figure.Rehearse(Dt); }
            if (k >= 3)
            {
                var gesture = duty == Duty.Axeman ? Gesture.Attack : k == 5 && duty == Duty.Gunner ? Gesture.Reload : Gesture.Shoot;
                figure.Play(gesture);
                float until = duty == Duty.Axeman ? 0.2f + (k - 3) * 0.17f : gesture == Gesture.Reload ? 1.2f : k == 3 ? 0.88f : k == 4 ? 0.9f : 1.05f;
                for (float t = 0; t < until; t += Dt) figure.Rehearse(Dt);
            }
            Aim(eye, go.transform.position + Vector3.up * 1.05f, 4.1f, 0.35f);
            return null;
        });

        /// The signs the men give the commander: a row for each sign, a column for each kind of man.
        [BridgeCommand("signshots")]
        public static string Signs() => Render("Temp/ptk_signs.png", 36, 34, (i, put, eye, palette) =>
        {
            Duty[] kinds = { Duty.Shield, Duty.Torch, Duty.Outer, Duty.Archer, Duty.Axeman, Duty.Scout };
            var gesture = new[] { Gesture.Nod, Gesture.Halt, Gesture.Wave, Gesture.Hush, Gesture.Bandage, Gesture.Salute }[i / 6];
            var go = put("Man");
            var figure = go.AddComponent<Figure>();
            figure.Setup(Role.Guard, kinds[i % 6], i % 6 * 3 + 1);
            figure.Build(palette);
            go.transform.rotation = Quaternion.Euler(0, 158, 0);
            for (float t = 0; t < 1; t += Dt) figure.Rehearse(Dt);
            figure.LookAt(new Vector3(0, 1.6f, -5));
            figure.Play(gesture);
            for (float t = 0; t < (i / 6 == 0 ? 0.32f : i / 6 == 2 ? 0.85f : 0.8f); t += Dt) figure.Rehearse(Dt);
            Aim(eye, go.transform.position + Vector3.up * 1.15f, 4.1f, 0.35f);
            return null;
        });

        static string Rider(int k, Func<string, GameObject> put, Camera eye, Material[] palette)
        {
            var go = put("Rider");
            var figure = go.AddComponent<Figure>();
            figure.Setup(Role.Guard, Duty.Rider, 17 + k % 2);
            figure.Build(palette);
            var child = put("Horse");
            child.transform.SetParent(go.transform, false);
            var horse = child.AddComponent<Horse>();
            horse.Setup(k % 4, true);
            horse.Build(palette[0]);
            go.transform.rotation = Quaternion.Euler(0, k == 1 ? 180 : k == 5 ? 20 : 95 + k * 14, 0);
            float speed = new[] { 0, 1.5f, 3.4f, 8, 8, 1.5f }[k];
            figure.Sit(horse.Seat, true);
            if (k == 4) figure.SetStance(Stance.Wary);
            for (float t = 0; t < 1.7f + k * 0.07f; t += Dt)
            {
                if (k == 4 && Mathf.Abs(t - 1.62f) < Dt / 2) figure.Play(Gesture.Attack);
                go.transform.position += go.transform.forward * (speed * Dt);
                horse.Rehearse(Dt); figure.Sit(horse.Seat, true); figure.Rehearse(Dt);
            }
            Aim(eye, go.transform.position + Vector3.up * 1.4f, 7.2f, 0.7f);
            return null;
        }

        /// Eleven of each of the two kinds that one sees most, from before; then the spearmen from behind and the others.
        [BridgeCommand("menshots")]
        public static string Men() => Render("Temp/ptk_men.png", 42, 30, (i, put, eye, palette) =>
        {
            var go = put("Man");
            var figure = go.AddComponent<Figure>();
            var duty = i < 11 || i >= 22 && i < 33 ? Duty.Outer : i < 22 ? Duty.Shield : new[] { Duty.Torch, Duty.Archer, Duty.Gunner }[(i - 33) / 3];
            figure.Setup(Role.Guard, duty, i % 11);
            figure.Build(palette);
            go.transform.rotation = Quaternion.Euler(0, i >= 22 && i < 33 ? 30 : 165, 0);
            for (float t = 0; t < 1.4f; t += Dt) figure.Rehearse(Dt);
            Aim(eye, Vector3.up, 4.6f, 0.4f);
            return null;
        });

        [BridgeCommand("cartshots")]
        public static string Cart() => Render("Temp/ptk_cart.png", 12, 40, (i, put, eye, palette) =>
        {
            if (i >= 6)
            {
                var camera = put("Head").transform;
                camera.position = new Vector3(0, 1.7f, 0);
                Sword.Build(camera, palette[0]);
                Arsenal.Build(camera);
                camera.Find("Sword").gameObject.SetActive(false);
                var arms = camera.GetComponentInChildren<Arsenal>();
                if (i < 9) arms.Rehearse(Weapon.Bow, i == 6 ? 0 : 1, 1, i == 8 ? 1 : 0); else arms.Rehearse(Weapon.Gun, 0, i == 11 ? 0.5f : 1, i == 10 ? 1 : 0);
                eye.transform.SetPositionAndRotation(camera.position, Quaternion.identity);
                eye.fieldOfView = 60;
                return null;
            }
            var king = put("King");
            var figure = king.AddComponent<Figure>();
            figure.Setup(Role.King, Duty.Shield, 0);
            figure.Build(palette);
            var cart = put("Cart").AddComponent<ProtectTheKing.Cart>();
            cart.Build(palette, 0);
            figure.Sit(CartBody.KingSeat, false);
            if (i == 5) figure.SetStance(Stance.Crouched);
            for (float t = 0; t < 1.5f; t += Dt) figure.Rehearse(Dt);
            float turn = new[] { 215f, 90, 20, 150, 0, 0 }[i];
            var way = Quaternion.Euler(0, turn, 0) * Vector3.forward;
            var at = new Vector3(0, 1.5f, 1.2f);
            eye.fieldOfView = 46;
            eye.transform.position = at - way * 10.5f + Vector3.up * 1.6f;
            eye.transform.LookAt(at);
            // From the bench, inside the cabin, and from the balcony.
            if (i == 3) { eye.transform.SetPositionAndRotation(CartBody.GuestSeat + Vector3.up * 0.76f, Quaternion.Euler(10, -4, 0)); eye.fieldOfView = 68; }
            if (i == 4) { eye.transform.SetPositionAndRotation(new Vector3(0.6f, CartBody.Floor + 1.7f, 0.85f), Quaternion.Euler(20, 222, 0)); eye.fieldOfView = 72; }
            if (i == 5) { eye.transform.SetPositionAndRotation(new Vector3(0.4f, CartBody.Floor + 1.7f, -2.4f), Quaternion.Euler(12, 0, 0)); eye.fieldOfView = 68; }
            return null;
        });

        /// Faces and clothes from close by.
        [BridgeCommand("faceshots")]
        public static string Faces() => Render("Temp/ptk_faces.png", 24, 30, (i, put, eye, palette) =>
        {
            (Role, Duty, int)[] who = { (Role.Guard, Duty.Outer, 0), (Role.Guard, Duty.Torch, 1), (Role.Guard, Duty.Archer, 2), (Role.Guard, Duty.Gunner, 3), (Role.Guard, Duty.Halberd, 4), (Role.King, Duty.Shield, 0),
                (Role.Worker, 0, 0), (Role.Worker, 0, 3), (Role.Villager, 0, 1), (Role.Villager, 0, 3), (Role.Elder, 0, 0), (Role.Queen, 0, 0), (Role.Lady, 0, 0), (Role.Peasant, 0, 1), (Role.Peasant, 0, 5), (Role.Healer, 0, 0), (Role.Child, 0, 0), (Role.Child, 0, 1) };
            var (role, duty, which) = who[i < 18 ? i : (i - 18) * 3 % 18];
            var go = put("Man");
            var figure = go.AddComponent<Figure>();
            figure.Setup(role, duty, which);
            figure.Build(palette);
            go.transform.rotation = Quaternion.Euler(0, i % 3 == 0 ? 180 : i % 3 == 1 ? 215 : 150, 0);
            for (float t = 0; t < 0.8f; t += Dt) figure.Rehearse(Dt);
            float high = figure.Eyes.y;
            if (i < 18) Aim(eye, new Vector3(figure.Eyes.x, high - 0.05f, 0), 0.95f, 0.02f); else { eye.fieldOfView = 36; Aim(eye, new Vector3(0, high * 0.62f, 0), 2.4f, 0.3f); }
            return null;
        });

        /// Four faces at rest, speaking and with closed eyes; then what the hands do with each kind of sentence, three moments of each.
        [BridgeCommand("sayshots")]
        public static string Sayings() => Render("Temp/ptk_say.png", 36, 30, (i, put, eye, palette) =>
        {
            (Role, Duty, int)[] who = { (Role.King, Duty.Shield, 0), (Role.Queen, 0, 0), (Role.Elder, 0, 0), (Role.Guard, Duty.Archer, 2) };
            string[] says = { "Will you come?", "My heart is heavy.", "No. I will not.", "It is beyond the forest.", "Listen to me!", "Three went out.", "Please, do it.", "He is dead." };
            bool face = i < 12;
            var (role, duty, which) = who[face ? i / 3 : (i - 12) / 3 % 2 * 2];
            var go = put("Man");
            var figure = go.AddComponent<Figure>();
            figure.Setup(role, duty, which);
            figure.Build(palette);
            go.transform.rotation = Quaternion.Euler(0, 160, 0);
            for (float t = 0; t < 0.5f; t += Dt) figure.Rehearse(Dt);
            if (face) figure.Grimace(i % 3 == 1 ? 1 : 0, i % 3 == 2 ? 1 : 0);
            else { figure.Tell(says[(i - 12) / 3], 5); for (float t = 0; t < 0.7f + (i - 12) % 3 * 1.15f; t += Dt) figure.Rehearse(Dt); }
            if (face) Aim(eye, figure.Eyes - Vector3.up * 0.04f, 0.72f, 0); else { eye.fieldOfView = 36; Aim(eye, new Vector3(0, figure.Eyes.y * 0.7f, 0), 2.5f, 0.2f); }
            return null;
        });

        internal static void Aim(Camera eye, Vector3 at, float far, float up) { eye.transform.position = at + new Vector3(0, up, -far); eye.transform.LookAt(at); }

        internal static string Render(string file, int count, float angle, Func<int, Func<string, GameObject>, Camera, Material[], string> stage)
        {
            var scene = EditorSceneManager.NewPreviewScene();
            var target = new RenderTexture(W, H, 24);
            int rows = (count + Columns - 1) / Columns, most = 0;
            var sheet = new Texture2D(W * Columns, H * rows, TextureFormat.RGB24, false);
            var before = new Dictionary<string, Mesh>(Figure.Meshes);
            Figure.Meshes.Clear();
            var palette = Figure.MakePalette(out var texture);
            var made = new List<GameObject>();
            bool fog = RenderSettings.fog, async = ShaderUtil.allowAsyncCompilation;
            ShaderUtil.allowAsyncCompilation = false;
            try
            {
                GameObject Put(string name) { var go = new GameObject(name); EditorSceneManager.MoveGameObjectToScene(go, scene); made.Add(go); return go; }
                var camera = Put("Eye").AddComponent<Camera>();
                camera.scene = scene; camera.enabled = false; camera.targetTexture = target; camera.nearClipPlane = 0.05f; camera.farClipPlane = 60;
                camera.clearFlags = CameraClearFlags.SolidColor; camera.backgroundColor = new Color(0.2f, 0.23f, 0.27f);
                camera.GetUniversalAdditionalCameraData().renderPostProcessing = false;
                foreach (var (turn, strong) in new[] { (Quaternion.Euler(38, 30, 0), 1.7f), (Quaternion.Euler(20, -70, 0), 0.8f) })
                {
                    var light = Put("Light").AddComponent<Light>();
                    light.type = LightType.Directional; light.intensity = strong; light.transform.rotation = turn;
                }
                made.Clear();
                Unsupported.SetRenderSettingsUseFogNoDirty(false);
                for (int i = 0; i < count; i++)
                {
                    camera.fieldOfView = angle;
                    stage(i, Put, camera, palette);
                    camera.Render();
                    RenderTexture.active = target;
                    sheet.ReadPixels(new Rect(0, 0, W, H), i % Columns * W, (rows - 1 - i / Columns) * H);
                    RenderTexture.active = null;
                    foreach (var go in made) if (go != null) Object.DestroyImmediate(go);
                    made.Clear();
                }
                sheet.Apply();
                File.WriteAllBytes(file, sheet.EncodeToPNG());
                var sizes = "";
                foreach (var mesh in Figure.Meshes) { most = Mathf.Max(most, mesh.Value.vertexCount); if (!mesh.Key.StartsWith("Guard") || mesh.Key.Contains("1")) sizes += ", " + mesh.Key + " " + mesh.Value.vertexCount; }
                return "saved " + file + ", points" + sizes;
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
    }
}
