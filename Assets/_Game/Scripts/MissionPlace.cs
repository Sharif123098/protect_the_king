using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using Random = UnityEngine.Random;

namespace ProtectTheKing
{
    /// What stands at a destination only for this errand: tents and fires, flowers, cages, dark lanterns. It is put round the spot where the king is received, and is gone again when the road has left it behind.
    sealed class MissionPlace : Adventure
    {
        struct Shine { public Vector3 at; public bool fire; public float phase; }

        readonly List<Shine> shines = new List<Shine>(6);
        readonly List<string> names = new List<string>(8);
        readonly List<GameObject> walls = new List<GameObject>(8);
        Vector3 king, host;
        PlaceSpots spots;
        int next;
        float glow = 0.3f;
        /// The errand is done: everything burns brightly.
        internal bool Lit;

        public override bool Stays => !Done;
        public override bool Lingers => true;

        public override bool Prepare()
        {
            var place = Destination.Of(Campaign.Goal);
            if (place == null) return false;
            Meet(Campaign.Now, place, out king, out host, out _);
            Place = king;
            spots = PlaceSpots.Of(Campaign.Goal);
            Lit = Game.Homeward;
            if (Campaign.Now.Sky is NightMood sky && !Game.Homeward) Host.Turn(sky);
            return true;
        }

        /// One thing at a time, so that no picture has to wait for it.
        public override void Beat(float now)
        {
            if (next < Campaign.Now.Dress.Length) Stand(Campaign.Now.Dress[next++]);
            if (Game.Homeward && King.PathIndex > 110) Done = true;
        }

        /// The scene begins: now everything has to be there.
        internal void Hurry() { while (next < Campaign.Now.Dress.Length) Stand(Campaign.Now.Dress[next++]); }

        void Stand(Prop what)
        {
            for (int i = 0; i < 30; i++)
            {
                Vector3 at = king + Quaternion.Euler(0, Random.Range(0f, 360f), 0) * Vector3.forward * Random.Range(3.4f, 5 + i * 0.25f);
                if (!NavMesh.SamplePosition(at, out var hit, 1.5f, NavMesh.AllAreas) || Mathf.Abs(hit.position.y - king.y) > 1.6f || !Free(hit.position)) continue;
                at = Ground(hit.position);
                Vector3 to = Walker.Flat(king - at);
                Put(what, at, Yaw(to) + Random.Range(-25f, 25f), true);
                names.Add(what.ToString());
                if (what == Prop.Lantern || what == Prop.WayLamp || what == Prop.Arch) shines.Add(new Shine { at = at + Vector3.up * (what == Prop.Lantern ? 0.16f : what == Prop.WayLamp ? 1.32f : 1.9f), phase = Random.Range(0f, 9f) });
                else if (what == Prop.Embers) shines.Add(new Shine { at = at + Vector3.up * 0.3f, fire = true, phase = Random.Range(0f, 9f) });
                var wall = new GameObject("Errand Wall").AddComponent<NavMeshObstacle>(); // people walk round it
                wall.transform.SetParent(Host.transform, false);
                wall.transform.position = at;
                wall.shape = NavMeshObstacleShape.Capsule; wall.radius = what == Prop.Tent || what == Prop.Barrier || what == Prop.Cage ? 0.95f : 0.5f; wall.height = 2; wall.carving = true;
                walls.Add(wall.gameObject);
                return;
            }
        }

        /// Not in a wall, not on the road, not between the two who speak, and not where somebody works.
        bool Free(Vector3 at)
        {
            var path = RoyalPath.Instance;
            if (Walker.Flat(path[path.Nearest(at)] - at).sqrMagnitude < 9 || Cart.Gap(at) < 1.5f) return false;
            Vector3 line = Walker.Flat(host - king), off = Walker.Flat(at - king);
            if ((off - line * Mathf.Clamp(Vector3.Dot(off, line) / Mathf.Max(line.sqrMagnitude, 0.01f), -1.8f, 1.8f)).sqrMagnitude < 5) return false;
            if (spots != null) for (int i = 0; i < spots.Count; i++) if (Walker.Flat(spots[i].at - at).sqrMagnitude < 2.6f || Walker.Flat(spots[i].aside - at).sqrMagnitude < 2) return false;
            foreach (var one in things) if (Walker.Flat(one.transform.position - at).sqrMagnitude < 5.5f) return false;
            return !Physics.CheckSphere(Ground(at) + Vector3.up * 1.15f, 0.95f, ~(1 << 2), QueryTriggerInteraction.Ignore);
        }

        public override void Frame(float dt, float now)
        {
            glow = Mathf.MoveTowards(glow, Lit ? 1 : 0.3f, dt * 0.5f);
            if (Reach(king) > 70) return;
            foreach (var one in shines)
            {
                float flicker = 0.9f + 0.1f * Mathf.Sin(now * 7 + one.phase) * Mathf.Sin(now * 3.1f + one.phase);
                Host.Glow(one.at, one.fire ? new Color(1, 0.55f, 0.2f) : Campaign.Now.Glow, one.fire ? 1.1f : 0.6f, (one.fire ? 2 : 1) * glow * flicker);
                if (one.fire) Host.Fire(one.at - Vector3.up * 0.25f, 0.8f * glow);
            }
        }

        public override void Clear() { foreach (var one in walls) if (one != null) Object.Destroy(one); walls.Clear(); shines.Clear(); base.Clear(); }

        internal string Tells => names.Count + " things (" + string.Join(" ", names) + "), lit " + Lit;

        // ---- Where the king is received

        static NavMeshHit edge;

        /// Each errand may have its own spot at the same place: at a grave, by the boat, before the banner. Without one, or without room there, it is the usual one.
        internal static void Meet(Errand errand, Destination place, out Vector3 king, out Vector3 host, out Vector3 work)
        {
            king = place.KingAt; host = place.HostAt; work = place.Work;
            var all = errand.At == Activity.None ? null : PlaceSpots.Of(place.Goal);
            int at = all != null ? all.Find(errand.At) : -1;
            if (at < 0) return;
            var spot = all[at];
            Vector3 looks = Walker.Flat(spot.look - spot.at), best = default;
            if (looks.sqrMagnitude < 0.01f) looks = Vector3.forward;
            looks.Normalize();
            float most = 0;
            for (int i = 0; i < 12; i++)
            {
                Vector3 way = Quaternion.Euler(0, i * 30, 0) * looks;
                Vector3 to = spot.at + way * 1.6f, from = spot.at - way * 2.6f; // where the other one stands, and from where he comes
                if (NavMesh.Raycast(spot.at, to, out edge, NavMesh.AllAreas) || NavMesh.Raycast(spot.at, from, out edge, NavMesh.AllAreas)) continue;
                float worth = 1.2f - Mathf.Abs(Vector3.Dot(way, looks)); // beside what it is about, not before it
                if (worth > most) { most = worth; best = to; }
            }
            if (most <= 0) return;
            king = spot.at; host = best; work = spot.look;
        }
    }
}
