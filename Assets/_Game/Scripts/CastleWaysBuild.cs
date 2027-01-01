using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace ProtectTheKing
{
    /// Finds the places and the ways, and where a post is in nobody's way.
    public sealed partial class CastleWays
    {
        /// A post with boards, or the sign of a place. Facing: where one comes from.
        sealed class Stand { public bool Post; public string Name; public Vector3 At, Facing; public Place Of; public readonly List<(string word, float yaw, int quarter, float far)> Boards = new List<(string, float, int, float)>(); }

        const float Wide = 1.5f, Narrow = 1.05f, Apart = 1; // half of the main way, half of a small one, metres between two points
        const int MostBoards = 6;
        readonly List<Stand> stands = new List<Stand>();
        readonly List<Vector3> main = new List<Vector3>(), forks = new List<Vector3>(), busy = new List<Vector3>();
        string told = "";

        IEnumerator Build()
        {
            Find();
            Survey();
            yield return null;
            Main();
            // The near ones first: what lies farther on leaves their ways somewhere and goes on from there.
            var order = new List<(float far, int place)>();
            for (int i = 1; i < Places.Count; i++) order.Add((Length(main[0], Places[i].At), i));
            order.Sort((a, b) => a.far.CompareTo(b.far));
            yield return null;
            foreach (var (far, place) in order) { if (far > 0) Branch(Places[place].At); yield return null; }
            Busy();
            yield return null;
            foreach (var place in Places) { if (place != Places[Carriage]) Sign(place); yield return null; }
            foreach (var fork in forks) { Post(fork); yield return null; }
            yield return null;
            Draw();
            yield return null;
            yield return Pave();
            told = Places.Count + " places, " + forks.Count + " forks, " + stands.Count + " stands" + told;
        }

        // ---- The places

        void Find()
        {
            var spots = CastleSpots.Instance;
            void Add(string name, WayPicture picture, int quarter, Vector3? where, bool leads = false)
            {
                NavMeshHit hit = default;
                if (where == null || !NavMesh.SamplePosition(where.Value, out hit, 9, NavMesh.AllAreas)) { told += ", not found: " + name; if (name != "Carriage") return; hit.position = RoyalPath.Instance[0]; }
                Places.Add(new Place { Name = name, Picture = picture, Quarter = quarter, At = hit.position, Main = leads });
            }
            Vector3? Nook(Nook what) { for (int i = 0; i < spots.Count; i++) if (spots[i].nook == what) return spots[i].at; return null; }
            Vector3? Store(Ware what) { var store = TownStore.Of(what); return store != null ? store.At : (Vector3?)null; }
            Vector3? Man(string title) { foreach (var man in Townsman.All) if (man.InCastle && man.Title == title) return man.Home; return null; }
            Vector3? Thing(string name) { var thing = GameObject.Find(name); return thing != null ? thing.transform.position : (Vector3?)null; }
            Vector3? Room(HouseHaunt what, bool inside, Vector3? near) => near != null && HouseLife.Where(what, inside, near.Value, out var at) ? at : (Vector3?)null;
            Vector3? kitchen = Nook(ProtectTheKing.Nook.Kitchen), cart = Cart.Instance != null ? Cart.Instance.transform.position : (Vector3?)null;
            Throne(out int first, out int step);
            Add("Carriage", WayPicture.Wheel, 5, cart); // always the first
            Add("Keep", WayPicture.Crown, 5, RoyalPath.Instance[first + step * 21], true);
            Add("Gate", WayPicture.Gate, 0, CastleGate.Place + CastleGate.Inward * 15, true);
            Add("Watchtower", WayPicture.Tower, 0, Tower.Foot);
            Add("Smithy", WayPicture.Hammer, 1, Nook(ProtectTheKing.Nook.Forge), true);
            Add("Stables", WayPicture.Horseshoe, 2, Man("Groom"), true);
            Add("Stores", WayPicture.Barrel, 2, Store(Ware.Flour));
            Add("Barracks", WayPicture.Swords, 3, Nook(ProtectTheKing.Nook.Grind), true);
            Add("Kitchen", WayPicture.Pot, 4, kitchen, true);
            Add("Tavern", WayPicture.Mug, 4, Room(HouseHaunt.Tavern, false, kitchen));
            Add("Market", WayPicture.Scales, 6, Room(HouseHaunt.Market, false, cart));
            Add("Great Hall", WayPicture.Mug, 6, Store(Ware.Keep), true);
            Add("Chapel", WayPicture.Cross, 7, Store(Ware.Chapel), true);
            Add("Graves", WayPicture.Grave, 7, Thing("Castle_Graves"));
            Add("Garden", WayPicture.Leaf, 8, Thing("Castle_Garden"), true);
            Add("Infirmary", WayPicture.Cross, 7, Room(HouseHaunt.Infirmary, true, Thing("Castle_Garden")));
            Add("Lodgings", WayPicture.Bed, 9, Room(HouseHaunt.Mess, true, kitchen), true);
        }

        /// The road ends at the throne: at which of its ends that is now.
        static void Throne(out int first, out int step)
        {
            var road = RoyalPath.Instance;
            bool begins = (road[0] - CastleGate.Place).sqrMagnitude < (road[road.Count - 1] - CastleGate.Place).sqrMagnitude;
            first = begins ? 0 : road.Count - 1; step = begins ? 1 : -1;
        }

        /// The houses on the plan: where each stands, how it is turned, and how large it is.
        internal static readonly List<(Vector3 at, float yaw, Vector2 size)> Houses = new List<(Vector3, float, Vector2)>();
        /// The wall between the lower and the upper ward, as it is drawn on the plan (the same line as in WorldLayout).
        internal static readonly Vector2[] InnerWall = { new Vector2(1560, 1560), new Vector2(1549, 1636.6f), new Vector2(1541, 1663.4f), new Vector2(1500, 1720), new Vector2(1462, 1760) };

        static void Survey()
        {
            Houses.Clear();
            var parents = new HashSet<Transform>();
            foreach (string name in new[] { "Castle_Keep", "Castle_Smithy", "Castle_Chapel", "Castle_Barracks", "Castle_GreatHall" }) { var thing = GameObject.Find(name); if (thing != null && thing.transform.parent != null) parents.Add(thing.transform.parent); }
            foreach (var parent in parents)
                foreach (Transform thing in parent)
                {
                    Vector2 size = thing.name.StartsWith("Castle_House") ? new Vector2(10, 8) : thing.name switch { "Castle_Keep" => new Vector2(27, 42), "Castle_Chapel" => new Vector2(28, 15), "Castle_GreatHall" => new Vector2(30, 16), "Castle_Barracks" => new Vector2(25, 8), "Castle_Stable" => new Vector2(18, 8), "Castle_Stores" => new Vector2(18, 7), "Castle_Smithy" => new Vector2(12, 7), _ => Vector2.zero };
                    if (size.x > 0) Houses.Add((thing.name == "Castle_Keep" ? thing.TransformPoint(0, 0, 21) : thing.position, thing.eulerAngles.y, size));
                }
        }

        // ---- The ways

        /// From the door of the keep to the gate the king's own road is the way.
        void Main()
        {
            Throne(out int first, out int step);
            var road = RoyalPath.Instance;
            var way = new List<Vector4>();
            int gate = road.Nearest(CastleGate.Place);
            for (int i = first + step * 20; i != gate && i >= 0 && i < road.Count; i += step)
                for (int k = 0; k < 2; k++) { Vector3 p = Vector3.Lerp(road[i], road[i + step], k * 0.5f); main.Add(p); way.Add(new Vector4(p.x, p.y, p.z, Wide)); }
            if (main.Count == 0) main.Add(road[first]);
            Ways.Add(way);
        }

        float Length(Vector3 from, Vector3 to)
        {
            if (!NavMesh.SamplePosition(from, out var start, 3, NavMesh.AllAreas) || !NavMesh.CalculatePath(start.position, to, NavMesh.AllAreas, path) || path.status != NavMeshPathStatus.PathComplete) return 0;
            int many = path.GetCornersNonAlloc(corners);
            float way = 0;
            for (int i = 1; i < many; i++) way += Vector3.Distance(corners[i], corners[i - 1]);
            return way;
        }

        /// The point so far along the way that was asked for last.
        Vector3 Along(int many, float far)
        {
            for (int i = 1; i < many; i++) { float d = Vector3.Distance(corners[i], corners[i - 1]); if (far <= d) return Vector3.Lerp(corners[i - 1], corners[i], far / d); far -= d; }
            return corners[many - 1];
        }

        /// How near the next way is, as a part of its width: below 1 one stands on it.
        float OnWay(Vector3 p, out Vector3 nearest)
        {
            float least = 999; nearest = p;
            foreach (var way in Ways) foreach (var q in way) { float x = q.x - p.x, z = q.z - p.z, d = (x * x + z * z) / (q.w * q.w); if (d < least) { least = d; nearest = q; } }
            return Mathf.Sqrt(least);
        }

        void Branch(Vector3 to)
        {
            float far = Length(main[0], to);
            if (far <= 0) return;
            int many = path.GetCornersNonAlloc(corners);
            var run = new List<Vector3>();
            bool on = true; Vector3 left = main[0];
            for (float d = 0; ; d += Apart)
            {
                bool last = d >= far;
                Vector3 p = Along(many, Mathf.Min(d, far));
                float near = OnWay(p, out var beside);
                if (near < 1.9f && !last) { if (!on) { run.Add(beside); End(run, left); run = new List<Vector3>(); } on = true; left = beside; continue; }
                if (on) run.Add(left);
                on = false;
                run.Add(p);
                if (last) { End(run, left); return; }
            }
        }

        void End(List<Vector3> run, Vector3 left)
        {
            if (run.Count < 7) return; // only a corner that was cut
            // The shortest way scrapes along the walls; people walk in the middle.
            for (int i = 1; i < run.Count - 1; i++) if (NavMesh.FindClosestEdge(run[i], out var edge, NavMesh.AllAreas) && edge.distance < 1.6f) run[i] += Walker.Flat(edge.normal).normalized * (1.6f - edge.distance);
            for (int turn = 0; turn < 6; turn++) for (int i = 1; i < run.Count - 1; i++) run[i] = (run[i - 1] + run[i] * 2 + run[i + 1]) * 0.25f;
            var way = new List<Vector4>();
            foreach (var p in run) way.Add(new Vector4(p.x, p.y, p.z, Narrow));
            Ways.Add(way);
            foreach (var fork in forks) if (Walker.Flat(fork - left).sqrMagnitude < 15 * 15) return;
            forks.Add(left);
        }

        // ---- Where posts stand

        /// Everything that needs room: where people work, sit and come out of their doors.
        void Busy()
        {
            var spots = CastleSpots.Instance;
            for (int i = 0; i < spots.Count; i++) { busy.Add(spots[i].at); if (spots[i].aside != Vector3.zero) busy.Add(spots[i].aside); }
            foreach (var man in Townsman.All) if (man.InCastle) foreach (var at in man.Places) busy.Add(at);
            HouseLife.Doors(busy);
            // Around the carriage horses are led about and chests are carried.
            if (Cart.Instance != null) for (int i = -6; i <= 6; i++) for (int k = -1; k <= 1; k++) busy.Add(Cart.Instance.transform.TransformPoint(k * 2.6f, 0, i * 2));
        }

        /// The nearest place to a spot where a post is in nobody's way.
        bool Room(Vector3 near, float from, float to, out Vector3 place)
        {
            var road = RoyalPath.Instance;
            for (float r = from; r <= to; r += 0.6f)
                for (int a = 0; a < 16; a++)
                {
                    Vector3 p = near + Quaternion.Euler(0, a * 22.5f + r * 31, 0) * Vector3.forward * r;
                    if (!NavMesh.SamplePosition(p, out var hit, 0.8f, NavMesh.AllAreas) || Walker.Flat(hit.position - p).sqrMagnitude > 0.04f || Mathf.Abs(hit.position.y - near.y) > 2.5f) continue;
                    p = hit.position;
                    if (NavMesh.FindClosestEdge(p, out var edge, NavMesh.AllAreas) && edge.distance < 0.35f || OnWay(p, out _) < 1.45f) continue;
                    if ((road[road.Nearest(p)] - p).sqrMagnitude < 2.9f * 2.9f) continue; // the carriage, its horses, and who walks beside it
                    bool free = true;
                    foreach (var b in busy) if (Mathf.Abs(b.y - p.y) < 3 && Walker.Flat(b - p).sqrMagnitude < 1.5f * 1.5f) { free = false; break; }
                    if (free) foreach (var s in stands) if (Walker.Flat(s.At - p).sqrMagnitude < 9) { free = false; break; }
                    if (!free || !Sky(p) || Physics.Linecast(near + Vector3.up * 2.4f, p + Vector3.up * 2.4f, ~0, QueryTriggerInteraction.Ignore) || Physics.CheckCapsule(p + Vector3.up * 0.8f, p + Vector3.up * 4.2f, 0.6f, ~0, QueryTriggerInteraction.Ignore)) continue;
                    place = Physics.Raycast(p + Vector3.up * 0.8f, Vector3.down, out var ground, 2, ~0, QueryTriggerInteraction.Ignore) ? ground.point : p;
                    return true;
                }
            place = near;
            return false;
        }

        static bool Sky(Vector3 p) => !Physics.Raycast(p + Vector3.up, Vector3.up, 40, ~0, QueryTriggerInteraction.Ignore);

        void Sign(Place place)
        {
            // What lies under a roof has its sign before the door.
            Vector3 door = place.At;
            float whole = Length(main[0], place.At);
            if (whole > 0) { int many = path.GetCornersNonAlloc(corners); for (float back = 0; back < 30 && back < whole && !Sky(door); back++) door = Along(many, whole - back); }
            if (!Room(door, 1.5f, 9, out var at)) { told += ", no room for " + place.Name; return; }
            float far = Length(main[0], door);
            Vector3 comes = far > 9 ? Walker.Flat(Along(path.GetCornersNonAlloc(corners), far - 9) - at) : Walker.Flat(main[Mathf.Min(8, main.Count - 1)] - at);
            stands.Add(new Stand { Name = place.Name, Of = place, At = at, Facing = comes.sqrMagnitude > 1 ? comes.normalized : Vector3.forward });
        }

        void Post(Vector3 fork)
        {
            if (!Room(fork, 1.8f, 11, out var at)) { told += ", no room for the post at " + fork.ToString("0"); return; }
            var post = new Stand { Post = true, Name = "Post" + stands.Count, At = at, Facing = Walker.Flat(fork - at).normalized };
            var all = new List<(string word, float yaw, int quarter, float far)>();
            for (int i = 0; i < Places.Count; i++)
            {
                float far = Length(at, At(i));
                if (far < 9) continue;
                Vector3 way = Walker.Flat(Along(path.GetCornersNonAlloc(corners), 7) - at);
                all.Add((Places[i].Name.ToUpperInvariant(), Mathf.Atan2(way.x, way.z) * Mathf.Rad2Deg, Places[i].Quarter, far * (Places[i].Name == "Keep" || Places[i].Name == "Gate" || i == Carriage ? 0.2f : Places[i].Main ? 0.7f : 1)));
            }
            all.Sort((a, b) => a.far.CompareTo(b.far));
            // No direction takes all the boards: at most three for one way, the nearest and the great ones first.
            foreach (var board in all)
            {
                int same = 0;
                foreach (var b in post.Boards) if (Mathf.Abs(Mathf.DeltaAngle(b.yaw, board.yaw)) < 40) same++;
                if (same < 3 && post.Boards.Count < MostBoards) post.Boards.Add(board);
            }
            if (post.Boards.Count > 1) stands.Add(post);
        }
    }
}
