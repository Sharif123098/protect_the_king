using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace ProtectTheKing
{
    /// What somebody does all night in the castle or in the village.
    public enum Trade { Watch, Smith, Carry, Sweep, Cook, Chop, Talk, Warm, Stall, Play, Fork, Feed, Pray, Stroll, Queen, Lady, Mother, Healer, Elder, Bake, Wash, Help }

    /// Somebody who lives in the castle or in the village. Walks over the walkable ground on soft curves, makes room, and lives after his trade (see TownTrades).
    /// Town moves them all; they have no Update of their own.
    public sealed partial class Townsman : MonoBehaviour
    {
        const float Step2 = 0.0004f;

        public static readonly List<Townsman> All = new List<Townsman>();

        [SerializeField] string title;
        [SerializeField] Trade trade;
        [SerializeField] Held tool;
        [SerializeField] int circle = -1; // those who talk or play with each other
        [SerializeField] bool castle, woman, child, planted; // planted: behind a table, where he turns but never walks
        [SerializeField] Vector3 refuge;
        [SerializeField] Vector3[] spots = new Vector3[0], looks = new Vector3[0]; // where he works, and what he looks at there

        /// His name, as the story knows him: "Queen", "Lady", "Healer", "Mother", "Elder" are fixed; the others have ordinary names.
        public string Title => title;
        public Trade Does => trade;
        public bool InCastle => castle;
        public bool Woman => woman;
        public bool Child => child;
        public Vector3 Position => transform.position;
        public Figure Figure => figure != null ? figure : figure = GetComponent<Figure>();
        /// Where he stood when the night began.
        internal Vector3 Home { get; private set; }
        internal int Circle => circle;
        /// Where his work may lead him, for checks.
        internal Vector3[] Places => spots;
        internal float Girth => child ? 0.24f : 0.31f;

        Figure figure;
        readonly Vector3[] corners = new Vector3[64];
        int many, corner;
        bool going, acting;
        float pace, speed, stuckFor, patience, high, natural = 1.2f;
        Vector3 goal, heading, facing, push, stand;

        /// Baker, smith and cook there are twice: at home the one of the castle is meant.
        public static Townsman Find(string title)
        {
            Townsman found = null;
            foreach (var one in All) if (one.title == title) { if (one.castle == CastleLife.Home) return one; found ??= one; }
            return found;
        }

        /// The story moves him now. He leaves his work, and goes back to it when this ends. Town never switches him off meanwhile.
        public bool Acting
        {
            get => acting;
            set
            {
                if (acting == value) return;
                acting = value;
                Leave();
                GetsUp();
                Stop();
                Figure.Rest();
                Figure.LookAhead();
                if (value) { Figure.Hold(Held.None); gameObject.SetActive(true); }
                Forget(value ? 0 : Random.Range(3f, 6f));
            }
        }

        /// He is where GoTo sent him, or as near as he can come.
        public bool Arrived => !going;

        /// For the builder.
        public void Setup(string name, Trade does, Held with, int friends, bool inCastle, bool isWoman, bool isChild, Vector3 shelter, Vector3[] places, Vector3[] towards)
        {
            title = name; trade = does; tool = with; circle = friends; castle = inCastle; woman = isWoman; child = isChild; refuge = shelter; spots = places; looks = towards;
        }

        /// One more place of his, for the builder.
        public void Also(Vector3 place, Vector3 towards) { System.Array.Resize(ref spots, spots.Length + 1); System.Array.Resize(ref looks, spots.Length); spots[^1] = place; looks[^1] = towards; }

        /// He stays on his place behind the table all night.
        public void Plant() { planted = true; refuge = Vector3.zero; }
        internal bool Planted => planted;

        /// Walks there over the walkable ground.
        public void GoTo(Vector3 place, float pace = 1.3f)
        {
            if (planted) { going = false; return; }
            this.pace = pace;
            if (going && (place - goal).sqrMagnitude < 0.04f) return;
            goal = stand = place;
            facing = Vector3.zero;
            stuckFor = 0;
            Way();
        }

        /// Another place for one of his works, for the builder.
        public void Instead(int which, Vector3 place, Vector3 towards) { if (which >= spots.Length) { Also(place, towards); return; } spots[which] = place; looks[which] = towards; }

        /// He stands right at the steps of the carriage: it does not push him away.
        internal bool AtSteps;
        public void Stop() { going = false; stand = transform.position; }

        /// Turns on the spot towards a level direction.
        public void Face(Vector3 direction) { facing = Walker.Flat(direction); if (facing.sqrMagnitude > Step2) facing.Normalize(); }

        /// Stands there at once, and that place becomes his home.
        public void Warp(Vector3 place, Vector3 way)
        {
            way = Walker.Flat(way);
            if (way.sqrMagnitude < Step2) way = transform.forward;
            going = false;
            speed = 0;
            heading = facing = way.normalized;
            stand = goal = place;
            transform.SetPositionAndRotation(place, Quaternion.LookRotation(way));
            if (spots.Length == 0) { spots = new Vector3[1]; looks = new Vector3[1]; }
            spots[0] = place;
            looks[0] = place + way.normalized * 3;
            Forget(2);
        }

        /// Shortcuts to the Figure.
        public void Play(Gesture gesture) => Figure.Play(gesture);
        public void Hold(Held what) => Figure.Hold(what);

        /// Called once by Town, before anybody else asks for him.
        internal void Settle()
        {
            natural = child ? Random.Range(1.2f, 1.6f) : trade == Trade.Elder ? 0.75f : trade == Trade.Queen ? 1.05f : Random.Range(0.98f, 1.42f);
            heading = Walker.Flat(transform.forward).normalized;
            stand = goal = Home = transform.position;
            nextKing = Random.Range(0f, 8f);
            nextPlayer = Time.time + Random.Range(4f, 30f);
            Forget(Random.Range(0f, 3f));
            Dawn();
        }

        void Way()
        {
            many = Town.Path(transform.position, goal, corners);
            corner = many > 1 ? 1 : 0;
            going = many > 0;
            if (going) goal = corners[many - 1];
        }

        // ---- One frame

        internal void Move(float dt, bool looksAround)
        {
            Vector3 here = transform.position, want = Vector3.zero;
            float wanted = 0;
            if (going)
            {
                Vector3 way = Walker.Flat(corners[corner] - here);
                float left = way.magnitude;
                bool end = corner == many - 1;
                if (left < (end ? 0.1f : 0.35f)) { if (end) going = false; else corner++; }
                else { want = way / left; wanted = end ? Mathf.Min(pace, 0.2f + left * 1.7f) : pace; }
            }
            bool walks = want != Vector3.zero;
            if (walks || looksAround)
            {
                push = Town.Room(this, here, want, out Vector3 aside, out float brake);
                if (walks)
                {
                    wanted *= Mathf.Max(brake, patience > 1.2f ? 0.5f : 0);
                    patience = brake < 0.3f ? patience + dt : Mathf.Max(0, patience - dt);
                    want = (want + aside * (patience > 1.2f ? 1.8f : 1)).normalized;
                }
            }
            float quick = pace > 2 ? 1.9f : 1;
            if (walks)
            {
                // Goes in curves: turns while walking and slows down for a sharp bend.
                float off = Vector3.SignedAngle(heading, want, Vector3.up), wide = Mathf.Abs(off);
                heading = Quaternion.Euler(0, Mathf.Clamp(off, -230 * quick * dt, 230 * quick * dt) * Mathf.Clamp01(0.35f + wide / 50), 0) * heading;
                wanted *= Mathf.Clamp(1.15f - wide / 100, 0.12f, 1);
            }
            if (planted) push = Vector3.zero;
            speed = Mathf.MoveTowards(speed, wanted, dt * (speed < wanted ? 1.7f : 3) * quick);
            Vector3 step = (heading * speed + push) * dt;
            if (step.sqrMagnitude > 1e-9f)
            {
                Vector3 next = Town.NearCart(here) ? Cart.Outside(here + step, AtSteps ? 0.15f : 0.5f) : here + step;
                if (NavMesh.SamplePosition(next, out var ground, 0.7f, NavMesh.AllAreas) && Walker.Flat(ground.position - here).sqrMagnitude < 0.25f)
                {
                    next = ground.position;
                    high = Mathf.Abs(next.y - here.y) > 0.6f ? next.y : Mathf.Lerp(here.y, next.y, 1 - Mathf.Exp(-14 * dt));
                    next.y = high;
                    if (walks && Walker.Flat(next - here).sqrMagnitude < step.sqrMagnitude * 0.06f) stuckFor += dt; else stuckFor = Mathf.Max(0, stuckFor - dt);
                    transform.position = next;
                }
                else stuckFor += dt;
            }
            else if (walks) stuckFor += dt * 0.5f;
            if (going && stuckFor > 2.5f) { stuckFor = 0; if ((goal - here).sqrMagnitude < 2.5f || ++tries > 2) { going = false; tries = 0; stand = here; } else Way(); }

            Vector3 look = walks && speed > 0.15f ? heading : facing;
            if (look.sqrMagnitude > Step2)
            {
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(look), 1 - Mathf.Exp(-(walks ? 7 : 4.5f) * dt));
                if (!walks) heading = Walker.Flat(transform.forward).normalized;
            }
        }

        int tries;

        /// Comes into sight again: somewhere where his night may have led him meanwhile.
        internal void Wake()
        {
            if (acting || spots.Length == 0) return;
            Leave();
            if (rose) { rose = false; return; } // he comes out of his door
            int at = trade == Trade.Talk || trade == Trade.Queen || trade == Trade.Lady || trade == Trade.Warm || trade == Trade.Mother ? 0 : Random.Range(0, spots.Length);
            going = false;
            speed = 0;
            transform.position = stand = goal = spots[at];
            Vector3 way = Walker.Flat(looks[at] - spots[at]);
            if (way.sqrMagnitude > 0.01f) { heading = facing = way.normalized; transform.rotation = Quaternion.LookRotation(way); }
            Forget(Random.Range(0f, 2f));
        }
    }
}

