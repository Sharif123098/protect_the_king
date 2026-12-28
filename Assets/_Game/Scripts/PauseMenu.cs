using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace ProtectTheKing
{
    /// The pause of the computer: Esc stops the night. A phone has the menu of its Glass instead. It puts itself into every World.
    [DefaultExecutionOrder(-900)] // after Controls, but before wheel and cards react to the same Esc and are closed already
    public sealed class PauseMenu : MonoBehaviour
    {
        /// The game stands still because of this menu.
        public static bool Open { get; private set; }

        Canvas screen;
        EventSystem events;
        MenuButton goOn, shop, sound, leave, quit;
        Text speed, note;
        PlayerMovement stopped;
        float timeBefore = 1;
        int sure; // 1: asked about the menu, 2: asked about leaving the game

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Begin()
        {
            Open = false;
            SceneManager.sceneLoaded -= OnScene;
            SceneManager.sceneLoaded += OnScene;
            OnScene(SceneManager.GetActiveScene(), LoadSceneMode.Single);
        }

        static void OnScene(Scene scene, LoadSceneMode how)
        {
            if (scene.name != Game.World || Controls.Touch) return;
            var menu = new GameObject("Pause Menu");
            SceneManager.MoveGameObjectToScene(menu, scene);
            menu.AddComponent<PauseMenu>();
        }

        /// Something else has the screen, or the same key.
        static bool Busy => Curtain.Covers || Choice.Open || Choices.Open || Journey.Over || Time.timeScale == 0 || Commander.Instance != null && Commander.Instance.WheelOpen;

        void Update()
        {
            if (!Open)
            {
                if (Controls.Down(Act.Cancel) && !Busy) Show(true);
                return;
            }
            if (Curtain.Covers || ShopScreen.Now != null || ShopScreen.Left == Time.frameCount) return; // on the way out, or in the shop
            if (Time.timeScale != 0) { timeBefore = Time.timeScale; Time.timeScale = 0; } // a held breath has ended meanwhile
            if (Controls.Down(Act.Cancel)) Show(false);
        }

        void OnDestroy()
        {
            if (!Open) return;
            Open = false;
            Time.timeScale = 1;
            AudioListener.pause = false;
        }

        void Show(bool on)
        {
            if (screen == null) Build();
            Open = on;
            screen.gameObject.SetActive(on);
            events.firstSelectedGameObject = goOn.gameObject;
            events.gameObject.SetActive(on);
            AudioListener.pause = on;
            Cursor.lockState = on ? CursorLockMode.None : CursorLockMode.Locked;
            Cursor.visible = on;
            sure = 0;
            if (on)
            {
                timeBefore = Time.timeScale;
                Time.timeScale = 0;
                stopped = FindFirstObjectByType<PlayerMovement>(); // or the mouse would turn his head
                if (stopped != null && !stopped.enabled) stopped = null;
                if (stopped != null) stopped.enabled = false;
                Write();
                events.SetSelectedGameObject(goOn.gameObject);
            }
            else
            {
                PlayerPrefs.Save();
                Time.timeScale = timeBefore > 0 ? timeBefore : 1;
                if (stopped != null) stopped.enabled = true;
            }
        }

        void Write()
        {
            speed.text = MenuKit.Number(Phone.Feeling);
            sound.Text = Phone.Sound ? "Sound: on" : "Sound: off";
            sound.Shows = Phone.Sound ? Crest.Horn : Crest.Mute;
            shop.Text = "Shop:  " + Purse.Coins + " coins";
            leave.Text = sure == 1 ? "Really leave the king here?" : "Main menu";
            quit.Text = sure == 2 ? "Really leave the king here?" : "Quit";
            note.text = Game.CanContinue ? "You can go on later from the last resting place." : "The king has not come to a resting place yet: this journey cannot be continued later.";
        }

        void Settle() { sure = 0; Write(); }

        void Build()
        {
            screen = MenuKit.Layer("Pause", 60, transform, out var root);
            events = MenuKit.Events(transform);
            var dark = MenuKit.Sheet("Dark", screen.transform, new Color(0.008f, 0.01f, 0.014f, 0.82f));
            dark.raycastTarget = true;
            dark.transform.SetAsFirstSibling();
            Vector2 middle = Vector2.one * 0.5f;
            const float wide = 480, high = 60;
            MenuKit.Label("Title", root, middle, new Vector2(0, 292), new Vector2(900, 70), 48, TextAnchor.MiddleCenter, MenuKit.Bone, "The night holds its breath", true);
            float at = 206;
            MenuButton Next(string words, Crest sign, Worth worth, System.Action act)
            {
                float own = worth == Worth.Main ? 80 : high;
                var button = MenuKit.Button(words, root, middle, new Vector2(0, at - (own - high) / 2), new Vector2(wide, own), worth == Worth.Main ? 31 : 24, act, TextAnchor.MiddleCenter).Dress(worth, sign);
                at -= own + 13;
                return button;
            }
            goOn = Next("Go on", Crest.Crown, Worth.Main, () => Show(false));
            shop = Next("Shop", Crest.Coin, Worth.Usual, () => ShopScreen.Open(() => { Settle(); events.SetSelectedGameObject(shop.gameObject); }));
            speed = MenuKit.Speed(root, middle, new Vector2(0, at), new Vector2(wide, high), 23, Settle);
            at -= high + 13;
            sound = Next("Sound", Crest.Horn, Worth.Usual, () => { Phone.TurnSound(); Settle(); });
            leave = Next("Main menu", Crest.Tower, Worth.Usual, () => { if (sure == 1) { PlayerPrefs.Save(); Game.ToMenu(); } else { sure = 1; Write(); } });
            quit = Next("Quit", Crest.Door, Worth.Small, () => { if (sure == 2) MenuScreen.Quit(); else { sure = 2; Write(); } });
            note = MenuKit.Label("Note", root, middle, new Vector2(0, at + 6), new Vector2(900, 30), 17, TextAnchor.MiddleCenter, MenuKit.Dim);
        }
    }
}
