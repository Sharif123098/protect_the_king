using System;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace ProtectTheKing
{
    /// What he does in the escort. Shield: beside the king. Outer: scattered in the forest around. Torch: lights the way. Scout: checks the way ahead. Banner: carries the king's colours.
    /// Archer and Gunner: shoot from beside the king. Axeman: strikes hard with a two-handed axe. Rider: a lancer on horseback.
    public enum Duty { Shield, Outer, Torch, Scout, Banner, Archer, Gunner, Axeman, Rider }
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

        const float Beat = 0.2f, Run = 6.5f, Sprint = 9, Reach = 2.2f, BlowEvery = 1.1f, SelfDefence = 5, FarEnough = 45;
        const int Squad = 19;

        // Metres to the right and ahead of the player.
        static readonly Vector2[] AroundPlayer =
        {
            new Vector2(-2.3f, -1.4f), new Vector2(2.4f, -1.7f), new Vector2(-1.1f, -3.3f), new Vector2(1.3f, -3.6f), new Vector2(-3.4f, -3.7f), new Vector2(3.5f, -3.3f),
            new Vector2(0.2f, -5.4f), new Vector2(-2.3f, -5.8f), new Vector2(2.5f, -5.5f), new Vector2(-0.8f, -7.4f), new Vector2(1.4f, -7.7f),
            new Vector2(-3.6f, -6.6f), new Vector2(3.9f, -7), new Vector2(-2.6f, -9), new Vector2(3, -9.4f), new Vector2(0.3f, -10), new Vector2(-4.2f, -10.5f), new Vector2(4.4f, -11), new Vector2(-1.4f, -12)
        };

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
            if (Life != null) Life.Softens = Soften;
            seed = number * 17.3f + Random.value * 9;
            if (duty == Duty.Rider) Mount();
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
            if (All.Count == 0) alarmUntil = lastGlance = 0;
            int at = 0;
            while (at < All.Count && All[at].number <= number) at++;
            All.Insert(at, this);
            placesChanged = true;
        }

        void Update()
        {
            if (down) { Lie(); return; }
            float now = Time.time;
            if (rides) InSaddle(); else if (mount != null) MountAgain();
            if (now < upAt) return;
            if (now >= nextThink)
            {
                float phase = number * Beat / Squad;
                nextThink = (Mathf.Floor((now - phase) / Beat) + 1) * Beat + phase;
                Think();
            }

            if (blockAt > 0 && now >= blockAt) { Block(now); return; }
            if (shotAt > 0 && now >= shotAt) Loose();
            if (reloadAt > 0 && now >= reloadAt) Reload();
            if (lanceAt > 0 && now >= lanceAt) Lance();
            if (landsAt > 0)
            {
                if (now >= landsAt) Land();
            }
            else if (striking && now >= nextBlow && now >= blockUntil && Standing(opponent))
            {
                nextBlow = now + BlowEvery * Random.Range(1, 1.5f) * (duty == Duty.Axeman ? 1.5f : 1);
                landsAt = now + Figure.ImpactTime(Gesture.Attack);
                if (figure != null) figure.Play(Gesture.Attack);
                Sounds.Play(Noise.Swing, Position + Vector3.up, 0.5f);
            }
        }

        void Think()
        {
            if (placesChanged) SharePlaces();
            WatchPlayer();
            VaryMarch();
            var king = King.Instance;
            LookForDanger();

            if (!Tend() && (opponent != null || rides || !StepAside(king)))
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

            bool danger = opponent != null || Alarmed || Time.time < stopUntil || (king != null && king.State == KingState.Afraid);
            Stand(crouched && opponent == null ? Stance.Crouched : danger ? Stance.Wary : Stance.Easy);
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
            switch (duty)
            {
                case Duty.Shield: fights = Ward(king); break;
                case Duty.Banner: fights = Defend(king.Position, 4, true, 3); break;
                case Duty.Torch: fights = Defend(king.Position, 5.5f, true, 3.5f); break;
                case Duty.Archer:
                case Duty.Gunner: fights = Snipe(king.Position, 26, true, ShootingPlace(king)); break;
                case Duty.Axeman: fights = Defend(king.Position, 8.5f, true); break;
                default: fights = Engage(king.Position, Venture, true, king.Position); break;
            }
            if (fights) BeginDuty(); else DoDuty(king);
        }

        void Follow()
        {
            if (player == null) { Rest("Waiting"); return; }
            Vector2 at = AroundPlayer[Mathf.Min(spot, AroundPlayer.Length - 1)] + new Vector2(Sway(0.09f, 0), Sway(0.07f, 1)) * 0.7f;
            Vector3 outward = Outward(at, playerWay), slot = player.position + Vector3.down + outward;
            if (Engage(player.position + Vector3.down, 8, true, slot)) return;
            Keep(slot, slot + playerVelocity * 0.6f, playerWay, playerVelocity.magnitude, outward, Sprint, 2.2f, "Following");
        }

        void Hold()
        {
            if (Engage(post, 7, false, post)) return;
            float away = Walker.Flat(post - Position).magnitude;
            walker.GoTo(post, Mathf.Clamp(1.5f + away, 2, Run));
            if (Time.time >= turnedUntil) walker.Face(Alarmed ? DangerPlace - Position : lookout + (post - OrderPoint) * 0.5f);
            Say(away < 1.5f || walker.Arrived ? "Holding" : "Moving");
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
            walker.GoTo(goal, Mathf.Clamp(pace + (away - 2) * 0.6f, 1.8f, Run));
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
            walker.GoTo(goal, Run);
            Say("Falling back");
        }

        // ---- Keeping a place beside someone

        /// slot: his place now. ahead: where to walk so that he keeps pace. loose: how far he may be off before he moves again.
        void Keep(Vector3 slot, Vector3 ahead, Vector3 way, float pace, Vector3 outward, float top, float loose, string doing)
        {
            Vector3 off = Walker.Flat(slot - Position);
            float away = off.magnitude;
            Say(away > (Doing == "Catching up" ? 3 : 8) ? "Catching up" : doing);
            if (Time.time >= turnedUntil) walker.Face(outward);

            if (pace < 0.5f)
            {
                if (away < (resting ? loose : 0.8f) || (away < loose && walker.Arrived))
                {
                    if (!resting) walker.Stop();
                    resting = true;
                    return;
                }
                resting = false;
                walker.GoTo(slot, Mathf.Clamp(0.8f + away, 1.3f, top));
                return;
            }

            resting = false;
            float behind = Vector3.Dot(off, way);
            Vector3 aside = off - way * behind;
            float beside = aside.magnitude;
            if (behind < -1.5f && behind > -8 && beside < 4) // too far ahead: clears the way and lets them come up
            {
                if (Time.time >= turnedUntil) walker.Face(way);
                if (beside > 0.7f) walker.GoTo(Position + aside, 3);
                else walker.Stop();
                return;
            }
            walker.GoTo(ahead, Mathf.Clamp(pace + behind * 0.9f + beside * 0.5f, 1, top));
        }

        void Rest(string doing)
        {
            if (opponent != null) EndFight();
            walker.Stop();
            Say(doing);
        }

        /// Gets out of the player's way, and gives room to a comrade who comes too near. True while he does.
        bool StepAside(King king)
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
            if (step == Vector3.zero)
            {
                bool standing = walker.Velocity.sqrMagnitude < 0.3f;
                if (!standing) return false;
                if (king != null) step = Room(here - king.Position);
                for (int i = 0; i < All.Count && step == Vector3.zero; i++)
                    if (All[i].number < number) step = Room(here - All[i].Position);
            }
            if (step == Vector3.zero) return false;
            walker.GoTo(here + step, step.sqrMagnitude > 1 ? 4 : 2, 0.1f);
            asideUntil = Time.time + 0.55f;
            resting = false;
            return true;
        }

        static Vector3 Room(Vector3 from)
        {
            from.y *= 0.4f;
            float near = from.sqrMagnitude;
            if (near > 0.81f) return Vector3.zero;
            from.y = 0;
            return near > 0.01f ? from.normalized * 0.75f : Vector3.right * 0.75f;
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
            }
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
            playerWas = player.position;
            playerVelocity = passed > 0 && passed < 1 ? Vector3.ClampMagnitude(Vector3.Lerp(playerVelocity, step / passed, 0.6f), 13) : Vector3.zero;
            if (playerVelocity.sqrMagnitude > 1) playerWay = Walker.Turn(playerWay, playerVelocity, 0.5f);
        }

        // ---- Fighting

        static bool Standing(Threat t) => t != null && t.Alive && !t.Hidden && t.isActiveAndEnabled;

        /// How far from the king the scattered guards look for a fight. The longer something lurks out there, the further they go for it.
        static float Venture => 13 + Mathf.Clamp((Time.time - alarmBegan - 3) * 2, 0, 9);

        /// Not even on an order does anyone run out into the dark alone.
        static bool TooFar(Threat t, King king) =>
            king != null && (t.Position - king.Position).sqrMagnitude > FarEnough * FarEnough && (player == null || (t.Position - player.position).sqrMagnitude > FarEnough * FarEnough);

        /// Whoever is sent to attack, one shield always remains with the king.
        bool Stays(King king)
        {
            if (duty != Duty.Shield || king == null || (Target.Position - king.Position).sqrMagnitude < 36) return false;
            foreach (var g in All) if (g.duty == Duty.Shield && g.number < number) return false;
            return true;
        }

        float Arm => Reach - 0.4f + opponent.Girth;

        /// Fights what comes near a place, or near himself (own: how near). False when there is nothing to fight.
        bool Defend(Vector3 centre, float reach, bool onlyScary, float own = SelfDefence)
        {
            float now = Time.time, leash = reach > 0 ? reach + 3 : 0;
            bool stands = Standing(opponent), left = stands && (opponent.Position - centre).sqrMagnitude > leash * leash && (opponent.Position - foughtFrom).sqrMagnitude > 64;
            if (left) { outOfReach = opponent; reachAgainAt = now + 3; }
            if (!stands || left || (!striking && now >= chooseAt))
            {
                chooseAt = now + 1.2f;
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
                if (far > reach * reach || !Standing(t) || (onlyScary && !t.ScaresKing) || (t == outOfReach && Time.time < reachAgainAt)) continue;
                int busy = 0;
                foreach (var g in All) if (g != this && g.opponent == t && g.side >= 0) busy++;
                if (busy >= (t.Full <= 100 ? 2 : t.Full <= 500 ? 3 : 4)) continue;
                float worth = (t.Position - Position).magnitude + Mathf.Sqrt(far) * 0.5f + (busy < 2 ? 0 : (busy - 1) * 4) - (t == opponent ? 2 : 0);
                if (worth < least) { least = worth; best = t; }
            }
            return best;
        }

        void StartFight(Threat threat)
        {
            EndFight();
            opponent = threat;
            foughtFrom = Position;
            wasAway = 0;
            side = FreeSide(Bearing(Position - threat.Position), -1);
            nextBlow = Mathf.Max(nextBlow, Time.time + Random.Range(0.1f, 0.8f)); // nobody is ready in the first moment
            shiftAt = Time.time + Random.Range(2.5f, 6);
        }

        void EndFight()
        {
            opponent = null;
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
            Say(distance < 4.5f ? "Fighting" : "Attacking");

            if (side < 0) side = FreeSide(bearing, -1);
            if (side < 0) // six are at him already: stands ready behind them
            {
                float around = (number * 360f / Squad + Sway(0.15f, 2) * 12) * Mathf.Deg2Rad;
                walker.GoTo(opponent.Position + new Vector3(Mathf.Sin(around), 0, Mathf.Cos(around)) * (3.8f + opponent.Girth), Mathf.Clamp(distance, 2, Run), 0.6f);
                walker.Face(-from);
                return true;
            }

            float turn = Mathf.DeltaAngle(bearing, side * 60);
            bool rushing = closing > 2 && distance < Arm + 6, there = walker.Arrived || rushing || distance < Arm - 0.7f || (distance < Arm - 0.3f && Mathf.Abs(turn) < 25);
            striking = distance < (striking ? Arm + 0.4f : Arm) && (striking || there);
            if (striking && now >= shiftAt && landsAt <= 0) // does not stand rooted to the spot
            {
                shiftAt = now + Random.Range(2.5f, 6);
                int next = FreeSide(side * 60 + (Random.value < 0.5f ? 60 : -60), side);
                if (next >= 0) { side = next; striking = false; turn = Mathf.DeltaAngle(bearing, side * 60); }
            }
            if (striking || (rushing && now >= winceAt)) // it comes by itself: awaits it
            {
                walker.Stop();
                walker.Face(-from);
                chasing = false;
                misses = 0;
                return true;
            }
            if (chasing && walker.Arrived)
            {
                if (++misses > 6) return false;
                int other = FreeSide(side * 60 + 60, side);
                if (other >= 0) side = other;
                turn = Mathf.DeltaAngle(bearing, side * 60);
            }
            // Walks around him rather than through him.
            bool past = distance < Arm + 1.5f && Mathf.Abs(turn) > 60;
            float angle = past ? bearing + Mathf.Sign(turn) * 50 : side * 60;
            walker.GoTo(opponent.Position + Quaternion.Euler(0, angle, 0) * new Vector3(0, 0, opponent.Girth + (past ? 1.7f : 1.1f)), Run, 0.3f);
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
            if (foe == null) { if (!ReferenceEquals(opponent, null)) EndFight(); return false; }
            if (opponent != foe) { EndFight(); opponent = foe; side = -1; }

            Vector3 way = Walker.Flat(foe.Position - king.Position), to = Walker.Flat(foe.Position - Position);
            float far = way.magnitude, across = mates < 2 || second != null ? 0 : place % 2 == 0 ? -0.75f : 0.75f;
            way = far > 0.3f ? way / far : king.Heading;
            Vector3 slot = king.Position + Outward(new Vector2(across, Mathf.Clamp(far - foe.Girth - 0.9f, 0.9f, 2.1f)), way);
            striking = to.magnitude < (striking ? Arm + 0.4f : Arm);
            float away = Walker.Flat(slot - Position).magnitude;
            if (away > (resting ? 0.7f : 0.35f)) { resting = false; walker.GoTo(slot, Mathf.Clamp(1.5f + away * 2, 2, Run), 0.2f); }
            else { resting = true; walker.Stop(); }
            walker.Face(to);
            Say(striking ? "Fighting" : "Shielding");
            return true;
        }

        void Land()
        {
            landsAt = 0;
            if (!Standing(opponent) || Walker.Flat(opponent.Position - Position).magnitude > Arm + 0.8f) return;
            if (swift && Random.value < 0.4f) return; // slips away under his blade
            Sounds.Play(Noise.FleshHit, opponent.Position + Vector3.up, 0.6f);
            opponent.TakeHit(damage * (duty == Duty.Banner || duty == Duty.Torch || Marksman ? 0.7f : duty == Duty.Axeman ? 2 : 1), Position);
            if (duty != Duty.Axeman) return;
            // The long axe also catches those beside him.
            for (int i = Threat.All.Count - 1; i >= 0; i--)
            {
                var t = Threat.All[i];
                if (t != opponent && Standing(t) && t.ScaresKing && Walker.Flat(t.Position - Position).magnitude < Reach + t.Girth && Fronts(t.Position, 0.1f)) t.TakeHit(damage, Position);
            }
        }

        // ---- Being struck

        void OnWinding(Threat threat, Life victim, float landsIn)
        {
            if (down || Life == null || Time.time < upAt) return;
            bool mine = victim == Life, kings = !mine && duty == Duty.Shield && victim != null && victim.Who == Who.King && Walker.Flat(victim.Position - Position).sqrMagnitude < 12;
            // A sweep may hit whoever fights beside the victim.
            if (!mine && !kings && (threat != opponent || !striking)) return;
            float chance = duty == Duty.Shield ? 0.9f : duty == Duty.Outer ? 0.4f : Marksman ? 0.12f : 0.3f;
            if (landsAt > 0) chance *= 0.6f; // in the middle of his own blow
            if (Random.value > chance) return;
            blocks = threat;
            blockAt = Time.time + Mathf.Max(0.01f, landsIn - 0.2f);
        }

        void Block(float now)
        {
            blockAt = landsAt = 0;
            blockUntil = now + 0.6f;
            nextBlow = Mathf.Max(nextBlow, now + 0.5f);
            if (Standing(blocks)) walker.Face(blocks.Position - Position);
            if (figure != null) figure.Play(Gesture.Block);
        }

        bool Fronts(Vector3 from, float least) => Vector3.Dot(Walker.Flat(from - Position).normalized, transform.forward) > least;

        float Soften(float hurt, Vector3 from)
        {
            if (Time.time > blockUntil || !Fronts(from, 0.2f)) return duty == Duty.Shield && landsAt <= 0 && Fronts(from, 0.5f) ? hurt * 0.7f : hurt;
            Sounds.Play(Noise.ShieldBlock, Position + Vector3.up);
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
            return closest < reach * reach;
        }

        void OnHurt(Life who, float hurt, Vector3 from)
        {
            if (who != Life || !who.Standing) return;
            float now = Time.time;
            Vector3 away = Walker.Flat(Position - from).normalized;
            if (hurt > 12) landsAt = shotAt = 0;
            if (now < winceAt || now < blockUntil) return;
            winceAt = now + 0.9f;
            nextBlow = Mathf.Max(nextBlow, now + 0.3f);
            if (figure != null && landsAt <= 0) figure.Play(Gesture.Hit);
            if (opponent == null) walker.Face(-away);
            Sounds.Play(Noise.ManHurt, Position + Vector3.up * 1.5f, 0.8f);
        }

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
                float d = Mathf.Abs(Mathf.DeltaAngle(bearing, s * 60));
                if (!taken && d < closest) { closest = d; best = s; }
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
