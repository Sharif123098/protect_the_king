#if UNITY_ANDROID
using System.IO;
using System.Text.RegularExpressions;
using UnityEditor.Android;
using UnityEngine;

namespace ProtectTheKing.EditorTools
{
    /// Puts Google's library for reward films into the APK: Unity writes a Gradle project, and this adds what our own bridge (Plugins/Android/RewardFilms.java) needs.
    /// Gradle fetches the library from Google by itself while it builds.
    class PhoneFilms : IPostGenerateGradleAndroidProject
    {
        /// Fits AGP 9 and SDK 36 of this Unity and needs Android 6 or later. From 25 on read the notes of Google first: they may ask for a newer Kotlin.
        const string Library = "com.google.android.gms:play-services-ads:24.5.0";
        const string Mark = "// Reward films";

        public int callbackOrder => 50;

        /// path: the folder unityLibrary.
        public void OnPostGenerateGradleAndroidProject(string path)
        {
            string gradle = Path.Combine(path, "build.gradle"), text = File.ReadAllText(gradle);
            if (!text.Contains(Mark))
            {
                text = new Regex(@"^dependencies\s*\{", RegexOptions.Multiline).Replace(text, "dependencies {\n    implementation '" + Library + "' " + Mark, 1);
                if (!text.Contains(Mark)) throw new UnityEditor.Build.BuildFailedException("PTK no place for the film library in " + gradle);
                File.WriteAllText(gradle, text);
            }

            string manifest = Path.Combine(path, "src/main/AndroidManifest.xml"), words = File.ReadAllText(manifest);
            if (!words.Contains("com.google.android.gms.ads.APPLICATION_ID"))
            {
                words = new Regex(@"(<application\b[^>]*>)").Replace(words, "$1\n    <meta-data android:name=\"com.google.android.gms.ads.APPLICATION_ID\" android:value=\"" + Films.AppId + "\" />", 1);
                foreach (var may in new[] { "android.permission.INTERNET", "android.permission.ACCESS_NETWORK_STATE", "com.google.android.gms.permission.AD_ID" })
                    if (!words.Contains(may)) words = new Regex(@"(<manifest\b[^>]*>)").Replace(words, "$1\n  <uses-permission android:name=\"" + may + "\" />", 1);
                if (!words.Contains("APPLICATION_ID")) throw new UnityEditor.Build.BuildFailedException("PTK no place for the film id in " + manifest);
                File.WriteAllText(manifest, words);
            }

            // Our class is only called by its name from C#, so nobody may shorten it or throw it away.
            string rules = Path.Combine(path, "proguard-unity.txt");
            if (File.Exists(rules) && !File.ReadAllText(rules).Contains("com.protecttheking.ads")) File.AppendAllText(rules, "\n-keep class com.protecttheking.ads.** { *; }\n");

            string settings = Path.Combine(path, "../gradle.properties"), all = File.ReadAllText(settings);
            if (!all.Contains("android.useAndroidX")) File.AppendAllText(settings, "\nandroid.useAndroidX=true\n");
            Debug.Log("PTK films: " + Library + " is in the build");
        }
    }
}
#endif
