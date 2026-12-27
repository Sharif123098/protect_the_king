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
    /// Renders the people of castle and village, their gestures, the sickbed and the animals to Temp, by daylight, to check how they look. Works in a scene of its own.
    static class TownShots
    {
        const int W = 330, H = 330;
        const float Dt = 1 / 60f;

        [BridgeCommand("townshots")]
        public static string All() => People() + "\n" + Gestures() + "\n" + Things() + "\n" + Bed() + "\n" + Animals();

        static readonly Role[] roles = { Role.Queen, Role.Lady, Role.Worker, Role.Villager, Role.Peasant, Role.Healer, Role.Elder, Role.Child };

        /// Everybody from the front and from behind.
        static string People()
        {
            var all = new List<(Role, int)>();
            foreach (var role in roles) for (int i = 0; i < FigureBody.Kinds(role); i++) all.Add((role, i));
            return Render("Temp/ptk_town_people.jpg", all.Count * 2, 8, 34, (i, put, eye, palette) =>
            {
                var (role, man) = all[i / 2];
                var figure = Person(put, palette, role, man, i % 2 == 0 ? 160 : 20);
                for (float t = 0; t < 1.5f; t += Dt) figure.Rehearse(Dt);
                Aim(eye, Vector3.up * (role == Role.Child ? 0.65f : 0.95f), role == Role.Child ? 2.9f : 3.7f, 0.3f);
            });
        }

        /// A row of moments for each gesture.
        static string Gestures()
        {
            var kinds = new[] { (Gesture.Bow, Role.Villager, 0), (Gesture.Give, Role.Queen, 0), (Gesture.Take, Role.King, 0), (Gesture.Feed, Role.King, 0), (Gesture.Clap, Role.Peasant, 0), (Gesture.Talk, Role.Villager, 1), (Gesture.Hammer, Role.Worker, 0), (Gesture.Sweep, Role.Villager, 2), (Gesture.Stir, Role.Worker, 4), (Gesture.Chop, Role.Worker, 5),
                (Gesture.Carry, Role.Worker, 1), (Gesture.Weep, Role.Peasant, 4), (Gesture.Pray, Role.Peasant, 5), (Gesture.Homage, Role.Peasant, 1), (Gesture.Cower, Role.Villager, 3), (Gesture.WarmHands, Role.Peasant, 3), (Gesture.CrossArms, Role.Worker, 3), (Gesture.Sow, Role.Peasant, 5), (Gesture.Fork, Role.Worker, 2), (Gesture.Tend, Role.Healer, 0) };
            return Render("Temp/ptk_town_gestures.jpg", kinds.Length * 8, 8, 34, (i, put, eye, palette) =>
            {
                var (gesture, role, man) = kinds[i / 8];
                var figure = Person(put, palette, role, man, 135);
                figure.Hold(gesture == Gesture.Hammer ? Held.Hammer : gesture == Gesture.Sweep ? Held.Broom : gesture == Gesture.Stir ? Held.Ladle : gesture == Gesture.Chop ? Held.Axe : gesture == Gesture.Carry ? Held.Sack : gesture == Gesture.Fork ? Held.Pitchfork : gesture == Gesture.Feed || gesture == Gesture.Give ? Held.Bottle : Held.None);
                for (float t = 0; t < 1; t += Dt) figure.Rehearse(Dt);
                figure.Play(gesture);
                for (float t = 0; t < Figure.Length(gesture) * (i % 8 + 0.5f) / 8; t += Dt) figure.Rehearse(Dt);
                Aim(eye, Vector3.up * 0.9f, 3.9f, 0.4f);
            });
        }

        /// What is carried while walking.
        static string Things() => Render("Temp/ptk_town_things.jpg", 26, 8, 34, (i, put, eye, palette) =>
        {
            var what = (Held)(1 + i / 2);
            var figure = Person(put, palette, i % 4 < 2 ? Role.Peasant : Role.Worker, i / 2, i % 2 == 0 ? 140 : 95);
            figure.Hold(what);
            for (float t = 0; t < 2 + i * 0.13f; t += Dt) { if (i % 2 == 1) figure.transform.position += figure.transform.forward * (1.2f * Dt); figure.Rehearse(Dt); }
            Aim(eye, figure.transform.position + Vector3.up * 0.9f, 3.7f, 0.3f);
        });

        static string Bed() => Render("Temp/ptk_town_bed.jpg", 12, 4, 40, (i, put, eye, palette) =>
        {
            if (i >= 9)
            {
                var mesh = i == 9 ? TownBuilder.Chest() : i == 10 ? TownBuilder.Cauldron() : TownBuilder.Block();
                var go = put("Prop");
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                go.AddComponent<MeshRenderer>().sharedMaterial = palette[0];
                go.transform.rotation = Quaternion.Euler(0, 200, 0);
                Aim(eye, Vector3.up * (i == 10 ? 0.7f : 0.4f), i == 10 ? 3 : 2, 0.7f);
                return;
            }
            var bed = put("Bed").AddComponent<Sickbed>();
            bed.Build(palette);
            var state = i < 4 ? Sickbed.State.Sick : i < 6 ? Sickbed.State.Drinks : Sickbed.State.Well;
            bed.Rehearse(state, i, i == 8);
            Vector3 head = bed.Head;
            Vector3[] from = { new Vector3(3, 2.6f, 6), new Vector3(-4.5f, 1.8f, 3.6f), new Vector3(0.3f, 1.5f, 2.6f), new Vector3(-0.6f, 1.5f, 1.4f), new Vector3(0.2f, 1.3f, 1.9f), new Vector3(1.2f, 1.2f, 1.2f), new Vector3(0.4f, 1.4f, 2.6f), new Vector3(1.8f, 1.5f, 1.6f), new Vector3(0, 1.4f, 2.8f) };
            eye.transform.position = from[i];
            eye.transform.LookAt(i < 2 ? new Vector3(0, 1.1f, 0) : i < 3 ? new Vector3(0, 0.6f, 0) : head);
            if (i != 2) return;
            var king = Person(put, palette, Role.King, 0, 0);
            king.transform.position = bed.Kneel;
            king.transform.rotation = Quaternion.LookRotation(Walker.Flat(head - bed.Kneel));
            king.Hold(Held.Bottle);
            for (float t = 0; t < 0.6f; t += Dt) king.Rehearse(Dt);
            king.LookAt(head);
            king.Play(Gesture.Feed);
            for (float t = 0; t < 2.1f; t += Dt) king.Rehearse(Dt);
            bed.Rehearse(Sickbed.State.Drinks, 1, false);
            eye.transform.position = new Vector3(1.1f, 1.7f, 2.5f);
            eye.transform.LookAt(new Vector3(-0.6f, 0.75f, 0.5f));
        });

        /// Each kind: stands, walks (twice), eats, rests, runs.
        static string Animals()
        {
            const int kinds = 7;
            int[] what = { 0, 1, 1, 2, 3, 4, 5, 0 };
            return Render("Temp/ptk_town_animals.jpg", kinds * 8, 8, 34, (i, put, eye, palette) =>
            {
                var kind = (Beast)(i / 8);
                var go = put(kind.ToString());
                var animal = go.AddComponent<Animal>();
                animal.Setup(kind, i % 8 == 7 ? 1 : i % 8 / 3, 3);
                animal.Build(palette[0]);
                go.transform.rotation = Quaternion.Euler(0, i % 8 == 0 ? 150 : i % 8 == 7 ? 35 : 100, 0);
                for (float t = 0; t < 3 + i % 8 * 0.19f; t += Dt) animal.Rehearse(Dt, what[i % 8]);
                var frame = AnimalBody.Frame(kind);
                float size = frame.head.y + frame.head.z;
                Aim(eye, Vector3.up * frame.middle * 0.85f, size * 1.75f + 0.25f, size * 0.25f);
            });
        }

        static Figure Person(Func<string, GameObject> put, Material[] palette, Role role, int man, float turn)
        {
            TownThings.Glow = palette[1];
            var go = put(role.ToString());
            var figure = go.AddComponent<Figure>();
            figure.Setup(role, Duty.Shield, man);
            figure.Build(palette);
            go.transform.rotation = Quaternion.Euler(0, turn, 0);
            return figure;
        }

        static void Aim(Camera eye, Vector3 at, float far, float up) { eye.transform.position = at + new Vector3(0, up, -far); eye.transform.LookAt(at); }

        static string Render(string file, int count, int columns, float angle, Action<int, Func<string, GameObject>, Camera, Material[]> stage)
        {
            var scene = EditorSceneManager.NewPreviewScene();
            var target = new RenderTexture(W, H, 24);
            int rows = (count + columns - 1) / columns;
            var sheet = new Texture2D(W * columns, H * rows, TextureFormat.RGB24, false);
            var before = new Dictionary<string, Mesh>(Figure.Meshes);
            var glow = TownThings.Glow;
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
                    sheet.ReadPixels(new Rect(0, 0, W, H), i % columns * W, (rows - 1 - i / columns) * H);
                    RenderTexture.active = null;
                    foreach (var go in made) if (go != null) Object.DestroyImmediate(go);
                    made.Clear();
                }
                sheet.Apply();
                File.WriteAllBytes(file, sheet.EncodeToJPG(88));
                string most = "";
                int points = 0;
                foreach (var mesh in Figure.Meshes) if (mesh.Value != null && mesh.Value.vertexCount > points) { points = mesh.Value.vertexCount; most = mesh.Key; }
                return "saved " + file + ", most points: " + most + " " + points;
            }
            finally
            {
                ShaderUtil.allowAsyncCompilation = async;
                Unsupported.SetRenderSettingsUseFogNoDirty(fog);
                RenderTexture.active = null;
                EditorSceneManager.ClosePreviewScene(scene);
                foreach (var mesh in Figure.Meshes.Values) if (mesh != null) Object.DestroyImmediate(mesh);
                Figure.Meshes.Clear();
                foreach (var pair in before) Figure.Meshes[pair.Key] = pair.Value;
                TownThings.Glow = glow;
                foreach (var one in palette) Object.DestroyImmediate(one);
                Object.DestroyImmediate(texture);
                Object.DestroyImmediate(target);
                Object.DestroyImmediate(sheet);
            }
        }
    }
}
