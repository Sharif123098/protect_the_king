using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace ProtectTheKing
{
    public enum CreatureState { Asleep, Hidden, Stalking, Attacking, Fleeing, Dead }

    /// The numbers that make one kind different from another.
    public readonly struct Nature
    {
        public readonly string title;
        public readonly float health, radius, height, girth, acceleration, turning; // the last two for the Walker
        public readonly float pace, rush; // metres per second: moving about, going for someone
        public readonly float reach, damage, heavy, shove; // metres; health taken by Attack and by Heavy; how hard a blow pushes

        Nature(string title, float health, float radius, float height, float girth, float acceleration, float turning, float pace, float rush, float reach, float damage, float heavy, float shove)
        {
            this.title = title; this.health = health; this.radius = radius; this.height = height; this.girth = girth;
            this.acceleration = acceleration; this.turning = turning; this.pace = pace; this.rush = rush;
            this.reach = reach; this.damage = damage; this.heavy = heavy; this.shove = shove;
        }

        static readonly Nature[] all =
        {
            new Nature("Crawler", 70, 0.45f, 1.1f, 0.4f, 30, 10, 5, 7.6f, 2, 16, 22, 1.5f),
            new Nature("Stalker", 420, 0.55f, 2.6f, 0.6f, 22, 7, 4.2f, 8.6f, 2.7f, 36, 50, 6),
            new Nature("Rootfiend", 800, 0.8f, 3.2f, 1.1f, 6, 2.8f, 2.5f, 3.7f, 3, 32, 54, 5),
            new Nature("Wraith", 340, 0.4f, 2.2f, 0.4f, 8, 5, 2.4f, 4.6f, 2.4f, 20, 30, -4)
        };
        public static ref readonly Nature Of(Kind kind) => ref all[(int)kind];
    }

    /// Those who came together.
    public sealed class Band
    {
        public int size, lost;
        /// They attack; whoever still hides comes too.
        public bool sprung;
        /// How long a stalker follows before it charges, in seconds.
        public float patience = 30;
    }

    /// The mind of a creature: where it lurks, whom it hunts, when it strikes. How each kind goes about it is in CreatureManners.cs.
    [RequireComponent(typeof(Threat), typeof(CreatureBody))]
    public sealed partial class Creature : MonoBehaviour
    {
        /// Every creature that is awake, dead bodies included.
        public static readonly List<Creature> All = new List<Creature>();

        const float Beat = 0.2f, LostAt = 60; // seconds, metres from the king

        public CreatureState State { get; private set; }
        public Kind Kind { get { Meet(); return body.Kind; } } // also while it has never been awake
        public Threat Threat { get; private set; }
        public Vector3 Position => transform.position;
        /// Alive and somewhere about.
        public bool Lives => State != CreatureState.Asleep && State != CreatureState.Dead;
        /// The escort has met it.
        public bool Met { get; private set; }

        CreatureBody body;
        Walker walker; // a wraith has none, it glides
        Band band;

        Life prey, shunned; // shunned: could not be reached
        float shunUntil, nextThink, busyUntil, landsAt, struckAt, goneAt, checkAt, seed, full;
        float before, pain; // health when it was last hurt, and what it has lost since it last gave way
        CreatureMove blow;
        Vector3 goal, was;
        int stuck;

        static readonly Noise[] calls = { Noise.CrawlerCall, Noise.StalkerCall, Noise.RootfiendCall, Noise.WraithCall }, attacks = { Noise.CrawlerAttack, Noise.StalkerAttack, Noise.RootfiendAttack, Noise.WraithAttack },
            wounds = { Noise.CrawlerHurt, Noise.StalkerHurt, Noise.RootfiendHurt, Noise.WraithHurt }, deaths = { Noise.CrawlerDie, Noise.StalkerDie, Noise.RootfiendDie, Noise.WraithDie };

        ref readonly Nature Self => ref Nature.Of(body.Kind);
        void Cry(Noise[] noises, float volume = 1) => Sounds.Play(noises[(int)body.Kind], body.Head, volume);

        // ---- Its life

        void Awake() => Meet();
        void OnEnable() => All.Add(this);
        void OnDisable() => All.Remove(this);

        void Meet()
        {
            if (body != null) return;
            body = GetComponent<CreatureBody>();
            Threat = GetComponent<Threat>();
            walker = GetComponent<Walker>();
            Threat.Struck += OnStruck;
            Threat.Staggered += OnStaggered;
            Threat.Fell += OnFell;
        }

        /// Asleep, or a body that nobody looks at: may be used again.
        public bool Spare => !gameObject.activeSelf || (State == CreatureState.Dead && !body.Seen);

        /// Puts it somewhere, unnoticed, as one of a band. It waits until the band attacks or somebody comes too near; a stalker follows the party instead.
        public void Lurk(Vector3 place, Vector3 way, Band with)
        {
            Meet();
            gameObject.SetActive(false);
            Threat.Hidden = true;
            way = Walker.Flat(way);
            transform.SetPositionAndRotation(place, way.sqrMagnitude > 0.01f ? Quaternion.LookRotation(way) : transform.rotation);
            gameObject.SetActive(true);
            if (walker != null) { walker.Lie(false); walker.SetPriority(Random.Range(20, 40)); }
            full = Self.health * Ambushes.Toughness;
            Threat.Setup(Self.title, full, true, Self.girth);
            body.Restore();
            band = with;
            if (band != null) band.size++;
            State = CreatureState.Hidden;
            Met = false;
            prey = shunned = null;
            before = Threat.Health;
            busyUntil = landsAt = struckAt = pain = 0;
            stuck = 0;
            goal = was = place;
            seed = Random.value * 100;
            nextThink = Time.time + Random.value * Beat;
            Settle();
        }

        /// Only its eyes open in the dark for some seconds, then it is gone again.
        public void Peek(Vector3 place, Vector3 at, float seconds)
        {
            Lurk(place, at - place, null);
            State = CreatureState.Hidden;
            body.SetEyes(true);
            body.LookAt(at + Vector3.up * 1.5f);
            Begin(Act.Peek, seconds);
        }

        /// Gone until it is needed again.
        public void Sleep()
        {
            State = CreatureState.Asleep;
            gameObject.SetActive(false);
        }

        /// Gives up and goes back into the dark.
        public void Flee()
        {
            if (!Lives || State == CreatureState.Fleeing) return;
            goneAt = Time.time + (State == CreatureState.Hidden ? 0 : Random.Range(5f, 9f));
            State = CreatureState.Fleeing;
            landsAt = busyUntil = 0;
            goal = Position;
            body.LookAhead();
            body.Hide(Kind == Kind.Rootfiend || Kind == Kind.Wraith, 1.2f); // stands still again, a tree like any other; or fades
        }

        void OnStruck(Vector3 from)
        {
            if (!Threat.Alive) return;
            float loss = before - Threat.Health;
            before = Threat.Health;
            pain += loss;
            Reveal();
            Cry(wounds);
            if (State == CreatureState.Attacking) Suffer(from);
        }

        void OnStaggered(Vector3 from)
        {
            if (State != CreatureState.Attacking) return;
            Flinch(1.3f);
        }

        /// Loses its blow and reels for a part of the Hit move.
        void Flinch(float part)
        {
            pain = landsAt = 0;
            body.Play(CreatureMove.Hit);
            busyUntil = Time.time + body.Length(CreatureMove.Hit) * part;
        }

        void OnFell()
        {
            State = CreatureState.Dead;
            Threat.Hidden = false;
            if (band != null) { band.lost++; band.sprung = true; }
            landsAt = 0;
            body.LookAhead();
            body.Play(CreatureMove.Die);
            Cry(deaths);
            if (walker != null) walker.Lie(true);
            goneAt = Time.time + (Kind == Kind.Wraith ? body.Length(CreatureMove.Die) : Random.Range(25f, 50f));
        }

        void Update()
        {
            float now = Time.time;
            if (State == CreatureState.Dead) { Perish(now); return; }
            if (landsAt > 0 && now >= landsAt) { landsAt = 0; Land(); }
            if (walker == null) Glide(Time.deltaTime);
            if (now < nextThink) return;
            nextThink = now + Beat;
            Think(now);
        }

        /// The body lies there until nobody looks. If somebody always looks, the ground takes it in the end.
        void Perish(float now)
        {
            if (now < goneAt) return;
            float late = now - goneAt - 40;
            if (!body.Seen || Kind == Kind.Wraith || late > 5) Sleep();
            else if (late > 0) transform.position += Vector3.down * (0.3f * Time.deltaTime);
        }

        void Think(float now)
        {
            var king = King.Instance;
            if (king == null) { Sleep(); return; }
            float away = Walker.Flat(king.Position - Position).magnitude;
            if (away > LostAt && !Ambushes.InView(Position, 1)) { Sleep(); return; }
            if (Journey.Over) Flee();
            if (State == CreatureState.Fleeing) { Run(king, away, now); return; }
            if (act == Act.Peek)
            {
                if (now < actUntil && Life.Nearest(Position, 4.5f) == null) return;
                body.SetEyes(false);
                Flee();
                return;
            }
            if (Threat.Hidden && State == CreatureState.Attacking && Noticed()) Reveal();
            if (now < busyUntil) { StayAt(); return; }
            switch (Kind)
            {
                case Kind.Crawler: Crawl(king, now); break;
                case Kind.Stalker: Stalk(king, now); break;
                case Kind.Rootfiend: Root(king, away, now); break;
                default: Haunt(king, now); break;
            }
        }

        void Run(King king, float away, float now)
        {
            bool late = now > goneAt;
            if (late || away > 22) { body.SetEyes(false); Threat.Hidden = true; }
            if (now > goneAt + (Kind == Kind.Rootfiend ? 120 : 15) || ((late || away > 26) && (Kind == Kind.Wraith || !body.Seen || !Ambushes.InView(Position, 0.7f)))) { Sleep(); return; }
            if (walker == null) return;
            if (Kind == Kind.Rootfiend) { walker.Stop(); return; }
            if ((goal - Position).sqrMagnitude < 9 || Blocked(now)) goal = Away(king.Position, Random.Range(28f, 40f), 45);
            walker.GoTo(goal, Self.rush * 1.1f, 1);
        }

        // ---- Being noticed

        /// The escort knows of it from now on.
        void Reveal()
        {
            if (!Threat.Hidden || State == CreatureState.Fleeing) return;
            Threat.Hidden = false;
            Met = true;
            if (band != null) band.sprung = true;
            if (State == CreatureState.Attacking) { body.SetEyes(true); return; }
            Rise();
        }

        /// Somebody is near enough to see it move in the dark. Those who look its way see it sooner.
        bool Noticed()
        {
            Vector3 here = Position;
            float far = Kind == Kind.Crawler ? 8 : 10.5f;
            foreach (var life in Life.All)
            {
                if (!life.Standing) continue;
                Vector3 to = Walker.Flat(here - life.Position);
                float d = to.sqrMagnitude;
                if (d > 196) continue;
                if (life.Who == Who.Commander)
                {
                    if (d < 16 || Ambushes.InView(here, Self.height * 0.6f)) return true;
                    continue;
                }
                float reach = Vector3.Dot(life.transform.forward, to) > 0 ? far : far * 0.55f;
                if (d < reach * reach) return true;
            }
            return false;
        }

        /// While it lies still: scouts search the ground, all others would have to step on it.
        bool Discovered(float byScout, float byOthers)
        {
            foreach (var guard in Guard.All)
                if (guard.Duty == Duty.Scout && (guard.Position - Position).sqrMagnitude < byScout * byScout) return true;
            return Life.Nearest(Position, byOthers) != null;
        }

        // ---- Whom it hunts

        /// The king when he is open, otherwise who is near, alone, weak or has his back turned.
        Life Choose(King king)
        {
            Life best = null;
            float most = float.MinValue;
            foreach (var life in Life.All)
            {
                if (!life.Standing || (life == shunned && Time.time < shunUntil)) continue;
                Vector3 to = Walker.Flat(Position - life.Position);
                float away = to.magnitude, worth = Random.Range(-0.35f, 0.35f) - away * 0.06f + (1 - life.Share) * 0.7f;
                if (Vector3.Dot(life.transform.forward, to) < -0.2f * away) worth += 0.5f;
                bool alone = !Company(life);
                if (alone) worth += 0.7f;
                if (Kind == Kind.Stalker) worth += Walker.Flat(life.Position - king.Position).magnitude * 0.07f;
                if (Kind == Kind.Rootfiend && life.Who == Who.King) worth += 1.4f;
                if (Kind == Kind.Wraith && alone) worth += 0.5f;
                if (life.Who == Who.Commander) worth += Kind == Kind.Wraith ? 0.8f : 0.3f;
                if (life.Who == Who.King) worth += (Covered(life, to) ? 0.2f : 1.7f) + king.Progress; // they know whom they came for
                foreach (var other in All)
                    if (other != this && other.prey == life && other.State == CreatureState.Attacking) worth -= 0.55f;
                if (life == prey) worth += 0.4f; // does not change its mind every moment
                if (worth > most) { most = worth; best = life; }
            }
            return best;
        }

        static bool Company(Life who)
        {
            foreach (var guard in Guard.All)
                if (guard.transform != who.transform && (guard.Position - who.Position).sqrMagnitude < 36) return true;
            return false;
        }

        /// A guard stands between him and what comes from this side.
        static bool Covered(Life who, Vector3 side)
        {
            side = side.normalized;
            foreach (var guard in Guard.All)
            {
                Vector3 to = Walker.Flat(guard.Position - who.Position);
                if (to.sqrMagnitude < 25 && Vector3.Dot(to.normalized, side) > 0.6f) return true;
            }
            return false;
        }

        /// They take turns: never more than two at once on one victim, and never in the same moment.
        bool MayStrike()
        {
            int busy = 0;
            foreach (var other in All)
            {
                if (other == this || other.prey != prey || other.State != CreatureState.Attacking) continue;
                if (Time.time - other.struckAt < 0.45f) return false;
                if (other.landsAt > 0) busy++;
            }
            return busy < 2;
        }

        // ---- Striking

        void Strike(CreatureMove move)
        {
            float now = Time.time, lands = body.ImpactTime(move);
            blow = move;
            struckAt = now;
            landsAt = now + lands;
            busyUntil = now + body.Length(move);
            Reveal();
            body.Play(move);
            Cry(attacks);
            Threat.WindUp(prey, lands);
            Begin(Act.Strike, 0);
            StayAt();
        }

        /// Stays on its victim while a move is under way.
        void StayAt()
        {
            if (walker == null) return;
            if (prey == null) { walker.Stop(); return; }
            Vector3 to = Walker.Flat(prey.Position - Position);
            walker.Face(to);
            if (landsAt > 0 && Kind != Kind.Rootfiend && to.magnitude > Self.reach * 0.7f) walker.GoTo(prey.Position - to.normalized * (Self.reach * 0.5f), Self.rush * 1.2f, 0.2f);
            else walker.Stop();
        }

        /// The blow lands on whoever is still there. A rootfiend sweeps through all of them.
        void Land()
        {
            bool heavy = blow == CreatureMove.Heavy, sweeps = Kind == Kind.Rootfiend;
            float damage = (heavy ? Self.heavy : Self.damage) * Ambushes.Fury;
            for (int i = Life.All.Count - 1; i >= 0; i--)
            {
                var life = Life.All[i];
                if (!life.Standing || (!sweeps && life != prey)) continue;
                Vector3 to = life.Position - Position;
                if (Mathf.Abs(to.y) > 2.5f) continue;
                to.y = 0;
                float away = to.magnitude;
                if (away > Self.reach + 0.4f || Vector3.Dot(transform.forward, to) < (sweeps && heavy ? 0.6f : 0) * away) continue;
                life.TakeHit(damage, Position);
                if (life.Standing && life.TryGetComponent<Walker>(out var victim)) victim.Shove(to.normalized * Self.shove);
            }
        }

        // ---- The ground

        /// It wants to go somewhere and has not come on for a while.
        bool Blocked(float now)
        {
            if (now < checkAt) return false;
            checkAt = now + 1.4f;
            bool still = (Position - was).sqrMagnitude < 0.5f && Walker.Flat(goal - Position).sqrMagnitude > 4;
            was = Position;
            stuck = still ? stuck + 1 : 0;
            return still;
        }

        /// Never gets to its victim: leaves him alone for a while, and gives up altogether after some tries.
        void Doubt(float now)
        {
            if (!Blocked(now)) return;
            shunned = prey;
            shunUntil = now + 8;
            prey = null;
            if (stuck >= 4) Flee();
        }

        /// A walkable place at a distance from somebody, roughly on its own side of him.
        Vector3 Away(Vector3 from, float distance, float spread)
        {
            Vector3 way = Walker.Flat(Position - from);
            way = way.sqrMagnitude > 0.1f ? way.normalized : -transform.forward;
            for (int i = 0; i < 4; i++)
                if (OnGround(from + Quaternion.Euler(0, Random.Range(-spread, spread), 0) * way * distance, 3, out var place)) return place;
            return OnGround(Position + way * 4, 4, out var close) ? close : Position;
        }

        public static bool OnGround(Vector3 wish, float slack, out Vector3 place)
        {
            bool found = NavMesh.SamplePosition(wish, out var hit, slack, NavMesh.AllAreas);
            place = found ? hit.position : wish;
            return found;
        }
    }
}
