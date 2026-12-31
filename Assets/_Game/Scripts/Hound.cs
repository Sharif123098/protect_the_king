using UnityEngine;

namespace ProtectTheKing
{
    /// The dog of the hound keeper: keeps at his heel, noses about, stands and barks at what hides, and goes for the legs of an enemy.
    /// When its master is lost it stays with the commander.
    [RequireComponent(typeof(Animal))]
    public sealed class Hound : MonoBehaviour
    {
        internal const float Bite = 14;
        const float Quick = 5.6f;

        enum Mood { Heel, Nosing, Scent, Fight, Back }

        /// A big dark hound beside a man. For the builders of the scenes.
        public static Animal Make(Transform man, int which, Material cloth)
        {
            var dog = new GameObject("Hound").AddComponent<Animal>();
            dog.transform.SetParent(man, false);
            dog.transform.localPosition = new Vector3(which % 2 == 0 ? -0.95f : 0.95f, 0, 0.35f);
            dog.Setup(Beast.Dog, which % 2 == 0 ? 0 : 1, 4);
            dog.Build(cloth);
            dog.Grow(1.3f);
            return dog;
        }

        internal static int Bites, Smells; // for tests
        internal Guard Keeper { get; set; }
        Animal body;
        Transform eye;
        Mood mood;
        Threat scent, foe;
        Vector3 slot, was, going; // his place beside the master, and how the master moves
        float thinkAt, until, scentUntil, nextBark, nextBite, bitesAt, sitAt;

        void Start()
        {
            body = GetComponent<Animal>();
            if (Keeper == null) Keeper = GetComponentInParent<Guard>();
            transform.SetParent(Keeper != null ? Keeper.transform.parent : null, true);
            body.Settle();
            was = Master;
        }

        public override string ToString() => mood + ", " + (transform.position - Master).magnitude.ToString("0.0") + " m from " + (Orphan ? "nobody" : Keeper.name) + (foe != null ? ", foe " + (foe.Position - transform.position).magnitude.ToString("0.0") + " m" : "");

        bool Orphan => Keeper == null || !Keeper.gameObject.activeInHierarchy;
        Vector3 Master => !Orphan ? Keeper.Position : Commander.Instance != null ? Commander.Instance.transform.position + Vector3.down : transform.position;

        /// The keeper has understood what it smells.
        internal void Smell(Threat what) { Smells++; scent = what; scentUntil = Time.time + Random.Range(4.5f, 7.5f); nextBark = Time.time + 0.2f; mood = Mood.Scent; thinkAt = 0; }

        void Update()
        {
            float now = Time.time, dt = Time.deltaTime;
            if (dt <= 0) return;
            if (eye == null) { if (Camera.main == null) return; eye = Camera.main.transform; }
            if (bitesAt > 0 && now >= bitesAt) Snap();
            if (now >= thinkAt) { thinkAt = now + 0.15f; Think(now); }
            body.Heel(dt, eye.position);
        }

        void Think(float now)
        {
            Vector3 here = transform.position, master = Master;
            going = Vector3.Lerp(going, Vector3.ClampMagnitude(Walker.Flat(master - was) / 0.15f, 7), 0.35f);
            was = master;
            float away = Walker.Flat(master - here).magnitude;
            if (away > 24 && !Seen(here) && !Seen(master)) { body.Place(master - going.normalized * 2); return; }

            if (mood != Mood.Back || now > until)
            {
                if (Guard.Danger && Prey(master) is Threat near) { if (foe != near) { foe = near; body.Bark(); Sounds.Play(Noise.Bark, here + Vector3.up * 0.5f, 1.3f); } mood = Mood.Fight; }
                else if (mood == Mood.Fight || mood == Mood.Back) { foe = null; mood = Mood.Heel; until = 0; }
            }
            switch (mood)
            {
                case Mood.Fight: Attack(now, here); return;
                case Mood.Back: return;
                case Mood.Scent:
                    if (now > scentUntil || scent == null || !scent.Alive || !scent.Hidden) { mood = Mood.Heel; scent = null; break; }
                    Point(now, here, master);
                    return;
            }
            if (!Orphan && Keeper.Down) // lies down beside him and waits
            {
                if (away > 1.3f) body.Lead(master + (here - master).normalized * 0.95f, 3.5f); else body.Stay(false, false, true, master - here);
                return;
            }
            Heel(now, here, master, away);
        }

        /// The nearest it can bite. There is nothing to bite on a wraith.
        Threat Prey(Vector3 master)
        {
            Threat best = null;
            float least = 13 * 13;
            foreach (var t in Threat.All)
            {
                if (!t.Alive || t.Hidden || !t.ScaresKing || t.TryGetComponent<Creature>(out var one) && one.Kind == Kind.Wraith) continue;
                float d = (t.Position - master).sqrMagnitude * 0.6f + (t.Position - transform.position).sqrMagnitude * 0.4f - (t == foe ? 12 : 0);
                if (d < least) { least = d; best = t; }
            }
            return best;
        }

        void Attack(float now, Vector3 here)
        {
            Vector3 to = Walker.Flat(foe.Position - here);
            float far = to.magnitude, reach = foe.Girth + 0.8f;
            if (now > nextBark) { nextBark = now + Random.Range(1.6f, 4f); body.Bark(); Sounds.Play(Noise.Bark, here + Vector3.up * 0.5f, 1.2f); }
            if (far > reach) { body.Lead(foe.Position - to / far * (reach - 0.25f), Quick); return; }
            body.Stay(false, false, false, to);
            if (now < nextBite || bitesAt > 0) return;
            nextBite = now + Random.Range(1.5f, 2.6f);
            bitesAt = now + 0.16f;
            body.Leap();
        }

        void Snap()
        {
            bitesAt = 0;
            if (foe == null || !foe.Alive || Walker.Flat(foe.Position - transform.position).magnitude > foe.Girth + 1.5f) return;
            Sounds.Play(Noise.Gnaw, transform.position + Vector3.up * 0.5f, 1);
            Bites++;
            foe.TakeHit(Bite, transform.position);
            Guard.Reels(foe, transform.position, 0.35f);
            // And away again, before it can be struck.
            mood = Mood.Back;
            until = Time.time + Random.Range(0.5f, 0.9f);
            Vector3 back = Walker.Flat(transform.position - foe.Position).normalized;
            body.Lead(transform.position + Quaternion.Euler(0, Random.Range(-60f, 60f), 0) * back * 2.6f, Quick);
        }

        /// Some steps before the master, stiff, its nose towards what is there.
        void Point(float now, Vector3 here, Vector3 master)
        {
            Vector3 way = Walker.Flat(scent.Position - master).normalized, spot = master + way * 1.9f;
            if (Walker.Flat(spot - here).sqrMagnitude > 0.8f) body.Lead(spot, 3.6f); else body.Stay(false, false, false, scent.Position - here);
            if (now < nextBark) return;
            nextBark = now + Random.Range(0.55f, 1.6f);
            body.Bark();
            Sounds.Play(Noise.Bark, here + Vector3.up * 0.5f, 0.9f);
        }

        void Heel(float now, Vector3 here, Vector3 master, float away)
        {
            float pace = going.magnitude;
            bool walks = pace > 0.4f;
            if (now >= until)
            {
                bool noses = mood == Mood.Heel && Random.value < 0.65f;
                mood = noses ? Mood.Nosing : Mood.Heel;
                until = now + (noses ? Random.Range(2.5f, 6f) : Random.Range(3f, 9f));
                float side = Random.value < 0.5f ? -1 : 1;
                slot = noses ? new Vector3(side * Random.Range(1.5f, 5f), 0, walks ? Random.Range(0.5f, 6.5f) : Random.Range(-3f, 4f)) : new Vector3(side * Random.Range(0.75f, 1.2f), 0, Random.Range(-0.3f, 0.9f));
                sitAt = now + Random.Range(1f, 3f);
            }
            Vector3 way = walks ? going / pace : Orphan || Keeper == null ? transform.forward : Walker.Flat(Keeper.transform.forward).normalized;
            Vector3 place = Cart.Outside(master + Quaternion.LookRotation(way) * slot + going * 0.5f, 0.9f);
            float left = Walker.Flat(place - here).magnitude;
            if (left > (walks ? 0.35f : 1.1f)) { body.Lead(place, Mathf.Clamp(pace + (left - 0.4f) * 0.9f, 0.7f, away > 7 ? Quick : 4.2f)); return; }
            bool nosing = mood == Mood.Nosing;
            body.Stay(!nosing && !walks && now > sitAt, nosing, false, nosing ? place - here : way);
        }

        bool Seen(Vector3 place) { Vector3 off = place - eye.position; return off.sqrMagnitude < 900 && Vector3.Dot(off, eye.forward) > 0; }
    }
}
