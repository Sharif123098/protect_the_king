using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace ProtectTheKing.EditorTools
{
    /// Takes a small picture of each kind of man for the army designer. The menu shows those who do not serve yet as black shapes.
    static class MenuFaces
    {
        const int W = 176, H = 244, Columns = 5;
        const float Dt = 1 / 60f;

        /// All pictures lie in one texture, which is saved in the folder.
        internal static Sprite[] Take(string folder, Material[] palette)
        {
            var scene = EditorSceneManager.NewPreviewScene();
            var target = new RenderTexture(W * 2, H * 2, 24);
            int rows = (ArmyPlan.Kinds + Columns - 1) / Columns;
            var sheet = new Texture2D(W * Columns, H * rows, TextureFormat.RGBA32, false) { name = "Faces", wrapMode = TextureWrapMode.Clamp };
            sheet.SetPixels32(new Color32[sheet.width * sheet.height]);
            var shot = new Texture2D(W * 2, H * 2, TextureFormat.RGBA32, false);
            bool fog = RenderSettings.fog, async = ShaderUtil.allowAsyncCompilation;
            ShaderUtil.allowAsyncCompilation = false;
            Unsupported.SetRenderSettingsUseFogNoDirty(false);
            try
            {
                GameObject Put(string name) { var go = new GameObject(name); EditorSceneManager.MoveGameObjectToScene(go, scene); return go; }
                var eye = Put("Eye").AddComponent<Camera>();
                eye.scene = scene; eye.enabled = false; eye.targetTexture = target; eye.nearClipPlane = 0.05f; eye.farClipPlane = 60;
                eye.clearFlags = CameraClearFlags.SolidColor;
                eye.GetUniversalAdditionalCameraData().renderPostProcessing = false;
                foreach (var (turn, strong) in new[] { (Quaternion.Euler(38, 30, 0), 2.1f), (Quaternion.Euler(20, -70, 0), 1.1f) })
                {
                    var light = Put("Light").AddComponent<Light>();
                    light.type = LightType.Directional; light.intensity = strong; light.transform.rotation = turn;
                }
                Color32[] Shoot(Color behind)
                {
                    eye.backgroundColor = behind;
                    eye.Render();
                    RenderTexture.active = target;
                    shot.ReadPixels(new Rect(0, 0, W * 2, H * 2), 0, 0);
                    RenderTexture.active = null;
                    return shot.GetPixels32();
                }
                for (int i = 0, number = 0; i < ArmyPlan.Kinds; number += ArmyPlan.Most[i++])
                {
                    var man = Pose((Duty)i, number, Put, palette, eye);
                    Color32[] dark = Shoot(Color.black), light = Shoot(Color.white);
                    Color32 none = dark[dark.Length - 1], full = light[light.Length - 1]; // a corner without anybody: what the haze of the world lays over the picture
                    float span = Mathf.Max(1, full.g - none.g);
                    for (int y = 0; y < H; y++)
                        for (int x = 0; x < W; x++)
                        {
                            // What shines through differs between the two; four dots make one.
                            float r = 0, g = 0, b = 0, a = 0;
                            for (int k = 0; k < 4; k++)
                            {
                                int at = (y * 2 + k / 2) * W * 2 + x * 2 + k % 2;
                                Color32 d = dark[at], l = light[at];
                                float through = Mathf.Clamp01((l.g - d.g) / span);
                                r += Mathf.Max(0, d.r - none.r * through); g += Mathf.Max(0, d.g - none.g * through); b += Mathf.Max(0, d.b - none.b * through);
                                a += 255 * (1 - through);
                            }
                            if (a < 12) continue;
                            float back = 255 / a;
                            sheet.SetPixel(i % Columns * W + x, i / Columns * H + y, new Color32((byte)Mathf.Min(255, r * back), (byte)Mathf.Min(255, g * back), (byte)Mathf.Min(255, b * back), (byte)(a / 4)));
                        }
                    Object.DestroyImmediate(man);
                }
                sheet.Apply();
                System.IO.File.WriteAllBytes("Temp/ptk_faces.png", sheet.EncodeToPNG());
                AssetDatabase.CreateAsset(sheet, folder + "/Faces.asset");
                var faces = new Sprite[ArmyPlan.Kinds];
                for (int i = 0; i < faces.Length; i++)
                {
                    faces[i] = Sprite.Create(sheet, new Rect(i % Columns * W, i / Columns * H, W, H), Vector2.one * 0.5f, 100, 0, SpriteMeshType.FullRect);
                    faces[i].name = ArmyPlan.KindOf((Duty)i);
                    AssetDatabase.AddObjectToAsset(faces[i], sheet);
                }
                return faces;
            }
            finally
            {
                ShaderUtil.allowAsyncCompilation = async;
                Unsupported.SetRenderSettingsUseFogNoDirty(fog);
                RenderTexture.active = null;
                EditorSceneManager.ClosePreviewScene(scene);
                Object.DestroyImmediate(target);
                Object.DestroyImmediate(shot);
            }
        }

        static GameObject Pose(Duty duty, int number, System.Func<string, GameObject> put, Material[] palette, Camera eye)
        {
            var man = put(duty.ToString());
            var figure = man.AddComponent<Figure>();
            figure.Setup(Role.Guard, duty, number);
            figure.Build(palette);
            man.transform.rotation = Quaternion.Euler(0, 162, 0);
            Horse horse = null;
            if (duty == Duty.Rider)
            {
                var child = put("Horse");
                child.transform.SetParent(man.transform, false);
                horse = child.AddComponent<Horse>();
                horse.Setup(number % 2, true);
                horse.Build(palette[0]);
                man.transform.rotation = Quaternion.Euler(0, 138, 0);
            }
            var dog = duty == Duty.Hound ? Hound.Make(man.transform, 1, palette[0]) : null;
            if (dog != null) dog.transform.localPosition = new Vector3(-0.44f, 0, 0.6f);
            for (float t = 0; t < 1.2f; t += Dt)
            {
                if (horse != null) { horse.Rehearse(Dt); figure.Sit(horse.Seat, true); }
                if (dog != null) dog.Rehearse(Dt, 3);
                figure.Rehearse(Dt);
            }
            bool whole = (int)duty >= ArmyPlan.FirstMore; // the new ones are known by their shape
            Vector3 at = Vector3.up * (horse != null ? 1.5f : whole ? 1.06f : 1.32f);
            eye.fieldOfView = 20;
            eye.transform.position = at + new Vector3(0, 0.25f, -(horse != null ? 8.6f : whole ? 6.6f : 3.6f));
            eye.transform.LookAt(at);
            return man;
        }
    }
}
