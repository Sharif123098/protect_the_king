using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace ProtectTheKing.EditorTools
{
    /// Marks a static string-returning method that EditorBridge may run by name.
    [AttributeUsage(AttributeTargets.Method)]
    public sealed class BridgeCommandAttribute : Attribute
    {
        public readonly string Name;
        public BridgeCommandAttribute(string name) { Name = name; }
    }

    /// Lets the world tools be started from a local file (Temp/ptk_command.txt).
    /// Only methods marked with [BridgeCommand] can run. Editor only, never in builds.
    [InitializeOnLoad]
    static class EditorBridge
    {
        const string CommandFile = "Temp/ptk_command.txt";
        const string ResultFile = "Temp/ptk_result.txt";
        static double nextCheck;

        static EditorBridge()
        {
            File.WriteAllText("Temp/ptk_ready.txt", DateTime.Now.ToString("o"));
            EditorApplication.update += Tick;
        }

        static void Tick()
        {
            if (EditorApplication.timeSinceStartup < nextCheck) return;
            nextCheck = EditorApplication.timeSinceStartup + 0.5;
            if (File.Exists("Temp/ptk_stop.txt")) // ends a play that hangs
            {
                File.WriteAllText("Temp/ptk_stopped.txt", "test " + SessionState.GetBool("ptk_play_running", false) + ", playing " + EditorApplication.isPlaying + ", paused " + EditorApplication.isPaused);
                File.Delete("Temp/ptk_stop.txt");
                EditorApplication.isPlaying = false; // the test sees it, writes its log and lets the scripts be loaded again
                return;
            }
            if (EditorApplication.isCompiling || EditorApplication.isUpdating || EditorApplication.isPlayingOrWillChangePlaymode || !File.Exists(CommandFile)) return;

            string command = File.ReadAllText(CommandFile).Trim();
            File.Delete(CommandFile);
            string result;
            var watch = System.Diagnostics.Stopwatch.StartNew();
            try
            {
                if (command == "refresh")
                {
                    AssetDatabase.Refresh();
                    result = "refresh requested";
                }
                else
                {
                    var method = TypeCache.GetMethodsWithAttribute<BridgeCommandAttribute>().FirstOrDefault(m =>
                        ((BridgeCommandAttribute)Attribute.GetCustomAttribute(m, typeof(BridgeCommandAttribute))).Name == command);
                    result = method == null ? "ERROR unknown command: " + command : (string)method.Invoke(null, null);
                }
            }
            catch (Exception e)
            {
                result = "ERROR " + (e.InnerException ?? e);
            }
            File.WriteAllText(ResultFile, command + " (" + watch.ElapsedMilliseconds + " ms, compile failed: " +
                                          EditorUtility.scriptCompilationFailed + ")\n" + result);
        }
    }
}
