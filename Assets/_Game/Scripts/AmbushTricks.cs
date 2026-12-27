using UnityEngine;
using UnityEngine.AI;

namespace ProtectTheKing
{
    /// The ambushes that are not simply a lair: one on a bough over the road, one that runs through the earth, and a torchbearer whom nobody knows.
    public sealed partial class Ambushes
    {
        static bool Tricky(Sort sort) => sort >= Sort.Branch;

        /// Nothing of that sort near a resting place.
        static bool NearRest(int at, int count) { int stage = Journey.StageOf(count), past = at % stage; return past < 9 || stage - past < 9; }

        /// A bough from a tall trunk beside the road, high enough for the carriage, and with nothing else there.
        internal struct Bough { public Vector3 foot, perch, road; public int at; }

        static bool FindBough(int at, int spread, out Bough bough)
        {
            var path = RoyalPath.Instance;
            bough = default;
            const float Low = 4.6f, High = 5.15f; // metres over the road: where it leaves the trunk, and over the middle
            for (int i = 0; i < 26; i++)
            {
                int index = Mathf.Clamp(at + Random.Range(-spread, spread + 1), 2, path.Count - 3);
                if (NearRest(index, path.Count)) continue;
                Vector3 road = path[index], way = path.Direction(index), side = new Vector3(way.z, 0, -way.x) * (i % 2 == 0 ? 1 : -1);
                side = Quaternion.Euler(0, Random.Range(-24f, 24f), 0) * side;
                if (!Trunk(road, side, Low, out var hit) || hit.distance < 2.6f || !Trunk(road, side, 3, out var lower) || Mathf.Abs(lower.distance - hit.distance) > 0.7f) continue;
                Vector3 across = Vector3.Cross(Vector3.up, side);
                if (Trunk(road + across * 1.9f, side, Low, out var beside) && Mathf.Abs(beside.distance - hit.distance) < 1.2f && Trunk(road - across * 1.9f, side, Low, out beside) && Mathf.Abs(beside.distance - hit.distance) < 1.2f) continue; // that is a slope
                Vector3 perch = road + Vector3.up * High - side * Random.Range(-0.1f, 0.35f);
                if (Physics.CheckSphere(perch + Vector3.up * 0.3f, 0.7f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) continue;
                bough = new Bough { foot = hit.point + side * 0.1f, perch = perch, road = road, at = index };
                return true;
            }
            return false;

            bool Trunk(Vector3 from, Vector3 to, float high, out RaycastHit hit) => Physics.Raycast(from + Vector3.up * high, to, out hit, 6.6f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) && Mathf.Abs(hit.normal.y) < 0.4f && hit.collider is TerrainCollider;
        }

        /// Finds the place for one of them. False when there is none.
        static bool SetTrap(Lair it, int at)
        {
            var path = RoyalPath.Instance;
            it.Temper = Temper.Strike;
            it.Scene = Scene.Mist;
            it.Wide = 2.5f;
            it.reach = 0;
            if (it.Sort == Sort.Branch || it.Sort == Sort.Hanged)
            {
                if (!FindBough(at, 16, out it.bough)) return false;
                it.At = it.bough.at;
                it.Place = Creature.OnGround(it.bough.road, 2, out var ground) ? ground : it.bough.road;
                return true;
            }
            while (NearRest(at, path.Count)) at += 3;
            it.At = Mathf.Min(at, path.Count - 3);
            Vector3 way = path.Direction(it.At), right = new Vector3(way.z, 0, -way.x);
            float near = it.Sort == Sort.Burrow ? 8 : it.Sort == Sort.Thief ? 7 : 3.6f, far = it.Sort == Sort.Falselight ? 5.5f : 13;
            for (int i = 0; i < 16; i++)
            {
                it.Off = Random.Range(near, far) * (Random.value < 0.5f ? -1 : 1);
                if (!Creature.OnGround(path[it.At] + right * it.Off, 1.5f, out var place) || NavMesh.FindClosestEdge(place, out var edge, NavMesh.AllAreas) && edge.distance < 0.5f) continue;
                it.Place = place;
                return true;
            }
            return false;
        }

        /// They take their places in it.
        void Bait(King king, Lair it)
        {
            switch (it.Sort)
            {
                case Sort.Branch:
                    var lurker = Take(Kind.Crawler);
                    if (lurker == null) return;
                    TrickProps.Away(ref it.bow, true);
                    it.bow = TrickProps.Limb(it.bough.foot, it.bough.perch);
                    Enlist(it, lurker, it.bough.road, king, Hiding.Usual);
                    lurker.Perch(it.bough.perch, it.bough.perch - it.bough.foot);
                    for (int i = 1; i < it.crawlers; i++) if (Place(it.At + Random.Range(-2, 5), 5, 5, 16, 0, out var bush)) Join(it, Kind.Crawler, bush, king, Hiding.Usual);
                    break;
                case Sort.Hanged:
                    TrickProps.Away(ref it.bow, true);
                    it.bow = TrickProps.Limb(it.bough.foot, it.bough.perch);
                    Vector3 along = it.bough.perch - it.bough.foot;
                    float length = along.magnitude;
                    along /= length;
                    // On the side of the trunk, where the carriage does not touch them.
                    for (int i = 0; i < it.zombies; i++)
                    {
                        float back = 2.05f + i * 1.15f;
                        if (length - back < 0.8f) break;
                        var hanged = TakeDead(false);
                        if (hanged == null) break;
                        Enlist(it, hanged, it.bough.road, king, Hiding.Camp);
                        hanged.Dangle(it.bough.perch - along * back);
                    }
                    break;
                case Sort.Thief:
                    var thief = Take(Kind.Crawler);
                    if (thief == null) return;
                    Enlist(it, thief, it.Place, king, Hiding.Usual);
                    thief.Covet();
                    for (int i = 1; i < it.crawlers; i++) if (Place(it.At + Random.Range(-1, 6), 5, 8, 18, 0, out var den)) Join(it, Kind.Crawler, den, king, Hiding.Usual);
                    break;
                case Sort.Burrow:
                    for (int i = 0; i < it.zombies; i++)
                    {
                        var digger = TakeDead(true);
                        if (digger == null || !(i == 0 ? Creature.OnGround(it.Place, 1, out var hole) : GravePlace(it.At + Random.Range(2, 7), 7, 13, out hole))) continue;
                        Enlist(it, digger, hole, king, Hiding.Grave);
                        digger.Delve();
                    }
                    break;
                default:
                    var stranger = TakeDead(false);
                    if (stranger == null) return;
                    Enlist(it, stranger, it.Place, king, Hiding.Camp);
                    stranger.Pretend();
                    for (int i = 1; i < it.zombies; i++) if (GravePlace(it.At + Random.Range(3, 9), 2.6f, 8, out var grave)) Join(it, Kind.Zombie, grave, king, Hiding.Grave);
                    break;
            }
        }

        void Enlist(Lair it, Creature creature, Vector3 place, King king, Hiding how)
        {
            foreach (var other in lairs) other.dwellers.Remove(creature);
            creature.Lurk(place, king.Position - place, it.Band, how, it);
            if (!it.dwellers.Contains(creature)) it.dwellers.Add(creature);
        }

        /// One of the dead with whole limbs, in a soldier's coat if there is one, or rather one that has only its arms.
        Creature TakeDead(bool halved)
        {
            Creature best = null;
            float most = 0;
            foreach (var c in pool)
            {
                if (c.Kind != Kind.Zombie || !c.Spare) continue;
                int look = c.GetComponent<CreatureBody>().Variant % 5;
                float worth = (halved ? look == 4 ? 3 : 1 : look == 1 ? 3 : look == 4 || look == 2 ? 0 : 1) * Random.Range(0.6f, 1);
                if (worth > most) { most = worth; best = c; }
            }
            return best;
        }

        /// For tests: one of these traps on the next stretch of road.
        bool Trap(King king, Lair it)
        {
            for (int ahead = 10; ahead < 40; ahead += 8) if (SetTrap(it, king.PathIndex + ahead)) { it.peopled = true; break; }
            if (!it.peopled) return false;
            it.peopledAt = Time.time;
            it.Band = new Band { runners = 0.2f };
            lairs.Add(it);
            Bait(king, it);
            return it.dwellers.Count > 0;
        }

        /// Every road has each of them at least once, a long one more often. On a short one there is only room for some, and others every time.
        void SetTraps(int[] used, int count)
        {
            if (count < 400 || lairs.Count < 6) return;
            int least = Mathf.Max(1, count / 2600), tricks = 0, most = Mathf.Max(2, lairs.Count * 2 / 5), many = Sorts - (int)Sort.Branch, from = Random.Range(0, many);
            foreach (var one in lairs) if (Tricky(one.Sort)) tricks++;
            for (int k = 0; k < many && tricks < most; k++)
            {
                var sort = Sort.Branch + (from + k) % many;
                for (int tries = 0; tries < 12 && used[(int)sort] < least; tries++)
                {
                    int i = Random.Range(0, lairs.Count);
                    var old = lairs[i];
                    if (old.last || Tricky(old.Sort) || i > 0 && lairs[i - 1].Sort == sort || i < lairs.Count - 1 && lairs[i + 1].Sort == sort) continue;
                    var it = new Lair();
                    Fill(it, sort, Mathf.Clamp01(Trouble(old.At / (float)count)));
                    if (!SetTrap(it, old.At)) continue;
                    lairs[i] = it;
                    used[(int)sort]++;
                    tricks++;
                }
            }
        }

        /// He looks up and sees it before it lets go.
        static void Glimpse(Lair it)
        {
            foreach (var c in it.dwellers)
            {
                if (!c.Perched || Eye == null || (c.Position - eye.position).sqrMagnitude > 24 * 24 || !Looks(c.Position + Vector3.up * 0.4f)) continue;
                Report(it);
                Renown.Earn(4, "Seen in time");
                CommandScreen.Say(it.Sort == Sort.Hanged ? "Hanged men. One of them has just moved. Do not let the king pass below!" : "Something lies on that bough, over the road. Bring it down!");
                return;
            }
        }

        // ---- Torches that are out

        struct Out { public CarriedLight light; public float until; }
        static readonly System.Collections.Generic.List<Out> dark = new System.Collections.Generic.List<Out>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void AllLit() => dark.Clear();

        /// Somebody's torch is gone for so many seconds. Then he has another.
        internal static void Darken(CarriedLight light, float seconds)
        {
            dark.RemoveAll(o => o.light == light);
            light.Burn = 0;
            dark.Add(new Out { light = light, until = Time.time + seconds });
        }

        static void Brighten(float now)
        {
            for (int i = dark.Count - 1; i >= 0; i--)
            {
                if (dark[i].light != null && now < dark[i].until) continue;
                if (dark[i].light != null) { dark[i].light.Burn = 1; Sounds.Play(Noise.FireUp, dark[i].light.Place, 0.8f); }
                dark.RemoveAt(i);
            }
        }

        static void PutAway(Lair it) => TrickProps.Away(ref it.bow, true);
    }
}
