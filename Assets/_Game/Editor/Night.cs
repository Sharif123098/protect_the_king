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
        static readonly Color Fog = new Color(0.052f, 0.065f, 0.087f);
        public const float LampBoost = 1.35f;
        const float Moon = 0.2f, Lantern = 1.9f, LanternReach = 9;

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
            RenderSettings.ambientSkyColor = new Color(0.064f, 0.081f, 0.117f);
            RenderSettings.ambientEquatorColor = new Color(0.045f, 0.056f, 0.078f);
            RenderSettings.ambientGroundColor = new Color(0.021f, 0.025f, 0.033f);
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
            var player = GameObject.FindWithTag("Player");
            var lantern = player == null ? null : player.GetComponentsInChildren<Light>(true).FirstOrDefault();
            if (lantern != null) { lantern.intensity = Lantern; lantern.range = LanternReach; }
            return "night: moon " + (moon != null) + ", weather " + (weather != null) + ", lamps " + (lamps != null) + ", lantern " + (lantern != null);
        }
    }
}
