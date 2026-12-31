using System;
using UnityEngine;

namespace ProtectTheKing
{
    /// The king or the commander is dead: begin again from the last resting place, or watch a film and go on where they fell.
    public sealed partial class Journey
    {
        /// A film was watched: the dead one lives, and the journey goes on.
        public static event Action Revived;

        /// Only the reward of a film calls this. Whoever attacked has fled meanwhile, and the men are on their feet again.
        internal void Revive()
        {
            if (Outcome != Outcome.Lost || Leaving) return;
            Outcome = Outcome.Walking;
            Victim = null;
            if (Cart.Instance != null) Cart.Instance.Brace();
            foreach (var life in Life.All.ToArray()) if (life.Who != Who.Guard) life.Heal(life.Full);
            for (int i = Guard.Fallen.Count - 1; i >= 0; i--) if (i < Guard.Fallen.Count) Guard.Fallen[i].Life.Heal(Guard.Fallen[i].Life.Full * 0.7f);
            foreach (var guard in Guard.All) guard.Life.Heal(guard.Life.Full * 0.4f);
            var player = GameObject.FindWithTag("Player");
            if (player != null && player.TryGetComponent<PlayerMovement>(out var movement)) movement.enabled = true;
            Revived?.Invoke();
        }
    }

    public sealed partial class King
    {
        bool rode; // he sat in his carriage when he fell

        void OnRose(Life who)
        {
            if (who != life) return;
            walker.Lie(false);
            if (figure != null) figure.Rise();
            nextThink = Time.time + 1;
            State = KingState.Waiting;
            Doing = "Alive";
            nextBolt = Time.time + 20;
            if (rode && cart != null && !Rides) GetIn();
            rode = false;
        }
    }

    /// The two ways on after a defeat, as two buttons under the words of the end screen.
    [DefaultExecutionOrder(500)]
    sealed class RevivalScreen : MonoBehaviour
    {
        Canvas canvas;
        CanvasGroup fade;
        FilmButton film;
        MenuButton again, menu;
        UnityEngine.EventSystems.EventSystem events;
        float openedAt = -1;
        bool kings, stolen;

        void OnEnable() { Journey.Ended += OnEnded; Journey.Revived += Close; }
        void OnDisable() { Journey.Ended -= OnEnded; Journey.Revived -= Close; if (openedAt > 0) Choices.Open = false; }

        void OnEnded(Outcome how)
        {
            if (how != Outcome.Lost) return;
            openedAt = Time.unscaledTime + 1.9f; // first one sees what has happened
            Films.Prepare();
        }

        void Update()
        {
            if (openedAt < 0 || Time.unscaledTime < openedAt) return;
            if (canvas == null || !canvas.gameObject.activeSelf) Open();
            fade.alpha = Mathf.MoveTowards(fade.alpha, 1, Time.unscaledDeltaTime * 2);
            if (Films.Asking || Journey.Instance == null || Journey.Instance.Leaving) return;
            if (Controls.Down(Act.One) || Input.GetKeyDown(KeyCode.F)) Watch();
            else if (Controls.Down(Act.Cancel)) ToMenu();
        }

        void Open()
        {
            stolen = Journey.Abducted;
            bool his = stolen || Journey.Instance.Victim != null && Journey.Instance.Victim.Who == Who.King;
            if (canvas != null) { Destroy(canvas.gameObject); Destroy(events.gameObject); canvas = null; }
            kings = his;
            if (canvas == null) Build();
            again.Text = Journey.Resting > 0 ? "Restart from the last resting place" : "Restart";
            fade.alpha = 0;
            canvas.gameObject.SetActive(true);
            events.gameObject.SetActive(true);
            events.SetSelectedGameObject(again.gameObject); // Enter does what it always did
            Choices.Open = true;
            Choices.Count = 0;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        bool Early => fade == null || fade.alpha < 0.7f; // a finger that was already there does not choose

        void Watch()
        {
            if (!Films.Asking && !Early) Films.Ask(Why, Earned);
        }

        string Why => stolen ? "Free the king and go on" : kings ? "Bring the king back to life" : "Get up again and go on";
        static void Earned(bool earned) { if (earned && Journey.Instance != null) Journey.Instance.Revive(); }

        void Restart() { if (!Films.Asking && !Early) Journey.Instance.TryAgain(); }
        void Army() { if (!Films.Asking && !Early) ArmyAdvice.ToDesigner(); }
        void ToMenu() { if (!Films.Asking && !Early) { Choices.Open = false; Game.ToMenu(); } }

        void Close()
        {
            openedAt = -1;
            if (canvas != null) canvas.gameObject.SetActive(false);
            if (events != null) events.gameObject.SetActive(false);
            Choices.Open = false;
            if (Controls.Touch) return;
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }

        internal bool Test(string how) { if (canvas == null || !canvas.gameObject.activeSelf) return false; fade.alpha = 1; if (how == "ad") Watch(); else Restart(); return true; }

        void Build()
        {
            canvas = MenuKit.Layer("Revival", 46, transform, out var root);
            events = MenuKit.Events(transform);
            fade = canvas.gameObject.AddComponent<CanvasGroup>();
            Vector2 middle = Vector2.one * 0.5f;
            film = FilmButton.Make(root, middle, new Vector2(0, -112), new Vector2(560, 80), 27, stolen ? "WATCH AD - THE KING IS FREED" : kings ? "WATCH AD - THE KING LIVES" : "WATCH AD - GET UP AGAIN", "", Why, Earned);
            again = MenuKit.Button("Restart", root, middle, new Vector2(0, -204), new Vector2(560, 62), 24, Restart, TextAnchor.MiddleCenter).Dress(Worth.Usual, Crest.Again);
            // The way to a better escort stands right beside the way to the menu.
            MenuKit.Button("Stronger escort", root, middle, new Vector2(-142, -280), new Vector2(276, 58), 20, Army, TextAnchor.MiddleCenter).Dress(Worth.Small, Crest.Shield);
            menu = MenuKit.Button("To the menu", root, middle, new Vector2(142, -280), new Vector2(276, 58), 20, ToMenu, TextAnchor.MiddleCenter).Dress(Worth.Small, Crest.Tower);
        }
    }
}
