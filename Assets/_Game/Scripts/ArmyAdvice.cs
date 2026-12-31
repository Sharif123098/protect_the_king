using UnityEngine;
using UnityEngine.UI;

namespace ProtectTheKing
{
    /// After hard losses, and only then, the player is told that he can make his escort stronger, with the way to it right beside: on the screens at the end, in the menu, and once in a while on the road when a fight is over.
    static class ArmyAdvice
    {
        const string Key = "ptk.advice"; // men lost, and 1 when the night was lost: until he has looked at his escort

        static bool straight; // the menu opens the designer at once
        static float saidAt, downAt;
        static int downs, saidOn = -1;
        static bool fought;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void NewGame()
        {
            straight = fought = false; downs = 0; saidOn = -1; saidAt = -999;
            Journey.Ended -= OnEnded; Journey.Ended += OnEnded;
            Guard.StruckDown -= OnDown; Guard.StruckDown += OnDown;
        }

        static void OnDown(Guard man) { downs++; fought = true; downAt = Time.time; }

        static void OnEnded(Outcome how)
        {
            int lost = Purse.LostMen + (how == Outcome.Lost ? Guard.Fallen.Count : 0);
            fought = false;
            downs = 0;
            if (how == Outcome.Lost || lost > 1) PlayerPrefs.SetString(Key, lost + "|" + (how == Outcome.Lost ? 1 : 0));
            else PlayerPrefs.DeleteKey(Key);
        }

        /// Men were lost, or everything.
        internal static bool Due(Outcome how) => how == Outcome.Lost || Journey.PayLost > 1;

        /// Called now and then on the road: when a fight that cost several men is over, one of the men says it. Once for each stretch.
        internal static void AfterFight()
        {
            if (!fought || Time.time < downAt + 5 || Guard.Alarmed || Journey.Over || Story.Plays) return;
            fought = false;
            int many = downs;
            downs = 0;
            if (many < 3 || saidOn == Journey.Resting || Time.time < saidAt + 240 && saidAt > 0 || !Campaign.Travels) return;
            saidOn = Journey.Resting;
            saidAt = Time.time;
            AdventureScreen.Tell(many + " of your men went down. A stronger escort would have held: Design the escort, in the main menu.", 7);
        }

        /// What stands under the button in the menu.
        internal static string Under(string usual)
        {
            var parts = PlayerPrefs.GetString(Key, "").Split('|');
            if (parts.Length < 2 || !int.TryParse(parts[0], out int lost)) return usual;
            return lost > 0 ? lost + (lost == 1 ? " man" : " men") + " fell last time: make the escort stronger" : parts[1] == "1" ? "The last night was lost: make the escort stronger" : usual;
        }

        /// He has seen to his men.
        internal static void Heard() => PlayerPrefs.DeleteKey(Key);

        internal static void ToDesigner() 
        {
            straight = true;
            Choices.Open = false;
            if (Journey.Instance != null && Journey.Instance.Outcome == Outcome.Won) Journey.Instance.Go(Game.ToMenu); else Game.ToMenu();
        }

        internal static bool Straight() { bool was = straight; straight = false; return was; }
    }

    /// The button on the screen after a night that ended well but cost men.
    sealed class AdviceButton : MonoBehaviour
    {
        static AdviceButton one;
        Canvas canvas;
        UnityEngine.EventSystems.EventSystem events;
        CanvasGroup fade;
        float openAt = -1;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void NewGame() => one = null;

        /// A finger there means the button, not the next evening.
        internal static bool Under(Vector2 pixel) => one != null && one.openAt > 0 && one.canvas != null && RectTransformUtility.RectangleContainsScreenPoint(one.place, pixel);
        RectTransform place;

        void OnEnable() { one = this; Journey.Ended += OnEnded; }
        void OnDisable() => Journey.Ended -= OnEnded;

        void OnEnded(Outcome how) { if (how == Outcome.Won && ArmyAdvice.Due(how)) openAt = Time.unscaledTime + 3; }

        void Update()
        {
            if (openAt < 0 || Time.unscaledTime < openAt) return;
            if (canvas == null)
            {
                canvas = MenuKit.Layer("Advice", 46, transform, out var root);
                events = MenuKit.Events(transform);
                fade = canvas.gameObject.AddComponent<CanvasGroup>();
                fade.alpha = 0;
                int lost = Journey.PayLost;
                place = MenuKit.Button("Make the escort stronger", root, new Vector2(0.5f, 0), new Vector2(0, 28), new Vector2(520, 74), 24, ArmyAdvice.ToDesigner, TextAnchor.MiddleCenter).Dress(Worth.Usual, Crest.Shield, lost + " men stayed behind. Choose better men for the next errand").GetComponent<RectTransform>();
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
            }
            if (Journey.Instance != null && Journey.Instance.Leaving) { canvas.enabled = false; return; }
            fade.alpha = Mathf.MoveTowards(fade.alpha, 1, Time.unscaledDeltaTime * 2);
        }
    }
}
