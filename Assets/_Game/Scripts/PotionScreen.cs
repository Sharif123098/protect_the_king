using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace ProtectTheKing
{
    /// He reaches for a potion and has none of that kind: watch an ad for two of them, buy one, or go on without. The night stands still meanwhile.
    sealed class PotionScreen : MonoBehaviour
    {
        internal static PotionScreen Now { get; private set; }

        Brew brew;
        Guard man; // whom it is for, when it is to heal; null: the commander himself
        Text words;
        System.Action refused;
        float openedAt;
        PlayerMovement stopped;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void NewGame() => Now = null;

        /// refused: he would rather not, just now.
        internal static void Ask(Brew brew, Guard man = null, System.Action refused = null)
        {
            if (Now != null || Journey.Over || Time.timeScale < 0.5f || Choices.Open) return;
            Now = new GameObject("Potion Screen").AddComponent<PotionScreen>();
            Now.brew = brew;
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
            var card = MenuKit.Board("Card", root, middle, Vector2.zero, new Vector2(640, pays ? 432 : 356)).transform;
            MenuKit.Label("Title", card, top, new Vector2(0, -20), new Vector2(600, 48), 34, TextAnchor.MiddleCenter, MenuKit.Bone, man == null ? "No " + Brews.Of(brew).Name + " left" : man.Title + (Lies ? " is struck down" : " is injured badly"), true);
            words = MenuKit.Label("Words", card, top, new Vector2(0, -72), new Vector2(580, 72), 19, TextAnchor.UpperCenter, MenuKit.Dim, (man == null ? Brews.Of(brew).Words : "You have no healing potion left. " + (Lies ? "If he stays behind, the pay for this mission is smaller." : "He can hardly stand, and the next blow may be his last.")) + "\nYour coins: " + Purse.Coins, false, true);
            float at = -158;
            MenuButton first = null;
            if (pays)
            {
                first = MenuKit.Button("Buy one for " + Purse.PotionPrice + " coins", card, top, new Vector2(0, at), new Vector2(560, 64), 24, Buy, TextAnchor.MiddleCenter).Dress(Worth.Usual, Crest.Flask);
                at -= 76;
            }
            FilmButton.Make(card, top, new Vector2(0, at), new Vector2(560, 84), 27, man != null ? "WATCH AD - SAVE HIM" : "WATCH AD - GET " + Purse.PotionsPerFilm, man != null ? Purse.PotionsPerFilm + " healing potions, one of them for him" : Purse.PotionsPerFilm + " x " + Brews.Of(brew).Name, Purse.PotionsPerFilm + " x " + Brews.Of(brew).Name, Earned);
            at -= 96;
            var leave = MenuKit.Button(man != null && Lies ? "Leave him here" : "Not now", card, top, new Vector2(0, at), new Vector2(560, 58), 22, Leave, TextAnchor.MiddleCenter).Dress(Worth.Small, Crest.Door);
            events.SetSelectedGameObject((first != null ? first : leave).gameObject);
        }

        bool Early => Time.unscaledTime < openedAt + 0.4f || Films.Asking; // the finger that opened it does not choose

        void Update()
        {
            if (Time.timeScale != 0) Time.timeScale = 0; // a held breath has ended meanwhile
            if (!Early && Controls.Down(Act.Cancel)) Leave();
        }

        internal void Buy() { if (!Early && Purse.Buy(brew)) Take(); }
        void Leave() { if (Early) return; refused?.Invoke(); Close(); }
        bool Lies => Guard.Fallen.Contains(man);

        void Earned(bool earned)
        {
            if (this == null) return;
            if (!earned) { words.text = "The ad did not run to its end, so there is no potion this time. No harm done: try again whenever you like."; return; }
            Purse.Give(brew, Purse.PotionsPerFilm);
            Take();
        }

        /// Now he has it. A wounded man gets his at once; everything else the commander uses himself.
        void Take()
        {
            var to = man;
            Close();
            if (to == null) BrewBelt.Reach(brew);
            else if (Purse.Use(Brew.Healing)) WoundedCall.Bring(to);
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

        /// For tests: buy, ad, early (an ad that was closed), leave.
        internal void Test(string how) { openedAt = -9; if (how == "buy") Buy(); else if (how == "ad") Films.Ask("Test", Earned); else if (how == "early") Earned(false); else Leave(); }
    }
}
