using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace ProtectTheKing
{
    /// One of the castle's own guards. They never travel: they stand at the gates and before the keep, walk the wards with torches, change their watch, and fight whatever gets in.
    /// The commander cannot order them, and they are not counted among his men.
    [RequireComponent(typeof(Walker), typeof(Life), typeof(Figure))]
    public sealed class Sentry : MonoBehaviour, IAnswers
    {
        const float Beat = 0.2f, Reach = 2.15f, Damage = 15;

        public static readonly List<Sentry> All = new List<Sentry>();

        [SerializeField] string title;
        [SerializeField] Duty duty;
        [SerializeField] Vector3[] posts = new Vector3[0], looks = new Vector3[0]; // one: he stands there; more: his round
        [SerializeField] bool rounds;
        [SerializeField] bool outside, keeper; // before the gate, or the one at the winch

        Walker walker;
        Figure figure;
        Life life;
        CarriedLight torch;
        Threat foe;
        int at;
        float insideSince, nextThink, nextBlow, landsAt, greetAt, idleAt, waitUntil, downAt, foeAt, seed;
        bool down, watched, still;

        public string Title => title;
        public Vector3 Position => transform.position;
        public bool Down => down;
        internal bool Rounds => rounds;
        internal Figure Figure => figure;
        internal bool Fights => foe != null;
        internal bool Outside => outside;
        internal bool Keeper => keeper;
        internal Walker Walker => walker;
        /// Somebody else leads him now: the commander talks to him, or he turns the winch. Only a foe makes him forget it.
        internal bool Borrowed { get => borrowed; set { if (borrowed == value) return; borrowed = value; still = false; if (!value) { figure.Rest(); figure.LookAhead(); } } }
        bool borrowed;
        Figure IAnswers.Figure => figure;
        Haunt IAnswers.Haunt => keeper ? Haunt.Winch : outside ? Haunt.Outside : Haunt.Inside;
        bool IAnswers.Hears => !down && foe == null && !CastleLife.Raided;
        void IAnswers.Attend(bool on, Vector3 to) { Borrowed = on; if (!on) return; greetAt = Time.time + 60; walker.Stop(); walker.Face(to - Position); figure.LookAt(to); }

        /// The horn has called all of them to the gate until then, though nothing has come yet.
        internal static float MusterUntil;
        static bool Mustered => Time.time < MusterUntil || CastleLife.Raided && CastleLife.Loud;

        /// For the builder.
        public void Station(bool outside, bool keeper) { this.outside = outside; this.keeper = keeper; }
        public void Setup(string name, Duty what, bool walks, Vector3[] places, Vector3[] towards) { title = name; duty = what; rounds = walks; posts = places; looks = towards; }

        void Awake()
        {
            walker = GetComponent<Walker>();
            figure = GetComponent<Figure>();
            life = GetComponent<Life>();
            torch = GetComponent<CarriedLight>();
            seed = Random.value * 100;
            walker.Setup(0.42f, 1.85f, 5.5f, 5);
            Life.Fell += OnFell;
            Life.Rose += OnRose;
        }

        void OnEnable() { All.Add(this); nextThink = Time.time + Random.value * Beat; greetAt = Time.time + Random.Range(2f, 12f); }
        void OnDisable() => All.Remove(this);
        void OnDestroy() { Life.Fell -= OnFell; Life.Rose -= OnRose; }

        /// The night begins: whole again, and at his post.
        internal void Begin()
        {
            foe = null;
            landsAt = 0;
            if (posts.Length == 0) return;
            at = rounds ? Random.Range(0, posts.Length) : 0;
            Vector3 way = Walker.Flat(looks[at] - posts[at]);
            walker.Lie(true);
            transform.SetPositionAndRotation(posts[at], Quaternion.LookRotation(way.sqrMagnitude > 0.01f ? way : Vector3.forward));
            if (life.Standing) walker.Lie(false);
            life.Heal(life.Full);
            still = false;
        }

        /// Two of them change their places. Returns false when one of them has something better to do.
        internal static bool Change(Sentry one, Sentry other)
        {
            if (one == other || one.outside || other.outside || one.keeper || other.keeper || one.borrowed || other.borrowed || one.rounds || other.rounds || one.down || other.down || one.foe != null || other.foe != null) return false;
            (one.posts, other.posts) = (other.posts, one.posts);
            (one.looks, other.looks) = (other.looks, one.looks);
            one.still = other.still = false;
            return true;
        }

        /// He may be put to sleep without anybody missing him.
        internal bool Calm => foe == null && !down && !borrowed;

        void OnFell(Life who)
        {
            if (who != life) return;
            down = true;
            downAt = Time.time;
            foe = null;
            landsAt = 0;
            walker.Lie(true);
            figure.Play(Gesture.Die);
            if (torch != null) torch.Burn = 0.2f;
            Sounds.Play(Noise.ManFalls, Position);
        }

        void OnRose(Life who)
        {
            if (who != life || !down) return;
            down = false;
            walker.Lie(false);
            figure.Rise();
            if (torch != null) torch.Burn = 1;
            nextThink = Time.time + Figure.Length(Gesture.Die);
            still = false;
        }

        void Update()
        {
            float now = Time.time;
            if (landsAt > 0 && now >= landsAt) Land();
            if (!down) Cart.PutOut(walker, at % 2 * 2 - 1, ref insideSince); // the carriage sets out across their rounds
            if (now < nextThink) return;
            nextThink = now + Beat;
            if (down) { if (!CastleLife.Raided && now > downAt + 14 + seed * 0.2f) life.Heal(life.Full * 0.6f); return; }
            Think(now);
        }

        void Think(float now)
        {
            if (now >= foeAt || foe != null && !Good(foe)) { foeAt = now + 0.8f; foe = Nearest(); if (foe != null) Borrowed = false; }
            if (foe != null) { Fight(now); return; }
            if (borrowed) { figure.SetStance(Stance.Easy); return; }
            figure.SetStance(CastleLife.Raided || Time.time < MusterUntil ? Stance.Wary : Stance.Easy);
            if (Mustered) { ToFront(); return; }
            if (posts.Length == 0) return;
            if (life.Share < 1) life.Heal(Beat * 0.7f);
            if (now < waitUntil) { Hail(now); return; }
            Vector3 to = Walker.Flat(posts[at] - Position);
            if (!still && to.sqrMagnitude > 0.5f && !(walker.Arrived && to.sqrMagnitude < 3)) { walker.Face(Vector3.zero); walker.GoTo(posts[at], rounds ? 1.35f + 0.15f * Mathf.PerlinNoise(now * 0.1f, seed) : 1.6f, 0.4f); Hail(now); return; }
            walker.Stop();
            if (rounds)
            {
                bool stops = Random.value < 0.45f;
                Vector3 look = looks[at];
                at = (at + 1) % posts.Length;
                if (!stops) return;
                waitUntil = now + Random.Range(3f, 10f);
                walker.Face(look - Position);
                figure.Play(Gesture.LookAround);
                return;
            }
            still = to.sqrMagnitude < 4;
            Vector3 way = looks[at] - posts[at];
            walker.Face(Quaternion.Euler(0, (Mathf.PerlinNoise(now * 0.05f, seed) - 0.5f) * 70, 0) * way);
            if (now > idleAt) { idleAt = now + Random.Range(7f, 22f); if (Random.value < 0.6f) figure.Play(Random.value < 0.7f ? Gesture.LookAround : Gesture.Nod); }
            Hail(now);
        }

        /// A greeting for the commander, and respect for the king.
        void Hail(float now)
        {
            if (watched && now > greetAt - 25) { watched = false; figure.LookAhead(); }
            if (now < greetAt || Commander.Instance == null) return;
            Vector3 eye = Commander.Instance.transform.position;
            var king = King.Instance;
            if (king != null && !king.Rides && (king.Position - Position).sqrMagnitude < 25) { greetAt = now + Random.Range(40f, 80f); watched = true; figure.LookAt(king.Position + Vector3.up * 1.6f); figure.Play(Gesture.Salute); return; }
            if ((eye - Position).sqrMagnitude > 20) return;
            greetAt = now + Random.Range(30f, 75f);
            watched = true;
            figure.LookAt(eye + Vector3.up * 0.6f);
            figure.Play(Random.value < 0.6f ? Gesture.Salute : Gesture.Nod);
            if (Random.value < 0.6f) Speech.Say(title, Position + Vector3.up * 1.6f, CastleLines.OfSentry, 0.4f);
        }

        /// Behind the gate, in two rows, or wherever they break in.
        void ToFront()
        {
            int me = All.IndexOf(this);
            still = false;
            Vector3 front = CastleLife.Raided ? CastleLife.Front : CastleGate.Place + CastleGate.Inward * 9, way = CastleLife.Raided ? Walker.Flat(CastleLife.From - front).normalized : -CastleGate.Inward, right = new Vector3(way.z, 0, -way.x);
            // Those before a shut gate stand with their backs to it. When it is open they come in.
            bool shutOut = outside && CastleGate.Shut && Beyond(Position);
            Vector3 slot = shutOut ? CastleGate.Place + way * (1.9f + me % 2 * 0.7f) + right * ((me % 4 - 1.5f) * 1.5f) : front + way * (1.6f - me / 5 * 1.7f) + right * ((me % 5 - 2) * 1.35f + me / 5 * 0.6f);
            if (Creature.OnGround(slot, 2, out var ground)) slot = ground;
            float away = Walker.Flat(slot - Position).magnitude;
            if (away < 0.9f || walker.Arrived && away < 2) { walker.Stop(); walker.Face(way); return; }
            walker.Face(Vector3.zero);
            walker.GoTo(slot, away > 5 ? 4.2f : 2, 0.4f);
        }

        // ---- Fighting

        static bool Good(Threat t) => t != null && t.isActiveAndEnabled && t.ScaresKing && !t.Hidden;

        /// The nearest, but not one that has three others at its throat already.
        Threat Nearest()
        {
            Threat best = null;
            float least = CastleLife.Raided ? 20 : 15;
            foreach (var t in Threat.All)
            {
                if (!Good(t)) continue;
                float away = (t.Position - Position).magnitude;
                if (away > least) continue;
                int others = 0;
                foreach (var one in All) if (one != this && one.foe == t) others++;
                away += others * 3.5f;
                if (away < least && !(CastleGate.Shut && Beyond(t.Position) && !Beyond(Position) && away > Reach + 1.2f)) { least = away; best = t; }
            }
            return best;
        }

        static bool Beyond(Vector3 place) => Vector3.Dot(place - CastleGate.Place, CastleGate.Inward) < 0;

        void Fight(float now)
        {
            still = false;
            figure.SetStance(Stance.Wary);
            figure.LookAt(foe.Position + Vector3.up);
            Vector3 to = Walker.Flat(foe.Position - Position);
            float away = to.magnitude - foe.Girth;
            if (away > Reach)
            {
                if (landsAt > 0) return;
                walker.Face(Vector3.zero);
                float side = (GetInstanceID() & 1) * 2 - 1;
                walker.GoTo(foe.Position - Quaternion.Euler(0, side * 24, 0) * to.normalized * 1.5f, away > 4 ? 4.3f : 2.4f, 0.3f);
                return;
            }
            walker.Stop();
            walker.Face(to);
            if (now < nextBlow || landsAt > 0 || Vector3.Dot(transform.forward, to.normalized) < 0.8f) return;
            if (Random.value < 0.18f) { figure.Play(Gesture.Block); nextBlow = now + 0.9f; return; }
            figure.Play(Gesture.Attack);
            Sounds.Play(Noise.Swing, Position + Vector3.up * 1.3f, 0.6f);
            landsAt = now + Figure.ImpactTime(Gesture.Attack);
            nextBlow = now + Random.Range(1.5f, 2.7f);
        }

        void Land()
        {
            landsAt = 0;
            if (!Good(foe)) return;
            Vector3 to = Walker.Flat(foe.Position - Position);
            if (to.magnitude - foe.Girth > Reach + 0.5f) return;
            foe.TakeHit(Damage * Random.Range(0.8f, 1.25f), foe.Position + Vector3.up - to.normalized * foe.Girth, to, Weapon.Sword, false);
            Sounds.Play(Noise.SteelHit, foe.Position + Vector3.up, 0.6f);
        }

        internal void Cheer() { if (!down && foe == null) { figure.Play(Gesture.Cheer); waitUntil = Time.time + 2.5f; } }
    }
}
