using System;
using UnityEngine;
using Random = UnityEngine.Random;

namespace ProtectTheKing
{
    /// The informer. While the king is at home a messenger comes sooner or later, runs to wherever the commander is, and tells him why the king is needed.
    /// The commander says yes, and the castle gets ready; or he says no, and after a while there is something else.
    public sealed class Summons : MonoBehaviour
    {
        enum Step { Waits, Runs, Speaks, Asks, Leaves }

        const float Near = 2.4f, Loud = 9, Longest = 45, Run = 3.4f; // metres, metres, seconds, metres in a second

        public static Summons Instance { get; private set; }

        /// A game that has just begun, or that was left before its first errand: no messenger, the king takes leave at once.
        internal static bool Straight;
        bool straight; // taken over by the world that is loaded for it, not by the one that closes

        Step step;
        float next, since, toldAt, thinkAt;
        bool called, urged;
        Townsman rider;
        Vector3 home;
        Transform player;
        SummonsScreen screen;
        string ask;

        void Awake() => Instance = this;
        void OnDestroy() { if (Instance == this) { Instance = null; Campaign.Asking = false; } }

        void Start()
        {
            straight = Straight && Campaign.AtCastle;
            Straight = false;
            // At first he comes soon, so that everybody learns how it goes; later the evenings are of different length.
            next = Time.time + (Campaign.Done == 0 ? Random.Range(95f, 130f) : Random.Range(150f, 280f));
            var found = GameObject.FindWithTag("Player");
            if (found != null) player = found.transform;
        }

        /// Somebody waits for news: he comes now.
        public void Send() { if (step == Step.Waits) next = 0; }

        static bool Quiet => Campaign.AtCastle && !Story.Plays && !Curtain.Covers && !Journey.Over && !CastleLife.Raided && !Guard.Alarmed && !Choice.Open;

        void Update()
        {
            if (!Campaign.AtCastle || player == null || Time.timeScale == 0) return;
            if (straight)
            {
                if (Time.timeSinceLevelLoad < 0.3f) return; // everybody finds his place first, still behind the curtain
                straight = false;
                next = float.MaxValue;
                Journey.Instance.Prepare();
                CastleLife.Instance.Hurry();
                return;
            }
            if (step == Step.Asks) return;
            float now = Time.time;
            if (step == Step.Waits) AskKing(now);
            if (now < thinkAt) return;
            thinkAt = now + 0.25f;
            if (CastleLife.Raided || Guard.Alarmed || Journey.Over) // first things first
            {
                if (step == Step.Runs || step == Step.Speaks) { rider.Acting = false; step = Step.Waits; Campaign.Asking = false; }
                if (step == Step.Waits) next = Mathf.Max(next, now + 12);
                return;
            }
            Vector3 feet = player.position + Vector3.down;
            switch (step)
            {
                case Step.Waits:
                    if (now >= next && Quiet && !Adventures.Busy && (!CastleDrama.Plays || urged) && !CastleLife.Coming) Begin(now, feet);
                    break;
                case Step.Runs:
                    Vector3 off = Walker.Flat(feet - rider.Position);
                    float far = off.magnitude;
                    if (far < nearest - 0.5f) { nearest = far; nearestAt = now; }
                    else if (now > nearestAt + 4) // somebody or something is in his way, or he is being led a dance
                    {
                        nearestAt = now;
                        if (far > Near + 2 && From(feet, 9, 18)) { nearest = float.MaxValue; break; }
                        nearest = far;
                    }
                    if (!called && far < 16) { called = true; Speech.Say("Messenger", rider.Position, "Captain! Captain!", 0.95f); Sounds.Play(Noise.ManShout, rider.Position + Vector3.up * 1.6f, 1); }
                    if (far < Near || now > since + Longest && far < Loud || now > since + Longest * 1.6f)
                    {
                        step = Step.Speaks;
                        toldAt = now + 2.6f;
                        rider.Stop();
                        rider.Face(off);
                        rider.Figure.LookAt(player.position + Vector3.up * 0.6f);
                        rider.Play(Gesture.Bow);
                        Speech.Say("Messenger", rider.Position, Campaign.Now.Call, 0.95f);
                    }
                    else rider.GoTo(feet - off / Mathf.Max(far, 0.1f) * 1.7f, far > 6 ? Run : 1.7f);
                    break;
                case Step.Speaks:
                    rider.Face(player.position - rider.Position);
                    if (now >= toldAt && Quiet && Time.timeScale > 0.9f) Ask();
                    break;
                case Step.Leaves:
                    if (now > since + 14 || rider.Arrived) { rider.Acting = false; if ((rider.Position - feet).sqrMagnitude > 900 || !Ambushes.InView(rider.Position, 1)) { rider.Warp(home, rider.transform.forward); step = Step.Waits; } }
                    break;
            }
        }

        /// Whoever does not want to wait goes to the king and asks him.
        void AskKing(float now)
        {
            var king = King.Instance;
            if (king == null || next - now < 6 || !Quiet || (player.position - king.Position).sqrMagnitude > 9) return;
            if (!Prompts.Offer(ask ??= Controls.Tell(Act.Use, "ask the king where he is needed"), -1, 4) || !Controls.Down(Act.Use)) return;
            king.Figure.Play(Gesture.Nod);
            Speech.Say("King", king.Position, urged ? "Patience, Captain. He is on his way." : Random.value < 0.5f ? "You too? I cannot sit still either. Let us hear what the messenger brings." : "I was hoping that you would ask. Send for the messenger!", 0.9f);
            urged = true;
            next = now + Random.Range(5f, 9f);
        }

        void Begin(float now, Vector3 feet)
        {
            CastleDrama.Instance?.End();
            rider = Townsman.Find("Rider");
            Campaign.Asking = true;
            since = now;
            if (rider == null) { Ask(); return; } // nobody there to bring it: the letter alone will do
            home = rider.Position;
            rider.Acting = true;
            // He was somewhere in the castle. Nobody wants to wait until he has come from its other end.
            float whole = Path(rider.Position, feet);
            if (whole <= 0 || whole > 60) From(feet, 22, 36);
            called = false;
            nearest = float.MaxValue;
            nearestAt = now;
            step = Step.Runs;
        }

        float nearest, nearestAt; // how close he has come, and when

        /// He comes round a corner from another side, where nobody sees him appear.
        bool From(Vector3 feet, float least, float most)
        {
            for (int i = 0; i < 40; i++)
            {
                Vector3 place = feet + Quaternion.Euler(0, Random.Range(0f, 360f), 0) * Vector3.forward * Random.Range(least, most);
                if (!UnityEngine.AI.NavMesh.SamplePosition(place, out var hit, 2, UnityEngine.AI.NavMesh.AllAreas) || Ambushes.InView(hit.position, 1)) continue;
                float way = Path(hit.position, feet);
                if (way <= 0 || way > most * 1.8f) continue;
                rider.Warp(hit.position, feet - hit.position);
                return true;
            }
            return false;
        }

        /// For tests.
        internal string Tells => step + (rider == null ? "" : ", messenger " + (rider.Position - player.position).magnitude.ToString("0.0") + " m away, closest " + nearest.ToString("0.0") + ", way " + Path(rider.Position, player.position + Vector3.down).ToString("0.0"));

        static UnityEngine.AI.NavMeshPath path;
        static readonly Vector3[] corners = new Vector3[64];

        /// How far it is on foot, or 0 when one cannot get there.
        internal static float Path(Vector3 from, Vector3 to)
        {
            path ??= new UnityEngine.AI.NavMeshPath();
            if (!UnityEngine.AI.NavMesh.CalculatePath(from, to, UnityEngine.AI.NavMesh.AllAreas, path) || path.status != UnityEngine.AI.NavMeshPathStatus.PathComplete) return 0;
            int many = path.GetCornersNonAlloc(corners);
            float way = 0;
            for (int i = 1; i < many; i++) way += (corners[i] - corners[i - 1]).magnitude;
            return way;
        }

        void Ask()
        {
            step = Step.Asks;
            if (screen == null) screen = new GameObject("Summons Screen").AddComponent<SummonsScreen>();
            screen.Open(Campaign.Now, Answer);
        }

        /// For tests: as if the button had been pressed.
        internal bool Answer(string how) { if (step != Step.Asks) return false; screen.Choose(how == "yes"); return true; }

        void Answer(bool yes)
        {
            Campaign.Asking = false;
            Vector3 there = rider != null ? rider.Position : player.position;
            if (yes)
            {
                step = Step.Waits;
                next = float.MaxValue;
                if (rider != null) { rider.Play(Gesture.Salute); rider.Acting = false; }
                Speech.Say("Messenger", there, Random.value < 0.5f ? "I will wake the stables!" : Purse.Worn(Shelf.Pull).Number > 0 ? "I will tell the king. And the stoker!" : "I will tell the king. And the horses!", 0.95f);
                Journey.Instance.Prepare();
                return;
            }
            Speech.Say("Messenger", there, Campaign.Now.Refused, 0.95f);
            step = Step.Leaves;
            since = Time.time;
            urged = false;
            next = Time.time + Random.Range(100f, 200f);
            if (rider != null) { rider.Figure.LookAhead(); rider.Play(Gesture.Bow); rider.GoTo(home, 1.5f); } else step = Step.Waits;
            Campaign.Next();
            AdventureScreen.Aim("The king stays at home. Somebody else will need him soon enough");
        }
    }

    /// The question itself: who needs the king, where that is, and two buttons.
    [DefaultExecutionOrder(500)] // after the pause menu, which would open with the same key
    sealed class SummonsScreen : MonoBehaviour
    {
        Canvas canvas;
        CanvasGroup fade;
        UnityEngine.UI.Text title, words, facts;
        MenuButton yes, no;
        UnityEngine.EventSystems.EventSystem events;
        Action<bool> then;
        PlayerMovement stopped;
        float openedAt;

        internal void Open(Errand errand, Action<bool> answer)
        {
            if (canvas == null) Build();
            then = answer;
            openedAt = Time.unscaledTime;
            title.text = errand.Title;
            words.text = errand.Reason;
            float km = RoyalPath.Instance != null ? RoyalPath.Instance.Count * 0.002f : 0;
            int hard = Mathf.Clamp(1 + Mathf.RoundToInt(km * 0.6f + Campaign.Done * 0.35f), 1, 5);
            facts.text = "To " + errand.Place + " by " + Campaign.NameOf(errand.Out) + ": " + Campaign.WordsOf(errand.Out) + ".\n" + km.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture) + " km      Danger  " + new string('\u25CF', hard) + new string('\u25CB', 5 - hard) + "      " + ArmyPlan.Now.Length + " men ride and march with you" + (errand.How != null ? "\n" + errand.How : "");
            fade.alpha = 0;
            canvas.gameObject.SetActive(true);
            events.gameObject.SetActive(true);
            events.SetSelectedGameObject(yes.gameObject);
            Choices.Open = true; // whoever reads keys or fingers leaves them to this screen
            Choices.Count = 0;
            Time.timeScale = Choice.Slow;
            stopped = FindFirstObjectByType<PlayerMovement>();
            if (stopped != null && !stopped.enabled) stopped = null;
            if (stopped != null) stopped.enabled = false;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            Sounds.Play(Noise.Chime, 0.4f);
        }

        internal void Choose(bool how)
        {
            if (then == null || Time.unscaledTime < openedAt + 0.5f) return; // a finger that was already there does not choose
            var what = then;
            Close();
            Sounds.Play(how ? Noise.Horn : Noise.Release, how ? 0.7f : 0.4f);
            what(how);
        }

        void Close()
        {
            then = null;
            canvas.gameObject.SetActive(false);
            events.gameObject.SetActive(false);
            Choices.Open = false;
            if (Mathf.Approximately(Time.timeScale, Choice.Slow)) Time.timeScale = 1;
            if (stopped != null) stopped.enabled = true;
            if (Controls.Touch) return;
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }

        void OnDestroy() { if (then != null) { Choices.Open = false; Time.timeScale = 1; } }

        void Update()
        {
            if (then == null) return;
            fade.alpha = Mathf.MoveTowards(fade.alpha, 1, Time.unscaledDeltaTime * 4);
            if (Controls.Down(Act.One) || Input.GetKeyDown(KeyCode.Y)) Choose(true);
            else if (Controls.Down(Act.Cancel) || Controls.Down(Act.Two) || Input.GetKeyDown(KeyCode.N)) Choose(false);
        }

        void Build()
        {
            canvas = MenuKit.Layer("Summons", 45, transform, out var root);
            events = MenuKit.Events(transform);
            fade = canvas.gameObject.AddComponent<CanvasGroup>();
            var dark = MenuKit.Sheet("Dark", canvas.transform, new Color(0.008f, 0.01f, 0.014f, 0.72f));
            dark.raycastTarget = true;
            dark.transform.SetAsFirstSibling();
            Vector2 middle = Vector2.one * 0.5f;
            MenuKit.Box("Edge", root, middle, new Vector2(0, 0), new Vector2(844, 484), new Color(MenuKit.Gold.r, MenuKit.Gold.g, MenuKit.Gold.b, 0.45f));
            MenuKit.Box("Paper", root, middle, new Vector2(0, 0), new Vector2(840, 480), new Color(0.045f, 0.05f, 0.065f, 0.98f));
            MenuKit.Label("From", root, middle, new Vector2(0, 202), new Vector2(760, 24), 16, TextAnchor.MiddleCenter, MenuKit.Dim, "The king is needed");
            title = MenuKit.Label("Title", root, middle, new Vector2(0, 160), new Vector2(780, 56), 40, TextAnchor.MiddleCenter, MenuKit.Gold, "", true);
            MenuKit.Box("Line", root, middle, new Vector2(0, 124), new Vector2(90, 1), new Color(MenuKit.Gold.r, MenuKit.Gold.g, MenuKit.Gold.b, 0.6f));
            words = MenuKit.Label("Words", root, middle, new Vector2(0, 36), new Vector2(740, 160), 22, TextAnchor.MiddleCenter, MenuKit.Bone, "", true);
            facts = MenuKit.Label("Facts", root, middle, new Vector2(0, -92), new Vector2(760, 84), 16, TextAnchor.MiddleCenter, MenuKit.Dim);
            foreach (var one in new[] { words, facts }) one.horizontalOverflow = HorizontalWrapMode.Wrap;
            yes = MenuKit.Button("Set out", root, middle, new Vector2(-172, -180), new Vector2(320, 62), 26, () => Choose(true), TextAnchor.MiddleCenter);
            no = MenuKit.Button("Not now", root, middle, new Vector2(172, -180), new Vector2(320, 62), 26, () => Choose(false), TextAnchor.MiddleCenter);
        }
    }
}
