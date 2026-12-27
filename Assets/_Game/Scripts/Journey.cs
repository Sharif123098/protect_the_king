using System;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ProtectTheKing
{
    public enum Outcome { Walking, Won, Lost }

    /// One evening of the king: he is at home, he is needed somewhere, he drives there and home again. Won when he is back at his throne, lost when he or the commander dies.
    /// Resting places on the way keep a defeat from costing everything.
    [DefaultExecutionOrder(-200)] // everybody has to stand in his place before the others start
    public sealed partial class Journey : MonoBehaviour
    {
        const int Stages = 8, Shortest = 150; // the way is divided into so many parts by the resting places, but none is shorter than so many points
        const float Beat = 0.5f, Quiet = 6, Around = 30, Pause = 1.5f; // seconds, seconds, metres, seconds

        public static Journey Instance { get; private set; }
        public static event Action<Outcome> Ended;
        /// The king has come to a resting place in peace: everybody is well again.
        public static event Action Rested;
        /// Where on the RoyalPath this try began: 0, or the last resting place after a defeat.
        public static int Began { get; private set; }
        /// The resting place reached last, as a point of the RoyalPath.
        public static int Resting { get; private set; }

        public Outcome Outcome { get; private set; }
        /// Whose death ended it, or null.
        public Life Victim { get; private set; }
        /// From one resting place to the next, in points of a road with so many.
        public static int StageOf(int count) => Mathf.Max(Shortest, count / Stages);
        /// Won or lost: nobody is hurt any more.
        public static bool Over => Instance != null && Instance.Outcome != Outcome.Walking;
        /// Enter was pressed: the world is being loaded anew.
        public bool Leaving { get; private set; }

        float nextLook, endedAt;

        /// Static things outlive the play mode when the Editor does not reload its scripts.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void NewGame() { Began = Resting = scoreThen = renownThen = 0; skip = -1; }

        const int Skipped = 4; // so many of the stages are left out in a short night
        static int skip = -1; // the resting place behind which that happens, 0: nothing (more) is left out, -1: not decided yet
        static int scoreThen, renownThen; // at the last resting place

        /// Which stretch is left out tonight. Only a long road has one to spare.
        static int Doze()
        {
            int count = RoyalPath.Instance != null ? RoyalPath.Instance.Count : 0;
            return Game.LongNight || count > 0 && count / StageOf(count) < Stages ? 0 : UnityEngine.Random.Range(1, 4);
        }

        /// From where the next world begins. skip: the resting place behind which a stretch is left out tonight.
        internal static void StartAt(int point, int skip = -1)
        {
            Began = Resting = point;
            Journey.skip = skip;
            scoreThen = Score.Points;
            renownThen = Renown.Points;
        }

        void Awake()
        {
            Instance = this;
            if (skip < 0) skip = Doze();
            Muster();
            gameObject.AddComponent<Story>();
            gameObject.AddComponent<CastleLife>();
            gameObject.AddComponent<Summons>();
            gameObject.AddComponent<RevivalScreen>();
        }

        /// The world holds more men ready than march. Those whom the plan names get their numbers, the others stay at home.
        void Muster()
        {
            var plan = ArmyPlan.Now;
            var ready = GetComponentsInChildren<Guard>(true);
            var called = new int[ArmyPlan.Kinds];
            var marches = new bool[ready.Length];
            for (int i = 0; i < plan.Length; i++)
            {
                int k = called[(int)plan[i].duty]++;
                for (int g = 0; g < ready.Length; g++)
                {
                    if (marches[g] || ready[g].Duty != plan[i].duty) continue;
                    marches[g] = true;
                    ready[g].Setup(ArmyPlan.NameOf(plan[i].duty, k), i, plan[i].duty);
                    break;
                }
            }
            for (int g = 0; g < ready.Length; g++) ready[g].gameObject.SetActive(marches[g]);
        }
        void OnEnable() => Life.Fell += OnFell;
        void OnDisable() => Life.Fell -= OnFell;

        void Start()
        {
            restedAt = Time.time + 20;
            if (Campaign.Travels) Gather(Began); else Game.Save(0, 0); // at home CastleLife knows where everybody is
        }

        // ---- Setting out

        /// The commander has said yes: horses, chests, men. Then the king takes leave.
        internal void Prepare()
        {
            if (!Campaign.AtCastle) return;
            Campaign.Turn(Phase.Preparing);
            AdventureScreen.Aim("The carriage is being made ready. " + (Controls.Touch ? "Go to it when you like" : "Go to it, or press Enter to go on at once"));
            preparing = Time.time;
            CastleLife.Instance.GetReady(() => Story.Instance.Leave());
        }

        float preparing;

        /// The king has got in: from here on it is a journey.
        internal void Depart()
        {
            skip = Doze();
            StartAt(0, skip);
            Campaign.Turn(Phase.Road);
            restedAt = Time.time + 20;
            Game.Save(0, skip);
        }

        void Update()
        {
            if (Outcome != Outcome.Walking)
            {
                float now = Time.unscaledTime;
                if (Leaving || Outcome == Outcome.Lost) return; // RevivalScreen asks him how it goes on
                if (now >= endedAt + Pause && Controls.Down(Act.Cancel)) { Leaving = true; Game.ToMenu(); }
                else if (now >= endedAt + Pause && Controls.Down(Act.Confirm)) TryAgain();
                return;
            }
            if (Campaign.Preparing && !Story.Plays && Time.time > preparing + 2 && Controls.Down(Act.Confirm)) CastleLife.Instance.Hurry();
            if (Time.time < nextLook) return;
            nextLook = Time.time + Beat;
            var king = King.Instance;
            if (king == null) return;
            if (Story.Plays) return;
            if (!Campaign.Travels) { if (!Guard.Alarmed && !CastleLife.Raided) Mend(); return; }
            if (king.State == KingState.Arrived) { Story.Instance.ComeHome(); return; }
            if (king.Rides && !Game.Homeward && king.PathIndex >= Cart.Instance.LastStop) { if (!Guard.Alarmed) Story.Instance.Arrive(); return; }
            if (Guard.Alarmed || king.State == KingState.Afraid || (Ambushes.Instance != null && Ambushes.Instance.Fighting)) return;
            Mend();
            Rest(king);
            Doze(king);
        }

        /// The king stands before his throne again.
        internal void Win()
        {
            if (Outcome != Outcome.Walking) return;
            if (King.Instance != null && King.Instance.TryGetComponent<Life>(out var his)) Score.Win(Mathf.RoundToInt(his.Share * 300), "The king is well");
            Score.Win(Guard.All.Count * 40, Guard.All.Count + " men came home");
            Score.Win(1000, "Home again");
            Campaign.Finish();
            StartAt(0);
            Game.Leg = Leg.Out;
            Game.Save(0, 0, true); // whoever stops here goes on in the castle
            End(Outcome.Won);
        }

        void OnFell(Life who)
        {
            if (who.Who == Who.Guard || Outcome != Outcome.Walking) return;
            Victim = who;
            End(Outcome.Lost);
        }

        void End(Outcome how)
        {
            Outcome = how;
            endedAt = Time.unscaledTime;
            StopPlayer();
            Ended?.Invoke(how);
        }

        // ---- Rest

        /// Wounds close slowly while it is calm.
        static void Mend()
        {
            foreach (var life in Life.All)
                if (life.Standing && life.Share < 1 && Time.time > life.HurtAt + Quiet)
                    life.Heal(life.Full * Beat * (life.Who == Who.Commander ? 0.025f : 0.012f));
        }

        static void Rest(King king)
        {
            var path = RoyalPath.Instance;
            if (path == null) return;
            int stage = StageOf(path.Count), place = king.PathIndex / stage * stage;
            if (place <= Resting || path.Count - place < stage / 2 || Cart.Instance != null && place > Cart.Instance.LastStop - 10) return; // where the carriage no longer goes nobody can begin again
            Resting = place;
            restedAt = Time.time;
            foreach (var life in Life.All)
                if (life.Standing) life.Heal(life.Full);
            for (int i = Guard.Fallen.Count - 1; i >= 0; i--) // whoever gets up leaves the list
            {
                var guard = Guard.Fallen[i];
                if ((guard.Position - king.Position).sqrMagnitude < Around * Around) guard.Life.Heal(guard.Life.Full);
            }
            Rested?.Invoke();
            Score.Win(50, "A stretch of the road is behind you");
            scoreThen = Score.Points;
            renownThen = Renown.Points;
            Game.Save(Resting, skip);
        }

        static float restedAt;
        bool dozes;

        /// In a short night the king falls asleep behind one of the resting places, and wakes some miles further on.
        void Doze(King king)
        {
            if (dozes || skip <= 0 || !king.Rides || Time.time < restedAt + 14 || !Adventures.Calm || Saga.Owed || Choice.Open || Adventures.Busy) return;
            int stage = StageOf(RoyalPath.Instance.Count);
            if (Resting < skip * stage) return;
            dozes = true;
            Saga.Keep();
            StartAt((Resting / stage + Skipped) * stage, 0);
            Game.Save(Began, 0);
            Curtain.Load(Game.World, "Some hours later", Game.Homeward ? "The king has fallen asleep. The wheels roll on through the night, mile after mile, and for once nothing comes out of the trees." : "The king has fallen asleep over his thoughts. The wheels roll on through the night, mile after mile.");
        }

        /// The errand is done: now it goes home, sometimes by another road.
        internal static void TurnHome()
        {
            Game.Leg = Leg.Home;
            Campaign.Homeward();
            Saga.Keep();
            StartAt(0);
            Game.Save(0, skip);
            Curtain.Load(Game.World, "The Way Home", Campaign.Now.Turning);
        }

        // ---- Another try

        /// After a defeat from the last resting place, after a victory on with the next evening in the castle.
        public void TryAgain()
        {
            if (Outcome == Outcome.Walking || Leaving) return;
            Leaving = true;
            if (Outcome == Outcome.Won) { Game.NextEvening(); return; }
            Began = Resting;
            Score.Set(scoreThen);
            Renown.Set(renownThen);
            if (Campaign.Preparing) Campaign.Settle(Phase.Castle);
            Curtain.Load(Game.World, "Once more", "It was only a dream, says the king. A bad one. But now he knows where they wait.");
        }

        /// At once and without a curtain, for tests.
        static void Reload()
        {
            Time.timeScale = 1;
            var scene = SceneManager.GetActiveScene();
#if UNITY_EDITOR
            // Also works for a scene that is not in the build list.
            UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode(scene.path, new LoadSceneParameters(LoadSceneMode.Single));
#else
            SceneManager.LoadScene(scene.buildIndex);
#endif
        }

        /// Puts everybody where the journey begins or goes on: the carriage at a point of the path, each man at the place the plan gives him.
        internal void Gather(int at)
        {
            var path = RoyalPath.Instance;
            var king = King.Instance;
            var cart = Cart.Instance;
            if (path == null || king == null) return;
            if (at <= 0) at = cart != null ? cart.FirstStop : Cart.VillageStop;
            if (cart != null) at = Mathf.Min(at, cart.LastStop - 10); // behind it the carriage would stand in the gate
            foreach (var guard in Guard.All)
            {
                Vector2 home = ArmyPlan.Home(guard.Number);
                int index = at + Mathf.RoundToInt(home.y / 2), crowd = guard.Number % 9;
                if (index < 0) index = Mathf.Min(crowd, at - 4); else if (index > path.Count - 1) index = path.Count - 1 - crowd; // the road does not go on so far: one behind the other
                Vector3 way = path.Direction(index), aside = new Vector3(way.z, 0, -way.x) * Mathf.Sign(home.x);
                guard.transform.SetPositionAndRotation(Guard.WalkOut(path[index], aside, Mathf.Abs(home.x), false), Quaternion.LookRotation(way));
            }
            if (cart != null) cart.Wait(path[at], path.Direction(at + 1));
            king.Begin(at);

            var player = GameObject.FindWithTag("Player");
            if (player == null) return;
            bool walks = player.TryGetComponent<CharacterController>(out var body) && body.enabled;
            if (walks) body.enabled = false; // it would put him back
            Vector3 ahead = path.Direction(at), place = Guard.WalkOut(path[at + 1], new Vector3(ahead.z, 0, -ahead.x), 4.5f, false);
            if ((place - path[at + 1]).sqrMagnitude < 9) place = path[at - 3]; // no room beside the carriage
            player.transform.SetPositionAndRotation(place + Vector3.up * 1.1f, Quaternion.LookRotation(ahead));
            if (walks) body.enabled = true;
        }

        static void StopPlayer()
        {
            var player = GameObject.FindWithTag("Player");
            if (player != null && player.TryGetComponent<PlayerMovement>(out var movement)) movement.enabled = false;
        }
    }
}
