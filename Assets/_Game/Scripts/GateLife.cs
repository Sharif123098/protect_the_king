using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace ProtectTheKing
{
    /// The life at the outer gate while the king is at home: the winch and the one who turns it, the guards before the gate and what one talks about with them, and what they ask for.
    [DefaultExecutionOrder(65)] // after CastleLife
    public sealed partial class GateLife : MonoBehaviour
    {
        const float Near = 2.5f, Crank = 0.27f; // how near one talks; how far the bar of the winch is from its axle
        const float HisEnd = -0.42f, MyEnd = 0.42f; // where the keeper and the commander stand at the winch, along its axle

        [SerializeField] Sentry keeper;
        [SerializeField] Transform winchStand; // z along the axle, x into the wall
        [SerializeField] Figure[] strangers = new Figure[0];
        [SerializeField] Light lantern;
        [SerializeField] Vector3[] road = new Vector3[0]; // from the gate outwards, 2 m apart
        [SerializeField] float axle = 0.95f;

        public static GateLife Instance { get; private set; }

        Transform player;
        bool home, cranks, saidOut, toldWord;
        float ticksAt, keepUntil, attendUntil, saidOpen;
        IAnswers near, talks;
        readonly Dictionary<string, string> words2 = new Dictionary<string, string>();
        string speak, hatchWords, callDown;

        public void Assign(Sentry keeper, Transform winchStand, float axle, Figure[] strangers, Light lantern, Vector3[] road)
        { this.keeper = keeper; this.winchStand = winchStand; this.axle = axle; this.strangers = strangers; this.lantern = lantern; this.road = road; }

        internal Vector3[] Road => road;

        void Awake() => Instance = this;
        void OnDestroy() { if (Instance == this) Instance = null; NightLights.Far.Remove(guestGlow); }

        void OnEnable() { Gatehouse.LeftOpen += OnLeftOpen; Tower.TorchFell += OnTorch; Tower.Named += OnNamed; }
        void OnDisable() { Gatehouse.LeftOpen -= OnLeftOpen; Tower.TorchFell -= OnTorch; Tower.Named -= OnNamed; }

        void Start()
        {
            var found = GameObject.FindWithTag("Player");
            if (found != null) player = found.transform;
            foreach (var one in strangers) one.gameObject.SetActive(false);
            if (lantern != null) lantern.enabled = false;
        }

        // ---- Places

        static Vector3 Right => new Vector3(CastleGate.Inward.z, 0, -CastleGate.Inward.x);
        /// Metres inside the gate; below 0 outside.
        internal static float Side(Vector3 place) => Vector3.Dot(place - CastleGate.Place, CastleGate.Inward);
        static float Aside(Vector3 place) => Vector3.Dot(place - CastleGate.Place, Right);
        static bool Level(Vector3 place) => Mathf.Abs(place.y - CastleGate.Place.y) < 4;
        static Vector3 On(Vector3 place) => Creature.OnGround(place, 3, out var ground) ? ground : place;
        internal static Vector3 Out(float right, float away) => On(CastleGate.Place - CastleGate.Inward * away + Right * right);
        static Vector3 In(float right, float away) => On(CastleGate.Place + CastleGate.Inward * away + Right * right);

        string Words(Act act, string what, bool hold = false)
        {
            if (!words2.TryGetValue(what, out string all)) words2[what] = all = hold ? Controls.TellHold(act, what) : Controls.Tell(act, what);
            return all;
        }

        // ---- The evening

        void Update()
        {
            if (player == null || CastleGate.Instance == null || Time.timeScale == 0) return;
            float now = Time.time;
            bool is_ = CastleLife.Home;
            if (is_ != home) { home = is_; if (home) Begin(now); else End(); }
            if (!home) return;
            Shine();
            if (now >= ticksAt) { ticksAt = now + 0.2f; Tick(now); }
            if (keeper != null && keeper.Borrowed && CastleGate.Winds && keeper.isActiveAndEnabled && atWinch) Turn(keeper.Figure);
            if (Journey.Over || Story.Plays || Choice.Open || Tower.Busy) return;
            Offers(now);
        }

        void Begin(float now)
        {
            Gatehouse.Begin();
            words2.Clear();
            speak = Controls.Tell(Act.Use, "speak with the stranger");
            hatchWords = Controls.Tell(Act.Use, "look through the hatch");
            callDown = Controls.Tell(Act.Use, "call down to the stranger");
            saidOut = toldWord = false;
            plea = Plea.None;
            talks = null;
            BeginVisits(now);
        }

        void End()
        {
            if (keeper != null) keeper.Borrowed = false;
            EndVisit();
            EndPlea();
            later = null;
        }

        bool atWinch;

        void Tick(float now)
        {
            Gatehouse.Count(now);
            Visits(now);
            Pleas(now);
            near = Nearest();
            if (talks != null && !Choice.Open && (now > attendUntil || (talks.Position - player.position).sqrMagnitude > 16)) { talks.Attend(false, default); talks = null; }

            // The one at the winch does his work whoever has asked for it.
            if (keeper != null && keeper.isActiveAndEnabled && !keeper.Down && talks != (IAnswers)keeper)
            {
                if (CastleGate.Winds) keepUntil = now + 1.4f;
                bool works = now < keepUntil && !keeper.Fights;
                keeper.Borrowed = works;
                atWinch = false;
                if (works)
                {
                    Vector3 stand = winchStand.TransformPoint(-0.62f, 0, HisEnd);
                    if (Walker.Flat(stand - keeper.Position).sqrMagnitude > 0.12f) { keeper.Figure.Rest(); keeper.Walker.Face(Vector3.zero); keeper.Walker.GoTo(stand, 2.4f, 0.12f); }
                    if (Walker.Flat(stand - keeper.Position).sqrMagnitude < 0.35f) { keeper.Walker.Stop(); keeper.Walker.Face(winchStand.right); atWinch = CastleGate.Winds; if (!atWinch) keeper.Figure.Rest(); }
                }
            }
            if (CastleGate.Waits && now > saidOpen) { saidOpen = now + 7; Speech.Say(keeper != null ? keeper.Title : "Gate guard", CastleGate.Place + CastleGate.Inward * 3 + Vector3.up * 1.6f, "Step out from under the iron, Captain!", 0.85f); }

            // Those before the gate when something comes.
            if (CastleLife.Raided && CastleLife.Loud && !saidOut && CastleGate.Shut)
                foreach (var one in Sentry.All)
                    if (one.Outside && !one.Down && Side(one.Position) < 0) { saidOut = true; Speech.Say(one.Title, one.Position + Vector3.up * 1.6f, "We are still out here! Backs to the gate!", 0.85f); break; }
            if (!CastleLife.Raided) saidOut = false;

            // The messenger cannot walk through iron.
            if (Campaign.Asking && CastleGate.Shut && !Gatehouse.Danger && Level(player.position) && Side(player.position) < -0.5f && Side(player.position) > -60)
            {
                Gatehouse.SetOpen(true, "messenger");
                Speech.Say(keeper != null ? keeper.Title : "Gate guard", CastleGate.Place + Vector3.up * 1.6f, "The king's messenger! Open the gate!", 0.9f);
            }
        }

        void OnLeftOpen()
        {
            if (keeper == null || keeper.Down || Gatehouse.Danger || (keeper.Position - player.position).sqrMagnitude > 1600) return;
            Speech.Say(keeper.Title, keeper.Position + Vector3.up * 1.6f, Gatehouse.OpenFor < 90 ? "The gate is still open, Captain. I do not like it." : Random.value < 0.5f ? "An open gate at night! My father turns in his grave." : "Shall I shut it, Captain? One word is enough.", 0.55f);
        }

        // ---- The winch

        /// Both hands on the bar between the wheels.
        void Hands(float end, out Vector3 left, out Vector3 right)
        {
            float a = CastleGate.Winch != null ? CastleGate.Winch.localEulerAngles.z * Mathf.Deg2Rad : 0;
            var bar = new Vector3(Mathf.Cos(a) * Crank, axle + Mathf.Sin(a) * Crank, end);
            left = winchStand.TransformPoint(bar + new Vector3(0, 0, 0.17f));
            right = winchStand.TransformPoint(bar - new Vector3(0, 0, 0.17f));
        }

        void Turn(Figure who) { Hands(HisEnd, out var left, out var right); who.Work(Labour.Winch, left, right, 0.85f); }

        bool OffersWinch(Vector3 feet)
        {
            Vector3 at = winchStand.InverseTransformPoint(feet);
            if (Mathf.Abs(at.z) > 1.5f || at.x < -1.7f || at.x > 0.4f || Mathf.Abs(at.y - 1) > 1.6f || Vector3.Dot(player.forward, winchStand.right) < 0.25f || CastleGate.Broken) { cranks = false; return false; }
            bool moves = CastleGate.Moving, shut = CastleGate.Shut;
            float share = moves ? shut ? 1 - CastleGate.Wide : CastleGate.Wide : -1;
            string what = moves ? Words(Act.Use, "turn the winch", true) : shut ? Words(Act.Use, "open the gate with the winch", true) : Words(Act.Use, "shut the gate with the winch", true);
            if (!Prompts.Offer(what, share, 2)) return true;
            if (Controls.Down(Act.Use))
            {
                cranks = true;
                if (!moves) { Gatehouse.SetOpen(shut, "commander"); if (keeper != null && !keeper.Down) Speech.Say(keeper.Title, keeper.Position + Vector3.up * 1.6f, shut ? "Together, Captain! And up!" : "Down with it! Slowly, slowly!", 0.6f); }
            }
            if (!cranks || !Controls.Held(Act.Use)) { cranks = false; return true; }
            if (!CastleGate.Moving) return true;
            CastleGate.Crank();
            Hands(MyEnd, out var left, out var right);
            WorkHands.Show(Labour.Winch, left, right);
            return true;
        }

        // ---- The wings

        float pushUntil, refusedAt;
        int pushed = -1;

        /// Beside a wing one moves that wing, before the middle both.
        bool OffersLeaf(Vector3 feet, float now)
        {
            if (pushed >= 0 && now < pushUntil) Lean(pushed == 2 ? 0 : pushed);
            else pushed = -1;
            if (CastleGate.Broken || CastleLife.Raided && CastleGate.Shut || comes == Comes.Enters || !Level(feet)) return false;
            Vector3 middle = CastleGate.Place + CastleGate.Inward * 0.8f;
            float side = Side(feet) - 0.8f, aside = Aside(feet);
            if (Mathf.Abs(side) > 4.2f || Mathf.Abs(aside) > 4) return false;
            int which = -1;
            bool left = CastleGate.LeafOpen(0), right = CastleGate.LeafOpen(1);
            if (left == right && Mathf.Abs(aside) < 0.6f && Mathf.Abs(side) > 1.1f && Mathf.Abs(side) < 3.6f && Vector3.Dot(player.forward, Walker.Flat(middle - feet).normalized) > 0.94f) which = 2;
            else
            {
                float best = 0.8f;
                for (int i = 0; i < 2; i++)
                {
                    Vector3 to = Walker.Flat(CastleGate.LeafPlace(i) - feet);
                    float dot = to.magnitude < 0.3f ? 0 : Vector3.Dot(player.forward, to.normalized);
                    if (to.sqrMagnitude < 2.7f * 2.7f && dot > best) { best = dot; which = i; }
                }
            }
            if (which < 0) return false;
            if (which == 2 ? CastleGate.Moving : CastleGate.LeafMoves(which)) return false;
            bool open = which == 2 ? left : CastleGate.LeafOpen(which);
            // Left and right as he sees them who stands there.
            bool toLeft = which != 2 && Vector3.Dot(CastleGate.LeafPlace(which) - CastleGate.LeafPlace(1 - which), player.right) < 0;
            string what = which == 2 ? open ? "shut both wings of the gate" : "open both wings of the gate" : toLeft ? open ? "shut the left wing" : "open the left wing" : open ? "shut the right wing" : "open the right wing";
            if (!Prompts.Offer(Words(Act.Use, what), -1, 1.5f) || !Controls.Down(Act.Use)) return true;
            string who = keeper != null ? keeper.Title : "Gate guard";
            Vector3 at = CastleGate.Place + CastleGate.Inward * 3 + Vector3.up * 1.6f;
            if (!open && Gatehouse.Danger && side > 0)
            {
                if (now > refusedAt) { refusedAt = now + 4; Speech.Say(who, at, "Now? With those out there? Not by my hand, Captain!", 0.85f); }
                return true;
            }
            bool iron = CastleGate.Shut;
            pushed = which;
            pushUntil = now + 1.5f;
            if (which == 2) { Gatehouse.SetLeaf(0, !open); Gatehouse.SetLeaf(1, !open); } else Gatehouse.SetLeaf(which, !open);
            if (iron) Speech.Say(who, at, which == 2 ? "Up with the iron! Aye, Captain!" : "Only the one? Wait, first the iron!", 0.7f);
            return true;
        }

        /// The hands on the wood, as long as it is within reach.
        void Lean(int which)
        {
            Vector3 at = CastleGate.LeafPlace(which), to = Walker.Flat(at - player.position);
            if (to.sqrMagnitude > 1.9f * 1.9f || Vector3.Dot(player.forward, to.normalized) < 0.6f) return;
            WorkHands.Show(Labour.Push, at - to.normalized * 0.12f, 0.8f);
        }

        /// One word and the others do it.
        void OffersCall(Vector3 feet)
        {
            if (CastleGate.Moving || CastleGate.Broken || comes == Comes.Enters) return;
            float side = Side(feet);
            bool above = Tower.AtFront, level = Level(feet) && Mathf.Abs(Aside(feet)) < 9, outside = level && side < -0.8f && side > -24, inside = level && side > 1.5f && side < 15 && Vector3.Dot(player.forward, CastleGate.Inward) < -0.55f;
            if (!above && !outside && !inside) return;
            bool shut = CastleGate.Shut;
            if (outside && !shut && side > -3) return; // on his way through
            if (!Prompts.Offer(shut ? Words(Act.Use, "call: open the gate!") : Words(Act.Use, "call: shut the gate!"), -1, -1) || !Controls.Down(Act.Use)) return;
            Sounds.Play(Noise.ManShout, 0.6f);
            string who = keeper != null ? keeper.Title : "Gate guard";
            Vector3 at = CastleGate.Place + CastleGate.Inward * 3 + Vector3.up * 1.6f;
            if (shut && Gatehouse.Danger && !outside) { Speech.Say(who, at, "Now? With those out there? Not by my hand, Captain!", 0.85f); return; }
            Gatehouse.SetOpen(shut, "keeper");
            Speech.Say(who, at, shut ? outside ? "It is the captain! Open up!" : "Up with the iron! Aye, Captain!" : outside ? "You stay out there? As you say. Shut it!" : "Down with it! Aye!", 0.85f);
        }

        // ---- Talking

        /// Whoever stands before the commander and has time.
        IAnswers Nearest()
        {
            IAnswers best = null;
            float least = Near;
            void Look(IAnswers one)
            {
                Vector3 to = one.Position + Vector3.up - player.position;
                float away = to.magnitude;
                if (away >= least || Vector3.Dot(player.forward, Walker.Flat(to).normalized) < 0.72f || !one.Hears) return;
                least = away;
                best = one;
            }
            foreach (var one in Sentry.All) Look(one);
            foreach (var one in TowerMan.All) Look(one);
            return best;
        }

        void Offers(float now)
        {
            Vector3 feet = player.position;
            if (!Campaign.AtCastle) return;
            if (OffersGuest(feet) || OffersWinch(feet) || OffersLeaf(feet, now) || Stands(now)) return;
            if (near != null && !CastleLife.Raided && !Campaign.Asking && talks == null)
            {
                if (Prompts.Offer(Words(Act.Use, "talk to " + near.Title), -1, 0.4f) && Controls.Down(Act.Use)) Talk(near, now);
                return;
            }
            if (talks == null) OffersCall(feet);
        }

        internal void Talk(IAnswers who, float now)
        {
            talks = who;
            attendUntil = now + 5;
            who.Attend(true, player.position);
            Vector3 mouth = who.Position + Vector3.up * 1.6f;
            if (Answered(who, mouth)) return;
            if (who.Haunt == Haunt.Winch && !toldWord)
            {
                toldWord = true;
                who.Figure.Play(Gesture.Hush);
                Speech.Say(who.Title, mouth, "The word tonight, Captain: '" + word.Split('|')[0] + "?' And they must say '" + word.Split('|')[1] + "'.", 0.75f);
                attendUntil = now + 7;
                return;
            }
            if (who is TowerMan up && up.Round && Random.value < 0.6f) { who.Figure.Play(Gesture.Point); Speech.Say(who.Title, mouth, RoundWatch.Report(), 0.75f); return; }
            string again = GateParley.Again(who.Title);
            if (again != null) { who.Figure.Play(Gesture.Talk); Speech.Say(who.Title, mouth, again, 0.75f); attendUntil = now + 6; return; }
            var one = GateParley.Next(who.Haunt);
            var cards = new string[one.replies.Length * 2];
            for (int i = 0; i < one.replies.Length; i++) { cards[i * 2] = one.replies[i].card; cards[i * 2 + 1] = ""; }
            who.Figure.Play(Gesture.Talk);
            bool asks = Choice.Ask(who.Title, "\"" + one.says + "\"", true, card =>
            {
                attendUntil = Time.time + 6.5f;
                if (card < 0) { Speech.Say(who.Title, mouth, Random.value < 0.5f ? "Another time, Captain." : "Yes, yes. I talk too much.", 0.7f); return; }
                var reply = one.replies[card];
                GateParley.Remember(who.Title, reply);
                who.Figure.Play(reply.trust < 0 ? Gesture.CrossArms : reply.trust > 0 ? Gesture.Nod : Gesture.Talk);
                Speech.Say(who.Title, mouth, reply.answer, 0.8f);
                if (reply.plea != Plea.None) Ask(reply.plea, who);
            }, cards);
            if (!asks) Speech.Say(who.Title, mouth, CastleLines.OfSentry, 0.6f);
        }

        // ---- What they ask for

        Plea plea;
        IAnswers asker;
        Vector3 askerPlace;
        float pleaEnds, stood;
        string seenThere;

        void Ask(Plea what, IAnswers who)
        {
            EndPlea();
            plea = what;
            asker = who;
            askerPlace = who.Position;
            pleaEnds = Time.time + 260;
            stood = 0;
            seenThere = null;
            if (what == Plea.Torch || what == Plea.Look) CastleWays.Send(Tower.Foot, "Watchtower", 60); else CastleWays.Send(who.Position);
            AdventureScreen.Aim(what == Plea.Torch ? "Climb the watchtower and throw a torch down to " + who.Title : what == Plea.Look ? "Look for the light from the watchtower, with the spyglass" : "Stand in " + who.Title + "'s place until he is warm again");
        }

        void EndPlea()
        {
            if (plea == Plea.Watch && asker != null && talks != asker) asker.Attend(false, default);
            plea = Plea.None;
            asker = null;
        }

        void Pleas(float now)
        {
            if (plea == Plea.None) return;
            if (now > pleaEnds || CastleLife.Raided || !Campaign.AtCastle || !asker.Hears && plea != Plea.Watch) { EndPlea(); return; }
            if (plea != Plea.Watch || talks == asker || !(asker is Sentry man)) return;
            // He warms his hands at the torch beside the gate.
            Vector3 fire = Out(Aside(askerPlace) > 0 ? 4.2f : -4.2f, 1.9f);
            man.Borrowed = true;
            if (Walker.Flat(fire - man.Position).sqrMagnitude > 0.8f) { man.Walker.Face(Vector3.zero); man.Walker.GoTo(fire, 1.7f, 0.4f); }
            else { man.Walker.Stop(); man.Walker.Face(CastleGate.Inward); if (!warms) { warms = true; man.Figure.Work(Gesture.WarmHands); } }
        }

        bool warms;

        /// On watch for somebody else.
        bool Stands(float now)
        {
            if (plea != Plea.Watch || (player.position + Vector3.down - askerPlace).sqrMagnitude > 7) return false;
            Prompts.Offer("On watch for " + asker.Title, stood / 22, 1);
            stood += Time.deltaTime;
            if (stood > 22) Thank("Feeling! In all ten of them! Thank you, Captain.", "Since you stood here for me, the others are jealous.", 15, "You stood his watch");
            return true;
        }

        void Thank(string words, string later, int points, string why)
        {
            var who = asker;
            warms = false;
            EndPlea();
            who.Attend(false, default);
            who.Figure.Play(Gesture.Salute);
            GateParley.Trust = Mathf.Min(5, GateParley.Trust + 1);
            GateParley.Later(who.Title, later);
            Speech.Say(who.Title, who.Position + Vector3.up * 1.6f, words, 0.85f);
            Score.Win(points, why);
        }

        void OnTorch(Vector3 place)
        {
            if (plea != Plea.Torch || Walker.Flat(place - asker.Position).sqrMagnitude > 110) return;
            Thank("That was well thrown! Now I can see my own feet again!", "I have kept the burnt end of your torch, Captain.", 15, "Light for the watch");
        }

        void OnNamed(string what)
        {
            if (plea != Plea.Look) return;
            seenThere = what;
            CastleWays.Send(asker.Position);
            AdventureScreen.Aim("Tell " + asker.Title + " what you have seen");
        }

        /// He waits for news from the tower.
        bool Answered(IAnswers who, Vector3 mouth)
        {
            if (plea != Plea.Look || who != asker || seenThere == null) return false;
            Thank("So that is what it was. " + (Random.value < 0.5f ? "Better to know it than to guess." : "I had hoped for something smaller."), "I looked for that light again. Now that it has a name, it is not so bad.", 15, "News from the tower");
            return true;
        }
    }
}
