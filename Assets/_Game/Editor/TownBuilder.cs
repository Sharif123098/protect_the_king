using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;

namespace ProtectTheKing.EditorTools
{
    /// Brings life into castle and village: people at their work, children, animals, the queen beside the carriage and the sickbed on the square.
    /// Everybody gets a place by what really stands there: smithies, wells, stalls, fires, stables and pens of the open scene.
    static partial class TownBuilder
    {
        const float Road = 3.1f, Reach = 41; // metres kept free beside the king's way, and how far the walkable ground goes
        const int Stop = 28; // the carriage stops so many points before the throne

        static Vector3[] road;
        static Material[] looks;
        static Transform castle, village, group;
        static bool inCastle;
        static readonly List<(Vector3 place, float wide)> taken = new List<(Vector3, float)>();
        static readonly List<Townsman> people = new List<Townsman>();
        static readonly List<Animal> animals = new List<Animal>();
        static readonly List<Transform> modules = new List<Transform>();
        static readonly List<Vector3> doors = new List<Vector3>();
        static readonly Dictionary<Role, int> made = new Dictionary<Role, int>();
        static readonly List<string> missing = new List<string>();
        static NavMeshPath way;
        static Vector3 anchor;
        static int circles;

        /// points: the king's way from the village square to the throne. Needs the walkable ground to be loaded.
        public static string Fill(Transform escort, Vector3[] points, Material[] palette)
        {
            Physics.SyncTransforms();
            road = points;
            looks = palette;
            taken.Clear(); people.Clear(); animals.Clear(); modules.Clear(); made.Clear(); missing.Clear();
            circles = 0;
            way = new NavMeshPath();
            Random.InitState(4711);
            foreach (var one in Object.FindObjectsByType<Transform>(FindObjectsInactive.Exclude, FindObjectsSortMode.InstanceID))
                if ((one.name.StartsWith("Castle_") || one.name.StartsWith("Village_")) && (one.parent == null || !one.parent.name.StartsWith("Castle_") && !one.parent.name.StartsWith("Village_"))) modules.Add(one);

            var root = new GameObject("Town").transform;
            root.SetParent(escort, false);
            var town = root.gameObject.AddComponent<Town>();
            village = Child(root, "Village");
            castle = Child(root, "Castle");

            inCastle = false;
            group = village;
            anchor = On(points[Mathf.Min(10, points.Length - 1)]);
            Doors("Village_House", "Village_Hall", "Village_Stable", "Village_Carpenter");
            FillVillage();
            int villagers = people.Count, beasts = animals.Count, all;
            inCastle = true;
            group = castle;
            anchor = On(points[Mathf.Max(0, points.Length - Stop)]);
            Doors("Castle_House", "Castle_Stable", "Castle_Barracks", "Castle_Stores");
            FillCastle();

            all = people.Count;
            TownThings.Draw(out var things, out var shines);
            foreach (var mesh in things.Concat(shines)) if (mesh != null) Figure.Meshes[mesh.name] = mesh;
            FillPlaces(root); // those at the end of the other roads, and what there is to do
            var loads = LoadShape.Draw();
            foreach (var mesh in loads) if (mesh != null) Figure.Meshes[mesh.name] = mesh;
            town.Assign(people.ToArray(), animals.ToArray(), things, shines, palette[1], loads);
            TownThings.Glow = palette[1];
            return "town: " + villagers + " people and " + beasts + " animals in the village, " + (all - villagers) + " and " + (animals.Count - beasts) + " in the castle" + ", " + Evening + (missing.Count > 0 ? ", no place for: " + string.Join(", ", missing) : "");
        }

        static Transform Child(Transform parent, string name) { var t = new GameObject(name).transform; t.SetParent(parent, false); return t; }

        // ---------------------------------------------------------------- The village

        static void FillVillage()
        {
            var bed = PlaceBed();

            // Around the bed.
            Fixed("Healer", Role.Healer, 0, Trade.Healer, bed.TransformPoint(Sickbed.HealerSide), bed.position + bed.right * -0.4f, bed.TransformPoint(1.9f, 0, -1.1f));
            Fixed("Mother", Role.Peasant, 4, Trade.Mother, bed.TransformPoint(Sickbed.MotherSide), bed.TransformPoint(-0.6f, 0, 0), bed.TransformPoint(0.35f, 0, -0.95f));
            Fixed("Elder", Role.Elder, 0, Trade.Elder, bed.TransformPoint(Sickbed.ElderSide), bed.position, bed.TransformPoint(3.2f, 0, 2.1f));

            var smithy = Module("Village_Smith");
            if (smithy != null)
            {
                Work("Smith", Role.Worker, 0, Trade.Smith, Held.Hammer, smithy.TransformPoint(-1, 0, 0.8f), 0.72f, smithy.TransformPoint(-0.5f, 0, -1.7f), 1.1f);
                Haul("Boy", Role.Child, 0, Held.Bucket, Well(smithy.position), smithy.TransformPoint(0.6f, 0, 0.6f));
            }
            var carpenter = Module("Village_Carpenter");
            if (carpenter != null) Work("Carpenter", Role.Worker, 5, Trade.Chop, Held.Axe, carpenter.TransformPoint(0.1f, 0, 2.6f), 0.9f, carpenter.TransformPoint(5.6f, 0, 2.4f), 1);

            // Market women and men behind their tables, one customer or two before them.
            int stalls = 0;
            foreach (var stall in Modules("Village_Stall").Take(3))
            {
                Vector3 table = stall.TransformPoint(0, 0, 0.7f);
                if (stalls == 0) Trader("Baker", Role.Worker, 4, stall, "Bread Ware", Loaves);
                else if (stalls == 1) Trader("Fruit seller", Role.Peasant, 3, stall, "Fruit Ware", Fruit);
                else Trader("Candle maker", Role.Villager, 2, stall, "Candle Ware", Candles);
                if (stalls == 0) Person("Farmer", Role.Peasant, Trade.Stroll, Held.Basket, -1, new[] { stall.TransformPoint(0.3f, 0, 1.75f), Around(anchor, 13), Around(anchor, 17) }, new[] { table, anchor, anchor }, 1.6f);
                stalls++;
            }

            var pit = Module("Village_FirePit");
            if (pit != null) for (int i = 0; i < 3; i++) { Vector3 side = Quaternion.Euler(0, 40 + i * 117, 0) * Vector3.forward; Person(i == 1 ? "Miller" : i == 0 ? "Shepherd" : "Widow", i == 2 ? Role.Peasant : Role.Villager, Trade.Warm, Held.None, -1, new[] { pit.position + side * 1.55f, pit.position + side * 3.6f }, new[] { pit.position, pit.position }, 0.8f); }

            var well = Module("Village_Well");
            if (well != null)
            {
                Haul("Water carrier", Role.Worker, 1, Held.Bucket, well.TransformPoint(1.9f, 0, 1.2f), Door(anchor + Vector3.right * 14));
                Circle(well.position + (anchor - well.position).normalized * 3.4f, ("Weaver", Role.Villager), ("Goat herd", Role.Peasant));
            }
            Inn();
            Circle(Around(anchor, 14), ("Thatcher", Role.Villager), ("Old neighbour", Role.Peasant));

            // A maid before a door, somebody on the doorstep, one who prays.
            Vector3 porch = Door(anchor);
            Person("Maid", Role.Peasant, Trade.Sweep, Held.Broom, -1, new[] { porch, porch + (anchor - porch).normalized * 1.6f }, new[] { anchor, porch }, 1.5f);
            for (int i = 1; i < 3 && doors.Count > i + 1; i++) { var step = doors[i + 1]; Person(i == 1 ? "Neighbour" : "Cooper", i == 1 ? Role.Villager : Role.Peasant, Trade.Watch, i == 1 ? Held.None : Held.Lantern, -1, new[] { step, step + (anchor - step).normalized * 2.2f }, new[] { anchor, anchor }, 1.4f); }
            var shrine = Module("Village_Shrine");
            Vector3 holy = shrine != null ? shrine.position : bed.TransformPoint(0, 0, -5);
            Person("Pilgrim", Role.Peasant, Trade.Pray, Held.None, -1, new[] { holy + Toward(holy, anchor) * 2, holy + Toward(holy, anchor) * 4 }, new[] { holy, anchor }, 1.8f);

            // A pot of soup for all who wake tonight.
            var pot = Prop("Cauldron", Around(anchor, 11.5f), 0.55f, Cauldron, true);
            if (pot != null) Work(inCastle ? "Cook" : "Village cook", Role.Worker, 4, Trade.Cook, Held.Ladle, pot.position, 0.86f, Around(pot.position, 3), 1);

            var first = Children(Around(anchor, 12), "Hanno", "Marthe", "Till");

            // Animals: in the pens, and those that run about.
            int pens = 0;
            foreach (var pen in Modules("Village_Pen").Take(3))
            {
                if (pens == 0) for (int i = 0; i < 4; i++) Beast(ProtectTheKing.Beast.Sheep, i, pen.TransformPoint(-1.4f + i * 0.95f, 0, i % 2 * 1.6f - 0.4f), 3.2f);
                else if (pens == 1) for (int i = 0; i < 2; i++) Beast(ProtectTheKing.Beast.Pig, i, pen.TransformPoint(-0.8f + i * 1.7f, 0, 0.3f), 3);
                else Beast(ProtectTheKing.Beast.Cow, 0, pen.TransformPoint(0, 0, 0.2f), 2);
                pens++;
            }
            if (pens > 0)
            {
                var pen = Modules("Village_Pen")[0];
                Vector3 fence = pen.position + Toward(pen.position, Nearest(pen.position)) * 6.4f;
                Person("Shepherd's wife", Role.Peasant, Trade.Fork, Held.Pitchfork, -1, new[] { fence, fence + pen.right * 2 }, new[] { pen.position, pen.position }, 2.2f);
            }
            Vector3 yard = doors.Count > 1 ? doors[1] : Around(anchor, 16);
            for (int i = 0; i < 4; i++) Beast(ProtectTheKing.Beast.Hen, i, yard + Quaternion.Euler(0, i * 90, 0) * Vector3.forward * 1.1f, 4.5f);
            Person("Granny", Role.Peasant, Trade.Feed, Held.None, -1, new[] { yard, yard + Toward(yard, anchor) * 1.8f }, new[] { yard + Vector3.right, yard }, 1.6f);
            Beast(ProtectTheKing.Beast.Dog, 0, first != null ? first.transform.position + Vector3.right : Around(anchor, 12), 7, first);
            Beast(ProtectTheKing.Beast.Cat, 0, porch + Vector3.right * 1.2f, 5);
        }

        /// Looks for the most open and most level place beside the square's road.
        static Transform PlaceBed()
        {
            float best = float.MaxValue;
            Vector3 at = On(road[5]), face = Vector3.forward;
            for (int index = 3; index <= 9 && index + 1 < road.Length; index++)
                for (int side = -1; side <= 1; side += 2)
                    for (float far = 6; far <= 9.1f; far += 0.75f)
                    {
                        Vector3 way = Walker.Flat(road[index + 1] - road[index]).normalized, right = new Vector3(way.z, 0, -way.x) * side, wish = road[index] + right * far;
                        if (!Sample(wish, 1, out var spot) || FromRoad(spot) < 5.4f) continue;
                        var turn = Quaternion.LookRotation(-right);
                        float cost = Mathf.Abs(far - 6.8f) * 0.4f + Mathf.Abs(index - 5.5f) * 0.25f;
                        cost += 6 * Physics.OverlapBox(spot + Vector3.up * 1.4f, new Vector3(2.2f, 1, 1.9f), turn, ~0, QueryTriggerInteraction.Ignore).Count(c => !(c is TerrainCollider));
                        cost += 5 * Physics.OverlapBox(spot - right * 2.6f + Vector3.up * 1.2f, new Vector3(1.8f, 0.8f, 1.4f), turn, ~0, QueryTriggerInteraction.Ignore).Count(c => !(c is TerrainCollider));
                        float low = float.MaxValue, high = float.MinValue;
                        foreach (var corner in new[] { new Vector3(-1.6f, 0, -1.6f), new Vector3(1.6f, 0, -1.6f), new Vector3(-1.6f, 0, 1.3f), new Vector3(1.6f, 0, 1.3f), new Vector3(-0.6f, 0, 3.4f) })
                        {
                            Vector3 p = spot + turn * corner;
                            if (!Sample(p, 0.6f, out _)) cost += 4;
                            float y = Ground(p + Vector3.up * 0.3f).y;
                            low = Mathf.Min(low, y); high = Mathf.Max(high, y);
                        }
                        cost += (high - low) * 6;
                        if (cost < best) { best = cost; at = spot; face = -right; }
                    }
            var go = new GameObject("Sickbed");
            go.transform.SetParent(village, false);
            go.transform.SetPositionAndRotation(Ground(at), Quaternion.LookRotation(face));
            go.AddComponent<Sickbed>().Build(looks);
            Physics.SyncTransforms();
            Vector3 kneel = go.transform.TransformPoint(-0.62f, 0, 0.92f);
            taken.Add((go.transform.position, 1.2f));
            for (int i = 0; i < 4; i++) taken.Add((kneel + go.transform.forward * i * 0.9f, 1.1f));
            // Room for the camera on both sides of the king.
            foreach (float x in new[] { -2.4f, 2.0f }) taken.Add((go.transform.TransformPoint(x, 0, 2.6f), 1.2f));
            return go.transform;
        }

        // ---------------------------------------------------------------- The castle

        static void FillCastle()
        {
            int stop = Mathf.Max(0, road.Length - Stop);
            Vector3 cart = road[stop], ahead = Walker.Flat(road[Mathf.Min(stop + 2, road.Length - 1)] - cart).normalized, right = new Vector3(ahead.z, 0, -ahead.x);

            // The queen waits where there is more room beside the carriage.
            float Room(Vector3 side) { float open = 0; foreach (float z in new[] { -1.5f, 0, 1.5f }) open += Physics.SphereCast(cart + ahead * z + Vector3.up * 1.2f, 0.3f, side, out var hit, 14, ~0, QueryTriggerInteraction.Ignore) ? hit.distance : 14; return open; }
            Vector3 beside = Room(right) >= Room(-right) ? right : -right;
            Vector3 hers = Free(cart + beside * 5, 2.5f, 1.4f, out var place) ? place : On(cart + beside * 5);
            Fixed("Queen", Role.Queen, 0, Trade.Queen, hers, cart, null);
            taken.Add((hers - beside * 1.45f, 1)); // here stands the king
            Fixed("Lady", Role.Lady, 0, Trade.Lady, hers + beside * 1.1f + ahead * 1.35f, cart, null);
            Prop("Medicine Chest", hers + beside * 0.35f - ahead * 1.25f, 0.4f, Chest, false, cart);
            Fixed("Steward", Role.Elder, 1, Trade.Elder, cart + beside * 5.4f - ahead * 4, cart, cart + beside * 7 - ahead * 6);

            var smithy = Module("Castle_Smithy");
            if (smithy != null)
            {
                Work("Smith", Role.Worker, 0, Trade.Smith, Held.Hammer, smithy.TransformPoint(-1.5f, 0, -0.6f), 0.72f, smithy.TransformPoint(-2, 0, 2.6f), 1.2f);
                if (people.Count > 0 && people[people.Count - 1].Title == "Smith" && Before(smithy.TransformPoint(-3.6f, 0, -0.4f), 0.8f, out var dip)) { people[people.Count - 1].Also(dip, smithy.TransformPoint(-3.6f, 0, -0.4f)); taken.Add((dip, 0.8f)); }
                Haul("Smith's boy", Role.Child, 2, Held.Bucket, Well(smithy.position), smithy.TransformPoint(-3.6f, 0, -0.4f));
            }
            var stable = Module("Castle_Stable");
            if (stable != null)
            {
                Vector3 front = Toward(stable.position, Nearest(stable.position)), door = stable.position + front * 6;
                Person("Rider", Role.Worker, Trade.Watch, Held.None, -1, new[] { door + front * 3 + new Vector3(front.z, 0, -front.x) * 8 }, new[] { stable.position }, 5, FigureBody.Own);
                Person("Groom", Role.Worker, Trade.Fork, Held.Pitchfork, -1, new[] { door, door + new Vector3(front.z, 0, -front.x) * 3 }, new[] { stable.position, stable.position }, 3, 2);
                Haul("Stable hand", Role.Worker, 5, Held.Bucket, Well(stable.position), door - new Vector3(front.z, 0, -front.x) * 2.5f);
                Beast(ProtectTheKing.Beast.Cow, 1, door + front * 3, 5);
                for (int i = 0; i < 2; i++) Beast(ProtectTheKing.Beast.Goat, i, door + front * (2 + i) - new Vector3(front.z, 0, -front.x) * (3 + i), 5);
            }
            // Sacks and chests go from the wagons into the stores.
            var stores = Module("Castle_Stores");
            var goods = Modules("Castle_Goods").Concat(Modules("Castle_Barrels")).OrderBy(m => FromRoad(m.position)).ToList();
            if (goods.Count > 0)
            {
                Vector3 store = stores != null ? stores.position + Toward(stores.position, Nearest(stores.position)) * 5.5f : Door(anchor);
                var near = goods.OrderBy(m => (m.position - store).sqrMagnitude).First();
                Haul("Porter", Role.Worker, 1, Held.Sack, near.position, store);
                var other = goods.OrderBy(m => Mathf.Abs((m.position - anchor).magnitude - 38)).First();
                Haul("Mason", Role.Worker, 3, Held.Crate, other.position, On(Around(other.position, 14)));
            }

            // Gate, wards and the steps of the keep.
            var gate = Module("Castle_Gatehouse");
            if (gate != null) Circle(Beside(IndexNear(gate.position) + 9, 5.2f), ("Gatekeeper", Role.Villager), ("Carter", Role.Worker));
            Circle(Beside(stop - 14, 7), ("Dyer", Role.Villager), ("Lady-in-waiting", Role.Lady), ("Falconer", Role.Peasant));
            Vector3 steps = Beside(Mathf.Min(road.Length - 1, stop + 7), 4.2f);
            Person("Maid", Role.Peasant, Trade.Sweep, Held.Broom, -1, new[] { steps, steps + ahead * 1.6f }, new[] { cart, steps }, 3);
            Person("Old servant", Role.Peasant, Trade.Sweep, Held.Broom, -1, new[] { Beside(stop - 34, -5), Beside(stop - 36, -6.5f) }, new[] { road[Mathf.Max(0, stop - 34)], road[Mathf.Max(0, stop - 30)] }, 3, 5);

            int fires = 0;
            foreach (var fire in Modules("Castle_FirePillar").OrderBy(m => (m.position - cart).sqrMagnitude))
            {
                if (fires >= 3) break;
                if (FromRoad(fire.position) > 34 || (fire.position - cart).sqrMagnitude < 36) continue;
                Vector3 side = Toward(fire.position, Nearest(fire.position));
                string[] who = { "Washerwoman", "Mason's wife", "Rope maker" };
                Person(who[fires], fires == 2 ? Role.Worker : Role.Villager, Trade.Warm, Held.None, -1, new[] { fire.position + Quaternion.Euler(0, 35 - fires * 60, 0) * side * 1.4f, fire.position + side * 3.4f }, new[] { fire.position, fire.position }, 1.1f, fires == 2 ? 3 : -1);
                fires++;
            }

            var pot = Prop("Cauldron", Beside(stop - 22, 7.5f), 0.55f, Cauldron, true);
            if (pot != null)
            {
                Work(inCastle ? "Cook" : "Village cook", Role.Worker, 4, Trade.Cook, Held.Ladle, pot.position, 0.86f, Around(pot.position, 3), 1);
                var block = Prop("Chopping Block", Around(pot.position, 4.2f), 0.4f, Block, false);
                if (block != null) Work("Woodcutter", Role.Peasant, 2, Trade.Chop, Held.Axe, block.position, 0.85f, Around(block.position, 2.6f), 1);
            }

            var first = Children(Beside(stop - 9, -8), "Wendel", "Lisbeth", "Jost");

            // In the throne room they wait for news.
            foreach (float side in new[] { 5.5f, -5.5f })
            {
                Vector3 hall = Beside(road.Length - 9, side), seat = road[road.Length - 1];
                Person(side > 0 ? "Chancellor" : "Countess", side > 0 ? Role.Villager : Role.Lady, Trade.Watch, Held.None, -1, new[] { hall, Beside(road.Length - 13, side * 1.05f) }, new[] { seat, seat }, 2.2f, side > 0 ? -1 : 1);
            }

            Vector3 yard = goods.Count > 0 ? goods[0].position + Toward(goods[0].position, Nearest(goods[0].position)) * 1.8f : Beside(stop - 28, 8);
            for (int i = 0; i < 4; i++) Beast(ProtectTheKing.Beast.Hen, i, yard + Quaternion.Euler(0, i * 90, 0) * Vector3.forward * 1.2f, 5);
            Person("Hen wife", Role.Peasant, Trade.Feed, Held.None, -1, new[] { yard, yard + Toward(yard, anchor) * 2 }, new[] { yard + Vector3.right, yard }, 2.4f);
            Beast(ProtectTheKing.Beast.Dog, 1, first != null ? first.transform.position + Vector3.right : Beside(stop - 9, -8), 8, first);
            Beast(ProtectTheKing.Beast.Dog, 2, Beside(stop - 40, 6), 6);
            Beast(ProtectTheKing.Beast.Cat, 1, steps + Vector3.right, 5);
            Beast(ProtectTheKing.Beast.Cat, 2, stores != null ? stores.position + Toward(stores.position, Nearest(stores.position)) * 6 : steps, 6);
            FillEvening(stop, cart, ahead, beside);
        }

        // ---------------------------------------------------------------- Places

        static bool Sample(Vector3 wish, float reach, out Vector3 place) { bool found = NavMesh.SamplePosition(wish, out var hit, reach, NavMesh.AllAreas); place = hit.position; return found; }
        static Vector3 On(Vector3 wish) => Sample(wish, 4, out var place) ? place : wish;
        static Vector3 Toward(Vector3 from, Vector3 to) { to = Walker.Flat(to - from); return to.sqrMagnitude > 0.01f ? to.normalized : Vector3.forward; }

        /// The ground that is seen, under a place.
        static Vector3 Ground(Vector3 place) => Physics.Raycast(place + Vector3.up * 0.9f, Vector3.down, out var hit, 2.4f, ~0, QueryTriggerInteraction.Ignore) ? hit.point : place;

        static int IndexNear(Vector3 place)
        {
            int best = 0;
            float closest = float.MaxValue;
            for (int i = 0; i < road.Length; i++) { float d = Walker.Flat(road[i] - place).sqrMagnitude; if (d < closest) { closest = d; best = i; } }
            return best;
        }
        static Vector3 Nearest(Vector3 place) => road[IndexNear(place)];

        static float FromRoad(Vector3 place)
        {
            int i = IndexNear(place);
            float best = float.MaxValue;
            for (int k = Mathf.Max(0, i - 1); k < Mathf.Min(road.Length - 1, i + 1); k++)
            {
                Vector3 a = Walker.Flat(road[k]), b = Walker.Flat(road[k + 1]) - a, p = Walker.Flat(place) - a;
                best = Mathf.Min(best, (p - b * Mathf.Clamp01(Vector3.Dot(p, b) / Mathf.Max(0.001f, b.sqrMagnitude))).magnitude);
            }
            return best;
        }

        /// Right (or left, below 0) of the king's way.
        static Vector3 Beside(int index, float right)
        {
            index = Mathf.Clamp(index, 1, road.Length - 2);
            Vector3 way = Walker.Flat(road[index + 1] - road[index - 1]).normalized;
            return road[index] + new Vector3(way.z, 0, -way.x) * right;
        }

        /// Some free place at about this distance.
        static Vector3 Around(Vector3 middle, float far)
        {
            float start = Random.Range(0f, 360f);
            for (int i = 0; i < 24; i++) if (Free(middle + Quaternion.Euler(0, start + i * 85, 0) * Vector3.forward * far, 0.9f, 1.1f, out var place)) return place;
            return On(middle + Vector3.forward * far);
        }

        /// The nearest place where somebody can stand: on the ground that can be walked to, not in a wall, not on the road, nobody else there.
        static bool Free(Vector3 wish, float reach, float gap, out Vector3 place, bool walks = true)
        {
            for (float r = 0; r <= reach + 0.01f; r += 0.35f)
            {
                int parts = r == 0 ? 1 : 12;
                for (int i = 0; i < parts; i++)
                {
                    Vector3 at = wish + Quaternion.Euler(0, i * 30 + r * 50, 0) * Vector3.forward * r;
                    if (!NavMesh.SamplePosition(at, out var hit, 2.4f, NavMesh.AllAreas) || Walker.Flat(hit.position - at).sqrMagnitude > 0.09f) continue;
                    place = hit.position;
                    if (inCastle && WorldLayout.CastleDistance(place.x, place.z) > -1.2f) continue; // that would be outside the wall, and the gate is shut
                    if (walks && FromRoad(place) < Road) continue;
                    Vector3 here = place;
                    if (taken.Any(t => Walker.Flat(t.place - here).magnitude < Mathf.Max(gap, t.wide) && Mathf.Abs(t.place.y - here.y) < 3)) continue;
                    Vector3 foot = Ground(place);
                    if (Mathf.Abs(foot.y - place.y) > 0.5f) continue;
                    if (Physics.CheckCapsule(foot + Vector3.up * 0.55f, foot + Vector3.up * 1.5f, walks ? 0.3f : 0.2f, ~0, QueryTriggerInteraction.Ignore)) continue;
                    if (walks && (!NavMesh.CalculatePath(place, anchor, NavMesh.AllAreas, way) || way.status != NavMeshPathStatus.PathComplete)) continue;
                    return true;
                }
            }
            place = wish;
            return false;
        }

        static List<Transform> Modules(string name) => modules.Where(m => m.name.StartsWith(name) && (inCastle || FromRoad(m.position) < Reach - 3)).OrderBy(m => (m.position - anchor).sqrMagnitude).ToList();
        static Transform Module(string name) => Modules(name).FirstOrDefault();
        static Vector3 Well(Vector3 near) { var well = modules.Where(m => m.name.StartsWith(inCastle ? "Castle_Well" : "Village_Well")).OrderBy(m => (m.position - near).sqrMagnitude).FirstOrDefault(); return well != null ? well.position : Around(near, 8); }

        /// Free places before the doors of houses, the nearest to the middle first.
        static void Doors(params string[] names)
        {
            doors.Clear();
            foreach (string name in names)
                foreach (var house in Modules(name).Take(9))
                    for (float far = 3; far < 9; far += 0.75f)
                        if (Free(house.position + house.forward * far, 0.7f, 1, out var place)) { doors.Add(place); break; }
            doors.Sort((a, b) => (a - anchor).sqrMagnitude.CompareTo((b - anchor).sqrMagnitude));
        }
        static Vector3 Door(Vector3 near) => doors.Count == 0 ? Around(near, 6) : doors.OrderBy(d => (d - near).sqrMagnitude).First();

        // ---------------------------------------------------------------- People

        /// Those whom the story knows stand exactly where they are wanted.
        static Townsman Fixed(string name, Role role, int variant, Trade trade, Vector3 place, Vector3 look, Vector3? other)
        {
            if (!Free(place, 1.2f, 0.75f, out var spot)) spot = On(place);
            var spots = new List<Vector3> { spot };
            var towards = new List<Vector3> { look };
            if (other != null && Free(other.Value, 1, 0.75f, out var second)) { spots.Add(second); towards.Add(look); }
            return Make(name, role, variant, trade, trade == Trade.Elder ? Held.Staff : Held.None, -1, spots, towards);
        }

        /// Two neighbours never look alike: each role goes through its kinds one after the other.
        static int Next(Role role) { made.TryGetValue(role, out int n); made[role] = n + 1; return role == Role.Peasant ? new[] { 0, 5, 1, 3, 2 }[n % 5] + n / 5 * 6 : n; }

        static Townsman Person(string name, Role role, Trade trade, Held tool, int circle, Vector3[] wishes, Vector3[] towards, float reach, int variant = -1)
        {
            var spots = new List<Vector3>();
            var looksAt = new List<Vector3>();
            for (int i = 0; i < wishes.Length; i++)
                if (Free(wishes[i], reach, i == 0 ? 0.95f : 0.8f, out var spot)) { spots.Add(spot); looksAt.Add(towards[i]); }
            if (spots.Count == 0) { missing.Add(name); return null; }
            return Make(name, role, variant < 0 ? Next(role) : variant, trade, tool, circle, spots, looksAt);
        }

        /// Stands before his work, and goes to a second place now and then.
        static void Work(string name, Role role, int variant, Trade trade, Held tool, Vector3 work, float away, Vector3 other, float otherAway)
        {
            if (!Before(work, away, out var spot)) { missing.Add(name); return; }
            var spots = new List<Vector3> { spot };
            var towards = new List<Vector3> { work };
            if (Before(other, otherAway, out var second)) { spots.Add(second); towards.Add(other); }
            else { spots.Add(spot); towards.Add(other); }
            Make(name, role, variant, trade, tool, -1, spots, towards);
        }

        static bool Before(Vector3 work, float away, out Vector3 spot)
        {
            float side = Mathf.Atan2(Nearest(work).x - work.x, Nearest(work).z - work.z) * Mathf.Rad2Deg;
            for (float more = 0; more < 1.3f; more += 0.18f)
                for (int i = 0; i < 16; i++)
                    if (Free(work + Quaternion.Euler(0, side + (i % 2 * 2 - 1) * (i + 1) / 2 * 22.5f, 0) * Vector3.forward * (away + more), 0, 0.8f, out spot)) return true;
            spot = work;
            return false;
        }

        /// Carries something from one place to another.
        static void Haul(string name, Role role, int variant, Held what, Vector3 from, Vector3 to)
        {
            if (!Before(from, 1.1f, out var a) || !Before(to, 0.9f, out var b)) { missing.Add(name); return; }
            var spots = new List<Vector3> { a, b };
            var towards = new List<Vector3> { from, to };
            if (Free(b + Toward(b, anchor) * 2.5f, 1.2f, 0.9f, out var c)) { spots.Add(c); towards.Add(anchor); }
            Make(name, role, variant, Trade.Carry, what, -1, spots, towards);
        }

        /// Two or three who talk, in a ring that is never quite even.
        static void Circle(Vector3 wish, params (string name, Role role)[] who)
        {
            if (!Free(wish, 3.5f, 1.7f, out var middle)) { missing.Add(who[0].name + "'s circle"); return; }
            float turn = Random.Range(0f, 360f), wide = who.Length == 2 ? 0.6f : 0.78f;
            int circle = circles++;
            for (int i = 0; i < who.Length; i++)
            {
                Vector3 outward = Quaternion.Euler(0, turn + i * 360f / who.Length + Random.Range(-14f, 14f), 0) * Vector3.forward, place = middle + outward * (wide + Random.Range(-0.05f, 0.14f));
                Person(who[i].name, who[i].role, Trade.Talk, Held.None, circle, new[] { place, middle + outward * 3 }, new[] { middle, middle + outward * 6 }, 0.4f);
            }
        }

        /// Three children who play tag over eight places. Returns the first: the dog follows it.
        static Townsman Children(Vector3 wish, params string[] names)
        {
            if (!Free(wish, 5, 1.2f, out var middle)) { missing.Add("the children"); return null; }
            var spots = new List<Vector3>();
            for (int i = 0; i < 10; i++) if (Free(middle + Quaternion.Euler(0, i * 137, 0) * Vector3.forward * (1.6f + i * 0.75f), 0.7f, 1, out var place)) spots.Add(place);
            if (spots.Count < names.Length) { missing.Add("the children"); return null; }
            int circle = circles++;
            Townsman first = null;
            for (int i = 0; i < names.Length; i++)
            {
                var mine = spots.Skip(i).Concat(spots.Take(i)).ToList();
                var one = Make(names[i], Role.Child, i + (inCastle ? 1 : 0), Trade.Play, Held.None, circle, mine, mine.Select(_ => middle).ToList(), false);
                if (first == null) first = one;
            }
            return first;
        }

        static Townsman Make(string name, Role role, int variant, Trade trade, Held tool, int circle, List<Vector3> spots, List<Vector3> towards, bool holds = true)
        {
            var go = new GameObject(name);
            go.transform.SetParent(group, false);
            Vector3 way = Walker.Flat(towards[0] - spots[0]);
            go.transform.SetPositionAndRotation(spots[0], Quaternion.LookRotation(way.sqrMagnitude > 0.01f ? way : Vector3.forward));
            var figure = go.AddComponent<Figure>();
            figure.Setup(role, Duty.Shield, variant);
            figure.Build(looks);
            var one = go.AddComponent<Townsman>();
            Vector3 shelter = doors.Count == 0 ? Vector3.zero : Door(spots[0]);
            bool woman = FigureBody.Woman(role, variant % FigureBody.Kinds(role));
            one.Setup(name, trade, tool, circle, inCastle, woman, role == Role.Child, shelter, spots.ToArray(), towards.ToArray());
            people.Add(one);
            if (holds) foreach (var spot in spots) taken.Add((spot, 0.7f)); else taken.Add((spots[0], 0.7f));
            return one;
        }

        // ---------------------------------------------------------------- Animals and things

        static void Beast(Beast kind, int coat, Vector3 wish, float range, Townsman friend = null)
        {
            if (!Free(wish, 2, kind == ProtectTheKing.Beast.Hen ? 0.45f : kind == ProtectTheKing.Beast.Cow ? 1.6f : 0.9f, out var place, false)) { missing.Add(kind.ToString()); return; }
            var go = new GameObject(kind.ToString());
            go.transform.SetParent(group, false);
            go.transform.SetPositionAndRotation(place, Quaternion.Euler(0, Random.Range(0f, 360f), 0));
            var one = go.AddComponent<Animal>();
            one.Setup(kind, coat, range, friend);
            one.Build(looks[0]);
            animals.Add(one);
            taken.Add((place, 0.5f));
        }

        static Transform Prop(string name, Vector3 wish, float wide, System.Func<Mesh> draw, bool burns, Vector3? towards = null, float reach = 2.2f)
        {
            // reach 0: exactly there, whoever stands beside it
            if (reach == 0 || reach < 1 && !Free(wish, reach, 0.3f, out _)) wish = On(wish);
            else if (!Free(wish, reach, wide + 0.45f, out wish)) { missing.Add(name); return null; }
            Vector3 place = Ground(wish);
            if (!Figure.Meshes.TryGetValue(name, out var mesh) || mesh == null) { mesh = draw(); mesh.name = name; Figure.Meshes[name] = mesh; }
            var go = new GameObject(name);
            go.transform.SetParent(group, false);
            go.transform.SetPositionAndRotation(place, towards != null ? Quaternion.LookRotation(Toward(place, towards.Value)) : Quaternion.Euler(0, Random.Range(0f, 360f), 0));
            Show(go, mesh, looks[0]);
            if (burns)
            {
                if (!Figure.Meshes.TryGetValue("Cooking Fire", out var fire) || fire == null) { fire = FigureBody.Glow("Cooking Fire", false, false); Figure.Meshes["Cooking Fire"] = fire; }
                for (int i = 0; i < 2; i++)
                {
                    var flame = new GameObject("Fire");
                    flame.transform.SetParent(go.transform, false);
                    flame.transform.localPosition = new Vector3(i * 0.16f - 0.08f, 0.05f, i * 0.09f - 0.04f);
                    flame.transform.localRotation = Quaternion.Euler(0, i * 70, 0);
                    Show(flame, fire, looks[1]);
                }
            }
            var box = go.AddComponent<BoxCollider>();
            box.center = new Vector3(0, 0.35f, 0);
            box.size = new Vector3(wide * 1.5f, 0.7f, wide * 1.5f);
            var obstacle = go.AddComponent<NavMeshObstacle>();
            obstacle.shape = NavMeshObstacleShape.Box;
            obstacle.center = box.center;
            obstacle.size = box.size * 0.6f;
            obstacle.carving = true;
            taken.Add((place, wide + 0.3f));
            Physics.SyncTransforms();
            return go.transform;
        }

        static void Show(GameObject go, Mesh mesh, Material material)
        {
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var surface = go.AddComponent<MeshRenderer>();
            surface.sharedMaterial = material;
            surface.shadowCastingMode = ShadowCastingMode.Off;
            surface.receiveShadows = false;
            surface.lightProbeUsage = LightProbeUsage.Off;
            surface.reflectionProbeUsage = ReflectionProbeUsage.Off;
        }

        static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

        /// Where the queen kept the medicine: a small chest with an open lid, on a stool.
        internal static Mesh Chest()
        {
            var s = new Shape(true);
            for (int i = 0; i < 4; i++) s.Box(V((i % 2 - 0.5f) * 0.36f, 0.2f, (i / 2 - 0.5f) * 0.24f), V(0.045f, 0.44f, 0.045f), Ink.Wood);
            s.Box(V(0, 0.42f, 0), V(0.5f, 0.04f, 0.36f), Ink.Wood, null, 0.05f);
            s.Box(V(0, 0.45f, -0.137f), V(0.4f, 0.03f, 0.03f), Ink.Leather);
            foreach (float z in new[] { -0.125f, 0.125f }) s.Box(V(0, 0.535f, z), V(0.42f, 0.19f, 0.022f), Ink.Leather);
            foreach (float x in new[] { -0.2f, 0.2f }) s.Box(V(x, 0.535f, 0), V(0.022f, 0.19f, 0.26f), Ink.Leather);
            s.Box(V(0, 0.46f, 0), V(0.4f, 0.03f, 0.24f), Ink.DeepRed);
            var open = Quaternion.Euler(-105, 0, 0);
            s.At(V(0, 0.63f, -0.135f), open);
            s.Box(V(0, 0.02f, 0.135f), V(0.43f, 0.045f, 0.28f), Ink.Leather, null, 0.04f, 0.94f);
            s.Box(V(0, -0.005f, 0.135f), V(0.38f, 0.01f, 0.23f), Ink.DeepRed);
            s.AtFeet();
            foreach (float x in new[] { -0.14f, 0.14f }) s.Box(V(x, 0.535f, 0.14f), V(0.03f, 0.2f, 0.012f), Ink.Gold);
            s.Ball(V(0, 0.58f, 0.142f), V(0.025f, 0.03f, 0.012f), Ink.Gold, -90, 7, 4);
            for (int i = 0; i < 3; i++) { s.At(V(-0.11f + i * 0.11f, 0.475f, 0)); s.Loft(8, i == 1 ? Ink.Moss : Ink.Rust, new[] { new Ring(0, 0.032f), new Ring(0.06f, 0.038f), new Ring(0.1f, 0.016f), new Ring(0.13f, 0.02f), new Ring(0.135f, 0.002f) }); }
            return s.Finish("Medicine Chest", null);
        }

        /// A black pot that hangs from three poles over a small fire.
        internal static Mesh Cauldron()
        {
            var s = new Shape(true);
            Vector3 top = V(0, 1.55f, 0);
            for (int i = 0; i < 3; i++) { var foot = Quaternion.Euler(0, i * 120 + 20, 0) * V(0, 0, 0.62f); s.Rod(foot, top + (top - foot) * 0.09f, 0.025f, 0.02f, Ink.Wood, 6); }
            s.Rod(top, V(0, 0.93f, 0), 0.008f, 0.008f, Ink.Iron, 4);
            s.Group = 1;
            s.At(V(0, 0.42f, 0));
            s.Loft(14, Ink.Iron, new[] { new Ring(0, 0.02f), new Ring(0.03f, 0.17f), new Ring(0.13f, 0.26f), new Ring(0.25f, 0.265f), new Ring(0.33f, 0.225f), new Ring(0.36f, 0.25f) }, true);
            s.Rod(V(0, 0.29f, 0), V(0, 0.295f, 0), 0.235f, 0.235f, Ink.Umber, 14, 0.1f);
            for (int i = 0; i < 5; i++) { var p = Quaternion.Euler(0, i * 77, 0) * V(0, 0.297f, 0.05f + i * 0.03f); s.Ball(p, V(0.03f, 0.012f, 0.024f), i % 2 == 0 ? Ink.Straw : Ink.Moss, 0, 6, 2); }
            for (int i = 0; i < 6; i++) { float a = i * Mathf.PI / 6, b = a + Mathf.PI / 6; s.Rod(V(Mathf.Cos(a) * 0.24f, 0.33f + Mathf.Sin(a) * 0.19f, 0), V(Mathf.Cos(b) * 0.24f, 0.33f + Mathf.Sin(b) * 0.19f, 0), 0.009f, 0.009f, Ink.Iron, 4); }
            s.AtFeet();
            s.Group = 2;
            for (int i = 0; i < 5; i++) { var turn = Quaternion.Euler(0, i * 72 + 9, 0); s.Rod(turn * V(0, 0.05f, 0.36f), turn * V(0.03f, 0.1f, 0.03f), 0.045f, 0.035f, i % 2 == 0 ? Ink.Bark : Ink.Black, 6); }
            for (int i = 0; i < 9; i++) { var p = Quaternion.Euler(0, i * 40, 0) * V(0, 0.03f, 0.47f); s.Ball(p, V(0.09f, 0.07f, 0.075f), Ink.Grey, -40, 7, 4, -0.12f, Quaternion.Euler(0, i * 71, 0)); }
            return s.Finish("Cauldron", null);
        }

        /// A block, a log on it, and what is already split.
        internal static Mesh Block()
        {
            var s = new Shape(true);
            s.Rod(V(0, -0.08f, 0), V(0, 0.44f, 0), 0.24f, 0.22f, Ink.Bark, 11);
            s.Rod(V(0, 0.44f, 0), V(0, 0.445f, 0), 0.2f, 0.2f, Ink.Straw, 11, -0.1f);
            s.Rod(V(0, 0.445f, 0), V(0.01f, 0.72f, 0), 0.075f, 0.07f, Ink.Wood, 8, 0.05f);
            s.Group = 1;
            for (int i = 0; i < 9; i++) { float x = 0.5f + i % 3 * 0.12f, y = 0.05f + i / 3 * 0.09f; s.Rod(V(x + i / 3 * 0.05f, y, -0.2f + i * 0.37f % 0.1f), V(x + i / 3 * 0.05f, y, 0.16f + i * 0.23f % 0.1f), 0.052f, 0.05f, i % 2 == 0 ? Ink.Wood : Ink.Bark, 5, i % 3 * 0.05f); }
            foreach (var p in new[] { V(-0.36f, 0.03f, 0.2f), V(-0.3f, 0.03f, -0.28f) }) s.Rod(p, p + V(0.2f, 0.02f, 0.14f), 0.045f, 0.04f, Ink.Wood, 5, 0.08f);
            return s.Finish("Chopping Block", null);
        }
    }
}
