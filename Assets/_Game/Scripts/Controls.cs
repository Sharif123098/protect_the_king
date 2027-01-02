using UnityEngine;

namespace ProtectTheKing
{
    /// Everything the commander can do with his hands and feet. On a computer these are keys, on a phone buttons on the glass.
    public enum Act { Strike, Guard, Use, Jump, Run, Sneak, Swap, Wheel, Order, Protect, Follow, KingWait, All, Faster, Slower, Confirm, Cancel, Help, One, Two, Three, Heal, Brew, Four, Five, Six, Seven, Eight, Plan, Slow }

    /// The one place where the game reads keys, mouse and touch. Everybody else asks here, so that the game plays the same on a phone.
    [DefaultExecutionOrder(-1000)]
    public sealed class Controls : MonoBehaviour
    {
        const int Acts = 30;

        /// Played on a phone or tablet. Tests may set it on a computer.
        public static bool Touch { get; set; }
        /// Set by the buttons on the glass: right and ahead, 0 to 1, and how far the view turns in this frame, in degrees.
        public static Vector2 PadMove, PadLook;
        static readonly bool[] pad = new bool[Acts], was = new bool[Acts], now = new bool[Acts];
        static readonly float[] byTest = new float[Acts];

        static readonly KeyCode[] keys = { KeyCode.Mouse0, KeyCode.Mouse1, KeyCode.E, KeyCode.Space, KeyCode.LeftShift, KeyCode.R, KeyCode.V, KeyCode.Q, KeyCode.F, KeyCode.G, KeyCode.H, KeyCode.X, KeyCode.T, KeyCode.W, KeyCode.S, KeyCode.Return, KeyCode.Escape, KeyCode.F1, KeyCode.Alpha1, KeyCode.Alpha2, KeyCode.Alpha3, KeyCode.C, KeyCode.B, KeyCode.Alpha4, KeyCode.Alpha5, KeyCode.Alpha6, KeyCode.Alpha7, KeyCode.Alpha8, KeyCode.M, KeyCode.Z },
            others = { 0, 0, 0, 0, 0, KeyCode.LeftControl, 0, 0, 0, 0, 0, 0, KeyCode.Alpha0, KeyCode.UpArrow, KeyCode.DownArrow, KeyCode.KeypadEnter, 0, 0, KeyCode.Keypad1, KeyCode.Keypad2, KeyCode.Keypad3, 0, 0, KeyCode.Keypad4, KeyCode.Keypad5, KeyCode.Keypad6, KeyCode.Keypad7, KeyCode.Keypad8, 0, 0 };
        static readonly string[] names = { "Left mouse", "Right mouse", "E", "Space", "Shift", "R", "V", "Q", "F", "G", "H", "X", "T", "W", "S", "Enter", "Esc", "F1", "1", "2", "3", "C", "B", "4", "5", "6", "7", "8", "M", "Z" };

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Begin()
        {
            Touch = Application.isMobilePlatform;
#if UNITY_EDITOR
            Touch |= UnityEditor.SessionState.GetBool("ptk.touch", false); // Tools > Protect the King > Play with Touch Buttons
#endif
            PadMove = PadLook = Vector2.zero;
            for (int i = 0; i < Acts; i++) { pad[i] = was[i] = now[i] = false; byTest[i] = 0; }
            Input.simulateMouseWithTouches = false;
            var hands = new GameObject("Controls").AddComponent<Controls>();
            DontDestroyOnLoad(hands.gameObject);
        }

        void Update()
        {
            for (int i = 0; i < Acts; i++)
            {
                was[i] = now[i];
                now[i] = pad[i] || byTest[i] > Time.unscaledTime || !(Touch && i < 2) && Input.GetKey(keys[i]) || others[i] != 0 && Input.GetKey(others[i]);
            }
        }

        // ---- Asking

        public static bool Held(Act what) => now[(int)what];
        /// Begun in this frame.
        public static bool Down(Act what) => now[(int)what] && !was[(int)what];
        /// Let go in this frame.
        public static bool Up(Act what) => !now[(int)what] && was[(int)what];

        /// Right and ahead, at most 1 long.
        public static Vector2 Move => Vector2.ClampMagnitude(new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical")) + PadMove, 1);
        /// How far the view turns in this frame: right and up, in the measure of the mouse.
        // On glass every finger also counts as a mouse, the one on the walking stick too: there only PadLook turns the view.
        public static Vector2 Look => Touch ? PadLook : new Vector2(Input.GetAxis("Mouse X"), Input.GetAxis("Mouse Y")) * Phone.Feeling + PadLook;

        /// How a key is called on the screen: "E: climb on" on a computer, "Climb on" on a phone, where the button itself lights up.
        public static string Tell(Act what, string words) => Touch ? char.ToUpper(words[0]) + words.Substring(1) : names[(int)what] + ": " + words;
        public static string TellHold(Act what, string words) => Touch ? "Hold to " + words : "Hold " + names[(int)what] + " to " + words;

        // ---- Telling

        /// The buttons on the glass call this before anybody asks.
        public static void Press(Act what, bool on) => pad[(int)what] = on;
        /// Holds a button for some seconds, for tests.
        public static void Hold(Act what, float seconds) => byTest[(int)what] = Time.unscaledTime + seconds;
    }

    /// What the commander could do right here. Whoever offers something calls Offer in every frame in which it holds; the screen shows it and the use button lights up.
    public static class Prompts
    {
        static string words, wordsBefore;
        static float share, shareBefore, rankOf;
        static int frame;

        /// words: "E: open the chest" (from Controls.Tell or TellHold). share: 0 to 1 when it takes time, otherwise below zero. first: a higher one wins over others in the same frame.
        /// Returns true when this offer has the screen, so only then react to the key.
        public static bool Offer(string what, float done = -1, float first = 0)
        {
            Turn();
            if (words != null && words != what && first <= rankOf) return false;
            words = what; share = done; rankOf = first;
            return wordsBefore == null || wordsBefore == what;
        }

        static void Turn()
        {
            if (frame == Time.frameCount) return;
            bool next = frame == Time.frameCount - 1;
            wordsBefore = next ? words : null;
            shareBefore = next ? share : -1;
            words = null; share = -1; rankOf = float.MinValue;
            frame = Time.frameCount;
        }

        /// What was offered, as of the last full frame.
        public static string Words { get { Turn(); return wordsBefore; } }
        public static float Share { get { Turn(); return shareBefore; } }
    }
}
