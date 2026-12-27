using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.AI;

namespace ProtectTheKing.EditorTools
{
    /// Stalls with goods in the village, and what there is to do for the king and the commander wherever a road ends.
    static partial class TownBuilder
    {
        // ---------------------------------------------------------------- The market

        /// Behind a table there is a strip so small that the walkable ground leaves it out. A trader does not need more: he stays there all night.
        static Townsman Trader(string name, Role role, int variant, Transform stall, string goods, System.Func<Mesh> draw)
        {
            for (float z = -0.5f; z > -1.05f; z -= 0.08f)
            {
                Vector3 at = Ground(stall.TransformPoint(0, 0.1f, z));
                if (Physics.CheckCapsule(at + Vector3.up * 0.5f, at + Vector3.up * 1.6f, 0.24f, ~0, QueryTriggerInteraction.Ignore)) continue;
                var one = Make(name, role, variant, Trade.Stall, Held.None, -1, new List<Vector3> { at }, new List<Vector3> { stall.TransformPoint(0, 0, 0.7f) });
                one.Plant();
                foreach (float x in new[] { -0.47f, 0.48f })
                {
                    if (!Physics.Raycast(stall.TransformPoint(x, 2, 0.7f), Vector3.down, out var top, 1.6f, ~0, QueryTriggerInteraction.Ignore)) continue;
                    var ware = new GameObject(goods).transform;
                    ware.SetParent(group, false);
                    ware.SetPositionAndRotation(top.point, stall.rotation * Quaternion.Euler(0, x < 0 ? 4 : 187, 0));
                    Show(ware.gameObject, Drawn(goods, draw), looks[0]);
                    if (goods == "Candle Ware") Flames(ware, new[] { V(0, 0.2f, 0), V(0.1f, 0.155f, 0.05f) });
                }
                return one;
            }
            missing.Add(name);
            return null;
        }

        static Mesh Drawn(string name, System.Func<Mesh> draw)
        {
            if (!Figure.Meshes.TryGetValue(name, out var mesh) || mesh == null) { mesh = draw(); mesh.name = name; Figure.Meshes[name] = mesh; }
            return mesh;
        }

        /// Small flames on wicks. Returns what holds them, so that they can be put out together.
        static Transform Flames(Transform on, Vector3[] at)
        {
            var all = Child(on, "Flames");
            foreach (var place in at)
            {
                var flame = Child(all, "Flame");
                flame.localPosition = place;
                flame.localScale = Vector3.one * 0.6f;
                Show(flame.gameObject, Drawn("Candle Flame", () => FigureBody.Glow("Candle Flame", false, true)), looks[1]);
            }
            return all;
        }

        /// The innkeeper has carried a barrel before his door: tonight everybody drinks for nothing.
        static void Inn()
        {
            Transform house = Module("Village_Hall") ?? Module("Village_House");
            if (house == null) { missing.Add("Innkeeper"); return; }
            foreach (var one in new[] { house }.Concat(Modules("Village_House")))
                for (float far = 4; far < 11; far += 0.7f)
                {
                    Vector3 front = one.forward;
                    if (!Free(one.position + front * far, 1, 1.5f, out var door)) continue;
                    var barrel = Prop("Ale Barrel", door, 0.5f, Ale, false, door + front * 3, 1.5f);
                    if (barrel == null) continue;
                    if (!Free(barrel.TransformPoint(1.05f, 0, 0), 0.7f, 0.7f, out var host)) { taken.RemoveAt(taken.Count - 1); Object.DestroyImmediate(barrel.gameObject); continue; }
                    var spots = new List<Vector3> { host };
                    var towards = new List<Vector3> { barrel.TransformPoint(2.2f, 0, 3) };
                    if (Free(barrel.TransformPoint(0.2f, 0, 1.5f), 0.8f, 0.7f, out var other)) { spots.Add(other); towards.Add(barrel.position); }
                    Make("Innkeeper", Role.Villager, Next(Role.Villager), Trade.Stall, Held.None, -1, spots, towards);
                    return;
                }
            missing.Add("Innkeeper");
        }

        // ---------------------------------------------------------------- Things to do

        static PlaceBuilder.Spot yard;
        static readonly List<PlaceSpots.Spot> deeds = new List<PlaceSpots.Spot>();

        /// Those at the ends of the other roads, and the things to do there and in the village. Needs the people of the village.
        static void FillPlaces(Transform root)
        {
            inCastle = false;
            doors.Clear();
            int before = people.Count;
            foreach (var goal in new[] { Goal.Abbey, Goal.Mine, Goal.Fort, Goal.Harbour })
            {
                var place = Destination.Of(goal);
                if (place == null) { missing.Add(goal.ToString()); continue; }
                yard = new PlaceBuilder.Spot(goal, null);
                group = Child(root, goal.ToString());
                anchor = On(place.KingAt);
                deeds.Clear();
                Keep(place, z => yard.Above(0, z));
                PlacePeople.Fill(goal, place);
                if (goal == Goal.Abbey) Abbey(); else if (goal == Goal.Mine) Mine(); else if (goal == Goal.Fort) Fort(); else Harbour();
                Horses(yard.Above(0, -0.7f), yard.Above(1, -0.7f) - yard.Above(0, -0.7f));
                group.gameObject.AddComponent<PlaceSpots>().Assign(goal, deeds.ToArray());
            }
            string where = PlacePeople.Village(people.Take(before).Where(p => !p.InCastle).ToList(), at => taken.Any(t => Walker.Flat(t.place - at).magnitude < 0.8f));
            group = village;
            anchor = On(road[Mathf.Min(10, road.Length - 1)]);
            deeds.Clear();
            var meeting = Destination.Of(Goal.Village);
            Vector3 stop = road[Mathf.Min(10, road.Length - 1)], ahead = Walker.Flat(stop - road[Mathf.Min(12, road.Length - 1)]).normalized; // he comes from the castle
            if (meeting != null) Keep(meeting, z => stop + ahead * (z + 7));
            Market();
            Horses(stop + ahead * 6.3f, new Vector3(ahead.z, 0, -ahead.x));
            village.gameObject.AddComponent<PlaceSpots>().Assign(Goal.Village, deeds.ToArray());
            Debug.Log("People at the end of the other roads: " + (people.Count - before) + "; " + where);
        }

        internal static void Host(string title, Role role, int variant, Held tool, Vector3 at, Vector3 other, Vector3 look, Vector3 far)
        {
            var spots = new List<Vector3> { On(at) };
            var towards = new List<Vector3> { look };
            if (Free(other, 1.2f, 0.8f, out var second)) { spots.Add(second); towards.Add(far); }
            Make(title, role, variant, Trade.Watch, tool, -1, spots, towards);
        }

        internal static void Stander(string title, Role role, int variant, Trade trade, Held tool, int circle, (float x, float z, float lookX, float lookZ)[] stands)
        {
            var spots = new List<Vector3>();
            var towards = new List<Vector3>();
            foreach (var s in stands) if (Free(yard.Above(s.x, s.z), 2.2f, 0.85f, out var at)) { spots.Add(at); towards.Add(yard.Above(s.lookX, s.lookZ)); }
            if (spots.Count == 0) { missing.Add(title); return; }
            Make(title, role, variant, trade, tool, circle, spots, towards);
        }

        /// Where king and host meet and where the carriage stands nobody else has his place.
        static void Keep(Destination place, System.Func<float, Vector3> axle)
        {
            taken.Add((place.KingAt, 1));
            taken.Add((place.HostAt, 0.9f));
            taken.Add(((place.KingAt + place.HostAt) / 2, 0.9f));
            for (float z = -10; z <= 0.6f; z += 1.2f) taken.Add((axle(z), 1.9f));
        }

        static void Add(Activity deed, Vector3 at, Vector3 look, Vector3 aside, Transform thing = null)
        {
            deeds.Add(new PlaceSpots.Spot { deed = deed, at = at, look = look, aside = aside, thing = thing });
            taken.Add((at, 0.75f));
        }

        /// A place to stand before something. For the king one more beside him.
        static bool Act(Activity deed, Vector3 wish, Vector3 look, float reach = 1.4f, Transform thing = null, float gap = 0.75f)
        {
            if (!Free(wish, reach, gap, out var at)) { missing.Add(yard == null || group == village ? "village " + deed : yard.Yard.Goal + " " + deed); return false; }
            Vector3 aside = at;
            if (PlaceSpots.Kings(deed))
            {
                Vector3 way = Toward(at, look), side = new Vector3(way.z, 0, -way.x);
                bool found = false;
                foreach (var next in new[] { side * 1.15f, -side * 1.15f, side * 1.05f - way * 0.6f, -side * 1.05f - way * 0.6f, side * 0.95f + way * 0.5f, -way * 1.2f })
                    if (Free(at + next, 0.25f, 0.8f, out aside)) { found = true; break; }
                if (!found) { missing.Add("a place beside the king: " + deed); aside = at - way * 1.2f; }
                taken.Add((aside, 0.6f));
            }
            Add(deed, at, look, aside, thing);
            return true;
        }

        static void Horses(Vector3 between, Vector3 right)
        {
            right = Walker.Flat(right).normalized;
            // The carriage itself keeps others away from here: this one place is looked for without it.
            foreach (float side in new[] { 1f, -1 })
            {
                Vector3 wish = between + right * side * 2.1f;
                if (!Sample(wish, 1, out var at) || Physics.CheckCapsule(at + Vector3.up * 0.6f, at + Vector3.up * 1.5f, 0.3f, ~0, QueryTriggerInteraction.Ignore)) continue;
                if (people.Any(p => Walker.Flat(p.transform.position - at).magnitude < 0.9f)) continue;
                Vector3 ahead = new Vector3(-right.z, 0, right.x);
                if (!Sample(at + ahead * 1.1f, 0.6f, out var aside)) continue;
                Add(Activity.Horses, at, between + right * side * 0.6f + Vector3.up * 1.5f, aside);
                return;
            }
            missing.Add("a place for the king beside the horses");
        }

        static float Height(Vector3 at, float up) => Ground(at).y + up;
        static Vector3 High(float x, float z, float up) => yard.Above(x, z, up);

        /// A barrel with a board on it, and a place on two sides.
        static void Table(float x, float z) => Table(yard.Above(x, z));
        static void Table(Vector3 wish)
        {
            for (float r = 0; r < 5; r += 0.6f)
                for (int i = 0; i < 10; i++)
                {
                    Vector3 at = wish + Quaternion.Euler(0, i * 36, 0) * Vector3.forward * r;
                    if (!Free(at, 0, 1.3f, out var middle)) continue;
                    for (int k = 0; k < 4; k++)
                    {
                        Vector3 way = Quaternion.Euler(0, k * 45, 0) * Vector3.forward;
                        if (!Free(middle + way * 0.74f, 0, 0.75f, out var a) || !Free(middle - way * 0.74f, 0, 0.75f, out var b)) continue;
                        var table = Prop("Barrel Table", middle, 0.5f, Barrel, false, middle + way, 0);
                        Add(Activity.Table, a, table.position + Vector3.up * 0.94f, b);
                        taken.Add((b, 0.75f));
                        return;
                    }
                }
            missing.Add("a table");
        }

        /// What is to be carried lies there, three of it.
        static Transform Pile(Cargo what, Vector3 wish, float reach = 2)
        {
            var mesh = Drawn("Load " + what, () => LoadShape.Of(what));
            var pile = Prop("Load " + what, wish, 0.42f, () => mesh, false, null, reach);
            if (pile == null) return null;
            float lift = -mesh.bounds.min.y;
            pile.position += Vector3.up * lift;
            foreach (var (at, turn) in new[] { (V(mesh.bounds.size.x + 0.03f, 0, 0.04f), 14f), (V(mesh.bounds.size.x * 0.5f, mesh.bounds.size.y * 0.86f, 0.02f), -9f) })
            {
                var more = Child(pile, "More");
                more.localPosition = at;
                more.localRotation = Quaternion.Euler(0, turn, 0);
                Show(more.gameObject, mesh, looks[0]);
            }
            return pile;
        }

        /// The way of a load: from the pile to where it is wanted.
        static void Carry(Cargo what, Vector3 from, Vector3 to)
        {
            var pile = Pile(what, from);
            if (pile == null || !Free(pile.position + Toward(pile.position, anchor) * 1.05f, 0.9f, 0.7f, out var at) || !Free(to, 2.2f, 0.7f, out var end)) { missing.Add("the way of " + what); return; }
            Add(Activity.Stock, at, pile.position, end);
            taken.Add((end, 0.6f));
        }

        static void Abbey()
        {
            // The rope of the bell hangs down outside, on the side of the yard.
            Vector3 tower = yard.Above(13, 18), out_ = Toward(tower, yard.Above(4, 8));
            for (float far = 2; far < 5; far += 0.2f)
            {
                if (!Free(tower + out_ * (far + 0.55f), 0, 0.8f, out var at)) continue;
                var rope = Child(group, "Bell Rope");
                rope.SetPositionAndRotation(Ground(tower + out_ * far), Quaternion.LookRotation(-out_));
                Show(rope.gameObject, Drawn("Bell Rope", BellRope), looks[0]);
                Add(Activity.Bell, at, rope.position + Vector3.up * 1.7f, at);
                break;
            }
            // Candles on stones, around the cross.
            foreach (var (x, z) in new[] { (-5.4f, 15.4f), (-3.6f, 20.6f), (0.9f, 19.4f), (2.8f, 16.2f), (-7.6f, 18.6f) })
            {
                var stone = Prop("Votive Candles", yard.Above(x, z), 0.26f, Votive, false, yard.Above(-1.4f, 12), 1.6f);
                if (stone == null) continue;
                Act(Activity.Candle, stone.position + Toward(stone.position, yard.Above(-1, 11)) * 0.85f, stone.position + Vector3.up * 0.5f, 0.6f, Flames(stone, VotiveWicks), 0.6f);
            }
            var grave = Prop("Open Grave", yard.Above(12.2f, -8.4f), 0.75f, Grave, false, yard.Above(9, -6), 3);
            if (grave != null)
            {
                var fill = Child(grave, "Fill");
                fill.localPosition = V(0, -0.27f, 0);
                Show(fill.gameObject, Drawn("Grave Fill", GraveFill), looks[0]);
                Act(Activity.Grave, grave.TransformPoint(0, 0, 1.75f), grave.position, 1.2f, fill);
            }
            Act(Activity.Dress, yard.Above(5.6f, 14.8f), yard.Above(5.4f, 16.6f));
            Act(Activity.Pray, yard.Above(-1.2f, 14.6f), High(-1.4f, 17, 2.6f));
            Act(Activity.Inspect, yard.Above(-14, -1.8f), High(-16, -1.8f, 1.4f));
            Act(Activity.Talk, yard.Above(11.4f, 11.6f), yard.Above(9.6f, 12.4f));
            Act(Activity.Eat, yard.Above(4, 15.2f), High(5.4f, 16.6f, 0.6f));
        }

        static void Mine()
        {
            var rock = Prop("Silver Vein", yard.Above(2.2f, 14), 0.8f, Vein, false, yard.Above(1, 6), 2.5f);
            if (rock != null) Act(Activity.Vein, rock.TransformPoint(0, 0, 1.3f), rock.TransformPoint(0.05f, 1.05f, 0.5f), 0.5f);
            // A cart on the rails, full of ore.
            Vector3 from = High(9, 10.3f, 0.13f), to = High(9, 18, 0.13f);
            var cart = Prop("Ore Cart", from, 0.8f, OreCart, false, to, 0);
            cart.SetPositionAndRotation(from, Quaternion.LookRotation(Walker.Flat(to - from)));
            cart.GetComponent<NavMeshObstacle>().carving = false; // it moves
            Add(Activity.Rails, from, to, from, cart);
            for (float z = 11.5f; z < 19; z += 1.4f) taken.Add((yard.Above(9, z), 0.9f));
            Table(-5.5f, -3.4f);
            Act(Activity.Hammer, yard.Above(-6.9f, -8.6f), High(-8, -9, 0.85f), 0.6f);
            Act(Activity.Warm, yard.Above(-10.6f, 0.2f), High(-9, 1.2f, 0.4f), 0.9f);
            Act(Activity.Inspect, yard.Above(5.2f, 19.8f), High(6.3f, 21.5f, 1.5f), 1.2f);
            Act(Activity.Talk, yard.Above(13.6f, 10), yard.Above(12.4f, 11.4f), 1);
        }

        static void Fort()
        {
            // Two straw men before the back wall, and a line from which one shoots.
            Vector3 line = yard.Above(2.6f, 7.6f);
            int straws = 0;
            foreach (float x in new[] { 1f, 4.2f, 2.6f, 6 })
            {
                if (straws == 2 || !Free(yard.Above(x, 20.4f), 1, 1.2f, out var stands)) continue;
                var straw = new GameObject("Training Dummy");
                straw.transform.SetParent(group, false);
                straw.transform.SetPositionAndRotation(stands, Quaternion.LookRotation(Toward(stands, line)));
                var body = straw.AddComponent<Figure>();
                body.Setup(Role.Dummy, Duty.Shield, 0);
                body.Build(looks);
                straw.AddComponent<Threat>().Setup("Training dummy", 100, false);
                straw.AddComponent<TrainingDummy>();
                taken.Add((stands, 1.1f));
                straws++;
            }
            if (straws > 0 && Act(Activity.Straw, line, yard.Above(2.6f, 20.4f))) for (float z = 9; z < 20; z += 1.5f) taken.Add((yard.Above(2.6f, z), 1.5f)); // nobody walks into the arrows
            Carry(Cargo.Stones, yard.Above(13.4f, 6), yard.Above(-19.8f, 7));
            if (deeds.Count > 0 && deeds[deeds.Count - 1].deed == Activity.Stock) Add(Activity.Gap, deeds[deeds.Count - 1].aside, High(-22.4f, 7.3f, 1), deeds[deeds.Count - 1].aside);
            Act(Activity.Dress, yard.Above(10.4f, -7), yard.Above(14.4f, -8));
            Table(7.6f, -7.5f);
            Act(Activity.Inspect, yard.Above(20.2f, 7), High(22.4f, 7.3f, 1.2f), 2);
            var pole = Prop("Banner Pole", yard.Above(-1.4f, 14.6f), 0.3f, Pole, false, yard.Above(0, 5), 2);
            if (pole != null)
            {
                var cloth = Child(pole, "Banner");
                cloth.localPosition = V(0, 1.75f, 0);
                Show(cloth.gameObject, Drawn("King's Banner", Banner), looks[0]);
                Act(Activity.Banner, pole.TransformPoint(0.4f, 0, 1.15f), pole.position + Vector3.up * 1.7f, 0.7f, cloth, 0.6f);
            }
            Act(Activity.Warm, yard.Above(-6.9f, 1.9f), High(-8, 3.6f, 0.4f), 0.9f);
            Act(Activity.Talk, yard.Above(3.6f, -17.2f), yard.Above(4.6f, -18.4f), 1);
        }

        static void Harbour()
        {
            float water = WorldLayout.Lakes[0].Centre.y;
            float Shore(float x) { for (float z = 14; z < 70; z += 0.5f) { var at = yard.Flat(x, z); if (WorldLayout.WaterDistance(at.x, at.y) < 0) return z; } return 40; }
            // The jetties as PlaceBuilder lays them.
            Vector3 Plank(float x, float lean, float side, float z) { var on = Quaternion.Euler(0, lean, 0) * new Vector3(side, 0, z - 17); return yard.Above(x + on.x, 17 + on.z); }
            Vector3 Wet(Vector3 at) { at.y = water; return at; }
            float left = Shore(-6) + 12, right = Shore(7) + 8;
            for (float z = right - 1.3f; z > right - 9; z -= 0.4f)
                if (Free(Plank(7, 7, -0.15f, z), 0.35f, 0.75f, out var stands)) { Add(Activity.Angle, stands, Wet(Plank(7, 7, -0.6f, Mathf.Max(right + 2.4f, z + 4.4f))), stands); break; }
            if (!deeds.Any(d => d.deed == Activity.Angle)) missing.Add("the rod on the right jetty");
            Act(Activity.Fish, Plank(-6, -5, -0.6f, left - 1.4f), Wet(Plank(-6, -5, -0.7f, left + 3)), 0.5f);
            float beach = Shore(0.8f);
            if (Act(Activity.Net, yard.Above(0.8f, beach - 1.6f), Wet(yard.Above(0.8f, beach + 4)), 2))
            {
                var net = Child(group, "Full Net");
                net.SetPositionAndRotation(Wet(yard.Above(0.8f, beach + 4)), Quaternion.Euler(0, yard.Facing, 0));
                Show(net.gameObject, Drawn("Full Net", Net), looks[0]);
                var spot = deeds[deeds.Count - 1];
                spot.thing = net;
                deeds[deeds.Count - 1] = spot;
            }
            Vector3 boat = High(-17.5f, 11, 0.7f);
            foreach (var wish in new[] { yard.Above(-15.6f, 12), yard.Above(-15.8f, 10), yard.Above(-17, 9), yard.Above(-18.8f, 12.6f) })
                if (Free(wish, 0.5f, 0.75f, out var at)) { Vector3 way = Toward(at, boat); Add(Activity.Boat, at, at + way * Mathf.Min(0.95f, Walker.Flat(boat - at).magnitude) + Vector3.up * 0.75f, at); break; }
            if (!deeds.Any(d => d.deed == Activity.Boat)) missing.Add("the boat");
            Carry(Cargo.Fish, yard.Above(-1.2f, 14.4f), yard.Above(14.6f, 0));
            Act(Activity.Sea, yard.Above(4.4f, 14.2f), Wet(yard.Above(3, 45)), 1.5f);
            Act(Activity.Warm, yard.Above(-9.8f, -9), High(-8.5f, -8, 0.4f), 0.9f);
            Act(Activity.Inspect, yard.Above(-12.6f, 11.6f), High(-13.4f, 13.5f, 0.6f), 1.2f);
        }

        static void Market()
        {
            var pit = Module("Village_FirePit");
            if (pit != null)
            {
                Vector3 side = Toward(pit.position, anchor);
                Act(Activity.Dance, pit.position + side * 3.2f, pit.position, 1.2f, null, 0.5f);
                Act(Activity.Ring, pit.position + new Vector3(side.z, 0, -side.x) * 3.2f, pit.position, 1.2f, null, 0.5f);
            }
            var inn = people.FirstOrDefault(p => !p.InCastle && p.Title == "Innkeeper");
            Table(inn != null ? inn.transform.position + inn.transform.forward * 3 : Around(anchor, 13));
            var baker = people.FirstOrDefault(p => !p.InCastle && p.Title == "Baker");
            var wagon = Module("Village_Wagon") ?? Module("Village_YardA") ?? Module("Village_Well");
            if (baker != null && wagon != null)
            {
                Vector3 front = baker.transform.position + baker.transform.forward * 2.6f;
                Carry(Cargo.Sack, wagon.position + Toward(wagon.position, anchor) * 3.4f, front + baker.transform.right * 1.2f);
            }
            var pot = village.Find("Cauldron");
            var well = Module("Village_Well");
            if (pot != null && well != null && Free(well.position + Toward(well.position, pot.position) * 2, 1.6f, 0.7f, out var draws) && Free(pot.position + Toward(pot.position, well.position) * 1.3f, 1.2f, 0.7f, out var pours))
            {
                Add(Activity.Pail, draws, well.position + Vector3.up, pours);
                taken.Add((pours, 0.7f));
            }
            else missing.Add("the way of the water");
            if (pot != null) Act(Activity.Eat, pot.position + Toward(pot.position, anchor) * 1.7f, pot.position + Vector3.up * 0.7f, 1.2f);
            var seller = people.FirstOrDefault(p => !p.InCastle && p.Title == "Fruit seller");
            if (seller != null) Act(Activity.Talk, seller.transform.position + seller.transform.forward * 2.5f, seller.transform.position, 1);
        }

        // ---------------------------------------------------------------- Things

        static Mesh Barrel()
        {
            var s = new Shape(true) { Tone = 0.1f };
            s.Loft(12, Ink.Wood, new[] { new Ring(0, 0.25f), new Ring(0.18f, 0.29f), new Ring(0.45f, 0.31f), new Ring(0.72f, 0.29f), new Ring(0.87f, 0.25f) });
            foreach (float y in new[] { 0.14f, 0.7f }) s.Rod(V(0, y, 0), V(0, y + 0.045f, 0), 0.3f, 0.303f, Ink.Iron, 12);
            s.Rod(V(0, 0.87f, 0), V(0, 0.915f, 0), 0.44f, 0.44f, Ink.Wood, 14, 0.12f);
            s.Rod(V(0, 0.914f, 0), V(0, 0.92f, 0), 0.41f, 0.41f, Ink.Straw, 14, -0.22f);
            Mug(s, V(0.3f, 0.915f, 0.12f));
            Mug(s, V(-0.31f, 0.915f, -0.1f));
            return s.Finish("Barrel Table", null);
        }

        static void Mug(Shape s, Vector3 at)
        {
            s.Rod(at, at + Vector3.up * 0.11f, 0.042f, 0.038f, Ink.Leather, 8, 0.1f);
            s.Rod(at + Vector3.up * 0.108f, at + Vector3.up * 0.118f, 0.036f, 0.03f, Ink.White, 8);
            s.Rod(at + V(0.045f, 0.03f, 0), at + V(0.075f, 0.055f, 0), 0.008f, 0.008f, Ink.Leather, 4);
            s.Rod(at + V(0.075f, 0.055f, 0), at + V(0.042f, 0.09f, 0), 0.008f, 0.008f, Ink.Leather, 4);
        }

        /// A big barrel on its side with a tap, mugs on it, and the sign of the inn on a pole.
        static Mesh Ale()
        {
            var s = new Shape(true) { Tone = 0.1f };
            foreach (float z in new[] { -0.24f, 0.24f }) { s.Rod(V(-0.36f, 0, z), V(0.3f, 0.5f, z), 0.035f, 0.035f, Ink.Wood, 5); s.Rod(V(0.36f, 0, z), V(-0.3f, 0.5f, z), 0.035f, 0.035f, Ink.Wood, 5); }
            var steps = new[] { (-0.46f, 0.27f), (-0.24f, 0.32f), (0f, 0.34f), (0.24f, 0.32f), (0.46f, 0.27f) };
            for (int i = 0; i < 4; i++) s.Rod(V(0, 0.68f, steps[i].Item1), V(0, 0.68f, steps[i + 1].Item1), steps[i].Item2, steps[i + 1].Item2, Ink.Wood, 14, i % 2 * 0.05f);
            foreach (float z in new[] { -0.36f, 0.32f }) s.Rod(V(0, 0.68f, z), V(0, 0.68f, z + 0.045f), 0.312f, 0.316f, Ink.Iron, 14);
            s.Rod(V(0, 0.5f, 0.46f), V(0, 0.5f, 0.58f), 0.022f, 0.018f, Ink.Gold, 6);
            s.Rod(V(0, 0.51f, 0.55f), V(0, 0.44f, 0.56f), 0.014f, 0.012f, Ink.Gold, 6);
            s.Box(V(0, 1.02f, 0), V(0.36f, 0.03f, 0.7f), Ink.Wood, null, 0.1f);
            foreach (var at in new[] { V(-0.08f, 1.035f, -0.22f), V(0.09f, 1.035f, -0.04f), V(-0.05f, 1.035f, 0.2f) }) Mug(s, at);
            s.Rod(V(-0.55f, 0, -0.3f), V(-0.55f, 2.5f, -0.3f), 0.035f, 0.03f, Ink.Wood, 6);
            s.Rod(V(-0.55f, 2.35f, -0.3f), V(0.15f, 2.4f, -0.3f), 0.022f, 0.018f, Ink.Iron, 5);
            s.Box(V(-0.16f, 2.05f, -0.3f), V(0.5f, 0.42f, 0.035f), Ink.DeepMoss, null, 0.05f);
            s.Box(V(-0.16f, 2.05f, -0.3f), V(0.44f, 0.36f, 0.045f), Ink.Straw, null, -0.1f);
            s.Box(V(-0.17f, 2.04f, -0.3f), V(0.16f, 0.2f, 0.056f), Ink.Wood);
            s.Box(V(-0.17f, 2.15f, -0.3f), V(0.18f, 0.05f, 0.06f), Ink.White);
            foreach (float x in new[] { -0.36f, 0.04f }) s.Rod(V(x, 2.25f, -0.3f), V(x, 2.38f, -0.3f), 0.006f, 0.006f, Ink.Iron, 4);
            return s.Finish("Ale Barrel", null);
        }

        static Mesh Loaves()
        {
            var s = new Shape(true) { Tone = 0.12f };
            s.Box(V(0, 0.012f, 0), V(0.4f, 0.024f, 0.36f), Ink.Cloth, null, 0.05f);
            for (int i = 0; i < 6; i++)
            {
                Vector3 at = i < 4 ? V(i % 2 * 0.17f - 0.085f, 0.07f, i / 2 * 0.17f - 0.08f) : V(0.01f, 0.155f, i % 2 * 0.15f - 0.08f);
                s.Ball(at, V(0.1f, 0.058f, 0.07f), i % 3 == 0 ? Ink.Brown : Ink.Straw, -50, 9, 5, -0.08f, Quaternion.Euler(0, i * 23, 0));
                for (int k = -1; k <= 1; k++) s.Box(at + Quaternion.Euler(0, i * 23, 0) * V(k * 0.045f, 0.054f, 0), V(0.012f, 0.012f, 0.07f), Ink.Cloth, Quaternion.Euler(0, i * 23 + 20, 0));
            }
            return s.Finish("Bread Ware", null);
        }

        static Mesh Fruit()
        {
            var s = new Shape(true) { Tone = 0.12f };
            s.Loft(10, Ink.Rope, new[] { new Ring(0, 0.15f), new Ring(0.06f, 0.19f), new Ring(0.12f, 0.21f), new Ring(0.135f, 0.2f) }, true);
            s.Rod(V(0, 0.1f, 0), V(0, 0.105f, 0), 0.19f, 0.19f, Ink.Umber, 10);
            for (int i = 0; i < 17; i++)
            {
                float a = i * 2.4f, r = i < 9 ? 0.14f : i < 15 ? 0.075f : 0.02f, y = i < 9 ? 0.13f : i < 15 ? 0.175f : 0.215f;
                s.Ball(V(Mathf.Sin(a) * r, y, Mathf.Cos(a) * r), Vector3.one * (0.042f + i % 3 * 0.004f), i % 4 == 0 ? Ink.Moss : i % 4 == 3 ? Ink.Gold : Ink.Red, -90, 7, 5, i % 3 * 0.08f - 0.05f);
            }
            return s.Finish("Fruit Ware", null);
        }

        static Mesh Candles()
        {
            var s = new Shape(true) { Tone = 0.1f };
            s.Box(V(0, 0.015f, 0), V(0.38f, 0.03f, 0.32f), Ink.Wood);
            foreach (var (x, z, h, r) in new[] { (0f, 0f, 0.16f, 0.03f), (0.1f, 0.05f, 0.115f, 0.026f), (-0.1f, 0.06f, 0.19f, 0.022f), (-0.06f, -0.08f, 0.09f, 0.03f), (0.07f, -0.09f, 0.21f, 0.02f), (0.15f, -0.05f, 0.14f, 0.022f), (-0.15f, -0.03f, 0.13f, 0.024f) })
            {
                s.Rod(V(x, 0.03f, z), V(x, 0.03f + h, z), r, r * 0.9f, Ink.Bone, 8, x * 0.4f);
                s.Rod(V(x, 0.03f + h, z), V(x, 0.045f + h, z), 0.003f, 0.002f, Ink.Black, 4);
            }
            return s.Finish("Candle Ware", null);
        }

        static readonly Vector3[] VotiveWicks = { V(0, 0.52f, 0), V(0.11f, 0.46f, 0.03f), V(-0.1f, 0.43f, 0.05f) };

        static Mesh Votive()
        {
            var s = new Shape(true) { Tone = 0.1f };
            s.Box(V(0, 0.13f, 0), V(0.46f, 0.28f, 0.34f), Ink.Grey, Quaternion.Euler(0, 6, 0), -0.12f, 0.88f);
            s.Box(V(0, 0.29f, 0), V(0.5f, 0.06f, 0.38f), Ink.Grey, null, 0.02f);
            foreach (var wick in VotiveWicks) { Vector3 foot = V(wick.x, 0.31f, wick.z); s.Rod(foot, V(wick.x, wick.y - 0.03f, wick.z), 0.036f, 0.03f, Ink.Bone, 8); s.Rod(foot, foot + Vector3.up * 0.02f, 0.055f, 0.045f, Ink.Bone, 8, -0.1f); }
            return s.Finish("Votive Candles", null);
        }

        /// Boards around a dark hole, the heap of earth beside it, and a plain cross.
        static Mesh Grave()
        {
            var s = new Shape(true) { Tone = 0.12f };
            s.Box(V(0, 0.02f, 0), V(0.86f, 0.03f, 2), Ink.Black);
            foreach (float x in new[] { -0.48f, 0.48f }) s.Box(V(x, 0.05f, 0), V(0.11f, 0.09f, 2.2f), Ink.Wood, Quaternion.Euler(0, x * 3, 0));
            foreach (float z in new[] { -1.06f, 1.06f }) s.Box(V(0, 0.045f, z), V(1.02f, 0.08f, 0.1f), Ink.Wood, Quaternion.Euler(0, z * 2, 0), -0.05f);
            for (int i = 0; i < 9; i++) s.Ball(V(-0.98f + i % 3 * 0.12f, 0.02f + i % 2 * 0.06f, -0.7f + i * 0.17f), V(0.3f, 0.24f - i % 3 * 0.04f, 0.27f), Ink.Umber, 0, 7, 3, i % 3 * 0.08f - 0.08f, Quaternion.Euler(0, i * 47, 0));
            s.Rod(V(0, 0, -1.35f), V(0.03f, 1.15f, -1.38f), 0.045f, 0.04f, Ink.Wood, 5);
            s.Rod(V(-0.27f, 0.82f, -1.36f), V(0.3f, 0.86f, -1.36f), 0.036f, 0.036f, Ink.Wood, 5);
            return s.Finish("Open Grave", null);
        }

        static Mesh GraveFill()
        {
            var s = new Shape(true) { Tone = 0.12f };
            for (int i = 0; i < 10; i++) s.Ball(V(i % 2 * 0.3f - 0.15f, 0, -0.8f + i * 0.175f), V(0.3f, 0.27f + i % 3 * 0.02f, 0.24f), Ink.Umber, 0, 7, 3, i % 3 * 0.08f - 0.06f, Quaternion.Euler(0, i * 53, 0));
            return s.Finish("Grave Fill", null);
        }

        static Mesh BellRope()
        {
            var s = new Shape(true) { Tone = 0.06f };
            Vector3 from = V(0, 0.75f, 0);
            for (int i = 1; i <= 10; i++) { Vector3 to = V(Mathf.Sin(i * 1.7f) * 0.012f, 0.75f + i * 0.72f, i * i * 0.006f); s.Rod(from, to, 0.017f, 0.017f, Ink.Rope, 6, i % 2 * 0.06f); from = to; }
            s.Ball(V(0, 0.72f, 0), V(0.04f, 0.06f, 0.04f), Ink.Rope, -90, 7, 4, -0.1f);
            s.Rod(V(0, 0.68f, 0), V(0.01f, 0.56f, 0), 0.03f, 0.045f, Ink.DeepRed, 7);
            return s.Finish("Bell Rope", null);
        }

        static Mesh Vein()
        {
            var s = new Shape(true) { Tone = 0.12f };
            foreach (var (at, size, turn) in new[] { (V(0, 0.5f, -0.1f), V(1.3f, 1.2f, 0.9f), 8f), (V(0.12f, 1.2f, -0.18f), V(0.9f, 0.7f, 0.7f), -16f), (V(-0.55f, 0.3f, 0.1f), V(0.6f, 0.7f, 0.6f), 30f), (V(0.62f, 0.25f, 0.12f), V(0.55f, 0.55f, 0.6f), -24f) })
                s.Box(at, size, Ink.Grey, Quaternion.Euler(turn * 0.4f, turn, turn * 0.3f), turn * 0.004f - 0.18f, 0.74f);
            for (int i = 0; i < 9; i++) s.Box(V(-0.3f + i * 0.075f, 0.72f + Mathf.Sin(i * 1.3f) * 0.05f + i * 0.055f, 0.345f - i * 0.022f), V(0.1f, 0.05f, 0.05f), i % 3 == 0 ? Ink.White : Ink.Steel, Quaternion.Euler(i * 31, i * 17, 35 + i * 9));
            for (int i = 0; i < 6; i++) s.Box(V(-0.5f + i * 0.2f, 0.06f, 0.62f + i % 2 * 0.14f), Vector3.one * (0.1f + i % 3 * 0.03f), Ink.Grey, Quaternion.Euler(i * 40, i * 60, 0), -0.1f);
            return s.Finish("Silver Vein", null);
        }

        static Mesh OreCart()
        {
            var s = new Shape(true) { Tone = 0.1f };
            foreach (float x in new[] { -0.45f, 0.45f }) foreach (float z in new[] { -0.42f, 0.42f }) s.Rod(V(x - 0.04f, 0.17f, z), V(x + 0.04f, 0.17f, z), 0.17f, 0.17f, Ink.Iron, 10);
            foreach (float z in new[] { -0.42f, 0.42f }) s.Rod(V(-0.5f, 0.17f, z), V(0.5f, 0.17f, z), 0.03f, 0.03f, Ink.Iron, 5);
            s.Box(V(0, 0.32f, 0), V(0.72f, 0.1f, 1.35f), Ink.Wood);
            foreach (float x in new[] { -0.44f, 0.44f }) for (int i = 0; i < 3; i++) s.Box(V(x * (1 + i * 0.05f), 0.47f + i * 0.17f, 0), V(0.06f, 0.16f, 1.4f), Ink.Wood, null, i % 2 * 0.07f - 0.05f);
            foreach (float z in new[] { -0.68f, 0.68f }) for (int i = 0; i < 3; i++) s.Box(V(0, 0.47f + i * 0.17f, z), V(0.9f + i * 0.04f, 0.16f, 0.06f), Ink.Wood, null, i % 2 * 0.07f - 0.02f);
            foreach (float x in new[] { -0.49f, 0.49f }) foreach (float z in new[] { -0.5f, 0.5f }) s.Box(V(x, 0.62f, z), V(0.03f, 0.56f, 0.07f), Ink.Iron);
            s.Rod(V(-0.32f, 0.94f, -0.8f), V(0.32f, 0.94f, -0.8f), 0.025f, 0.025f, Ink.Iron, 6);
            foreach (float x in new[] { -0.32f, 0.32f }) s.Rod(V(x, 0.94f, -0.8f), V(x, 0.8f, -0.69f), 0.02f, 0.02f, Ink.Iron, 5);
            for (int i = 0; i < 16; i++) s.Box(V(i % 4 * 0.2f - 0.3f, 0.86f + (i % 5) * 0.03f, i / 4 * 0.32f - 0.48f), Vector3.one * (0.22f + i % 3 * 0.04f), i % 5 == 0 ? Ink.Steel : Ink.Grey, Quaternion.Euler(i * 37, i * 71, i * 13), i % 3 * 0.06f - 0.2f);
            return s.Finish("Ore Cart", null);
        }

        static Mesh Net()
        {
            var s = new Shape(true) { Tone = 0.1f };
            s.Ball(V(0, -0.1f, 0), V(1.05f, 0.42f, 0.85f), Ink.Umber, 0, 12, 4, -0.1f);
            for (int i = 0; i < 12; i++) { float a = i * 30 * Mathf.Deg2Rad; for (int k = 0; k < 3; k++) { float p = k * 0.5f, q = p + 0.5f; s.Rod(V(Mathf.Sin(a + k * 0.2f) * 1.07f * Mathf.Cos(p), 0.44f * Mathf.Sin(p) - 0.1f, Mathf.Cos(a + k * 0.2f) * 0.87f * Mathf.Cos(p)), V(Mathf.Sin(a + 0.2f + k * 0.2f) * 1.07f * Mathf.Cos(q), 0.44f * Mathf.Sin(q) - 0.1f, Mathf.Cos(a + 0.2f + k * 0.2f) * 0.87f * Mathf.Cos(q)), 0.014f, 0.014f, Ink.Rope, 4); } }
            for (int i = 0; i < 14; i++) { float a = i * 2.4f, r = 0.2f + i % 4 * 0.2f; s.Ball(V(Mathf.Sin(a) * r, 0.33f - r * r * 0.28f, Mathf.Cos(a) * r * 0.8f), V(0.17f, 0.05f, 0.06f), i % 3 == 0 ? Ink.White : Ink.Steel, -90, 6, 4, 0, Quaternion.Euler(0, i * 67, i * 9 % 25)); }
            for (int i = 0; i < 8; i++) { float a = i * 45 * Mathf.Deg2Rad; s.Ball(V(Mathf.Sin(a) * 1.16f, 0, Mathf.Cos(a) * 0.95f), Vector3.one * 0.065f, i % 2 == 0 ? Ink.Red : Ink.Bone, -90, 6, 4); }
            for (int i = 0; i < 6; i++) s.Rod(V(0, 0.02f + i * 0.05f, -0.8f - i * 0.55f), V(0, 0.07f + i * 0.05f, -1.35f - i * 0.55f), 0.016f, 0.016f, Ink.Rope, 5);
            return s.Finish("Full Net", null);
        }

        static Mesh Pole()
        {
            var s = new Shape(true) { Tone = 0.08f };
            s.Rod(V(0, 0, -0.06f), V(0, 5.5f, -0.06f), 0.065f, 0.05f, Ink.Wood, 8);
            s.Ball(V(0, 5.56f, -0.06f), Vector3.one * 0.085f, Ink.Gold, -90, 8, 5);
            for (int i = 0; i < 7; i++) { var at = Quaternion.Euler(0, i * 51, 0) * V(0, 0.05f, 0.22f); s.Ball(at, V(0.14f, 0.13f, 0.12f), Ink.Grey, -30, 7, 4, i % 3 * 0.05f - 0.12f, Quaternion.Euler(0, i * 80, 0)); }
            s.Rod(V(0.07f, 0.9f, -0.02f), V(0.05f, 5.35f, -0.03f), 0.008f, 0.008f, Ink.Rope, 4);
            return s.Finish("Banner Pole", null);
        }

        /// The king's colours on a crossbar: red, with a crown.
        static Mesh Banner()
        {
            var s = new Shape(true) { Tone = 0.06f };
            s.Rod(V(-0.56f, 0, 0), V(0.56f, 0, 0), 0.02f, 0.02f, Ink.Wood, 6);
            for (int i = 0; i < 6; i++) { float x = -0.42f + i * 0.168f, wave = Mathf.Sin(i * 1.4f) * 0.035f, low = i % 2 == 0 ? 1.45f : 1.32f; s.Box(V(x, -low / 2, wave), V(0.172f, low, 0.02f), Ink.Crimson, Quaternion.Euler(0, Mathf.Cos(i * 1.4f) * 14, 0), i % 2 * 0.06f - 0.03f); }
            foreach (float z in new[] { 0.055f, -0.055f })
            {
                s.Box(V(0, -0.75f, z), V(0.36f, 0.09f, 0.015f), Ink.Gold);
                for (int i = -1; i <= 1; i++) s.Box(V(i * 0.13f, -0.63f, z), V(0.07f, 0.2f, 0.015f), Ink.Gold, null, 0, 0.3f);
            }
            return s.Finish("King's Banner", null);
        }
    }
}
