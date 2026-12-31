using UnityEngine;
using UnityEngine.UI;

namespace ProtectTheKing
{
    /// What is special about an errand. They are saved by the errand, not by this number.
    public enum Rule { None, Candle, Gather, Lamps, Cargo, Secret, Rider, Hunt, Trap }

    /// What an errand asks for besides arriving: things to be found, glass that must not break, a prisoner who works at his ropes. One of them runs on each way, as an Adventure of its own (see MissionRules).
    /// Its counts are saved with the errand. After a defeat they stand as they stood at the last resting place.
    public sealed class Missions : MonoBehaviour
    {
        struct Notes { public int Got; public float Left; public bool Bad, Slain; }

        static Notes now = new Notes { Left = 1 }, kept = now;

        /// So many have been found, broken or let go; and how much is left of what runs out, 1 to 0.
        internal static int Got { get => now.Got; set => now.Got = value; }
        internal static float Left { get => now.Left; set => now.Left = Mathf.Clamp01(value); }
        /// It did not go as it should: other words are said at the end, and it pays less.
        internal static bool Bad { get => now.Bad; private set => now.Bad = value; }
        /// The named one is dead.
        internal static bool Slain { get => now.Slain; set => now.Slain = value; }

        /// How well enemies hear and see them, and how brightly their lamps burn: 1 is usual.
        internal static float Loud { get; set; } = 1;
        internal static float Lamps { get; set; } = 1;

        internal static Missions Instance { get; private set; }
        /// Nobody can leave yet.
        internal static bool Holds => Instance != null && Instance.run != null && Instance.run.Holding;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void NewGame() { Fresh(); Loud = Lamps = 1; }

        // ---- What is written down

        /// Another errand begins.
        internal static void Fresh() => kept = now = new Notes { Left = 1 };

        /// The way home: what went wrong stays wrong, everything else is counted anew.
        internal static void Turn() { now.Got = 0; now.Left = 1; }

        internal static string Write()
        {
            kept = now;
            return now.Got + "," + Mathf.RoundToInt(now.Left * 1000) + "," + (now.Bad ? 1 : 0) + "," + (now.Slain ? 1 : 0);
        }

        internal static void Read(string words)
        {
            Fresh();
            var parts = (words ?? "").Split(',');
            if (parts.Length < 4 || !int.TryParse(parts[0], out int got) || !int.TryParse(parts[1], out int left)) return;
            kept = now = new Notes { Got = got, Left = Mathf.Clamp01(left * 0.001f), Bad = parts[2] == "1", Slain = parts[3] == "1" };
        }

        // ---- On the way

        Mission run;
        MissionPlace place;
        float nextLook, helloAt;
        bool placed;

        void Awake()
        {
            Instance = this;
            now = kept;
            Loud = Lamps = 1;
        }

        void OnDestroy() { if (Instance != this) return; Instance = null; Loud = Lamps = 1; }

        void Update()
        {
            if (Time.time < nextLook) return;
            nextLook = Time.time + 0.5f;
            var king = King.Instance;
            var path = RoyalPath.Instance;
            if (Campaign.Travels && Adventures.Instance != null && king != null && path != null && !Journey.Over && !Story.Plays)
            {
                if (run == null || run.Cleared)
                {
                    run = Mission.For(Campaign.Now, Game.Homeward);
                    if (run != null) { Adventures.Instance.Follow(run, 0); helloAt = Journey.Began == 0 ? Time.time + 13 : 0; } // first the task itself is told
                }
                if (helloAt > 0 && Time.time > helloAt) { helloAt = 0; if (run != null && !run.Cleared) AdventureScreen.Tell(run.Hello, 5); }
                // What stands there tonight is put up before anybody can see it.
                if (!placed && (Game.Homeward ? king.PathIndex < 90 : king.PathIndex > path.Count - 170)) { placed = true; Place(); }
            }
            Tell();
        }

        MissionPlace Place()
        {
            if (place != null || Campaign.Now.Dress == null || Adventures.Instance == null) return place;
            place = new MissionPlace();
            if (!Adventures.Instance.Follow(place, 0)) place = null;
            return place;
        }

        /// The end of a way: did it go well?
        internal static void Judge()
        {
            if (Instance == null || Instance.run == null || Instance.run.Cleared || Bad && !(Game.Homeward && Slain)) return; // only a hunt can still turn out well on the way home
            Bad = !Instance.run.Well;
            if (Game.Homeward && !Bad) Score.Win(200, "The errand went well from beginning to end");
        }

        /// The scene at the place is about to begin: what belongs there has to stand.
        internal static void Arrive() { if (Instance != null) { Instance.placed = true; Instance.Place()?.Hurry(); } }
        /// It is done: the lights of the place go on.
        internal static void Kindle() { if (Instance != null && Instance.place != null) Instance.place.Lit = true; }
        /// The scene at the place is over.
        internal static void After() { if (Instance != null && Instance.run != null && !Instance.run.Cleared) Instance.run.After(); }
        /// He who rides along gets down there. Null when nobody rides.
        internal static Figure StepDown(Vector3 at, Vector3 way) => Instance != null && Instance.run is RuleRider rider ? rider.StepDown(at, way) : null;

        // ---- The sign on the left: what it is about, and how it stands

        Canvas sign;
        Text words;
        Image line, whole;
        int shows = int.MinValue;
        const float Wide = 176, LineWide = 160;

        void Tell()
        {
            bool on = run != null && !run.Cleared && run.Told && !Journey.Over && !Story.Plays && (Commander.Instance == null || !Commander.Instance.WheelOpen);
            if (sign == null) { if (!on) return; Build(); }
            if (sign.enabled != on) sign.enabled = on;
            if (!on) return;
            int state = run.State;
            if (state != shows) { shows = state; words.text = run.Words; } // words are only made when something has changed
            float share = run.Share;
            whole.enabled = line.enabled = share >= 0;
            if (share < 0) return;
            line.rectTransform.sizeDelta = new Vector2(LineWide * share, 4);
            line.color = share < 0.3f ? MenuKit.Red : MenuKit.Gold;
        }

        void Build()
        {
            sign = MenuKit.Layer("Errand", 11, transform, out var root);
            Vector2 corner = new Vector2(0, 1);
            var back = MenuKit.Box("Errand", root, new Vector2(0, 0.5f), new Vector2(16, 146), new Vector2(Wide, 40), new Color(0.02f, 0.03f, 0.045f, 0.55f));
            words = MenuKit.Label("Words", back.transform, corner, new Vector2(8, -4), new Vector2(LineWide, 22), 15, TextAnchor.MiddleLeft, MenuKit.Bone);
            whole = MenuKit.Box("Whole", back.transform, corner, new Vector2(8, -30), new Vector2(LineWide, 4), new Color(1, 1, 1, 0.12f));
            line = MenuKit.Box("Left", back.transform, corner, new Vector2(8, -30), new Vector2(LineWide, 4), MenuKit.Gold);
        }

        /// For tests: where the thing lies that is to be picked up now.
        internal static Vector3? Lies => Instance != null && Instance.run != null && !Instance.run.Cleared ? Instance.run.Lies : null;
        /// For tests: mission got,2   mission left,0.05   mission tell.
        internal static string Test(string how)
        {
            var parts = how.Split(',');
            if (parts[0] == "got") Got = int.Parse(parts[1]);
            if (parts[0] == "left") Left = float.Parse(parts[1], System.Globalization.CultureInfo.InvariantCulture);
            var it = Instance != null ? Instance.run : null;
            return Campaign.Now.Key + " " + Campaign.Now.Rule + (it == null || it.Cleared ? ", nothing runs" : ", " + it.GetType().Name + " \"" + it.Words + "\", well " + it.Well + ", holding " + it.Holding + it.Tells) + ", written " + now.Got + " " + now.Left.ToString("0.00")
                + (now.Bad ? " bad" : "") + (now.Slain ? " slain" : "") + ", loud " + Loud + ", lamps " + Lamps + ", place " + (Instance != null && Instance.place != null ? Instance.place.Tells : "none");
        }
    }

    /// The rule of one errand while it runs. It goes along with the king from beginning to end.
    abstract class Mission : Adventure
    {
        protected Errand Errand => Campaign.Now;
        internal bool Cleared { get; private set; }
        public override bool Stays => !Done;
        public override bool Seen() => false;
        public override bool Prepare() { last = King != null ? King.Position : default; return true; }
        public override void Frame(float dt, float now) { }
        public override void Clear() { Cleared = true; base.Clear(); }

        /// The first thing that is said about it.
        internal virtual string Hello => Errand.How;
        /// For the sign: whether there is one, what it says, a number that changes with the words, and how much is left (less than 0: no line).
        internal virtual bool Told => true;
        internal abstract string Words { get; }
        internal virtual int State => Missions.Got;
        internal virtual float Share => Missions.Left;
        internal virtual bool Well => true;
        internal virtual bool Holding => false;
        internal virtual Vector3? Lies => null;
        internal virtual void After() { }
        internal virtual string Tells => "";

        Vector3 last;
        float stoodFor, beatAt;
        /// Seconds since the last beat.
        protected float Step { get; private set; }
        /// The king has not come on for a moment.
        protected bool Stands { get; private set; }

        public override void Beat(float now)
        {
            Step = beatAt > 0 ? Mathf.Min(now - beatAt, 1) : 0;
            beatAt = now;
            bool still = (King.Position - last).sqrMagnitude < 0.0036f;
            last = King.Position;
            stoodFor = still ? stoodFor + Step : 0;
            Stands = stoodFor > 1.5f;
        }

        /// The rule of this errand on this way, or null: then arriving is enough.
        internal static Mission For(Errand errand, bool home)
        {
            switch (errand.Rule)
            {
                case Rule.Candle: return home ? null : new RuleCandle();
                case Rule.Gather: case Rule.Lamps: return home ? null : new RuleGather();
                case Rule.Cargo: return home ? null : new RuleCargo();
                case Rule.Secret: return new RuleSecret();
                case Rule.Rider: return home == errand.RidesHome ? new RuleRider() : null;
                case Rule.Hunt: return Missions.Slain ? null : new RuleHunt();
                case Rule.Trap: return home ? new RuleHunt() : new RuleTrap();
                default: return null;
            }
        }
    }
}
