using System;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace ProtectTheKing
{
    /// What he does in the escort. Shield: beside the king. Outer: scattered in the forest around. Torch: lights the way. Scout: checks the way ahead. Banner: carries the king's colours.
    /// Archer and Gunner: shoot from beside the king. Axeman: strikes hard with a two-handed axe. Rider: a lancer on horseback.
    public enum Duty { Shield, Outer, Torch, Scout, Banner, Archer, Gunner, Axeman, Rider,
        // Those the player has to win first (DutiesMore.cs).
        Crossbow, Halberd, Hound, Monk, Drummer, Alchemist }
    public enum Order { ProtectKing, FollowMe, HoldHere, Attack, Scout, FallBack }

    /// A bodyguard. Does what the commander ordered; without other orders he does his duty around the king (Duties.cs).
    [RequireComponent(typeof(Walker))]
    public sealed partial class Guard : MonoBehaviour
    {
        /// In the order of their numbers.
        public static readonly List<Guard> All = new List<Guard>();
        /// An order or Doing has changed.
        public static event Action<Guard> Changed;

        [SerializeField] string title = "Guard";
        [SerializeField] int number;
        [SerializeField] Duty duty;
        [SerializeField] float damage = 17;

        const float Beat = 0.2f, Run = Pace.Run, Reach = 2.2f, BlowEvery = 1.6f, SelfDefence = 5, FarEnough = 45;
        const int Squad = Unlocks.MostSlots;

        static bool placesChanged;
        static Transform player;
        static Vector3 playerWas, playerVelocity, playerWay = Vector3.forward;
        static float playerSeen;

        Walker walker;
        Figure figure;
        Stance stance;
        float nextThink, asideUntil, seed;
        bool resting;
        int place, mates = 1; // his place among those with the same duty around the king, and how many they are
        int spot; // among guards with the same order
        Vector3 post, lookout; // where he holds or scouts to
        Order before;
        Vector3 beforePoint;

        Threat opponent, outOfReach;
        Vector3 foughtFrom;
        int side, misses; // which sixth of the circle around the opponent, -1: no room there
        bool chasing, striking, swift, ignoreTame; // swift: the opponent darts about
        float nextBlow, landsAt, reachAgainAt, stopUntil, chooseAt, shiftAt, wasAway, winceAt;
        float blockAt, blockUntil; // raises his shield then, and is covered until
        Threat blocks;

        public string Title => title;
        public int Number => number; // 0-based place in the squad
        public Order Order { get; private set; }
        /// Where he was told to hold or scout to. Zero while he scouts ahead of the king.
        public Vector3 OrderPoint { get; private set; }
        public Threat Target { get; private set; }
        /// One or two words for the screen, such as "Moving", "Guarding", "Fighting", "Scouting".
        public string Doing { get; private set; } = "";
        public Vector3 Position => transform.position;

        public Duty Duty => duty;
        public void Setup(string name, int place, Duty task)
        {
            duty = task;
            title = name;
            number = place;
            if (All.Remove(this)) Register();
        }

        /// point: ground position for HoldHere and Scout. target: for Attack.
        public void Give(Order order, Vector3 point = default, Threat target = null)
        {
            if (order == Order.Attack)
            {
                if (!Standing(target)) return;
                if (Order != Order.Attack) { before = Order == Order.FallBack ? Order.ProtectKing : Order; beforePoint = OrderPoint; }
            }
            if (order == Order.HoldHere && point == Vector3.zero) point = Position;

            EndFight();
            EndErrand();
            Order = order;
            OrderPoint = order == Order.HoldHere || order == Order.Scout ? point : Vector3.zero;
            Target = order == Order.Attack ? target : null;
            spot = FreeSpot();
            post = OrderPoint != Vector3.zero ? FindPost() : Vector3.zero;
            stopUntil = asideUntil = 0;
            ignoreTame = false;
            placesChanged = true;
            nextThink = 0;
            BeginDuty();

            var king = King.Instance;
            lookout = king != null ? Walker.Flat(point - king.Position) : Vector3.zero;
            if (lookout.sqrMagnitude < 9) lookout = Walker.Flat(point - Position);
            lookout = lookout.sqrMagnitude > 1 ? lookout.normalized : Walker.Flat(transform.forward);
            Changed?.Invoke(this);
        }

        void Awake()
        {
            walker = GetComponent<Walker>();
            figure = GetComponent<Figure>();
            carried = GetComponent<CarriedLight>();
            Life = GetComponent<Life>();
            if (Life != null) Life.Softens = Bears;
            seed = number * 17.3f + Random.value * 9;
            if (duty == Duty.Rider) Mount();
            if (duty == Duty.Hound) CallHound();
        }

        void OnEnable()
        {
            Life.Hurt += OnHurt;
            Life.Fell += OnFell;
            Life.Rose += OnRose;
            Threat.Winding += OnWinding;
            Register();
            nextThink = 0;
            BeginDuty();
        }

        void Start() => walker.SetPriority(40 + Mathf.Clamp(number, 0, 50));

        void OnDisable()
        {
            Life.Hurt -= OnHurt;
            Life.Fell -= OnFell;
            Life.Rose -= OnRose;
            Threat.Winding -= OnWinding;
            All.Remove(this);
            Fallen.Remove(this);
            EndFight();
            placesChanged = true;
        }

        void Register()
        {
            if (All.Count == 0) { alarmUntil = lastGlance = 0; ForgetCommander(); ForgetFight(); }
            int at = 0;
            while (at < All.Count && All[at].number <= number) at++;
            All.Insert(at, this);
            placesChanged = true;
        }

        void Update()
        {
            if (down) { Lie(); return; }
            float now = Time.time;
            if (!ReferenceEquals(leansOn, null) || !ReferenceEquals(bears, null)) { if (Paired(now)) return; }
            StayOut();
            if (rides) InSaddle(); else if (mount != null) MountAgain();
            if (Floored(now) || now < upAt) return;
            if (knock > 0 || parryAt > 0 || seated || sunk > 0) Knocks(now);
            if (now >= nextThink)
            {
                float phase = number * Beat / Squad;
                nextThink = (Mathf.Floor((now - phase) / Beat) + 1) * Beat + phase;
                Think();
            }

            Sparring();
            if (drinksTill > 0) { Drinks(now); if (drinksTill <= 0) DropFlask(); }
            if (blockAt > 0 && now >= blockAt) { Block(now); return; }
            if (wards) { if (now < blockUntil && Standing(blocks)) figure.Ward(Claw(blocks), false); else wards = false; }
            if (evadeAt > 0 && now >= evadeAt) { evadeAt = 0; if (Standing(evades)) Evade(evades); }
            if (shotAt > 0 && now >= shotAt) Loose();
            if (reloadAt > 0 && now >= reloadAt) Reload();
            if (lanceAt > 0 && now >= lanceAt) Lance();
            if (soundAt > 0 && now >= soundAt) Ring();
            if (duty >= Duty.Crossbow) MoreDuty(now);
            if (landsAt > 0)
            {
                if (now >= landsAt) Land(); else Striking(now);
            }
            else if (striking && now >= nextBlow && now >= blockUntil && Standing(opponent))
            {
                BeginBlow(now);
            }
        }

        void Think()
        {
            if (placesChanged) SharePlaces();
            WatchPlayer();
            CatchBreath();
            var king = King.Instance;
            if (!Alarmed || CastleLife.Home || Order != Order.ProtectKing) { task = Task.None; quarry = null; }
            if (CastleLife.Home && Order == Order.ProtectKing) { ThinkAtHome(king); return; }
            if (idle != Ease.None || seated) Rouse();
            WeighUp(king);
            VaryMarch();
            MindCommander(king);
            LookForDanger();
            Unwind();
            Stride();
            KeepClear(king);
            React();
            Spy(king);
            Uneasy(king);
            walker.Strafes = false;

            if (!Sags(king) && !Covering() && !Spying() && !Bless() && !Tend() && (opponent != null || rides || !StepAside()))
                switch (Order)
                {
                    case Order.ProtectKing: Protect(king); break;
                    case Order.FollowMe: Follow(); break;
                    case Order.HoldHere: Hold(); break;
                    case Order.Attack:
                        if (Standing(Target) && !TooFar(Target, king))
                        {
                            if (Marksman || rides) { if (Engage(Target.Position, 6, false, Near(Target))) break; }
                            else if (Stays(king)) { if (!Ward(king)) Shield(king); break; }
                            else
                            {
                                if (opponent != Target) StartFight(Target);
                                if (Fight()) break;
                            }
                        }
                        Give(before, beforePoint);
                        break;
                    case Order.Scout: Scout(king); break;
                    case Order.FallBack: Retreat(king); break;
                }

            bool stirred = Stirred;
            if (stirred && opponent == null && !rides && !sunkDown && holder != this && (Aware ? errand == Errand.With : patient == null)) // nobody turns his back on it, wherever his feet carry him
            {
                walker.Strafes = true;
                walker.Face(DangerPlace - Position);
            }
            bool danger = opponent != null || stirred || Time.time < stopUntil || Time.time < waryUntil || (king != null && king.State == KingState.Afraid);
            float now = Time.time;
            Stand((crouched || now >= lowFrom && now < lowUntil) && opponent == null ? Stance.Crouched : danger ? Stance.Wary : Stance.Easy);
            Glance(king);
        }

        void Stand(Stance how)
        {
            if (stance == how) return;
            stance = how;
            if (figure != null) figure.SetStance(how);
        }

        // ---- Orders

        void Protect(King king)
        {
            if (king == null) { Rest("Waiting"); return; }
            bool fights;
            Vector3 centre = Stead(king, out float near);
            if (Alarmed && !Aware && (sees == null || (sees.Position - Position).sqrMagnitude > 49)) fights = false; // has not grasped it yet
            else if (centre != king.Position) fights = Engage(centre, near, true, Position);
            else if (Aware && Ruled && Acts(king)) { EndErrand(); BeginDuty(); return; }
            else if (Outpost) fights = Engage(Post, 10, true, Post);
            else switch (duty)
            {
                case Duty.Shield: fights = Ward(king); break;
                case Duty.Banner: fights = Defend(king.Position, 5.5f, true, 3); break;
                case Duty.Torch: fights = Engage(Post, 4.5f, true, Post); break; // the light first: he strikes only what others leave to him
                case Duty.Archer:
                case Duty.Crossbow:
                case Duty.Alchemist:
                case Duty.Gunner: fights = Snipe(king.Position, 26, true, Vantage(king)); break;
                case Duty.Axeman: fights = Defend(king.Position, 10, true); break;
                case Duty.Halberd: fights = HoldLine(king); break;
                case Duty.Monk:
                case Duty.Drummer: fights = Defend(Position, 0, true, 2.8f); break;
                default: fights = Engage(Post, Venture, true, Post); break;
            }
            if (fights && !ForCommander) EndErrand();
            if (fights) { if (opponent != null) minds = opponent; BeginDuty(); } else if (duty != Duty.Torch || !Aware || Outpost || ForCommander || !LightFight(king)) DoDuty(king);
        }

        void Hold()
        {
            if (Engage(post, 7, false, post)) return;
            float away = Walker.Flat(post - Position).magnitude;
            Go(post, Mathf.Clamp(1 + away * 0.6f, 1.2f, brisk ? Run : Jog));
            if (Time.time >= turnedUntil) walker.Face(Alarmed ? DangerPlace - Position : lookout + (post - OrderPoint) * 0.5f);
            Say(away < 1.5f || There ? "Holding" : "Moving");
        }

        void Scout(King king)
        {
            if (Defend(Position, 0, true)) { BeginDuty(); return; }
            if (duty == Duty.Scout && OrderPoint == Vector3.zero && king != null) { GoAhead(king); return; }

            float now = Time.time;
            var seen = Threat.Nearest(Position, now < stopUntil ? 20 : 17, ignoreTame && now >= stopUntil);
            if (seen != null)
            {
                if (now >= stopUntil && figure != null) figure.Play(Gesture.Point);
                // Real danger holds him there; for a dummy he only stops a moment.
                if (seen.ScaresKing) stopUntil = now + 1;
                else if (now >= stopUntil) { stopUntil = now + 4; ignoreTame = true; }
            }
            if (now < stopUntil)
            {
                walker.Stop();
                if (seen != null) walker.Face(seen.Position - Position);
                Say("Sees danger");
                return;
            }

            Vector3 goal, look = lookout;
            float pace = 0;
            if (OrderPoint != Vector3.zero) { goal = post; look += (post - OrderPoint) * 0.5f; }
            else
            {
                var path = RoyalPath.Instance;
                if (king == null || path == null || path.Count < 2) { Rest("Waiting"); return; }
                int index = Mathf.Min(king.PathIndex + 18 - spot, path.Count - 1);
                look = path.Direction(index);
                goal = path[index] + new Vector3(look.z, 0, -look.x) * (Sway(0.08f, 0) * 2 + (spot % 2 == 0 ? -1.4f : 1.4f));
                pace = king.Velocity.magnitude;
            }
            float away = Walker.Flat(goal - Position).magnitude;
            Go(goal, Mathf.Clamp(pace + (away - 2) * 0.5f, 1.4f, brisk ? Run : Jog));
            if (now >= turnedUntil) walker.Face(look);
            Say("Scouting");
        }

        /// From where to shoot at one: as near as he must, no nearer.
        Vector3 Near(Threat t)
        {
            Vector3 from = Walker.Flat(Position - t.Position);
            return from.sqrMagnitude > 18 * 18 ? t.Position + from.normalized * 15 : Position;
        }

        void Retreat(King king)
        {
            if (king == null && player == null) { Give(Order.ProtectKing); return; }
            if (Defend(Position, 0, true, 2.6f)) return;
            float across = (number % 6 - 2.5f) * 0.8f, back = -3.5f - number / 6 * 1.5f;
            Vector3 friend = king != null ? king.Position : player.position + Vector3.down;
            Vector3 goal = king != null ? king.Beside(across, back) : friend + Outward(new Vector2(across, back), playerWay);
            if (Walker.Flat(friend - Position).sqrMagnitude < 42) { Give(Order.ProtectKing); return; }
            Go(goal, Run);
            Say("Falling back");
        }

        // ---- Keeping a place beside someone

        /// slot: his place now. way, pace: how the others go. loose: how far he may be off before he moves again.
        void Keep(Vector3 slot, Vector3 way, float pace, Vector3 outward, float top, float loose, string doing)
        {
            slot = Cart.Outside(slot, rides ? 1.1f : 0.65f);
            Vector3 off = Walker.Flat(slot - Position);
            float away = off.magnitude;
            Say(away > (Doing == "Catching up" ? 4 : 8) ? "Catching up" : doing);
            if (Time.time >= turnedUntil || Aware) walker.Face(outward);
            if (away < 6 && !rides && Aware) walker.Strafes = true; // the last steps sideways, his eyes on what he watches
            if (!brisk) top = Mathf.Max(Mathf.Min(top, away > 5 ? Jog : Pace.Hurry), Mathf.Min(Run, pace * 1.2f + 0.4f)); // running is for danger, and beside a carriage that rolls fast

            if (pace < 0.5f)
            {
                if (away < (resting ? loose : 0.8f) || (away < loose && There))
                {
                    if (!resting) walker.Stop();
                    resting = true;
                    return;
                }
                resting = false;
                Go(slot, Mathf.Clamp(0.7f + away * 0.7f, 0.9f, top));
                return;
            }

            resting = false;
            float behind = Vector3.Dot(off, way), even = pace / Mathf.Clamp(ground * stride, 0.6f, 1.2f); // his own step, but as fast as the others
            Vector3 aside = off - way * behind;
            float beside = aside.magnitude;
            if (behind < -1.2f && behind > -16 && beside < 4.5f) // too far ahead: strolls on and lets them come up
            {
                if (behind > -7) { Go(Position + way * 2.5f + aside * 0.7f, Mathf.Max(0.6f, even + behind * 0.24f)); return; }
                walker.Stop();
                return;
            }
            Go(slot + way * Mathf.Max(1.2f, pace * 1.5f), Mathf.Clamp(even + behind * (behind > 0 ? 0.42f : 0.3f) + beside * 0.3f, 0.6f, top));
        }

        void Rest(string doing)
        {
            if (opponent != null) EndFight();
            walker.Stop();
            Say(doing);
        }

        /// Gets out of the player's way. True while he does.
        bool StepAside()
        {
            if (Time.time < asideUntil) return true;
            Vector3 here = Position, step = Vector3.zero;
            if (player != null)
            {
                Vector3 from = Walker.Flat(here - player.position), going = playerVelocity;
                float pace = going.magnitude;
                if (pace > 1)
                {
                    going /= pace;
                    float along = Vector3.Dot(from, going);
                    Vector3 off = from - going * along;
                    if (along > -0.4f && along < 1.2f + pace * 0.45f && off.sqrMagnitude < 0.9f)
                    {
                        float hand = Vector3.Dot(off, new Vector3(going.z, 0, -going.x)) >= 0 ? 1 : -1;
                        step = new Vector3(going.z, 0, -going.x) * (1.3f * hand) + going * 0.4f;
                    }
                }
                else if (from.sqrMagnitude < 0.9f) step = from.sqrMagnitude > 0.01f ? from.normalized : transform.right;
            }
            if (step == Vector3.zero || aboard) return false;
            if (player != null && Time.time >= greetAt) Greet(Time.time, 0.12f); // makes way, and shows him that he has seen him
            walker.GoTo(Cart.Outside(here + step, 0.6f), step.sqrMagnitude > 1 ? Pace.Hurry : Pace.Walk, 0.1f);
            asideUntil = Time.time + 0.55f;
            resting = false;
            return true;
        }

        static Vector3 Outward(Vector2 at, Vector3 way) => way * at.y + new Vector3(way.z, 0, -way.x) * at.x;

        /// Slowly wanders between -1 and 1, differently for everyone.
        float Sway(float rate, int kind) => Mathf.Clamp(Mathf.PerlinNoise(Time.time * rate + seed, kind * 7.7f + 0.3f) * 2.8f - 1.4f, -1, 1);

        int FreeSpot()
        {
            for (int s = 0; ; s++)
            {
                bool taken = false;
                foreach (var g in All)
                    taken |= g != this && g.Order == Order && g.spot == s && (g.OrderPoint - OrderPoint).sqrMagnitude < 4;
                if (!taken) return s;
            }
        }

        /// A place for him near the point of his order: the first in the middle, the others in two loose rings around it.
        Vector3 FindPost()
        {
            Vector3 best = OrderPoint;
            float widest = -1;
            for (int turn = 0; turn < 5; turn++)
            {
                float radius = (spot == 0 && turn == 0 ? 0 : spot < 6 ? 2.3f : 4.4f) + (spot == 0 ? turn * 0.6f : Random.Range(-0.3f, 0.5f));
                float angle = spot * 72 + (spot < 6 ? 0 : 36) + turn * 47 + Random.Range(-14f, 14f);
                Vector3 at = WalkOut(OrderPoint, Quaternion.Euler(0, angle, 0) * Vector3.forward, radius, false);
                float room = 9;
                foreach (var g in All)
                    if (g != this && g.OrderPoint != Vector3.zero && g.Order == Order) room = Mathf.Min(room, Walker.Flat(g.post - at).magnitude);
                if (room > widest) { widest = room; best = at; }
                if (room > 1.4f) break;
            }
            return best;
        }

        static readonly int[] many = new int[ArmyPlan.Kinds]; // how many there are of each kind

        /// Counts those who do the same duty around the king, so that they share the places.
        static void SharePlaces()
        {
            placesChanged = false;
            foreach (var g in All)
            {
                g.place = 0;
                g.mates = 0;
                foreach (var other in All)
                {
                    if (other.duty != g.duty || !other.OnDuty) continue;
                    g.mates++;
                    if (other.number < g.number) g.place++;
                }
                g.DrawCharacter();
            }
            System.Array.Clear(many, 0, many.Length);
            foreach (var g in All) if (g.OnDuty) many[(int)g.duty]++;
        }

        bool OnDuty => Order == Order.ProtectKing || (Order == Order.Scout && duty == Duty.Scout && OrderPoint == Vector3.zero);

        /// Follows how the player moves, once for all guards. Looking around while he stands does not count.
        static void WatchPlayer()
        {
            float now = Time.time, passed = now - playerSeen;
            if (passed >= 0 && passed < 0.15f) return;
            playerSeen = now;
            if (player == null)
            {
                var found = GameObject.FindWithTag("Player");
                if (found == null) return;
                player = found.transform;
                playerWas = player.position;
                playerVelocity = Vector3.zero;
                Vector3 forward = Walker.Flat(player.forward);
                playerWay = forward.sqrMagnitude > 0.01f ? forward.normalized : Vector3.forward;
                return;
            }
            Vector3 step = Walker.Flat(player.position - playerWas);
            float rise = player.position.y - playerWas.y;
            if (passed > 0 && passed < 1 && !aboard && rise > 1.5f * passed && rise > step.magnitude * 0.8f && now > jumpedAt + 0.5f) { jumpedAt = now; if (jumps++ == 0) jumpsFrom = now; }
            playerWas = player.position;
            playerVelocity = passed > 0 && passed < 1 ? Vector3.ClampMagnitude(Vector3.Lerp(playerVelocity, step / passed, 0.6f), 13) : Vector3.zero;
            if (playerVelocity.sqrMagnitude > 1) playerWay = Walker.Turn(playerWay, playerVelocity, 0.5f);
            Foresee(now);
        }

        // ---- Fighting

        static bool Standing(Threat t) => t != null && t.Alive && !t.Hidden && t.isActiveAndEnabled;

        /// How far from their posts the scattered guards look for a fight. The longer something lurks out there, the further they go for it.
        static float Venture => 10 + Mathf.Clamp((Time.time - alarmBegan - 3) * 1.5f, 0, 5);
        /// Whoever stands near the king comes when it is at the carriage, wherever his own post is.
        bool Helps(Threat t) => Order == Order.ProtectKing && (t == joined || !Stands && !ForCommander && Pressing(t));

        /// Not even on an order does anyone run out into the dark alone.
        bool TooFar(Threat t, King king) =>
            king != null && (t.Position - Position).sqrMagnitude > 30 * 30 && (t.Position - king.Position).sqrMagnitude > FarEnough * FarEnough && (player == null || (t.Position - player.position).sqrMagnitude > FarEnough * FarEnough);

        /// Whoever is sent to attack, one shield always remains with the king.
        bool Stays(King king)
        {
            if (duty != Duty.Shield || king == null || (Target.Position - king.Position).sqrMagnitude < 36) return false;
            foreach (var g in All) if (g.duty == Duty.Shield && g.number < number) return false;
            return true;
        }

        /// It is at the king or his carriage: no time for caution.
        static bool Pressing(Threat t) => King.Instance != null && (Ambushes.Kidnapper is Creature thief && t == thief.Threat || (King.Instance.Rides ? Cart.Gap(t.Position) < 2.5f : (t.Position - King.Instance.Position).sqrMagnitude < 20));

        float Arm => Reach - 0.4f + LongArm + opponent.Girth;

        /// Fights what comes near a place, or near himself (own: how near). False when there is nothing to fight.
        bool Defend(Vector3 centre, float reach, bool onlyScary, float own = SelfDefence)
        {
            float now = Time.time, leash = reach > 0 ? reach + 3 : 0;
            bool stands = Standing(opponent), left = stands && (opponent.Position - centre).sqrMagnitude > leash * leash && (opponent.Position - foughtFrom).sqrMagnitude > 64 && !Helps(opponent);
            if (left) { outOfReach = opponent; reachAgainAt = now + 3; }
            if (!stands || left || (!striking && now >= chooseAt))
            {
                chooseAt = now + 2.4f;
                var found = reach > 0 ? FindOpponent(centre, reach, onlyScary) : null;
                if (found == null) found = FindOpponent(Position, own, true);
                if (!stands || left)
                {
                    if (!ReferenceEquals(opponent, null)) EndFight();
                    if (found == null) return false;
                }
                if (found != null && found != opponent) StartFight(found);
            }
            if (Fight()) return true;
            outOfReach = opponent;
            reachAgainAt = now + 10;
            EndFight();
            return false;
        }

        /// The one that suits him best: near to him and to the place he defends, one with a comrade on it rather than a crowd.
        Threat FindOpponent(Vector3 centre, float reach, bool onlyScary)
        {
            Threat best = null;
            float least = float.MaxValue;
            foreach (var t in Threat.All)
            {
                float far = (t.Position - centre).sqrMagnitude;
                if (far > reach * reach && !Helps(t) || !Standing(t) || (onlyScary && !t.ScaresKing) || (t == outOfReach && Time.time < reachAgainAt)) continue;
                int busy = 0;
                foreach (var g in All) if (g != this && g.opponent == t && g.side >= 0) busy++;
                bool upon = (t.Position - Position).sqrMagnitude < 5.8f; // it is upon him: no time to count
                if (busy >= Enough(t) + (upon ? 1 : 0) || t != opponent && Time.time < breathUntil && !upon) continue;
                if (!upon && task != Task.None && task != Task.Light && t != quarry && !(task == Task.Close && Pressing(t))) continue; // others have it in hand
                if (!upon && opponent == null && far > 36 && Plenty()) continue;
                float worth = (t.Position - Position).magnitude + Mathf.Sqrt(far) * 0.5f + (busy < 2 ? 0 : (busy - 1) * 4) - (t == opponent ? 4 : 0) - (Pressing(t) ? 5 : 0) + (!upon && CartBetween(Position, t.Position) ? 7 : 0); // whoever stands on its side of the carriage takes it
                if (worth < least) { least = worth; best = t; }
            }
            return best;
        }

        void StartFight(Threat threat)
        {
            EndFight();
            opponent = threat;
            foughtFrom = Position;
            foeAt = threat.Position;
            wasAway = 0;
            // The first one holds it where he meets it, the others take it from the flanks.
            float bearing = Bearing(Position - threat.Position), front = 0, wish = bearing;
            int others = 0;
            foreach (var g in All) if (g != this && g.opponent == threat && g.side >= 0 && g.duty != Duty.Shield) { others++; if (others == 1) front = g.side * 60; else front += Mathf.DeltaAngle(front, g.side * 60) * 0.5f; }
            if (others > 0) { float flank = others == 1 ? 120 : 180; wish = front + (Mathf.DeltaAngle(front, bearing) < 0 ? -flank : flank); }
            side = FreeSide(wish, -1);
            nextBlow = Mathf.Max(nextBlow, Time.time + Random.Range(0.15f, 0.8f)); // nobody is ready in the first moment
            shiftAt = Time.time + Random.Range(2.5f, 6);
        }

        Vector3 foeAt; // where he takes the opponent to be on his way to him: not every hop of it moves his goal
        float barredAt;

        /// A sixth of the circle that lies in the carriage cannot be stood on.
        bool Barred(int s)
        {
            if (King.Instance == null || !King.Instance.Rides) return false;
            Vector3 spot = SpotAt(s);
            return Walker.Flat(Cart.Outside(spot, 0.35f) - spot).sqrMagnitude > 0.09f;
        }
        Vector3 SpotAt(int s) => opponent.Position + Quaternion.Euler(0, s * 60, 0) * new Vector3(0, 0, opponent.Girth + 1.1f);

        Vector3 stepTo;
        float stepUntil;
        float settleUntil; // after a fight he stands and looks around before he goes anywhere

        void EndFight()
        {
            if (!ReferenceEquals(opponent, null)) settleUntil = Threat.Nearest(Position, 20, true) != null ? 0 : Time.time + Random.Range(1.3f, 2.8f);
            opponent = null;
            darts = false;
            landsAt = 0;
            misses = 0;
            chasing = striking = resting = false;
        }

        /// Gets to his side of the opponent and strikes. False if he cannot get there.
        bool Fight()
        {
            Vector3 from = Walker.Flat(Position - opponent.Position);
            float now = Time.time, distance = from.magnitude, bearing = Bearing(from), closing = wasAway > 0 ? (wasAway - distance) / Beat : 0;
            wasAway = distance;
            swift = Mathf.Abs(closing) > 2;
            walker.Strafes = distance < 7;
            if (StandsBy()) // the commander has this one
            {
                striking = chasing = false;
                Ring(opponent);
                return true;
            }
            Say(distance < 4.5f ? "Fighting" : side >= 0 && Mathf.Abs(Mathf.DeltaAngle(bearing, side * 60)) > 40 ? "Flanking" : "Attacking");

            foeAt = distance < Arm + 1 ? opponent.Position : Vector3.Lerp(foeAt, opponent.Position, 0.4f);
            if (side >= 0 && !striking && now >= barredAt && Barred(side)) { side = -1; barredAt = now + 1.5f; } // it has gone to the wall of the carriage
            if (side < 0) side = FreeSide(bearing, -1);
            if (darts && now > dartUntil) { EndDart(); return true; }
            if (side < 0 && opponent.ScaresKing) { striking = chasing = false; Ring(opponent); return true; } // no room at him
            if (side < 0) // no room at him: stands ready behind the others, on the side where he is
            {
                float around = (bearing + Sway(0.15f, 2) * 8) * Mathf.Deg2Rad;
                Vector3 ready = foeAt + new Vector3(Mathf.Sin(around), 0, Mathf.Cos(around)) * (3.8f + opponent.Girth);
                float off = Walker.Flat(ready - Position).magnitude;
                resting = off < (resting ? 1.7f : 0.7f) || resting && distance > 3 && distance < 5.5f + opponent.Girth && !CartBetween(Position, opponent.Position); // does not dance after every step of it
                if (resting) walker.Stop(); else Go(ready, Mathf.Clamp(off * 0.8f, 1.6f, Run), 0.6f);
                walker.Face(-from);
                return true;
            }

            float turn = Mathf.DeltaAngle(bearing, side * 60);
            bool rushing = closing > 2 && distance < Arm + 6, there = There || rushing || distance < Arm - 0.7f || (distance < Arm - 0.3f && Mathf.Abs(turn) < 25);
            striking = distance < (striking ? Arm + 0.95f : Arm + 0.1f) && (striking || there);
            if (striking && now >= shiftAt && landsAt <= 0) // does not stand rooted to the spot
            {
                shiftAt = now + Random.Range(5f, 11);
                int next = FreeSide(side * 60 + (Random.value < 0.5f ? 60 : -60), side);
                if (next >= 0) { side = next; striking = false; turn = Mathf.DeltaAngle(bearing, side * 60); }
            }
            if (striking || (rushing && now >= winceAt)) // it comes by itself: awaits it
            {
                if (striking) Spar(from, distance, bearing, now); else { walker.Stop(); walker.Face(-from); }
                chasing = false;
                misses = 0;
                return true;
            }
            if (chasing && There && Mathf.Abs(turn) < 32) // at his own side, and still it is out of reach
            {
                if (++misses > 6) return false;
                int other = FreeSide(side * 60 + 60, side);
                if (other >= 0) side = other;
                turn = Mathf.DeltaAngle(bearing, side * 60);
            }
            // In a wide bow to his own side first, and only from there at him.
            float wide = Mathf.Abs(turn), angle = side * 60, radius = opponent.Girth + 1.1f;
            bool arc = wide > 32;
            if (distance > 9) { angle = bearing + Mathf.Clamp(turn, -60, 60); radius = 5; }
            else if (arc) { angle = bearing + Mathf.Sign(turn) * Mathf.Min(wide, 55); radius = Mathf.Clamp(distance * 0.92f, Arm + 1.5f, 5.5f); }
            Vector3 goal = foeAt + Quaternion.Euler(0, angle, 0) * new Vector3(0, 0, radius);
            if (now < stepUntil && (goal - stepTo).sqrMagnitude < 5) goal = stepTo; else { stepTo = goal; stepUntil = now + 0.9f; } // finishes the step he has begun
            Go(goal, distance > 7 ? Run : arc ? 2.7f : Pace.Hurry, 0.3f);
            walker.Face(-from);
            chasing = true;
            return true;
        }

        /// The shields never leave the king: each of the two stands between him and one of the nearest attackers, and strikes what comes within reach.
        bool Ward(King king)
        {
            Threat first = null, second = null;
            float near = 144, next = 144;
            foreach (var t in Threat.All)
            {
                if (!Standing(t) || !t.ScaresKing) continue;
                float d = (t.Position - king.Position).sqrMagnitude;
                if (d < near) { second = first; next = near; first = t; near = d; }
                else if (d < next) { second = t; next = d; }
            }
            var foe = place % 2 == 1 && second != null ? second : first;
            // Not around the whole carriage because another one is a step nearer now.
            if (foe != null && opponent != null && opponent != foe && Standing(opponent) && Walker.Flat(opponent.Position - king.Position).magnitude < Walker.Flat(foe.Position - king.Position).magnitude + 2.5f)
            {
                bool taken = false;
                foreach (var g in All) if (g != this && g.duty == Duty.Shield && g.opponent == opponent) taken = true;
                if (!taken) foe = opponent;
            }
            if (foe == null) { if (!ReferenceEquals(opponent, null)) EndFight(); return false; }
            if (opponent != foe) { EndFight(); opponent = foe; side = -1; }

            Vector3 way = Walker.Flat(foe.Position - king.Position), to = Walker.Flat(foe.Position - Position);
            float far = way.magnitude, across = mates < 2 || second != null && mates < 3 ? 0 : (place - (mates - 1) * 0.5f) * (mates > 2 ? 1.1f : 1.5f);
            way = far > 0.3f ? way / far : king.Heading;
            // In the carriage: at its wall, where the attacker comes. On foot: right before the king.
            Vector3 slot = king.Rides ? AtHull(king, Quaternion.Euler(0, across * 26, 0) * way, 0.85f) : king.Position + Outward(new Vector2(across, Mathf.Clamp(far - foe.Girth - 0.9f, 0.9f, 2.1f)), way);
            walker.Strafes = true;
            striking = to.magnitude < (striking ? Arm + 0.4f : Arm);
            float away = Walker.Flat(slot - Position).magnitude;
            if (away > (resting ? 0.7f : 0.35f)) { resting = false; Go(slot, Mathf.Clamp(1.5f + away * 1.5f, 2, Run), 0.2f); }
            else { resting = true; walker.Stop(); }
            walker.Face(to);
            Say(striking ? "Fighting" : "Shielding");
            return true;
        }

        void Land()
        {
            landsAt = 0;
            bool dart = darts;
            if (!Standing(opponent) || Walker.Flat(opponent.Position - Position).magnitude > Arm + 0.8f) { if (figure != null) figure.Miss(); if (dart) EndDart(); return; }
            if (swift && duty != Duty.Halberd && Random.value < 0.4f) { if (figure != null) figure.Miss(); if (dart) EndDart(); return; } // slips away under his blade
            if (figure != null) figure.Bite();
            if (!dart && duty != Duty.Axeman && Random.value < 0.34f) nextBlow = Time.time + Random.Range(0.32f, 0.5f); // and at once the next one
            Sounds.Play(Noise.FleshHit, opponent.Position + Vector3.up, 0.6f);
            if (duty == Duty.Halberd) Thrust(swift);
            Strikes(damage * Skill * Shared(opponent) * Edge(opponent) * (swift && duty == Duty.Halberd ? 1.5f : 1));
            if (dart) { EndDart(); return; }
            if (duty != Duty.Axeman) return;
            // The long axe also catches those beside him.
            for (int i = Threat.All.Count - 1; i >= 0; i--)
            {
                var t = Threat.All[i];
                if (t != opponent && Standing(t) && t.ScaresKing && Walker.Flat(t.Position - Position).magnitude < Reach + t.Girth && Fronts(t.Position, 0.1f)) t.TakeHit(damage * Edge(t), Position);
            }
        }

        // ---- Being struck

        void OnWinding(Threat threat, Life victim, float landsIn)
        {
            if (victim != null && victim.Who == Who.Commander && All.Count > 0 && All[0] == this) Shelter(threat, landsIn);
            if (down || Life == null || Time.time < upAt) return;
            bool mine = victim == Life, kings = !mine && duty == Duty.Shield && victim != null && victim.Who == Who.King && Walker.Flat(victim.Position - Position).sqrMagnitude < 12;
            // A sweep may hit whoever fights beside the victim.
            if (!mine && !kings && (threat != opponent || !striking)) return;
            float chance = duty == Duty.Shield ? 0.9f : duty == Duty.Outer ? 0.4f : Marksman ? 0.12f : 0.3f;
            if (landsAt > 0) chance *= 0.6f; // in the middle of his own blow
            if (Floor) return;
            if (Random.value > chance)
            {
                if (mine && !rides && duty != Duty.Shield && landsIn > 0.12f && Random.value < 0.45f) { evadeAt = Time.time + Mathf.Max(0, landsIn - 0.2f); evades = threat; } // no shield up: he leaps aside
                return;
            }
            blocks = threat;
            blockAt = Time.time + Mathf.Max(0.01f, landsIn - 0.28f);
        }

        void Block(float now)
        {
            blockAt = landsAt = 0;
            blockUntil = now + 0.7f;
            nextBlow = Mathf.Max(nextBlow, now + 0.5f);
            if (Standing(blocks)) walker.Face(blocks.Position - Position);
            if (figure != null) { if (rides || !Standing(blocks)) figure.Play(Gesture.Block); else { wards = true; figure.Ward(Claw(blocks), true, Random.Range(0.72f, 0.95f)); } }
            if (opponent == blocks && Random.value < 0.5f) { nextBlow = now + 0.42f; if (Random.value < 0.4f) Reels(blocks, Position, 0.6f); } // and strikes back before it has its balance again
        }
        float evadeAt;
        Threat evades;

        bool Fronts(Vector3 from, float least) => Vector3.Dot(Walker.Flat(from - Position).normalized, transform.forward) > least;

        float Soften(float hurt, Vector3 from)
        {
            if (Time.time > blockUntil || !Fronts(from, 0.2f)) return duty == Duty.Shield && landsAt <= 0 && Fronts(from, 0.5f) ? hurt * 0.7f : hurt;
            Sounds.Play(Noise.ShieldBlock, Position + Vector3.up);
            Holds(hurt, from);
            return hurt * (duty == Duty.Shield ? 0.15f : 0.4f);
        }

        /// A shield is raised between the king and a blow.
        public static bool Shields(Vector3 king, Vector3 from)
        {
            Vector3 way = Walker.Flat(from - king).normalized;
            foreach (var g in All)
            {
                Vector3 to = Walker.Flat(g.Position - king);
                if (g.duty != Duty.Shield || to.sqrMagnitude > 12 || Vector3.Dot(to, way) < 0.2f || Time.time > g.blockUntil || !g.Fronts(from, 0.2f)) continue;
                Sounds.Play(Noise.ShieldBlock, g.Position + Vector3.up);
                return true;
            }
            return false;
        }

        /// A torchbearer who stands, near a place. Creatures shy away from fire.
        public static bool FireNear(Vector3 place, float reach, out Vector3 fire)
        {
            fire = default;
            float closest = reach * reach;
            foreach (var g in All)
            {
                float d = (g.Position - place).sqrMagnitude;
                if (g.duty != Duty.Torch || d >= closest) continue;
                closest = d;
                fire = g.Position;
            }
            return closest < reach * reach || Wonders.FireNear(place, reach + 1.5f, out fire);
        }

        void OnHurt(Life who, float hurt, Vector3 from)
        {
            if (who != Life || !who.Standing) return;
            float now = Time.time;
            Vector3 away = Walker.Flat(Position - from).normalized;
            var by = Threat.Nearest(from, 1.5f, true);
            if (by != null) { hurtBy = by; hurtByAt = now; }
            if (figure != null) figure.Jolt(away, Mathf.Clamp(hurt / 16, 0.35f, 1.6f));
            if (hurt > 12) landsAt = shotAt = 0;
            if (hurt > 21 && now > blockUntil && now > lastTumble + 9 && duty != Duty.Shield && Random.value < 0.6f) { lastTumble = now; Tumble(now); Sounds.Play(Noise.ManHurt, Position + Vector3.up * 1.5f, 1); return; }
            if (now < winceAt || now < blockUntil) return;
            winceAt = now + 0.9f;
            nextBlow = Mathf.Max(nextBlow, now + 0.3f);
            if (figure != null && landsAt <= 0) figure.Flinch();
            if (opponent == null) walker.Face(-away);
            Sounds.Play(Noise.ManHurt, Position + Vector3.up * 1.5f, 0.8f);
        }

        /// Where three or more hack at one they are in each other's way.
        static float Shared(Threat foe) { int on = 0; foreach (var g in All) if (g.opponent == foe) on++; return on > 2 ? 0.8f : 1; }

        float lastTumble = -99;

        static float Bearing(Vector3 v) => Mathf.Atan2(v.x, v.z) * Mathf.Rad2Deg;

        /// The free sixth of the circle around the opponent that is nearest to a bearing, or -1.
        int FreeSide(float bearing, int except)
        {
            int best = -1;
            float closest = float.MaxValue;
            for (int s = 0; s < 6; s++)
            {
                bool taken = s == except;
                foreach (var g in All) taken |= g != this && g.opponent == opponent && g.side == s;
                if (taken || Barred(s)) continue;
                float d = Mathf.Abs(Mathf.DeltaAngle(bearing, s * 60)) + (CartBetween(Position, SpotAt(s)) ? 100 : 0); // rather not once around the carriage
                if (d < closest) { closest = d; best = s; }
            }
            return best;
        }

        void Say(string doing)
        {
            if (Doing == doing) return;
            Doing = doing;
            Changed?.Invoke(this);
        }
    }
}
