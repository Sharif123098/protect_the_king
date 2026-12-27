using System.Collections.Generic;
using UnityEngine;

namespace ProtectTheKing
{
    /// One man of the escort as he stands in the menu. He goes on his own feet to the place he is given, around the carriage and not through it.
    /// The figure reads from the way he moves how his legs have to walk.
    public sealed class MenuMan : MonoBehaviour
    {
        const float Brisk = 6, Off = 11, Leap = 14, Room = 0.7f, Corner = 0.35f; // m/s, metres: out of the dark he comes from so far off, and nobody walks further than Leap before the eyes of the player
        static readonly List<MenuMan> all = new List<MenuMan>();

        [SerializeField] Duty duty;
        [SerializeField] int number;
        [SerializeField] Figure figure;
        [SerializeField] Horse horse;

        Vector2 goal;
        float pace, most = 1.6f, own, looks, nextHabit;
        bool leaves, strides; // strides: he is on his way and looks where he goes

        public Duty Duty => duty;
        /// The how-manieth of his kind he is.
        public int Number => number;
        public Vector2 At { get { var p = transform.position; return new Vector2(p.x, p.z); } }

        /// For the builder of the scene. The horse only if he rides.
        public void Assign(Duty duty, int number, Figure figure, Horse horse) { this.duty = duty; this.number = number; this.figure = figure; this.horse = horse; }

        void Awake()
        {
            goal = At;
            own = Random.Range(0.88f, 1.12f);
            looks = Random.Range(-14f, 14f);
        }

        void OnEnable()
        {
            all.Add(this);
            nextHabit = Time.time + Random.Range(3f, 30f);
            if (horse != null) figure.Sit(horse.Seat, true);
        }

        void OnDisable() => all.Remove(this);

        /// Stands there at once.
        public void Place(Vector2 at)
        {
            transform.SetPositionAndRotation(new Vector3(at.x, 0, at.y), Quaternion.Euler(0, looks, 0));
            goal = at;
            pace = 0;
            leaves = false;
            if (!gameObject.activeSelf) gameObject.SetActive(true);
        }

        /// Walks there, and hurries when it is far. Who was not there yet comes out of the dark.
        public void Go(Vector2 to, bool quick = false)
        {
            Vector2 way = to - At;
            float most = quick ? Leap * 0.5f : Leap;
            if (!gameObject.activeSelf) Place(to + new Vector2(to.x < 0 ? -Off : Off, Random.Range(-3f, 3f)));
            else if (way.sqrMagnitude > most * most) Set(to - way.normalized * (most * 0.6f)); // the field is long: he has gone the rest already
            leaves = false;
            Head(to, quick ? 1.1f : 2.6f);
        }

        void Set(Vector2 at) => transform.position = new Vector3(at.x, 0, at.y);

        /// Is not needed: walks off into the dark.
        public void Leave()
        {
            if (!gameObject.activeSelf || leaves) return;
            leaves = true;
            Head(At + new Vector2(At.x < 0 ? -Off : Off, Random.Range(-2f, 2f)), 2.2f);
        }

        public void Hide() => gameObject.SetActive(false);
        public void Play(Gesture gesture) => figure.Play(gesture);

        /// seconds: about how long he may take.
        void Head(Vector2 to, float seconds)
        {
            goal = to;
            most = Mathf.Clamp((to - At).magnitude / seconds, 1.5f, Brisk) * own;
        }

        void Update()
        {
            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            if (dt <= 0) return;
            Vector2 at = At, way = goal - at;
            float far = way.magnitude;
            if (far < 0.03f)
            {
                pace = 0;
                strides = false;
                if (leaves) { gameObject.SetActive(false); return; }
                Turn(looks, dt);
                Habit();
                return;
            }
            // A small step to the side needs no turning around. But who has turned walks on to the end, so that nobody comes backwards.
            strides = far > (strides ? 0.12f : horse != null ? 2 : 0.9f);
            Vector2 next = Around(at, goal), dir = (next - at).normalized;
            float want = Mathf.Min(strides ? most : 0.8f, 0.3f + far * 1.6f);
            if (strides)
            {
                float to = Mathf.Atan2(dir.x, dir.y) * Mathf.Rad2Deg;
                Turn(to, dt);
                // He turns first and walks then, so nobody goes backwards.
                want *= Mathf.Lerp(1, 0.1f, Mathf.InverseLerp(35, 110, Mathf.Abs(Mathf.DeltaAngle(transform.eulerAngles.y, to))));
                dir = (dir + Aside(at, dir)).normalized;
            }
            else Turn(looks, dt);
            pace = Mathf.MoveTowards(pace, want, dt * (want > pace ? 3.5f : 9));
            at += dir * Mathf.Min(pace * dt, (next - at).magnitude);
            transform.position = new Vector3(at.x, 0, at.y);
        }

        void Turn(float to, float dt)
        {
            float now = transform.eulerAngles.y, off = Mathf.DeltaAngle(now, to);
            if (Mathf.Abs(off) < 0.1f) return;
            transform.rotation = Quaternion.Euler(0, now + Mathf.MoveTowards(0, off, dt * (horse != null ? Horse.MostTurn(pace) : 240)), 0);
        }

        /// Now and then one of them does something, each at his own time.
        void Habit()
        {
            if (Time.time < nextHabit) return;
            nextHabit = Time.time + Random.Range(14f, 45f);
            looks = Random.Range(-16f, 16f);
            if (horse == null) figure.Play(Random.value < 0.6f ? Gesture.LookAround : Gesture.Nod);
        }

        /// Out of the way of those who are close.
        Vector2 Aside(Vector2 at, Vector2 way)
        {
            Vector2 sum = Vector2.zero;
            for (int i = 0; i < all.Count; i++)
            {
                if (all[i] == this) continue;
                Vector2 off = at - all[i].At;
                float near = off.magnitude, room = horse != null || all[i].horse != null ? Room * 2 : Room;
                if (near >= room || near < 0.001f) continue;
                Vector2 side = new Vector2(way.y, -way.x);
                sum += side * ((Vector2.Dot(off, side) < 0 ? -1 : 1) * (1 - near / room) * 1.4f);
            }
            return sum;
        }

        // ---- Around the carriage

        /// Where to go next, so that the way does not lead through carriage and horses: the goal itself, or the best corner on the way.
        static Vector2 Around(Vector2 from, Vector2 to)
        {
            if (!Through(from, to)) return to;
            Vector2 best = to;
            float least = float.MaxValue;
            for (int i = 0; i < 4; i++)
            {
                var corner = new Vector2((i % 2 * 2 - 1) * (ArmyPlan.CartSide + 0.45f), i < 2 ? ArmyPlan.CartNose + 0.45f : ArmyPlan.CartTail - 0.45f);
                float first = (corner - from).magnitude;
                if (first < Corner || Through(from, corner)) continue;
                float all = first + (to - corner).magnitude + (Through(corner, to) ? 12 : 0);
                if (all < least) { least = all; best = corner; }
            }
            return best;
        }

        /// The straight way touches the ground under the carriage.
        static bool Through(Vector2 from, Vector2 to)
        {
            const float side = ArmyPlan.CartSide - 0.05f, nose = ArmyPlan.CartNose - 0.05f, tail = ArmyPlan.CartTail + 0.05f;
            Vector2 way = to - from;
            float enter = 0, leave = 1;
            return Cut(from.x, way.x, -side, side, ref enter, ref leave) && Cut(from.y, way.y, tail, nose, ref enter, ref leave) && enter < leave;
        }

        static bool Cut(float from, float way, float low, float high, ref float enter, ref float leave)
        {
            if (Mathf.Abs(way) < 0.0001f) return from > low && from < high;
            float a = (low - from) / way, b = (high - from) / way;
            enter = Mathf.Max(enter, Mathf.Min(a, b));
            leave = Mathf.Min(leave, Mathf.Max(a, b));
            return enter < leave;
        }
    }
}
