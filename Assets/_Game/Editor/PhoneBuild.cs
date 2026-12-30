using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace ProtectTheKing.EditorTools
{
    /// Makes the APK. The project holds many gigabytes of bought assets the game does not use, and preparing them all for Android would take hours.
    /// So a small copy with only what the game needs is made beside it, and a second, invisible Unity builds the APK from that copy.
    /// This project and its settings stay as they are.
    public static class PhoneBuild
    {
        const string World = "Assets/_Game/Scenes/World.unity", Begin = "Assets/_Game/Scenes/Start.unity", Menu = "Assets/_Game/Scenes/Menu.unity";
        /// Short and without spaces, because the Android tools stumble over long paths.
        const string Copy = @"C:\ptk_phone";

        static string Apk => Path.GetFullPath("Builds/ProtectTheKing.apk");

        [MenuItem("Tools/Protect the King/Build Phone APK")]
        static void FromMenu()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Android, BuildTarget.Android) && !Directory.Exists(EditorApplication.applicationContentsPath + "/PlaybackEngines/AndroidPlayer"))
            {
                EditorUtility.DisplayDialog("Phone", "Add 'Android Build Support' to this Unity version in Unity Hub first.", "OK");
                return;
            }
            Debug.Log(Sync());
            Launch();
            EditorUtility.DisplayDialog("Phone", "The APK is being built in the background. This takes several minutes. It will lie here:\n" + Apk + "\n\nThe log: " + Copy + "\\build.log", "OK");
        }

        static void Launch()
        {
            // The Android tools cannot work in a temporary folder with blanks or tildes in its name.
            Directory.CreateDirectory(Copy + @"\tmp");
            var how = new System.Diagnostics.ProcessStartInfo(EditorApplication.applicationPath, Orders) { UseShellExecute = false };
            how.EnvironmentVariables["TEMP"] = how.EnvironmentVariables["TMP"] = Copy + @"\tmp";
            System.Diagnostics.Process.Start(how);
        }

        static string Orders => "-batchmode -quit -projectPath \"" + Copy + "\" -buildTarget Android -executeMethod ProtectTheKing.EditorTools.PhoneBuild.Make -logFile \"" + Copy + "\\build.log\" -ptkApk \"" + Apk + "\"";

        /// Brings the small copy up to date: only what the three scenes need, and all of the game's own code.
        [BridgeCommand("phonesync")]
        public static string Sync()
        {
            if (!File.Exists(Begin)) MakeStart();
            var wanted = new HashSet<string>(AssetDatabase.GetDependencies(new[] { World, Begin, Menu }.Concat(AssetDatabase.FindAssets("", new[] { "Assets/_Game/Resources" }).Select(AssetDatabase.GUIDToAssetPath)).Distinct().ToArray(), true).Where(p => p.StartsWith("Assets/")), StringComparer.OrdinalIgnoreCase);
            foreach (var p in AssetDatabase.GetAllAssetPaths())
                if (File.Exists(p) && (p.StartsWith("Assets/_Game/Scripts/") || p.StartsWith("Assets/_Game/Editor/") || p.StartsWith("Assets/_Game/Shaders/") || p.StartsWith("Assets/_Game/Plugins/") || p.StartsWith("Assets/_Game/Icon/") || p.StartsWith("Assets/Settings/") || p == "Assets/PlayerMovement.cs"
                    || (p.EndsWith(".hlsl") || p.EndsWith(".cginc") || p.EndsWith(".shadersubgraph")) && wanted.Any(w => w.Split('/')[1] == p.Split('/')[1]))) wanted.Add(p);
            int copied = 0;
            long size = 0;
            var there = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            void Bring(string from, string to)
            {
                there.Add(Path.GetFullPath(to));
                var a = new FileInfo(from);
                var b = new FileInfo(to);
                size += a.Length;
                if (b.Exists && b.Length == a.Length && b.LastWriteTimeUtc == a.LastWriteTimeUtc) return;
                Directory.CreateDirectory(b.DirectoryName);
                a.CopyTo(to, true);
                copied++;
            }
            foreach (var p in wanted)
            {
                Bring(p, Path.Combine(Copy, p));
                if (File.Exists(p + ".meta")) Bring(p + ".meta", Path.Combine(Copy, p + ".meta"));
            }
            Bring("Assets/_Game/Editor/PhoneImport.txt", Path.Combine(Copy, "Assets/Phone/Editor/PhoneImport.cs"));
            foreach (var p in Directory.GetFiles("ProjectSettings"))
            {
                string to = Path.Combine(Copy, p), name = Path.GetFileName(p);
                if (name == "ProjectSettings.asset")
                {
                    // Old input only (Android cannot have both), and nothing of the high definition pipeline.
                    Put(to, Regex.Replace(File.ReadAllText(p), "activeInputHandler: \\d", "activeInputHandler: 0"));
                    there.Add(Path.GetFullPath(to));
                }
                else if (name == "GraphicsSettings.asset") { Put(to, Regex.Replace(File.ReadAllText(p), ".*HighDefinition.*\\r?\\n", "")); there.Add(Path.GetFullPath(to)); }
                else if (name == "EditorBuildSettings.asset") { }
                else Bring(p, to);
            }
            var unwanted = new[] { "high-definition", "visualscripting", "collab-proxy", "multiplayer", "ide.", "terrain-tools", "test-framework", "timeline", "inputsystem" };
            var lines = File.ReadAllLines("Packages/manifest.json").Where(l => !unwanted.Any(l.Contains)).ToArray();
            Put(Path.Combine(Copy, "Packages/manifest.json"), string.Join("\n", lines));
            // What the game no longer uses goes from the copy. Only files that this method itself has put there.
            int gone = 0;
            foreach (var f in Directory.GetFiles(Path.Combine(Copy, "Assets"), "*", SearchOption.AllDirectories))
                if (!there.Contains(Path.GetFullPath(f)) && !f.EndsWith(".meta")) { File.Delete(f); if (File.Exists(f + ".meta")) File.Delete(f + ".meta"); gone++; }
            return wanted.Count + " files, " + size / 1048576 + " MB, copied " + copied + ", removed " + gone + "\n" + string.Join("\n", wanted.GroupBy(w => w.Split('/')[1]).Select(g => g.Key + " " + g.Count() + "  " + g.Sum(w => new FileInfo(w).Length) / 1048576 + " MB"));
        }

        static void Put(string to, string text)
        {
            if (File.Exists(to) && File.ReadAllText(to) == text) return;
            Directory.CreateDirectory(Path.GetDirectoryName(to));
            File.WriteAllText(to, text);
        }

        /// The game's three scenes come first in the list of the computer version. What else stands there stays, behind them.
        [BridgeCommand("scenelist")]
        public static string ListScenes()
        {
            var ours = new[] { Begin, Menu, World };
            foreach (var path in ours) if (!File.Exists(path)) return "ERROR missing " + path;
            EditorBuildSettings.scenes = ours.Select(p => new EditorBuildSettingsScene(p, true)).Concat(EditorBuildSettings.scenes.Where(s => !ours.Contains(s.path))).ToArray();
            AssetDatabase.SaveAssets();
            return string.Join(", ", EditorBuildSettings.scenes.Select(s => s.path + (s.enabled ? "" : " (off)")));
        }

        /// The first scene: nearly empty, so that it is there at once.
        [BridgeCommand("startscene")]
        public static string MakeStart()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            var eye = new GameObject("Camera", typeof(Camera)).GetComponent<Camera>();
            eye.clearFlags = CameraClearFlags.SolidColor;
            eye.backgroundColor = new Color(0.012f, 0.016f, 0.024f);
            eye.cullingMask = 0;
            var screen = new GameObject("Start Screen", typeof(StartScreen));
            EditorSceneManager.MoveGameObjectToScene(eye.gameObject, scene);
            EditorSceneManager.MoveGameObjectToScene(screen, scene);
            bool saved = EditorSceneManager.SaveScene(scene, Begin);
            EditorSceneManager.CloseScene(scene, true);
            return "saved " + saved;
        }

        // ---- In the copy

        /// Unity draws less grass on weak phones only where the sorts of grass allow it.
        internal static void ThinGrass(TerrainData land, bool allowed)
        {
            var sorts = land.detailPrototypes;
            foreach (var sort in sorts) sort.useDensityScaling = allowed;
            land.detailPrototypes = sorts;
        }

        /// Android wants its icon in several shapes: whole pictures, and a front that moves before a back.
        static void Icons(NamedBuildTarget phone)
        {
            Texture2D Load(string name) => AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_Game/Icon/" + name + ".png");
            Texture2D whole = Load("Icon"), back = Load("IconBack"), front = Load("IconFront");
            if (whole == null || back == null || front == null) { Debug.LogWarning("PTK no icon"); return; }
            foreach (var kind in PlayerSettings.GetSupportedIconKinds(phone))
            {
                var icons = PlayerSettings.GetPlatformIcons(phone, kind);
                foreach (var icon in icons) if (icon.maxLayerCount > 1) icon.SetTextures(back, front); else icon.SetTextures(whole);
                PlayerSettings.SetPlatformIcons(phone, kind, icons);
            }
        }

        /// Runs in the invisible Unity. Without a keystore the APK is signed with the common test key: good for one's own phone, not for a shop.
        public static void Make()
        {
            var args = Environment.GetCommandLineArgs();
            string apk = args[Array.IndexOf(args, "-ptkApk") + 1];
            var phone = NamedBuildTarget.Android;
            // The day and minute it was built: the menu of the test version shows it, and a phone takes it for newer than the last one.
            PlayerSettings.bundleVersion = System.DateTime.Now.ToString("d MMM HH:mm", System.Globalization.CultureInfo.InvariantCulture);
            PlayerSettings.Android.bundleVersionCode = int.Parse(System.DateTime.Now.ToString("yyMMddHH"));
            PlayerSettings.productName = "Protect the King";
            if (PlayerSettings.companyName == "DefaultCompany") PlayerSettings.companyName = "Protect the King";
            PlayerSettings.SetApplicationIdentifier(phone, "com.protecttheking.game");
            PlayerSettings.SetScriptingBackend(phone, ScriptingImplementation.IL2CPP);
            PlayerSettings.SetManagedStrippingLevel(phone, ManagedStrippingLevel.Low);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel26;
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[] { GraphicsDeviceType.Vulkan, GraphicsDeviceType.OpenGLES3 });
            PlayerSettings.colorSpace = ColorSpace.Linear;
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
            PlayerSettings.allowedAutorotateToLandscapeLeft = PlayerSettings.allowedAutorotateToLandscapeRight = true;
            PlayerSettings.allowedAutorotateToPortrait = PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.Android.useCustomKeystore = false;
            PlayerSettings.stripEngineCode = true;
            PlayerSettings.gcIncremental = true;
            Icons(phone);
            foreach (var id in AssetDatabase.FindAssets("t:TerrainData", new[] { "Assets/_Game" }))
            {
                var land = AssetDatabase.LoadAssetAtPath<TerrainData>(AssetDatabase.GUIDToAssetPath(id));
                ThinGrass(land, true);
                EditorUtility.SetDirty(land);
            }
            AssetDatabase.SaveAssets();
            EditorUserBuildSettings.buildAppBundle = false;
            Directory.CreateDirectory(Path.GetDirectoryName(apk));
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions { scenes = new[] { Begin, Menu, World }, locationPathName = apk, target = BuildTarget.Android, options = BuildOptions.CompressWithLz4HC });
            var sum = report.summary;
            Debug.Log("PTK BUILD " + sum.result + ", " + sum.totalSize / 1048576 + " MB, " + sum.totalTime + ", errors " + sum.totalErrors);
            EditorApplication.Exit(sum.result == BuildResult.Succeeded ? 0 : 1);
        }
    }
}
