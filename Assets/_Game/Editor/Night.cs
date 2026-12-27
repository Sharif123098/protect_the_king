using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace ProtectTheKing.EditorTools
{
    /// How dark the night is. Only lamps, torches and fires show the way; without them there are just faint shapes.
    static class Night
    {
        static readonly Color Fog = new Color(0.031f, 0.039f, 0.053f);
        public const float LampBoost = 1.35f;
        const float Moon = 0.12f, Trace = 0.032f;

        [MenuItem("Tools/Protect the King/Darken the Night")]
        static void FromMenu()
        {
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) Debug.Log(Darken());
        }

        /// Gives an already built world the current night, in a second.
        [BridgeCommand("night")]
        public static string Darken()
        {
            if (EditorApplication.isPlaying) return "ERROR during play mode";
            var scene = SceneManager.GetActiveScene();
            if (scene.isDirty) return "ERROR unsaved changes in " + scene.name;
            string result = Apply();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            return result;
        }

        /// The caller saves the scene.
        public static string Apply()
        {
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.039f, 0.049f, 0.071f);
            RenderSettings.ambientEquatorColor = new Color(0.027f, 0.034f, 0.047f);
            RenderSettings.ambientGroundColor = new Color(0.013f, 0.015f, 0.02f);
            RenderSettings.reflectionIntensity = 0.04f;
            RenderSettings.fogColor = Fog;
            var moon = RenderSettings.sun;
            if (moon != null) moon.intensity = Moon;

            var weather = Object.FindFirstObjectByType<FogWeather>();
            if (weather != null)
            {
                var fields = new SerializedObject(weather);
                fields.FindProperty("colour").colorValue = Fog;
                fields.ApplyModifiedPropertiesWithoutUndo();
            }
            var lamps = Object.FindFirstObjectByType<NightLights>();
            if (lamps != null)
            {
                var fields = new SerializedObject(lamps);
                fields.FindProperty("boost").floatValue = LampBoost;
                fields.ApplyModifiedPropertiesWithoutUndo();
            }
            // The commander himself does not shine: the light is with his torchbearers and the lamps.
            var player = GameObject.FindWithTag("Player");
            var lantern = player == null ? null : player.GetComponentsInChildren<Light>(true).FirstOrDefault(l => l.name == "Lantern");
            bool had = lantern != null;
            if (had) Object.DestroyImmediate(lantern.gameObject);
            // Neither his blade nor the men shine more than the night around them.
            foreach (var one in Resources.FindObjectsOfTypeAll<Material>())
            {
                if (one.shader != null && one.shader.name == "ProtectTheKing/Sword") one.SetFloat("_Trace", Trace);
                else if (one.name == "Figure" && one.HasProperty("_EmissionColor")) one.SetColor("_EmissionColor", new Color(Trace, Trace, Trace));
                else continue;
                if (AssetDatabase.Contains(one)) { EditorUtility.SetDirty(one); AssetDatabase.SaveAssetIfDirty(one); }
            }
            return "night: moon " + (moon != null) + ", weather " + (weather != null) + ", lamps " + (lamps != null) + ", took away the commander's lantern " + had;
        }
    }
}
