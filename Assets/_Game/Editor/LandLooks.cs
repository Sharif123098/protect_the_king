using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace ProtectTheKing.EditorTools
{
    /// Trees, rocks and walls of the packs are coloured from a palette and otherwise bare. Gives their materials the shader Land, which adds bark, leaves and stone.
    static class LandLooks
    {
        static readonly (string path, int kind)[] all =
        {
            ("Assets/EmaceArt/NecroPOLY Dark Corners/Materials/NecroPoly.mat", 0), ("Assets/EmaceArt/NecroPOLY Dark Corners/Materials/EA_Halloween_Texture.mat", 0),
            (Kit.Generated + "/Materials/NecroPoly.mat", 0), (Kit.Generated + "/Materials/EA_Halloween_Texture_Unlit.mat", 0), (Kit.Generated + "/Materials/Rock_Stone.mat", 1), (Kit.Generated + "/Materials/Wilds_Earth.mat", 4), (Kit.Generated + "/Materials/Wilds_Dark.mat", 2), (Kit.Generated + "/Materials/Wilds_Bone.mat", 3),
            (Kit.Generated + "/Materials/RoadLights_Bone.mat", 3), (Kit.Generated + "/Materials/Place_Bone.mat", 3), (Kit.Generated + "/Materials/Place_Ore.mat", 1), (Kit.Generated + "/Materials/LandB_Bone.mat", 3), (Kit.Generated + "/Materials/LandB_Charcoal.mat", 2)
        };

        /// Hands the shader Land to all of them. What they are is told in a property of URP's Lit that is otherwise free.
        public static string Dress(Texture2DArray tiles)
        {
            var shader = Shader.Find("ProtectTheKing/Land");
            if (shader == null) return "no shader Land; ";
            int done = 0;
            foreach (var (path, kind) in all)
            {
                var m = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (m == null) continue;
                m.shader = shader;
                m.SetTexture("_GroundLitter", tiles);
                m.SetFloat("_DetailAlbedoMapScale", kind); m.SetFloat("_DetailNormalMapScale", 1); m.SetFloat("_Cull", 2);
                m.enableInstancing = true;
                EditorUtility.SetDirty(m); AssetDatabase.SaveAssetIfDirty(m);
                done++;
            }
            return done + " materials dressed, ";
        }

        /// How the points of the room meshes lie on their stuffs.
        [BridgeCommand("roomlies")]
        public static string Lies()
        {
            var text = new StringBuilder();
            foreach (var guid in AssetDatabase.FindAssets("Mess t:Mesh", new[] { "Assets/_Game/Characters/Lodges" }))
            {
                var m = AssetDatabase.LoadAssetAtPath<Mesh>(AssetDatabase.GUIDToAssetPath(guid));
                var a = m.uv; var b = m.uv2;
                text.Append(m.name).Append(' ').Append(m.vertexCount).Append(" uv ").Append(a.Length).Append(" uv2 ").Append(b.Length);
                for (int i = 0; i < 6 && i < b.Length; i++) { int k = i * 397 % b.Length; text.Append(" | ").Append(b[k].ToString("F2")).Append(" stuff ").Append((a[k].x * 16 % 1).ToString("F3")); }
                text.Append('\n');
            }
            return text.ToString();
        }

        /// What Unity has to say against the shaders of the game. A broken one is quietly replaced by its fallback.
        [BridgeCommand("shaders")]
        public static string Check()
        {
            var text = new StringBuilder();
            foreach (var guid in AssetDatabase.FindAssets("t:Shader", new[] { "Assets/_Game/Shaders" }))
            {
                var s = AssetDatabase.LoadAssetAtPath<Shader>(AssetDatabase.GUIDToAssetPath(guid));
                foreach (var m in ShaderUtil.GetShaderMessages(s)) if (m.severity == UnityEditor.Rendering.ShaderCompilerMessageSeverity.Error || !m.message.Contains("implicit truncation")) text.Append(s.name).Append(": ").Append(m.severity).Append(' ').Append(m.message).Append(" (").Append(System.IO.Path.GetFileName(m.file)).Append(' ').Append(m.line).Append(", ").Append(m.platform).Append(")\n");
            }
            return text.Length == 0 ? "all shaders fine" : text.ToString();
        }

        /// Compiles all own shaders the way phones need them. The editor itself only shows what fails on this PC.
        [BridgeCommand("phoneshaders")]
        static string PhoneShaders()
        {
            var text = new StringBuilder(); int good = 0, bad = 0, odd = 0;
            var sets = new[] { new string[0], new[] { "_CLUSTER_LIGHT_LOOP" }, new[] { "_CLUSTER_LIGHT_LOOP", "INSTANCING_ON" }, new[] { "_CLUSTER_LIGHT_LOOP", "_EMISSION" } };
            foreach (var guid in AssetDatabase.FindAssets("t:Shader", new[] { "Assets/_Game" }))
            {
                var shader = AssetDatabase.LoadAssetAtPath<Shader>(AssetDatabase.GUIDToAssetPath(guid));
                var sub = ShaderUtil.GetShaderData(shader).GetSubshader(0);
                for (int p = 0; p < sub.PassCount; p++)
                {
                    var pass = sub.GetPass(p);
                    if (string.IsNullOrEmpty(pass.SourceCode)) continue;
                    foreach (var platform in new[] { UnityEditor.Rendering.ShaderCompilerPlatform.Vulkan, UnityEditor.Rendering.ShaderCompilerPlatform.GLES3x })
                        foreach (var words in sets)
                            foreach (var type in new[] { UnityEditor.Rendering.ShaderType.Vertex }) // for phones both halves are compiled together
                            {
                                var made = pass.CompileVariant(type, words, platform, BuildTarget.Android);
                                var wrong = made.Messages.Where(m => m.severity == UnityEditor.Rendering.ShaderCompilerMessageSeverity.Error && !m.message.Contains("top-level params")) /* that one comes from asking this way, not from the shader */.ToArray();
                                if (wrong.Length == 0) { good++; if (!made.Success) odd++; continue; }
                                bad++;
                                if (bad < 12) text.Append('\n').Append(shader.name).Append(' ').Append(pass.Name).Append(' ').Append(platform).Append(' ').Append(type).Append(" [").Append(string.Join(" ", words)).Append("] ").Append(wrong[0].message + " line " + wrong[0].line);
                            }
                }
            }
            return good + " fine, " + bad + " failed, " + odd + " without a result but also without an error" + text;
        }

        /// Which materials the open world is drawn with, and on what.
        [BridgeCommand("landlist")]
        public static string List()
        {
            var by = new Dictionary<Material, (int count, HashSet<string> names)>();
            void Note(Renderer r)
            {
                foreach (var m in r.sharedMaterials)
                {
                    if (m == null) continue;
                    if (!by.TryGetValue(m, out var e)) by[m] = e = (0, new HashSet<string>());
                    e.names.Add(r.TryGetComponent<MeshFilter>(out var f) && f.sharedMesh != null ? f.sharedMesh.name : r.name);
                    by[m] = (e.count + 1, e.names);
                }
            }
            foreach (var r in Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Include, FindObjectsSortMode.None)) Note(r);
            var text = new StringBuilder();
            foreach (var forest in Object.FindObjectsByType<ForestRenderer>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                var models = new SerializedObject(forest).FindProperty("models");
                for (int i = 0; i < models.arraySize; i++)
                    if (models.GetArrayElementAtIndex(i).objectReferenceValue is GameObject g)
                    {
                        var r = g.GetComponent<LODGroup>().GetLODs()[0].renderers[0];
                        text.Append("tree ").Append(g.name).Append(": ").Append(r.GetComponent<MeshFilter>().sharedMesh.vertexCount).Append(" points, ").Append(string.Join(" + ", r.sharedMaterials.Select(m => m.name + " [" + m.shader.name + "]"))).Append('\n');
                    }
            }
            foreach (var e in by.OrderByDescending(e => e.Value.count)) text.Append(e.Value.count).Append(' ').Append(e.Key.name).Append(" [").Append(e.Key.shader.name).Append("] ").Append(AssetDatabase.GetAssetPath(e.Key)).Append(": ").Append(string.Join(", ", e.Value.names.Take(7))).Append('\n');
            return text.ToString();
        }
    }
}
