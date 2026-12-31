using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace ProtectTheKing
{
    /// What the player has chosen for his phone, and the care that it runs smoothly: when the pictures come too slowly it paints fewer dots,
    /// and when that is not enough it settles for an even 30 pictures a second.
    public sealed class Phone : MonoBehaviour
    {
        public enum Look { Auto, Low, Medium, High }

        /// How fast the view turns under the thumb, 1 = normal. How much help he gets with aiming, 0 or 1.
        public static float Feeling { get; private set; } = 1;
        public static float Help { get; private set; } = 1;
        public static Look Picture { get; private set; }
        public static bool Sound { get; private set; } = true;

        /// The menu shows errors; to be switched off for the shop.
        internal const bool TestVersion = true;
        const float Beat = 2; // seconds over which the pictures are counted
        const int Least = 480; // rows of dots
        int rows, most, strength;
        float since, spent, really = 60;
        int frames, slow, quick;
        UniversalRenderPipelineAsset painter;
        float usual;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Begin()
        {
            Feeling = PlayerPrefs.GetFloat("ptk.feeling", 1);
            Help = PlayerPrefs.GetFloat("ptk.help", 1);
            Picture = (Look)PlayerPrefs.GetInt("ptk.picture", 0);
            Sound = PlayerPrefs.GetInt("ptk.sound", 1) == 1;
            AudioListener.volume = Sound ? 1 : 0;
            if (!Application.isMobilePlatform) return;
            if (Debug.isDebugBuild || TestVersion) Application.logMessageReceived += OnLog;
            var one = new GameObject("Phone").AddComponent<Phone>();
            DontDestroyOnLoad(one.gameObject);
        }

        static Phone instance;

        void Awake()
        {
            instance = this;
            QualitySettings.vSyncCount = 0;
            painter = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            if (painter != null) usual = painter.renderScale;
            Set();
        }

        void OnEnable() { UnityEngine.SceneManagement.SceneManager.sceneLoaded += OnScene; }
        void OnDisable() { UnityEngine.SceneManagement.SceneManager.sceneLoaded -= OnScene; }
        void OnScene(UnityEngine.SceneManagement.Scene scene, UnityEngine.SceneManagement.LoadSceneMode how) { Mow(strength); }

        void OnDestroy() { if (painter != null) painter.renderScale = usual; }

        /// Begins anew with what the player wants, or with what a phone like this can probably do.
        void Set()
        {
            strength = Picture != Look.Auto ? (int)Picture : SystemInfo.systemMemorySize < 3500 || SystemInfo.processorCount < 6 ? 1 : SystemInfo.systemMemorySize < 7000 ? 2 : 3;
            most = strength == 1 ? 540 : strength == 2 ? 720 : 960;
            Application.targetFrameRate = strength == 1 ? 30 : 60;
            NightLights.Most = strength == 1 ? 9 : strength == 2 ? 14 : 20;
            MistField.Share = strength == 1 ? 0.45f : strength == 2 ? 0.65f : 0.85f;
            Mow(strength);
            slow = quick = 0;
            Paint(most);
        }

        /// Grass has more corners than all the rest together, so a weak phone gets less of it. strength: 0 (nearly none) to 3.
        public static void Mow(int strength)
        {
            foreach (var land in Terrain.activeTerrains)
            {
                land.detailObjectDistance = strength == 0 ? 13 : strength == 1 ? 17 : strength == 2 ? 21 : 26;
                land.detailObjectDensity = strength == 0 ? 0.12f : strength == 1 ? 0.28f : strength == 2 ? 0.45f : 0.65f; // works where PhoneBuild.ThinGrass has allowed it
            }
        }

        void Paint(int to)
        {
            rows = Mathf.Clamp(to, Least, most);
            if (painter == null) return;
            float scale = Mathf.Clamp(rows / (float)Mathf.Min(Screen.width, Screen.height), 0.35f, 1);
            if (Mathf.Abs(painter.renderScale - scale) > 0.01f) painter.renderScale = scale;
        }

        void Update()
        {
            if (Time.timeScale == 0 || Time.unscaledDeltaTime > 0.25f) { since = Time.unscaledTime; spent = 0; frames = 0; return; } // a pause or loading says nothing
            spent += Time.unscaledDeltaTime;
            frames++;
            if (Time.unscaledTime < since + Beat) return;
            float ms = spent / Mathf.Max(1, frames) * 1000, goal = 1000f / Application.targetFrameRate;
            really = 1000 / Mathf.Max(1, ms);
            since = Time.unscaledTime; spent = 0; frames = 0;
            bool late = ms > goal * 1.2f, even = ms < goal * 1.05f;
            slow = late ? slow + 1 : 0;
            quick = even ? quick + 1 : 0;
            if (slow >= 2)
            {
                slow = 0;
                if (rows > Least) Paint(rows - (ms > goal * 1.6f ? 120 : 60));
                else if (Application.targetFrameRate > 30) { Application.targetFrameRate = 30; Paint(Mathf.Min(most, 600)); } // rather even than hasty
                else if (strength > 0) { strength = 0; Mow(0); NightLights.Most = 6; MistField.Share = 0.35f; } // the plainest that is still this game
            }
            else if (quick >= 12 && rows < most) { quick = 0; Paint(rows + 30); }
        }

        // ---- The menu

        public static void Feel(float by) { Feeling = Mathf.Clamp(Mathf.Round((Feeling + by) * 10) / 10, 0.4f, 2.5f); PlayerPrefs.SetFloat("ptk.feeling", Feeling); }
        public static void TurnHelp() { Help = Help > 0 ? 0 : 1; PlayerPrefs.SetFloat("ptk.help", Help); }
        public static void TurnSound() { Sound = !Sound; AudioListener.volume = Sound ? 1 : 0; PlayerPrefs.SetInt("ptk.sound", Sound ? 1 : 0); }
        public static void TurnPicture() { Picture = (Look)(((int)Picture + 1) % 4); PlayerPrefs.SetInt("ptk.picture", (int)Picture); if (instance != null) instance.Set(); }
        /// For the menu: how many rows of dots, and how many pictures a second there really were.
        public static string State => instance == null ? "" : instance.rows + " p, " + Mathf.RoundToInt(instance.really) + " fps";
        /// What went wrong so far, for the menu of the test version. Empty when all is well.
        public static string Trouble { get; private set; } = "";
        static int troubles;

        static void OnLog(string words, string where, LogType type)
        {
            if (type == LogType.Log || type == LogType.Warning) return;
            troubles++;
            if (troubles > 1) { if (troubles % 50 == 0) Trouble = troubles + "x, first: " + first; return; }
            int end = where.IndexOf('\n');
            first = words + "  " + (end > 0 ? where.Substring(0, end) : where);
            Trouble = first;
        }

        static string first = "";
    }

    /// A question with two or three cards on the screen. Whoever shows one fills this in; fingers find the cards through it.
    public static class Choices
    {
        public static bool Open;
        public static int Count;
        /// Where the cards are, in dots of the screen from the lower left corner.
        public static readonly Rect[] Cards = new Rect[10];
        public static System.Action<int> Choose;

        public static bool Tap(Vector2 at)
        {
            if (!Open) return false;
            for (int i = 0; i < Count; i++) if (Cards[i].Contains(at)) { Choose?.Invoke(i); return true; }
            return true;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void NewGame() { Open = false; Count = 0; Choose = null; }
    }
}
