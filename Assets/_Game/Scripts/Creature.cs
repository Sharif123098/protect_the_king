using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace ProtectTheKing
{
    public enum CreatureState { Asleep, Hidden, Stalking, Attacking, Fleeing, Dead }
    /// Where one waits. Usual: as its kind does. Grave: under the earth. Corpse: on the ground like a dead man. Fog: on its feet out there, and on its way. Trail: behind the column, for a while. Camp: lives in its lair, for everybody to see who goes there.
    public enum Hiding { Usual, Grave, Corpse, Fog, Trail, Camp }

    /// The numbers that make one kind different from another.
    public readonly struct Nature
    {
        public readonly string title;
        public readonly float health, radius, height, girth, acceleration, turning; // the last two for the Walker
        public readonly float fury; // how soon it strikes again: 1 is usual, more is wilder
        public readonly float pace, rush; // metres per second: moving about, going for someone
        public readonly float reach, damage, heavy, shove; // metres; health taken by Attack and by Heavy; how hard a blow pushes

        Nature(string title, float health, float radius, float height, float girth, float acceleration, float turning, float pace, float rush, float reach, float damage, float heavy, float shove, float fury)
        {
            this.title = title; this.health = health; this.radius = radius; this.height = height; this.girth = girth;
            this.acceleration = acceleration; this.turning = turning; this.pace = pace; this.rush = rush;
            this.reach = reach; this.damage = damage; this.heavy = heavy; this.shove = shove; this.fury = fury;
        }

        static readonly Nature[] all =
        {
            new Nature("Robber", 150, 0.4f, 1.8f, 0.36f, 13, 7, 1.5f, 4.2f, 1.9f, 14, 22, 2, 1.25f),
            new Nature("Stalker", 480, 0.55f, 2.6f, 0.6f, 12, 5, 1.8f, 4.8f, 2.7f, 34, 50, 5, 1.2f),
            new Nature("Rootfiend", 860, 0.8f, 3.2f, 1.1f, 5, 2.6f, 1.3f, 2.2f, 3, 38, 66, 5, 0.75f),
            new Nature("Wraith", 380, 0.4f, 2.2f, 0.4f, 5, 4, 1.4f, 2.7f, 2.4f, 20, 30, -4, 1),
            new Nature("Zombie", 145, 0.4f, 1.8f, 0.35f, 6, 3.6f, 0.95f, 1.5f, 1.8f, 18, 30, 2, 0.8f)
        };
        public static ref readonly Nature Of(Kind kind) => ref all[(int)kind];
    }

    /// Those who came together.
    public sealed class Band
    {
        public int size, lost;
        /// They attack; whoever still hides comes too.
        public bool sprung;
        /// How many of its dead run, as a part of all.
        public float runners = 0.2f;
        /// How long a stalker follows before it charges, in seconds, and how long it still waits when the others have sprung.
        public float patience = 30, later = 3;
        /// Until when its robbers say nothing more.
        public float silent;
    }

    /// The mind of a creature: where it lurks, whom it hunts, when it strikes. How each kind goes about it is in CreatureManners.cs.
    [RequireComponent(typeof(Threat), typeof(CreatureBody))]
    public sealed partial class Creature : MonoBehaviour
    {
        /// Every creature that is awake, dead bodies included.
        public static readonly List<Creature> All = new List<Creature>();

        const float Beat = 0.2f, LostAt = 60, Alone = 34; // seconds, metres from the king, metres to anybody at all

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
        float before, metAt, pain; // health when it was last hurt, and what it has lost since it last gave way
        CreatureMove blow;
        Vector3 goal, was;
        int stuck;

        static readonly Noise[] calls = { Noise.ThiefCall, Noise.StalkerCall, Noise.RootfiendCall, Noise.WraithCall, Noise.ZombieCall }, attacks = { Noise.ThiefAttack, Noise.StalkerAttack, Noise.RootfiendAttack, Noise.WraithAttack, Noise.ZombieAttack },
            wounds = { Noise.ThiefHurt, Noise.StalkerHurt, Noise.RootfiendHurt, Noise.WraithHurt, Noise.ZombieHurt }, deaths = { Noise.ThiefDie, Noise.StalkerDie, Noise.RootfiendDie, Noise.WraithDie, Noise.ZombieDie };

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
            nest = transform.parent;
            Threat.Struck += OnStruck;
            Threat.Staggered += OnStaggered;
            Threat.Fell += OnFell;
            Threat.Judges = Weigh;
        }

        /// Asleep, or a body that nobody looks at: may be used again.
        public bool Spare => !gameObject.activeSelf || (State == CreatureState.Dead && !Stirs && !body.Seen);
        /// It has fallen, but it will get up once more.
        public bool Stirs => State == CreatureState.Dead && riseAt > 0;

        /// Puts it somewhere, unnoticed, as one of a band. It waits until the band attacks or somebody comes too near; a stalker follows the party instead.
        /// at: the lair it belongs to, if any.
        public void Lurk(Vector3 place, Vector3 way, Band with, Hiding where = Hiding.Usual, Ambushes.Lair at = null)
        {
            Meet();
            Renew();
            Unstage();
            if (Volley.Instance != null) Volley.Instance.Drop(transform);
            gameObject.SetActive(false);
            Threat.Hidden = true;
            Threat.FromGuards = Ambushes.Thickness;
            home = at;
            refuge = null;
            grudge = null;
            raids = false;
            Forget();
            wary = downUntil = 0;
            falls = false;
            lamed = 0;
            slide = Vector3.zero;
            way = Walker.Flat(way);
            transform.SetPositionAndRotation(place, way.sqrMagnitude > 0.01f ? Quaternion.LookRotation(way) : transform.rotation);
            gameObject.SetActive(true);
            if (walker != null) { walker.Lie(false); walker.SetPriority(Random.Range(20, 40)); }
            if (Kind == Kind.Zombie && TryGetComponent<NavMeshAgent>(out var agent)) agent.obstacleAvoidanceType = ObstacleAvoidanceType.LowQualityObstacleAvoidance; // they are many
            hiding = where;
            full = Self.health * Ambushes.Toughness * Sturdy();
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
            Uncrown();
            Letgo();
            openUntil = feignAt = shyUntil = dodgeAt = startledAt = commitAt = spun = 0;
            committed = maimed = warned = false;
            Settle();
        }

        /// It is on its way already.
        public void SetOut() { if (State == CreatureState.Hidden) Rise(); }

        /// Only its eyes open in the dark for some seconds, then it is gone again.
        public void Peek(Vector3 place, Vector3 at, float seconds)
        {
            Lurk(place, at - place, new Band(), Kind == Kind.Zombie ? Hiding.Fog : Hiding.Usual);
            State = CreatureState.Hidden;
            body.SetEyes(true);
            body.LookAt(at + Vector3.up * 1.5f);
            Begin(Act.Peek, seconds);
        }

        /// Gone until it is needed again.
        public void Sleep()
        {
            State = CreatureState.Asleep;
            Unstage();
            gameObject.SetActive(false);
        }

        /// Gives up and goes back into the dark.
        public void Flee()
        {
            if (!Lives || State == CreatureState.Fleeing) return;
            if (stage != Stage.None) { Halt(); return; }
            LetWheel();
            if (IsChampion && !Journey.Over) { throne = Position; Await(false); return; } // it does not run, it waits for the next chance
            Threat.Open = Kind != Kind.Wraith;
            if (Kind == Kind.Zombie) { Crumble(); return; }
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
            wary = 1;
            if (hit.mine && grudge == null && Commander.Instance != null) grudge = Commander.Instance.GetComponent<Life>();
            Resent(from);
            if (stage == Stage.None) Reveal();
            if (warded) { Ward(); return; }
            React(loss);
            Cry(wounds);
            if (stage != Stage.None) { if (Shaken(loss)) return; Reveal(); }
            if (State == CreatureState.Attacking && Time.time >= downUntil) Suffer(from);
        }

        void OnStaggered(Vector3 from)
        {
            if (State != CreatureState.Attacking) return;
            if (Commander.Instance != null && Walker.Flat(from - Commander.Instance.transform.position).sqrMagnitude < 1) { Parried(); return; }
            Flinch(IsChampion ? 0.8f : 1.3f);
        }

        /// Loses its blow and reels for a part of the Hit move.
        void Flinch(float part)
        {
            pain = landsAt = feignAt = 0;
            Letgo();
            // No move of its own for that: what it was doing breaks off, and the blow itself throws it once more.
            body.Break();
            body.Give(this.part, hitPlace, hit.way, Hard * sways[(int)Kind] * 0.8f, hit.weapon, false);
            busyUntil = Time.time + body.Length(CreatureMove.Hit) * part;
        }

        void OnFell()
        {
            if (body.Buried && State == CreatureState.Hidden) { Sleep(); return; } // never came out
            bool fought = State == CreatureState.Attacking, silent = Threat.Hidden && State == CreatureState.Hidden;
            Letgo();
            State = CreatureState.Dead;
            Threat.Hidden = false;
            Cease();
            Death(silent);
            riseAt = !maimed && this.part != BodyPart.Head && fought && Rises() ? Time.time + body.Length(CreatureMove.Die) + Random.Range(1.5f, 5f) : 0;
            if (band != null && riseAt == 0) { band.lost++; band.sprung |= !silent; }
            landsAt = feignAt = 0;
            body.LookAhead();
            if (stage == Stage.Fall && Topples) { falls = true; body.SetEyes(false); } else Collapse(going);
            Cry(deaths, silent ? 0.5f : 1);
            if (walker != null) walker.Lie(true);
            Mourn(this);
            if (IsChampion) { glowUntil = 0; if (hit.mine) Renown.Earn(40, ChampionName + " is dead"); ChampionFell?.Invoke(this); }
            goneAt = Time.time + (Kind == Kind.Wraith ? body.Length(CreatureMove.Die) : Random.Range(25f, 50f));
        }

        void Update()
        {
            float now = Time.time;
            if (State == CreatureState.Dead) { if (stage != Stage.None) Stunt(now, Time.deltaTime); else if (body.Falls) Follow(); else if (slide != Vector3.zero || spun != 0) Slide(Time.deltaTime); Perish(now); return; }
            if (body.Falls) { Tumbles(now); return; }
            if (landsAt > 0) Swinging(now);
            if (Holder == this) Holding(now);
            if (stage != Stage.None) Stunt(now, Time.deltaTime);
            if (walker == null) Glide(Time.deltaTime);
            if (State == CreatureState.Attacking || stage == Stage.March) KeepOff(Time.deltaTime);
            if (now < nextThink) return;
            nextThink = now + Beat;
            Think(now);
        }

        /// The body lies there until nobody looks. If somebody always looks, the ground takes it in the end.
        void Perish(float now)
        {
            if (riseAt > 0 && now >= riseAt) { Return(); return; }
            if (now < goneAt) return;
            float late = now - goneAt - 40;
            if (!body.Seen || Kind == Kind.Wraith || late > 5) Sleep();
            else if (late > 0) transform.position += Vector3.down * (0.3f * Time.deltaTime);
        }

        void Think(float now)
        {
            var king = King.Instance;
            if (king == null) { Sleep(); return; }
            Spread();
            float away = Walker.Flat(king.Position - Position).magnitude;
            bool dwells = home != null && State == CreatureState.Hidden;
            if (IsChampion && State != CreatureState.Fleeing)
            {
                if (Journey.Over) { Flee(); return; }
                if (State == CreatureState.Hidden) { if (now >= busyUntil) Reign(now); return; }
                if (away > LostAt && Life.Nearest(Position, Alone) == null) { Flee(); return; }
            }
            else if (!dwells && !raids && away > LostAt && refuge == null && Life.Nearest(Position, Alone) == null && !Ambushes.InView(Position, 1))
            {
                if (home != null && !home.Passed && State == CreatureState.Attacking) GoHome(); else Sleep();
                return;
            }
            if (Journey.Over) Flee();
            if (State == CreatureState.Fleeing && now < downUntil) { if (walker != null) walker.Stop(); return; }
            if (State == CreatureState.Fleeing) { Run(king, away, now); return; }
            if (stage != Stage.None) { if (!Journey.Over) Perform(king, now); return; }
            if (gripsWheel && Cart.Gap(Position) > (Kind == Kind.Rootfiend ? 4 : 2.6f)) LetWheel();
            if (act == Act.Peek)
            {
                if (now < actUntil && Life.Nearest(Position, 4.5f) == null) return;
                body.SetEyes(false);
                Flee();
                return;
            }
            if (Threat.Hidden && State == CreatureState.Attacking && Noticed()) Reveal();
            if (now < downUntil) { if (walker != null) walker.Stop(); return; }
            if (now < busyUntil) { if (IsChampion) body.Heart = Exposed ? 1 : 0; StayAt(); return; }
            if (IsChampion ? Tower(now) : Wits(now)) return;
            if (dwells && hiding == Hiding.Camp) { Dwell(king, now); return; }
            if (raids && Raiding(king, now)) return;
            switch (Kind)
            {
                case Kind.Thief: Rob(king, now); break;
                case Kind.Stalker: Stalk(king, now); break;
                case Kind.Rootfiend: Root(king, away, now); break;
                case Kind.Zombie: Shamble(king, away, now); break;
                default: Haunt(king, now); break;
            }
        }

        void Run(King king, float away, float now)
        {
            if (refuge != null) { Seek(now); return; }
            bool late = now > goneAt;
            if (Kind == Kind.Zombie) { walker.Stop(); if (late) Threat.TakeHit(Threat.Health + 1, Position); return; } // whatever held it up lets go of it
            if (late || away > 22) { body.SetEyes(false); Threat.Hidden = true; }
            if (now > goneAt + (Kind == Kind.Rootfiend ? 120 : 15) || ((late || away > 26) && (Kind == Kind.Wraith || !body.Seen || !Ambushes.InView(Position, 0.7f)))) { Sleep(); return; }
            if (walker == null) return;
            if (Kind == Kind.Rootfiend) { walker.Stop(); return; }
            if ((goal - Position).sqrMagnitude < 9 || Blocked(now)) goal = Away(king.Position, Random.Range(28f, 40f), 45);
            walker.GoTo(goal, Rush * 1.1f, 1);
        }

        // ---- Being noticed

        /// The escort knows of it from now on.
        void Reveal()
        {
            if (!Threat.Hidden || State == CreatureState.Fleeing || State == CreatureState.Dead) return;
            Threat.Hidden = false;
            if (!Met) metAt = Time.time;
            Met = true;
            if (band != null) band.sprung = true;
            if (home != null) home.Found = true;
            body.Flare(1.4f);
            if (State == CreatureState.Attacking) { body.SetEyes(true); body.Mood = CreatureMood.Hunt; return; }
            Rise();
        }

        /// Somebody is near enough to see it move in the dark. Those who look its way see it sooner.
        bool Noticed()
        {
            Vector3 here = Position;
            float far = Mathf.Clamp(Ambushes.Sight * 0.42f, 11, 18);
            foreach (var life in Life.All)
            {
                if (!life.Standing) continue;
                Vector3 to = Walker.Flat(here - life.Position);
                float d = to.sqrMagnitude;
                if (d > 400) continue;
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

        /// Whom it came for. When it cannot get at him: the king when he is open, otherwise who is near, alone, weak or has his back turned.
        Life Choose(King king)
        {
            Life best = null;
            float most = float.MinValue;
            var wanted = Wanted(king);
            if (wanted != null) return wanted;
            foreach (var life in Life.All)
            {
                if (!life.Standing || (life == shunned && Time.time < shunUntil) || life.Who == Who.King && Kind == Kind.Thief && Ambushes.KingTaken) continue;
                Vector3 to = Walker.Flat(Position - life.Position);
                float away = to.magnitude, worth = Random.Range(-0.35f, 0.35f) - away * 0.06f + (1 - life.Share) * 0.7f;
                if (Vector3.Dot(life.transform.forward, to) < -0.2f * away) worth += 0.5f;
                bool alone = !Company(life);
                if (alone) worth += 0.7f;
                if (Kind == Kind.Stalker) worth += Walker.Flat(life.Position - king.Position).magnitude * (home != null && home.Passed ? 0.01f : 0.03f);
                if (Kind == Kind.Rootfiend && life.Who == Who.King) worth += 1.4f;
                if (Kind == Kind.Wraith && alone) worth += 0.5f;
                if (life.Who == Who.Commander) worth += Kind == Kind.Wraith ? 0.8f : 0.3f;
                if (OnTop(life)) worth -= 2.5f;
                if (Kind == Kind.Zombie) worth -= away * 0.09f; // too slow to be choosy
                worth += Craves(life, alone);
                if (life == grudge && away < 22) worth += 1.3f;
                if (life.Who == Who.King) worth += (Covered(life, to) ? 0.2f : 1.7f) + king.Progress; // they know whom they came for
                foreach (var other in All)
                    if (other != this && other.prey == life && other.State == CreatureState.Attacking) worth -= 0.55f;
                if (life == prey) worth += 0.4f; // does not change its mind every moment
                if (worth > most) { most = worth; best = life; }
            }
            return best;
        }

        /// Everyone has a taste of its own.
        float Craves(Life life, bool alone)
        {
            switch (taste)
            {
                case Taste.Fire: return life.Who == Who.Guard && life.TryGetComponent<Guard>(out var guard) && guard.Duty == Duty.Torch ? 1.3f : 0;
                case Taste.Lonely: return alone ? 0.9f : 0;
                case Taste.Commander: return life.Who == Who.Commander ? 1.1f : 0;
                case Taste.Weak: return (1 - life.Share) * 1.5f;
                case Taste.King: return life.Who == Who.King ? 0.7f : 0;
                default: return 0;
            }
        }

        /// He sits in the closed carriage: they can only beat on its walls.
        static bool Walled(Life who) => who.Who == Who.King && Cart.Instance != null && Cart.Instance.Carries;
        /// He stands on the roof: only what jumps, throws or shoots can touch him.
        static bool OnTop(Life who) => who.Who == Who.Commander && Cart.Instance != null && Cart.Instance.OnRoof;
        static bool Aboard(Life who) => who.Who == Who.Commander && Cart.Instance != null && Cart.Instance.Seated;

        /// How far it still is to somebody. Who sits in the carriage is as near as its wall.
        float Gap(Life who, float away) => Harries(who) ? Walker.Flat(Cart.Instance.Flank(seed % 1 < 0.5f ? 1 : -1) - Position).magnitude + 0.9f : Walled(who) ? Cart.Gap(Position) + 0.9f : Aboard(who) ? Mathf.Max(Cart.Gap(Position) + 0.6f, away - 1.7f) : away;

        /// Where to stand to strike him: before him, or at the wall of the carriage.
        Vector3 Before(Life who, Vector3 to, float away, float keep)
        {
            Vector3 way = to / Mathf.Max(away, 0.1f);
            if (Harries(who)) return Cart.Instance.Flank(seed % 1 < 0.5f ? 1 : -1);
            return Walled(who) || Aboard(who) ? Cart.Outside(who.Position - way * 1.3f, 0.75f) : who.Position - way * keep;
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

        /// They take turns: never more than two at once on one victim, three round the carriage, and never in the same moment.
        bool MayStrike()
        {
            int busy = 0;
            foreach (var other in All)
            {
                if (other == this || other.prey != prey || other.State != CreatureState.Attacking) continue;
                if (Time.time - other.struckAt < 0.45f) return false;
                if (other.landsAt > 0) busy++;
            }
            return busy < (Walled(prey) ? 3 : 2);
        }

        // ---- The ground

        /// It wants to go somewhere and has not come on for a while.
        bool Blocked(float now)
        {
            if (now < checkAt) return false;
            checkAt = now + 1.4f;
            bool still = (Position - was).sqrMagnitude < (Kind == Kind.Zombie ? 0.1f : 0.5f) && Walker.Flat(goal - Position).sqrMagnitude > 4;
            was = Position;
            stuck = still ? stuck + 1 : 0;
            return still;
        }

        /// Never gets to its victim: leaves him alone for a while, and gives up altogether after some tries.
        void Doubt(float now)
        {
            if (!Blocked(now) || bound && prey == quarry && stuck < 3) return; // who came for the king does not give up at the first shield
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
