using UnityEngine;
using UnityEngine.EventSystems;

namespace ProtectTheKing
{
    /// A man lies there and no healing potion is left: buy one, watch an ad for one, or leave him. The night stands still meanwhile.
    sealed class PotionScreen : MonoBehaviour
    {
        internal static PotionScreen Now { get; private set; }

        Guard man;
        System.Action refused;
        float openedAt;
        PlayerMovement stopped;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void NewGame() => Now = null;

        /// refused: he would rather not, just now.
        internal static void Ask(Guard man, System.Action refused = null)
        {
            if (Now != null || man == null || Journey.Over || Time.timeScale < 0.5f || Choices.Open) return;
            Now = new GameObject("Potion Screen").AddComponent<PotionScreen>();
            Now.man = man;
            Now.refused = refused;
            Now.Build();
        }

        void Build()
        {
            openedAt = Time.unscaledTime;
            Time.timeScale = 0;
            Choices.Open = true;
            Choices.Count = 0;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            stopped = FindFirstObjectByType<PlayerMovement>(); // or the mouse would turn his head
            if (stopped != null && !stopped.enabled) stopped = null;
            if (stopped != null) stopped.enabled = false;
            Films.Prepare();

            MenuKit.Layer("Potion", 47, transform, out var root);
            var events = MenuKit.Events(transform);
            var dark = MenuKit.Sheet("Dark", root.parent, new Color(0.008f, 0.01f, 0.014f, 0.6f));
            dark.raycastTarget = true;
            dark.transform.SetAsFirstSibling();
            bool pays = Purse.Coins >= Purse.PotionPrice;
            Vector2 middle = Vector2.one * 0.5f, top = new Vector2(0.5f, 1);
            var card = MenuKit.Board("Card", root, middle, Vector2.zero, new Vector2(640, pays ? 420 : 344)).transform;
            MenuKit.Label("Title", card, top, new Vector2(0, -20), new Vector2(600, 48), 34, TextAnchor.MiddleCenter, MenuKit.Bone, man.Title + (Lies ? " is struck down" : " is injured badly"), true);
            MenuKit.Label("Words", card, top, new Vector2(0, -72), new Vector2(580, 56), 19, TextAnchor.UpperCenter, MenuKit.Dim, "You have no healing potion left. " + (Lies ? "If he stays behind, the pay for this mission is smaller." : "He can hardly stand, and the next blow may be his last.") + "\nYour coins: " + Purse.Coins, false, true);
            float at = -146;
            MenuButton first = null;
            if (pays)
            {
                first = MenuKit.Button("Buy a potion for " + Purse.PotionPrice + " coins", card, top, new Vector2(0, at), new Vector2(560, 64), 24, Buy, TextAnchor.MiddleCenter).Dress(Worth.Usual, Crest.Flask);
                at -= 76;
            }
            FilmButton.Make(card, top, new Vector2(0, at), new Vector2(560, 84), 27, "WATCH AD - SAVE HIM", "a potion for him, and " + (Purse.PerFilm - Purse.PotionPrice) + " coins for you", "Save " + man.Title, Earned);
            at -= 96;
            var leave = MenuKit.Button(Lies ? "Leave him here" : "Not now", card, top, new Vector2(0, at), new Vector2(560, 58), 22, Leave, TextAnchor.MiddleCenter).Dress(Worth.Small, Crest.Door);
            events.SetSelectedGameObject((first != null ? first : leave).gameObject);
        }

        bool Early => Time.unscaledTime < openedAt + 0.4f || Films.Asking; // the finger that opened it does not choose

        void Update()
        {
            if (Time.timeScale != 0) Time.timeScale = 0; // a held breath has ended meanwhile
            if (!Early && Controls.Down(Act.Cancel)) Leave();
        }

        internal void Buy() { if (!Early && Purse.BuyPotion()) Drink(); }
        void Leave() { if (Early) return; refused?.Invoke(); Close(); }
        bool Lies => Guard.Fallen.Contains(man);

        void Earned(bool earned)
        {
            if (!earned) return;
            Purse.Earn(Purse.PerFilm);
            if (Purse.BuyPotion()) Drink();
        }

        void Drink()
        {
            if (Purse.DrinkPotion()) WoundedCall.Bring(man);
            Close();
        }

        void Close()
        {
            Now = null;
            Destroy(gameObject);
            Time.timeScale = 1;
            Choices.Open = false;
            if (stopped != null) stopped.enabled = true;
            if (Controls.Touch) return;
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }

        void OnDestroy() { if (Now == this) { Now = null; Time.timeScale = 1; Choices.Open = false; } }

        /// For tests: buy, ad, leave.
        internal void Test(string how) { openedAt = -9; if (how == "buy") Buy(); else if (how == "ad") Films.Ask("Save him", Earned); else Leave(); }
    }
}
