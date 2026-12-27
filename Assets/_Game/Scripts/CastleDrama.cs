using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace ProtectTheKing
{
    /// The small dramas of an evening at home: something between people that the commander can take a hand in, or walk past. Each has several ways to begin and to end.
    /// This part chooses what comes next, keeps quiet between two of them, plays them one at a time, and clears the stage. The stories are in CastleDramaTales and CastleDramaNights, who plays in them in CastleDramaCast.
    public sealed partial class CastleDrama : MonoBehaviour
    {
        sealed class Tale
        {
            public string key;
            public bool big;     // rarer, and never two of them close together
            public int ways, from; // how many ways it can go; after how many errands it comes for the first time
            public Func<int, IEnumerator> play;
        }

        Tale[] tales;
        Tale now_;
        readonly Stack<IEnumerator> acts = new Stack<IEnumerator>();
        float taleAt, bigAt, taleSince, goalAt, gripped, echoAt, thinkTale;
        int way, picked, tonight;
        Vector3 goal;
        bool carries;   // the story has put something into his hands
        bool asked_;
        bool fights;    // something that bites belongs to this story

        public static CastleDrama Instance { get; private set; }
        /// A small story is being played in the castle right now, and where.
        public static bool Plays => Instance != null && Instance.now_ != null;
        public static Vector3 At { get; private set; }

        CastleLife home;
        Transform player;

        void Awake() { Instance = this; home = GetComponent<CastleLife>(); }
        void OnDestroy() { if (Instance == this) Instance = null; }

        /// The evening begins.
        internal void Begin(Transform commander)
        {
            player = commander;
            End();
            tales ??= AllTales();
            float now = Time.time;
            taleAt = now + (Campaign.Done == 0 ? Random.Range(22f, 34f) : Random.Range(30f, 80f));
            bigAt = now + (Campaign.Done == 0 ? 150 : Random.Range(40f, 200f));
            echoAt = now + Random.Range(18f, 45f);
            tonight = 0;
        }

        /// Those of the story take up room like everybody else.
        internal void Room(Action<UnityEngine.Object, Vector3, float> take) { foreach (var one in cast) if (one.own && one.There) take(one.man != null ? (UnityEngine.Object)one.man : one.body, one.At, 0.4f); }

        /// Everything is as before: people go back to their work, things vanish. Whoever was in the middle of something is left alone.
        internal void End()
        {
            bool was = now_ != null;
            now_ = null;
            acts.Clear();
            if (was && asked_ && Choice.Open) Choice.Close();
            asked_ = false;
            if (carries && Burden.Now != null) Burden.Take(Cargo.None);
            carries = fights = false;
            gripped = 0;
            PutHorseBack();
            ClearStage();
            if (!was) return;
            AdventureScreen.Aim("");
            taleAt = Time.time + (tonight < 2 ? Random.Range(95f, 150f) : Random.Range(130f, 220f));
            home.RaidAt = Mathf.Max(home.RaidAt, Time.time + 55);
        }

        /// After something big nothing small for a while.
        internal void Quiet(float seconds) => taleAt = Mathf.Max(taleAt, Time.time + seconds);

        /// Nothing else has the commander's ear now.
        bool Idle => Campaign.AtCastle && !CastleLife.Raided && !CastleLife.Coming && !Campaign.Asking && !Story.Plays && !Journey.Over && !Guard.Alarmed && !Choice.Open && !Curtain.Covers && !home.Busy && Burden.Now == null && !CastleLife.Aloft;

        /// Called by CastleLife in every frame of an evening at home.
        internal void Live(float now)
        {
            if (now_ == null)
            {
                if (now < thinkTale) return;
                thinkTale = now + 0.5f;
                if (now < taleAt && now < echoAt) return;
                if (!Idle) { taleAt = Mathf.Max(taleAt, now + 6); echoAt = Mathf.Max(echoAt, now + 8); return; }
                if (now >= echoAt) { echoAt = now + Random.Range(200f, 330f); if (Echo() is IEnumerator end) { Play(new Tale { key = "Echo" }, 0, end); return; } }
                if (now >= taleAt) Next(now);
                return;
            }
            if (CastleLife.Raided || !Campaign.AtCastle || Journey.Over || Story.Plays || Guard.Alarmed && !fights) { End(); return; }
            foreach (var one in cast) one.Frame(Mathf.Min(Time.deltaTime, 0.1f));
            TurnShines();
            if (acts_) return;
            acts_ = true;
            try { Step(); } finally { acts_ = false; }
            if (acts.Count == 0) { bool saves = now_ != null && now_.key != "Echo"; End(); if (saves) Remember(); }
        }
        bool acts_;

        /// One step of the story. A part that is yielded is played to its end before the story goes on.
        void Step()
        {
            for (int guard = 0; guard < 20 && acts.Count > 0; guard++)
            {
                var act = acts.Peek();
                if (!act.MoveNext()) { if (acts.Count > 0 && acts.Peek() == act) acts.Pop(); continue; }
                if (act.Current is IEnumerator deeper) { acts.Push(deeper); continue; }
                return;
            }
        }

        /// What has not been told for the longest time, by and large.
        void Next(float now)
        {
            bool big = now > bigAt && Random.value < 0.6f;
            var best = Choose(big, out int how);
            if (best == null) { taleAt = now + 20; return; }
            if (big) bigAt = now + Random.Range(330f, 540f);
            Play(best, how, best.play(how));
        }

        Tale Choose(bool big, out int how)
        {
            how = 0;
            Tale best = null;
            float most = float.MinValue;
            foreach (var one in tales)
            {
                if (one.big != big || Campaign.Done < one.from) continue;
                int ago = Chronicle.Ago(one.key);
                if (ago < Mathf.Min(6, Chronicle.Told - 1)) continue;
                float worth = Mathf.Min(ago, 20) + Random.Range(0f, 9f) + Chronicle.Of("wish." + one.key) * 12;
                if (worth > most) { most = worth; best = one; }
            }
            if (best == null) return null;
            // Never the way it went the last time.
            int last = Chronicle.Of(best.key) - 1;
            how = Random.Range(0, best.ways);
            if (how == last) how = (how + 1) % best.ways;
            return best;
        }

        /// For tests: what would be told next, one after the other, every fourth a big one. Nothing of it is remembered.
        internal string Order(int many)
        {
            string before = Chronicle.Write();
            var seen = new List<string>();
            int nearest = 99, same = 0;
            var ways = new Dictionary<string, int>();
            var words = new System.Text.StringBuilder();
            for (int i = 0; i < many; i++)
            {
                var one = Choose(i % 4 == 3, out int how);
                if (one == null) { words.Append(" -"); continue; }
                int at = seen.LastIndexOf(one.key);
                if (at >= 0) nearest = Mathf.Min(nearest, seen.Count - at);
                if (ways.TryGetValue(one.key, out int last) && last == how) same++;
                ways[one.key] = how;
                seen.Add(one.key);
                Chronicle.Tell(one.key);
                Chronicle.Note(one.key, how + 1);
                words.Append(' ').Append(one.key).Append(how);
            }
            Chronicle.Read(before);
            return tales.Length + " stories; the same one again after " + nearest + " at the soonest, " + same + " times in the same way as before:" + words;
        }

        void Play(Tale tale, int how, IEnumerator first)
        {
            now_ = tale;
            way = how;
            taleSince = Time.time;
            goalAt = gripped = 0;
            picked = -1;
            At = player.position;
            acts.Clear();
            acts.Push(first);
            if (tale.key == "Echo") return;
            tonight++;
            Chronicle.Tell(tale.key);
            Chronicle.Note(tale.key, how + 1);
            Chronicle.Drop("wish." + tale.key);
        }

        /// The reign is written down, so that what happened tonight is not forgotten.
        static void Remember() { if (Campaign.AtCastle && !Journey.Over) Game.Save(0, 0); }

        /// For tests: this story now, and in this way.
        internal string StartTale(string key, string how)
        {
            if (!Campaign.AtCastle || CastleLife.Raided) return "not now";
            End();
            tales ??= AllTales();
            foreach (var one in tales)
                if (string.Equals(one.key, key, StringComparison.OrdinalIgnoreCase))
                {
                    int which = int.TryParse(how, out int n) ? n % one.ways : Random.Range(0, one.ways);
                    Play(one, which, one.play(which));
                    return "story " + one.key + ", way " + which;
                }
            return "no such story; there are " + string.Join(" ", Array.ConvertAll(tales, t => t.key));
        }

        internal string Tells => now_ == null ? "no story, next in " + (taleAt - Time.time).ToString("0") + " s, raid in " + (home.RaidAt - Time.time).ToString("0") + " s" : now_.key + " way " + way + ", " + (Time.time - taleSince).ToString("0") + " s, cast " + string.Join(" ", cast.ConvertAll(a => a.name + (a.There ? "" : "(gone)") + " " + Walker.Flat(a.At - player.position).magnitude.ToString("0"))) + ", goal " + Walker.Flat(goal - player.position).magnitude.ToString("0") + " m, step '" + stepped + "'";
        string stepped = "";

        // ---- What a story is made of

        static IEnumerator Rest(float seconds) { float until = Time.time + seconds; while (Time.time < until) yield return null; }

        static IEnumerator Go(Actor who, Vector3 place, float pace, float longest)
        {
            who.GoTo(place, pace);
            float until = Time.time + longest;
            yield return null;
            while (Time.time < until && !who.Arrived) yield return null;
        }

        bool Close(Vector3 place, float near) => Walker.Flat(player.position - place).sqrMagnitude < near * near && Mathf.Abs(player.position.y - place.y) < 4;

        /// Shows where he could go. True when he is there.
        bool Lead(Vector3 place, string what, float near = 3)
        {
            bool there = Close(place, near);
            goal = At = place;
            stepped = what;
            if (Time.time > goalAt) { goalAt = Time.time + 3; AdventureScreen.Aim(there ? what : what + ": " + home.Whither(place)); }
            if (acting) Pretend(place, there);
            return there;
        }

        /// Only words, no place.
        void Hint(string what) { stepped = what; if (Time.time > goalAt) { goalAt = Time.time + 5; AdventureScreen.Aim(what); } }

        bool Use(string words)
        {
            if (!Prompts.Offer(Tell(words), -1, 5)) return false;
            return Controls.Down(Act.Use) || acting && Time.time > pretendAt;
        }

        /// The button held long enough.
        /// how, at: what his hands do meanwhile, and where.
        bool Keep(string words, float seconds, Labour how = Labour.None, Vector3 at = default)
        {
            bool on = Prompts.Offer(Tell(words, true), Mathf.Clamp01(gripped / seconds), 5) && (Controls.Held(Act.Use) || acting);
            if (on && how != Labour.None) WorkHands.Show(how, at);
            gripped = Mathf.Max(0, gripped + (on ? Time.deltaTime : -Time.deltaTime * 0.6f));
            if (gripped < seconds) return false;
            gripped = 0;
            return true;
        }

        /// A question with up to three cards; the answer is in picked, -1 when he turns away.
        IEnumerator Ask(string title, string words, params string[] cards)
        {
            picked = -1;
            bool done = false;
            float until = Time.time + 6;
            while (!asked_)
            {
                if (Time.time > until || Campaign.Asking) yield break;
                if (Choice.Ask(title, words, true, card => { picked = card; done = true; }, cards)) asked_ = true; else yield return null;
            }
            float opened = Time.unscaledTime;
            while (!done && Choice.Open) { if (acting && Time.unscaledTime > opened + 1.6f) Choice.Choose(Mathf.Min(pretends, cards.Length / 2 - 1)); yield return null; }
            asked_ = false;
            goalAt = 0;
        }

        /// Somebody comes running and calls him. He waits a moment for an answer, whatever it is.
        IEnumerator Fetch(Actor who, string call, float longest = 16)
        {
            if (who == null) yield break;
            if (Walker.Flat(who.At - player.position).magnitude > 34 && Unseen(player.position, 14, 26, out var from)) who.Warp(from, player.position - from);
            float until = Time.time + longest, step = 0;
            bool called = false;
            while (Time.time < until && !Close(who.At, 3.1f))
            {
                if (Time.time > step) { step = Time.time + 0.3f; Vector3 to = Walker.Flat(player.position - who.At); if (Creature.OnGround(player.position + Vector3.down - to.normalized * 1.7f, 2.5f, out var by)) who.GoTo(by, who.man != null && who.man.Child ? 3.2f : 3.4f); }
                if (!called && Close(who.At, 14)) { called = true; who.Say("Captain! Captain!", 0.7f); }
                yield return null;
            }
            who.Stop();
            Vector3 way = player.position - who.At;
            who.Face(way);
            who.figure.LookAt(player.position + Vector3.up * 0.6f);
            who.Play(Gesture.Beckon);
            yield return Rest(0.7f);
            Cry_(who, call);
            yield return Rest(1.6f);
            who.figure.LookAhead();
        }

        /// Says it loudly enough that it is not lost.
        static void Cry_(Actor who, string words) { if (!who.Say(words, 0.95f)) CommandScreen.Say(who.name + ": " + words); }

        /// A place on the walkable ground from which one can come on foot, and that he does not see.
        static bool Unseen(Vector3 near, float least, float most, out Vector3 place)
        {
            for (int i = 0; i < 40; i++)
            {
                Vector3 wish = near + Quaternion.Euler(0, Random.Range(0f, 360f), 0) * Vector3.forward * Random.Range(least, most);
                if (!Creature.OnGround(wish, 2, out place) || Ambushes.InView(place, 1)) continue;
                float path = Summons.Path(place, near + Vector3.down);
                if (path > 0 && path < most * 2.2f) return true;
            }
            place = near;
            return false;
        }

        /// A place of a kind that he can walk to, rather not too far. The commander's own place if there is none.
        Vector3 Site(Nook nook, float least, float most, out Vector3 look)
        {
            var spots = CastleSpots.Instance;
            for (int i = 0; i < 8; i++)
            {
                int at = spots.Some(nook, player.position, least, most * (1 + i * 0.3f));
                if (at < 0 || Summons.Path(spots[at].at, player.position + Vector3.down) <= 0) continue;
                look = spots[at].look;
                return spots[at].at;
            }
            int any = spots.Nearest(nook, player.position);
            look = any >= 0 ? spots[any].look : player.position + player.forward * 3;
            return any >= 0 ? spots[any].at : player.position + Vector3.down;
        }

        static Vector3 Ground_(Vector3 wish) => Creature.OnGround(wish, 2.5f, out var ground) ? ground : wish;
        static string One(params string[] words) => CastleLines.Any(words);

        static readonly Dictionary<string, string> told = new Dictionary<string, string>();
        static bool toldTouch;
        /// The words for the use button, made only once.
        static string Tell(string words, bool hold = false)
        {
            if (toldTouch != Controls.Touch) { toldTouch = Controls.Touch; told.Clear(); }
            string key = hold ? words + "_" : words;
            if (!told.TryGetValue(key, out string all)) told[key] = all = hold ? Controls.TellHold(Act.Use, words) : Controls.Tell(Act.Use, words);
            return all;
        }

        static void KingSays(string words) => Speech.Say("King", King.Instance.Position + Vector3.up * 1.7f, words, 0.9f);

        void Good(int points, string why) { Score.Win(points, why); Renown.Earn(Mathf.Max(2, points / 4), why); Sounds.Play(Noise.Chime, 0.4f); }
        static void Bad(int points, string why) => Score.Win(-Mathf.Min(Score.Points, points), why);
        void Carry(Cargo what) { Burden.Take(what); carries = what != Cargo.None; }
        static void Mend_() { if (Commander.Instance != null && Commander.Instance.TryGetComponent<Life>(out var life)) life.Heal(life.Full); }

        // ---- A test play without anybody at the keys

        internal bool acting;
        internal int pretends;
        float pretendAt, stepAt;

        /// He is where the story wants him, a moment later.
        void Pretend(Vector3 place, bool there)
        {
            if (there) { if (Time.time > stepAt) { stepAt = Time.time + 1; Vector3 to = Walker.Flat(place - player.position); if (to.sqrMagnitude > 0.2f) { player.rotation = Quaternion.LookRotation(to); } } return; }
            pretendAt = Time.time + 1.2f;
            if (Time.time < stepAt) return;
            stepAt = Time.time + 1.6f;
            Vector3 off = Walker.Flat(player.position - place);
            home.Put(place, off.sqrMagnitude > 0.1f ? off : Vector3.forward, 1.6f);
        }
    }
}
