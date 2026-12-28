using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace ProtectTheKing
{
    /// How the people feel: before the girl is healed, and after it.
    public enum Mood { Worried, Joyful }

    /// Moves everybody who lives in castle and village, people and animals. Whoever is far away from the eye is switched off as a whole.
    [DefaultExecutionOrder(-150)] // before the story looks for its people
    public sealed class Town : MonoBehaviour
    {
        const float Off = 57, On = 52, Fear = 60; // metres
        const int Looks = 4; // how many are looked at in one frame, whether they are near enough
        const int Most = 160;

        [SerializeField] Townsman[] people = new Townsman[0];
        [SerializeField] Animal[] animals = new Animal[0];
        [SerializeField] Mesh[] things = new Mesh[0], shines = new Mesh[0], loads = new Mesh[0];
        [SerializeField] Material glow;

        public static Town Instance { get; private set; }

        static Mood mood;
        /// Joyful: the villagers near the bed come and cheer for a while, and are cheerful from then on.
        public static Mood Mood
        {
            get => mood;
            set
            {
                if (mood == value) return;
                mood = value;
                CheerUntil = value == Mood.Joyful ? Time.time + 16 : 0;
            }
        }

        internal static float CheerUntil { get; private set; }
        /// The next word of anybody to the commander.
        internal static float GreetAt { get; set; }
        internal static Transform Player { get; private set; }
        internal static Vector3 PlayerAt { get; private set; }

        /// Those who are near enough to be seen, for others who need them.
        public static readonly List<Townsman> Present = new List<Townsman>();
        static readonly List<Animal> beasts = new List<Animal>();

        // Everybody who takes up room, once per frame.
        static readonly Vector3[] places = new Vector3[Most];
        static readonly float[] girths = new float[Most];
        static readonly Object[] whose = new Object[Most];
        static int crowd;
        // The creatures near by, twice in a second.
        static readonly Vector3[] dangers = new Vector3[16];
        static int threats;

        static NavMeshPath path;

        struct Ring { public Townsman speaker, hunter, before; public float until, rest; }
        static Ring[] rings = new Ring[0];

        int next;
        float dangerAt;
        bool first = true;

        /// For the builder.
        public void Assign(Townsman[] who, Animal[] what, Mesh[] held, Mesh[] shine, Material flame, Mesh[] burdens) { loads = burdens; people = who; animals = what; things = held; shines = shine; glow = flame; }

        void Awake()
        {
            Instance = this;
            mood = Game.Homeward ? Mood.Joyful : Mood.Worried;
            CheerUntil = 0;
            GreetAt = 0;
            crowd = threats = 0;
            path = new NavMeshPath();
            TownThings.Give(things, shines, glow);
            LoadShape.Give(loads);
            Townsman.All.Clear();
            Townsman.NewDay();
            Present.Clear();
            beasts.Clear();
            int most = 0;
            foreach (var one in people) if (one != null) { Townsman.All.Add(one); most = Mathf.Max(most, one.Circle + 1); one.Settle(); one.gameObject.SetActive(false); }
            rings = new Ring[most];
            foreach (var one in animals) if (one != null) { one.Settle(); one.gameObject.SetActive(false); }
        }

        void OnDestroy() { if (Instance == this) { Instance = null; Player = null; Townsman.All.Clear(); Present.Clear(); beasts.Clear(); } }

        void Start()
        {
            var player = GameObject.FindWithTag("Player");
            Player = player != null ? player.transform : null;
        }

        void Update()
        {
            float now = Time.time, dt = Mathf.Min(Time.deltaTime, 0.1f);
            if (dt <= 0) return;
            var eye = Ambushes.Eye;
            Vector3 at = eye != null ? eye.position : Player != null ? Player.position : Vector3.zero;
            PlayerAt = Player != null ? Player.position + Vector3.up * 0.6f : new Vector3(0, -999, 0);
            Sort(at);
            if (Present.Count == 0 && beasts.Count == 0) return;
            if (now >= dangerAt) { dangerAt = now + 0.5f; Dangers(at); }
            Crowd(at);

            int frame = Time.frameCount;
            for (int i = 0; i < Present.Count; i++)
            {
                var one = Present[i];
                one.Move(dt, ((frame + i) & 3) == 0);
                if (now >= one.ThinkAt) one.Think(now);
                if (((frame + i) & 3) == 0 && one.Struck(out var noise, out float loud) && (one.Position - at).sqrMagnitude < 900) Sounds.Play(noise, one.Position + Vector3.up, loud);
            }
            for (int i = 0; i < beasts.Count; i++) beasts[i].Live(dt, now, at);
        }

        // ---- Who is there

        void Sort(Vector3 at)
        {
            int all = people.Length + animals.Length;
            if (all == 0) return;
            for (int k = 0; k < (first ? all : Mathf.Min(Looks, all)); k++)
            {
                next = (next + 1) % all;
                if (next < people.Length)
                {
                    var one = people[next];
                    if (one == null) continue;
                    var go = one.gameObject;
                    if (one.Asleep && !one.Rises(Time.time)) { Present.Remove(one); continue; }
                    bool was = go.activeSelf, near = one.Acting || Near(one.Position, at, was);
                    if (near == was && Present.Contains(one) == was) continue;
                    if (near) { if (!was) { if (!first) one.Wake(); go.SetActive(true); } if (!Present.Contains(one)) Present.Add(one); }
                    else { one.Vanish(); go.SetActive(false); Present.Remove(one); }
                }
                else
                {
                    var one = animals[next - people.Length];
                    if (one == null) continue;
                    bool was = one.gameObject.activeSelf, near = Near(one.transform.position, at, was);
                    if (near == was) continue;
                    one.gameObject.SetActive(near);
                    if (near) beasts.Add(one); else beasts.Remove(one);
                }
            }
            first = false;
        }

        static bool Near(Vector3 place, Vector3 at, bool was) { float reach = was ? Off : On; return (place - at).sqrMagnitude < reach * reach; }

        static void Take(Object who, Vector3 place, float girth)
        {
            if (crowd >= Most) return;
            places[crowd] = place; girths[crowd] = girth; whose[crowd++] = who;
        }

        static readonly System.Action<Object, Vector3, float> takes = Take;

        static void Crowd(Vector3 at)
        {
            crowd = 0;
            if (Player != null) Take(Player, Player.position, 0.42f);
            var king = King.Instance;
            if (king != null && !king.Rides) Take(king, king.Position, 0.5f);
            foreach (var one in Present) Take(one, one.Position, one.Girth);
            var bed = Sickbed.Instance;
            if (bed != null && (bed.transform.position - at).sqrMagnitude < 3600) for (int i = -1; i <= 1; i++) Take(bed, bed.transform.TransformPoint(i * 0.55f, 0, 0), 0.5f);
            foreach (var one in beasts) Take(one, one.transform.position, one.Girth);
            foreach (var one in Sentry.All) Take(one, one.Position, 0.42f);
            Revels.Room(at, takes);
            HouseLife.Room(at, takes);
            if (CastleLife.Home) CastleLife.Horses(at, Take);
            foreach (var guard in Guard.All)
            {
                Vector3 place = guard.Position;
                if ((place - at).sqrMagnitude < 3600) Take(guard, place, guard.Mounted ? 1.1f : 0.42f);
            }
        }

        // ---- What everybody may ask

        /// Which way somebody is pushed by others, and how he should walk around those before him. brake: 0 somebody stands right in his way, 1 free.
        internal static Vector3 Room(Object me, Vector3 here, Vector3 way, out Vector3 aside, out float brake)
        {
            Vector3 push = aside = Vector3.zero;
            brake = 1;
            if (me is Townsman loader && loader.AtSteps) return push;
            float own = me is Townsman man ? man.Girth : me is Animal beast ? beast.Girth : 0.3f;
            bool walks = way != Vector3.zero;
            for (int i = 0; i < crowd; i++)
            {
                float dx = here.x - places[i].x, dz = here.z - places[i].z, far = dx * dx + dz * dz, reach = own + girths[i];
                if (far > 6.8f && far > reach * reach || ReferenceEquals(whose[i], me) || Mathf.Abs(here.y - places[i].y) > 2.4f) continue;
                far = Mathf.Sqrt(far);
                if (far < reach) push += (far > 0.01f ? new Vector3(dx, 0, dz) / far : Quaternion.Euler(0, i * 47, 0) * Vector3.forward) * ((reach - far) * 4 + 0.12f);
                if (!walks) continue;
                float ahead = -(dx * way.x + dz * way.z);
                if (ahead <= 0 || ahead > 2.5f) continue;
                float side = -(dx * way.z - dz * way.x); // where the other is: above 0 to my right
                float wide = reach * 1.15f - Mathf.Abs(side);
                if (wide <= 0) continue;
                // Everybody gives way to the right, unless the other is there already.
                float turn = side > 0.12f ? -1 : 1;
                aside += new Vector3(way.z, 0, -way.x) * (turn * (1.25f - ahead * 0.42f));
                brake = Mathf.Min(brake, Mathf.InverseLerp(reach * 0.75f, reach * 0.75f + 0.8f, ahead));
            }
            if (NearCart(here))
            {
                Vector3 away = Cart.Outside(here, 0.95f) - here;
                away.y = 0;
                push += away * 2.6f;
            }
            return Vector3.ClampMagnitude(push, 2.3f);
        }

        /// A place beside somebody where nobody else stands: rather the one that was wished for, else around him.
        internal static Vector3 Clear(Vector3 whom, Vector3 wish, Townsman me)
        {
            Vector3 way = wish - whom;
            for (int k = 0; k < 6; k++)
            {
                Vector3 place = whom + Quaternion.Euler(0, (k % 2 * 2 - 1) * (k + 1) / 2 * 50, 0) * way;
                bool free = true;
                for (int i = 0; i < crowd && free; i++) free = ReferenceEquals(whose[i], me) || Walker.Flat(places[i] - place).sqrMagnitude > 0.7f * 0.7f || Mathf.Abs(places[i].y - place.y) > 2;
                if (free && NavMesh.SamplePosition(place, out var hit, 0.5f, NavMesh.AllAreas)) return hit.position;
            }
            return wish;
        }

        internal static bool NearCart(Vector3 place) => Cart.Instance != null && (Cart.Instance.transform.position - place).sqrMagnitude < 90;

        /// The way over the walkable ground. Returns how many corners it has; 0: there is none.
        internal static int Path(Vector3 from, Vector3 to, Vector3[] corners)
        {
            path ??= new NavMeshPath();
            if (!NavMesh.SamplePosition(to, out var end, 2.5f, NavMesh.AllAreas) || !NavMesh.SamplePosition(from, out var start, 2.5f, NavMesh.AllAreas)) return 0;
            if (!NavMesh.CalculatePath(start.position, end.position, NavMesh.AllAreas, path) || path.status == NavMeshPathStatus.PathInvalid) return 0;
            return path.GetCornersNonAlloc(corners);
        }

        void Dangers(Vector3 at)
        {
            threats = 0;
            if (!Guard.Alarmed && !CastleLife.Raided) return;
            if (CastleLife.Raided && CastleLife.Loud) { dangers[threats++] = CastleLife.Front; dangers[threats++] = CastleGate.Place; }
            foreach (var one in Threat.All)
            {
                if (threats >= dangers.Length) break;
                if (one.ScaresKing && !one.Hidden && (one.Position - at).sqrMagnitude < Fear * Fear) dangers[threats++] = one.Position;
            }
        }

        internal static bool Danger(Vector3 place, float reach)
        {
            for (int i = 0; i < threats; i++) if ((dangers[i] - place).sqrMagnitude < reach * reach) return true;
            return false;
        }

        internal static bool Cheerful(bool castle) => castle ? Game.Homeward : mood == Mood.Joyful;
        /// The commander is near enough to hear what is said there.
        internal static bool Heard(Vector3 place, float reach) => (PlayerAt - place).sqrMagnitude < reach * reach;
        internal static Vector3 Some(float wide) { var p = Random.insideUnitCircle * wide; return new Vector3(p.x, 0, p.y); }

        /// A place around the bed for somebody who comes to see her, never where the king kneels or the mother is.
        internal static Vector3 Around(Sickbed bed, float far)
        {
            Vector3 front = Walker.Flat(bed.Kneel - bed.Head).normalized;
            return bed.transform.position + Quaternion.Euler(0, (Random.value < 0.5f ? -1 : 1) * Random.Range(62f, 172f), 0) * front * (far + Random.Range(-0.8f, 1.6f));
        }

        // ---- Those who talk or play together

        /// Who has the word in a circle now. Null: they are silent for a moment.
        internal static Townsman Speaker(int circle, float now, Townsman asks)
        {
            if (circle < 0 || circle >= rings.Length) return null;
            ref var ring = ref rings[circle];
            if (now < ring.until && (ring.speaker == null || ring.speaker.isActiveAndEnabled)) return ring.speaker;
            ring.until = now + Random.Range(2.5f, 8f);
            ring.speaker = Random.value < 0.18f || ring.speaker == asks ? null : asks;
            return ring.speaker;
        }

        /// Who catches the others now, and whether they rest.
        internal static Townsman Hunter(int circle, float now, out bool rests)
        {
            rests = true;
            if (circle < 0 || circle >= rings.Length) return null;
            ref var ring = ref rings[circle];
            if (ring.until == 0) ring.until = now + Random.Range(2f, 25f);
            if (now > ring.until)
            {
                bool played = ring.rest > 0;
                ring.rest = played ? 0 : 1;
                ring.until = now + (played ? Random.Range(10f, 28f) : Random.Range(18f, 50f));
                if (ring.hunter == null) ring.hunter = Prey(circle, null);
            }
            if (ring.hunter != null && !ring.hunter.isActiveAndEnabled) ring.hunter = Prey(circle, null);
            rests = ring.rest == 0;
            return ring.hunter;
        }

        /// The nearest of the others, but not the one who has just caught him.
        internal static Townsman Prey(int circle, Townsman hunter)
        {
            Townsman best = null;
            float closest = float.MaxValue;
            var before = rings[circle].before;
            foreach (var one in Present)
            {
                if (one.Circle != circle || one == hunter || one.Acting) continue;
                float d = hunter == null ? 0 : (one.Position - hunter.Position).sqrMagnitude + (one == before ? 400 : 0);
                if (d < closest) { closest = d; best = one; }
            }
            return best;
        }

        internal static void Caught(int circle, Townsman prey, float now) { rings[circle].before = rings[circle].hunter; rings[circle].hunter = prey; }
    }
}
