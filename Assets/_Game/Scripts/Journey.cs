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
        const int Stretch = 300; // from one resting place to the next, in points: ten minutes, whatever the length of the road
        const float Beat = 0.5f, Quiet = 6, Around = 30, Pause = 1.5f; // seconds, seconds, metres, seconds

        public static Journey Instance { get; private set; }
        public static event Action<Outcome> Ended;
        /// The king has come to a resting place in peace: everybody is well again.
        public static event Action Rested;
        /// Where on the RoyalPath this try began: 0, or the last resting place after a defeat.
        public static int Began { get; private set; }
        /// The resting place reached last, as a point of the RoyalPath.
        public static int Resting { get; private set; }

        /// From this number all lairs of the present way are drawn: the same one when somebody goes on or tries again, another one for every way. 0: not drawn yet.
        internal static int Night { get; set; }

        public Outcome Outcome { get; private set; }
        /// Whose death ended it, or null.
        public Life Victim { get; private set; }
        /// From one resting place to the next, in points of a road with so many.
        public static int StageOf(int count) => Mathf.Max(20, count / Mathf.Max(1, Mathf.RoundToInt(count / (float)Stretch)));
        /// Won or lost: nobody is hurt any more.
        public static bool Over => Instance != null && Instance.Outcome != Outcome.Walking;
        /// Enter was pressed: the world is being loaded anew.
        public bool Leaving { get; private set; }

        float nextLook, endedAt;

        /// Static things outlive the play mode when the Editor does not reload its scripts.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void NewGame() { Night = 0; Began = Resting = scoreThen = renownThen = 0; skip = -1; older = -1; }

        const int Ridden = 6; // so many of the stages are travelled in a short night; the king sleeps through the others, a few at a time
        static int skip = -1; // the resting place behind which he falls asleep, 0: he does not (any more), -1: not decided yet
        static int scoreThen, renownThen; // at the last resting place

        /// Behind which resting place the king falls asleep next, seen from the one where he is now. Only a long road has stretches to spare.
        static int Doze()
        {
            int count = RoyalPath.Instance != null ? RoyalPath.Instance.Count : 0;
            if (Game.LongNight && !Campaign.Opening || count == 0) return 0;
            int stage = StageOf(count), many = count / stage, now = Resting / stage;
            for (int ride = Campaign.Opening ? 1 : UnityEngine.Random.Range(1, 4); ride < 4; ride++) if (Sleeps(now + ride, ride, many) > 1) return now + ride;
            return 0;
        }

        /// How many stages he sleeps through at a resting place, after so many that he was awake. He always wakes some time before the end.
        /// On the very first errand he sleeps from the first resting place to the last, whatever the menu says: a new player shall see how a story ends before he is tired.
        static int Sleeps(int at, int rode, int many) => Campaign.Opening ? many - 1 - at : Mathf.Min(Mathf.RoundToInt(rode * (many / (float)Ridden - 1)), many - 2 - at);

        // A game that was saved when the roads were shorter: the same part of the way counts, not the same point.
        static readonly int[] shorter = { 2415, 2277, 1015, 738, 1400, 1505 }; // points of each Road then
        static int older = -1;
        /// The world of a saved game has other roads than this one. at: where he was, as a point of the old road.
        internal static void StartOlder(int at) { StartAt(0); older = at; }

        void Convert()
        {
            if (older < 0) return;
            int was = older, count = RoyalPath.Instance != null ? RoyalPath.Instance.Count : 0;
            older = -1;
            if (!Campaign.Travels || count == 0) return;
            int stage = StageOf(count), last = count / stage - 1;
            Began = Resting = Mathf.Clamp(Mathf.FloorToInt(was / (float)shorter[(int)Campaign.Road] * count / stage), 0, last) * stage;
        }

        /// From where the next world begins. skip: the resting place behind which a stretch is left out tonight.
        internal static void StartAt(int point, int skip = -1)
        {
            Began = Resting = point;
            older = -1;
            Journey.skip = skip;
            scoreThen = Score.Points;
            renownThen = Renown.Points;
        }

        void Awake()
        {
            Instance = this;
            Convert();
            if (skip < 0) skip = Doze();
            Muster();
            gameObject.AddComponent<Story>();
            gameObject.AddComponent<Missions>();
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
        void OnEnable() { Life.Fell += OnFell; Guard.GivenUp += OnLeft; }
        void OnDisable() { Life.Fell -= OnFell; Guard.GivenUp -= OnLeft; }

        /// A man stays behind on the road: the errand pays less.
        static void OnLeft(Guard man) { if (Campaign.Travels) Purse.Lose(); }
        /// Those who still lie there when the world is loaded anew stay behind, too.
        static void CountFallen() { for (int i = 0; i < Guard.Fallen.Count; i++) Purse.Lose(); Purse.MarkLost(); }

        /// What the last errand has paid, and how many men it cost.
        internal static int Pay { get; private set; }
        internal static int PayLost { get; private set; }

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
            StartAt(0);
            Night = UnityEngine.Random.Range(1, int.MaxValue); // other places for everybody who waits out there
            Purse.SetLost(0);
            Missions.Fresh();
            skip = Doze();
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
                if (now >= endedAt + Pause && Controls.Down(Act.Cancel)) { Leaving = true; Films.Break(Game.ToMenu); }
                else if (now >= endedAt + Pause && Controls.Down(Act.Confirm)) TryAgain();
                return;
            }
            if (Campaign.Preparing && !Story.Plays && Time.time > preparing + 2 && Controls.Down(Act.Confirm)) CastleLife.Instance.Hurry();
            if (Time.time < nextLook) return;
            nextLook = Time.time + Beat;
            var king = King.Instance;
            if (king == null) return;
            if (Story.Plays) return;
            if (Ambushes.KingAway) return; // first he has to be back
            if (!Campaign.Travels) { if (!Guard.Alarmed && !CastleLife.Raided) Mend(); return; }
            if (king.State == KingState.Arrived) { Story.Instance.ComeHome(); return; }
            if (king.Rides && !Game.Homeward && king.PathIndex >= Cart.Instance.LastStop) { if (!Guard.Alarmed) Story.Instance.Arrive(); return; }
            if (Guard.Alarmed || king.State == KingState.Afraid || (Ambushes.Instance != null && Ambushes.Instance.Fighting)) return;
            Mend();
            Rest(king);
            Doze(king);
        }

        /// Away from the last screen.
        internal void Go(Action where) { if (Leaving) return; Leaving = true; Films.Break(where); }

        /// The king stands before his throne again.
        internal void Win()
        {
            if (Outcome != Outcome.Walking) return;
            if (King.Instance != null && King.Instance.TryGetComponent<Life>(out var his)) Score.Win(Mathf.RoundToInt(his.Share * 300), "The king is well");
            Score.Win(Guard.All.Count * 40, Guard.All.Count + " men came home");
            Score.Win(1000, "Home again");
            PayLost = Purse.LostMen + Guard.Fallen.Count;
            Pay = Purse.PayFor(PayLost);
            Purse.Earn(Pay);
            if (Purse.Worn(Shelf.Aboard).Potion) Purse.Give(Brew.Healing, 1);
            Purse.SetLost(0);
            Films.PrepareBreak();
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
                    life.Heal(life.Full * Beat * (life.Who == Who.Commander ? 0.025f : life.Who == Who.Guard && life.Share < 0.35f ? 0.002f : 0.012f)); // a grave wound does not close by itself: that takes a potion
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
            Purse.MarkLost();
            if (Game.Homeward) Films.PrepareBreak(); // so that it is there when they are home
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
            int now = Resting / stage, asleep = Sleeps(now, Mathf.Max(1, now - Mathf.CeilToInt(Began / (float)stage)), RoyalPath.Instance.Count / stage);
            dozes = true;
            if (asleep < 2) { skip = 0; return; }
            Saga.Keep();
            CountFallen();
            StartAt((now + asleep) * stage);
            skip = Doze();
            Game.Save(Began, skip);
            Curtain.Load(Game.World, "Some hours later", Game.Homeward ? "The king has fallen asleep. The wheels roll on through the night, mile after mile, and for once nothing comes out of the trees." : "The king has fallen asleep over his thoughts. The wheels roll on through the night, mile after mile.");
        }

        /// The errand is done: now it goes home, sometimes by another road.
        internal static void TurnHome()
        {
            Game.Leg = Leg.Home;
            Campaign.Homeward();
            Missions.Turn();
            Saga.Keep();
            CountFallen();
            StartAt(0);
            Night = UnityEngine.Random.Range(1, int.MaxValue); // others wait there. The king's sleep is decided when the other road is there
            Game.Save(0, skip);
            Curtain.Load(Game.World, "The Way Home", Campaign.Now.Turning);
        }

        // ---- Another try

        /// After a defeat from the last resting place, after a victory on with the next evening in the castle.
        public void TryAgain()
        {
            if (Outcome == Outcome.Walking || Leaving) return;
            Leaving = true;
            if (Outcome == Outcome.Won) { Films.Break(Game.NextEvening); return; }
            Began = Resting;
            Score.Set(scoreThen);
            Renown.Set(renownThen);
            Purse.ForgetLost();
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
