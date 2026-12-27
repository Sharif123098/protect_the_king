using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.AI;
using static ProtectTheKing.EditorTools.WorldLayout;

namespace ProtectTheKing.EditorTools
{
    /// What an evening in the castle needs: places at the fires with logs to sit on, places to fence, to whet and to keep watch, stalls for the horses, a heap of baggage, the gate, and the castle's own guards.
    static partial class TownBuilder
    {
        static readonly List<CastleSpots.Spot> nooks = new List<CastleSpots.Spot>();

        static void Nook_(Nook nook, Vector3 at, Vector3 look, Vector3 turn = default)
        {
            nooks.Add(new CastleSpots.Spot { nook = nook, at = at, look = look, turn = turn });
            taken.Add((at, 0.7f));
        }

        /// A free place, and it is taken from now on.
        static bool Spot(Nook nook, Vector3 wish, float reach, Vector3 look, float gap = 0.8f)
        {
            if (!Free(wish, reach, gap, out var at)) return false;
            Nook_(nook, at, look);
            return true;
        }

        static void FillEvening(int stop, Vector3 cart, Vector3 ahead, Vector3 beside)
        {
            nooks.Clear();
            Evening = "";
            // Where the men will stand around the carriage nothing may be built.
            for (int i = 0; i < 25; i++) { Vector2 home = ArmyPlan.Home(i); taken.Add((Beside(stop + Mathf.RoundToInt(home.y / 2), home.x), 1.1f)); }
            int gate = IndexNear(new Vector3(OuterGate.Position.x, 0, OuterGate.Position.y)), inner = IndexNear(new Vector3(InnerGate.Position.x, 0, InnerGate.Position.y)), last = road.Length - 1;

            MorePeople(stop, gate, last);

            // The two horses of the carriage, a little way off, and room for those of the riders.
            var stable = Module("Castle_Stable");
            Vector3 yard = Beside(stop - 20, 11);
            Rail(Nook.Rail, new[] { Beside(stop - 9, 8), Beside(stop - 9, -8), Beside(stop - 13, 9), Beside(stop + 6, 8), Beside(stop - 16, -9) }, 2, cart);
            int bar = nooks.FindIndex(n => n.nook == Nook.Rail);
            if (bar >= 0)
            {
                Vector3 horses = nooks[bar].look, behind = horses - nooks[bar].turn * 3.4f, flank = new Vector3(nooks[bar].turn.z, 0, -nooks[bar].turn.x);
                Person("Stablemaster", Role.Worker, Trade.Watch, Held.None, -1, new[] { nooks[bar].at - flank * 1.6f, behind }, new[] { horses, horses }, 3, 2);
                Person("Stable boy", Role.Worker, Trade.Fork, Held.Pitchfork, -1, new[] { behind + flank * 2, behind + flank * 4 }, new[] { horses, horses }, 3, 1);
            }
            else Person("Stablemaster", Role.Worker, Trade.Watch, Held.None, -1, new[] { Beside(stop - 10, 8) }, new[] { cart }, 5, 2);
            if (!people.Any(p => p.Title == "Rider")) Person("Rider", Role.Worker, Trade.Watch, Held.None, -1, new[] { Beside(stop - 24, 9) }, new[] { cart }, 6, FigureBody.Own);
            for (int left = 10, tries = 0; left > 0 && tries < 5; tries++) left -= Rail(Nook.Horse, new[] { yard, Beside(stop - 18, -11), Beside(stop - 25, 13), Beside(stop - 22, -11), Beside(stop - 28, 12), Beside(inner + 6, 12), Beside(inner + 8, -12) }, Mathf.Min(left, tries == 0 ? 4 : 3), Nearest(yard));

            // Chests and sacks for the journey.
            var heap = Prop("Baggage", Free(cart - beside * 7 - ahead * 9, 5, 2, out var goods) ? goods : Beside(stop - 6, 8), 0.8f, Baggage, false, cart);
            if (heap != null) for (int i = 0; i < 3; i++) Spot(Nook.Load, heap.position + Quaternion.Euler(0, -50 + i * 50, 0) * Toward(heap.position, cart) * 1.45f, 0.6f, heap.position, 0.7f);

            foreach (var fire in Modules("Castle_FirePillar"))
            {
                float turn = Random.Range(0f, 360f);
                int seats = 0, stands = 0;
                for (int i = 0; i < 8 && seats < 2; i++)
                {
                    Vector3 way = Quaternion.Euler(0, turn + i * 83, 0) * Vector3.forward, across = new Vector3(way.z, 0, -way.x), log = fire.position + way * 2.75f;
                    if (!Free(log, 0.3f, 1.1f, out var lies)) continue;
                    way = Toward(fire.position, lies);
                    across = new Vector3(way.z, 0, -way.x);
                    Vector3 first = lies - way * 0.6f + across * 0.44f, second = lies - way * 0.6f - across * 0.44f;
                    if (!Free(first, 0.15f, 0.5f, out first) || !Free(second, 0.15f, 0.5f, out second)) continue;
                    var bench = Prop("Log Bench", lies, 0.45f, Log, false, fire.position, 0);
                    if (bench == null) continue;
                    Nook_(Nook.Seat, first, first - way * 2);
                    Nook_(Nook.Seat, second, second - way * 2);
                    seats++;
                }
                for (int i = 0; i < 10 && stands < 3; i++) if (Spot(Nook.Fire, fire.position + Quaternion.Euler(0, turn + 40 + i * 47, 0) * Vector3.forward * 1.5f, 0.2f, fire.position)) stands++;
                nooks.Add(new CastleSpots.Spot { nook = Nook.Pit, at = fire.position, look = fire.position });
            }

            // Fencing in pairs, in the training yard and wherever there is room.
            var training = Module("Castle_TrainingYard");
            int pairs = 0;
            foreach (var wish in new[] { training != null ? training.TransformPoint(3, 0, 4.5f) : Beside(stop - 24, 10), training != null ? training.TransformPoint(-3, 0, 5) : Beside(stop - 30, -10), Beside(stop - 18, -9), Beside(stop - 26, 10), Beside(inner + 7, 9), Beside(inner - 9, -9), Beside(gate + 16, 10) })
            {
                if (pairs >= 5 || !Free(wish, 3, 1.9f, out var middle)) continue;
                Vector3 way = Quaternion.Euler(0, Random.Range(0f, 360f), 0) * Vector3.forward;
                if (!Free(middle + way * 0.85f, 0.3f, 0.8f, out var one) || !Free(middle - way * 0.85f, 0.3f, 0.8f, out var two)) continue;
                Nook_(Nook.Spar, one, two);
                Nook_(Nook.Spar, two, one);
                pairs++;
            }
            if (training != null)
                for (int i = 0; i < 4; i++)
                {
                    Vector3 straw = training.TransformPoint(-7 + i * 4.3f, 0, -3 + i * i * 13 % 7);
                    Spot(Nook.Dummy, straw + Toward(straw, Nearest(straw)) * 1.35f, 0.7f, straw);
                }

            // The straw men on which the commander can show a blow stand where the journeys begin.
            int straws = 0;
            foreach (var straw in Object.FindObjectsByType<TrainingDummy>(FindObjectsSortMode.InstanceID))
            {
                Vector3 wish = training != null ? training.TransformPoint(straws * 3.5f - 2, 0, 7.5f) : Beside(gate + 24, 9);
                if (!Free(wish, 5, 1.3f, out var stands) && !Free(Beside(gate + 24 + straws * 3, 9), 5, 1.3f, out stands)) continue;
                straw.transform.SetPositionAndRotation(stands, Quaternion.LookRotation(Toward(stands, Nearest(stands))));
                taken.Add((stands, 1));
                straws++;
            }

            foreach (var wish in new[] { Module("Castle_Barracks")?.position, Module("Castle_Smithy")?.TransformPoint(4, 0, -2), training?.TransformPoint(8, 0, 4), Beside(stop - 20, 9), Beside(inner + 5, -8) })
            {
                if (wish == null) continue;
                Vector3 near = wish.Value + Toward(wish.Value, Nearest(wish.Value)) * 4;
                var stone = Prop("Grindstone", near, 0.45f, Grindstone, false, Nearest(near));
                if (stone != null) Spot(Nook.Grind, stone.position + stone.forward * 0.85f, 0.4f, stone.position, 0.6f);
            }

            // On watch: at the gates, before the keep, and at corners from which one sees far.
            foreach (var (index, side, look) in new[] { (gate + 7, 3.4f, gate - 6), (gate + 7, -3.4f, gate - 6), (inner - 5, 4.6f, inner - 20), (inner + 5, -4.6f, inner - 20), (stop + 9, 4.2f, stop - 10), (stop - 34, 8f, gate), (gate + 22, -9f, gate), (last - 16, 5f, last - 24), (inner + 12, 14f, inner), (stop - 12, -14f, stop - 30) })
                Spot(Nook.Watch, Beside(index, side), 2, road[Mathf.Clamp(look, 0, last)]);

            // One round through both wards, up on one side and down on the other.
            for (int i = gate + 8; i < stop + 8; i += 7) if (Free(Beside(i, 4.6f + i % 3), 2.5f, 0.2f, out var up)) nooks.Add(new CastleSpots.Spot { nook = Nook.Walk, at = up, look = up + Toward(road[i - 1], road[i]) * 3 + Beside(i, 1) - road[i] });
            for (int i = stop + 4; i > gate + 8; i -= 7) if (Free(Beside(i, -5 - i % 4), 2.5f, 0.2f, out var down)) nooks.Add(new CastleSpots.Spot { nook = Nook.Walk, at = down, look = down + Toward(road[i], road[i - 1]) * 3 - Beside(i, 1) + road[i] });

            // Where the king looks after things.
            void King(Vector3? wish, Vector3? look, float away, Activity deed = Activity.Talk, float reach = 2.5f)
            {
                if (wish == null) return;
                Vector3 way = Toward(wish.Value, Nearest(wish.Value)), aside = Vector3.zero, eyes = look ?? wish.Value;
                if (!Free(wish.Value + way * away, reach, 0.9f, out var at)) return;
                Vector3 to = Toward(at, eyes), right = new Vector3(to.z, 0, -to.x);
                taken.Add((at, 0.8f));
                if (!Free(at + right * 1.15f, 0.3f, 0.75f, out aside) && !Free(at - right * 1.15f, 0.3f, 0.75f, out aside) && !Free(at - to * 1.1f, 0.4f, 0.75f, out aside)) deed = Activity.Talk;
                else taken.Add((aside, 0.6f));
                nooks.Add(new CastleSpots.Spot { nook = Nook.King, at = at, look = eyes, deed = deed, aside = aside });
            }
            King(road[last - 6] + Vector3.zero, road[last - 14], 0, Activity.None);
            nooks.Add(new CastleSpots.Spot { nook = Nook.King, at = On(road[last - 7]), look = road[last - 14] });
            var queen = people.FirstOrDefault(p => p.Title == "Queen");
            if (queen != null) nooks.Add(new CastleSpots.Spot { nook = Nook.King, at = On(queen.transform.position - beside * 1.45f), look = queen.transform.position });
            King(Module("Castle_Well")?.position, Module("Castle_Well")?.TransformPoint(0, 0.9f, 0), 2.2f, Activity.Inspect);
            King(Module("Castle_Smithy")?.TransformPoint(-1.5f, 0, -0.6f), Module("Castle_Smithy")?.TransformPoint(-1.5f, 0.85f, -0.6f), 1, Activity.Hammer, 0.7f);
            int rail = nooks.FindIndex(n => n.nook == Nook.Rail);
            if (rail >= 0) { Vector3 head = nooks[rail].look + nooks[rail].turn * 1.5f; King(head + nooks[rail].turn * 0.9f, head + Vector3.up * 1.4f, 0, Activity.Horses, 1.1f); }
            King(Module("Castle_Chapel")?.position, null, 8, Activity.Pray);
            King(Module("Castle_Garden")?.position, null, 6);
            King(training?.position, null, 9);
            King(Module("Castle_WallDamaged")?.position, null, 3.4f, Activity.Inspect, 3.5f);
            King(Modules("Castle_FirePillar").Skip(1).FirstOrDefault()?.position, null, 1.7f, Activity.Warm);

            // Where the gate is held, and where they come from.
            Vector3 mouth = On(road[Mathf.Min(last, gate + 7)]);
            nooks.Add(new CastleSpots.Spot { nook = Nook.Front, at = mouth, look = road[gate] });
            nooks.Add(new CastleSpots.Spot { nook = Nook.Front, at = On(road[inner + 5]), look = road[inner] });
            for (int k = 15; k <= 24; k += 3) foreach (float side in new[] { 0f, 4, -4 }) if (gate - k > 0 && Sample(Beside(gate - k, side), 2.5f, out var outside)) nooks.Add(new CastleSpots.Spot { nook = Nook.Outside, at = outside, look = road[gate] });
            foreach (string wall in new[] { "Castle_WallDamaged", "Castle_TowerRuin", "Castle_WallStairs", "Castle_WallLookout", "Castle_Graves" })
                foreach (var part in Modules(wall).Take(3))
                {
                    Vector3 way = Toward(part.position, Nearest(part.position));
                    if (Free(part.position + way * 5, 4, 0.4f, out var at) && FromRoad(at) > 12) nooks.Add(new CastleSpots.Spot { nook = Nook.Breach, at = at, look = at + way * 4 });
                }
            // Dark corners behind the houses.
            for (int i = 0, found = 0; i < 160 && found < 18; i++)
            {
                Vector3 wish = Beside(Random.Range(gate + 8, last - 12), Random.Range(12f, 32f) * (i % 2 * 2 - 1));
                if (Free(wish, 1.5f, 1.2f, out var at) && Physics.CheckSphere(at + Vector3.up * 1.4f, 2.6f, ~0, QueryTriggerInteraction.Ignore)) { Nook_(Nook.Hide, at, Nearest(at)); found++; }
            }

            // Where one can lend a hand.
            void Near(Nook nook, Vector3? thing, float away, float reach = 1.2f) { if (thing != null) Spot(nook, thing.Value + Toward(thing.Value, Nearest(thing.Value)) * away, reach, thing.Value, 0.6f); }
            var pot = group.Find("Cauldron");
            Near(Nook.Kitchen, pot != null ? pot.position : (Vector3?)null, 1.3f);
            var block = group.Find("Chopping Block");
            Near(Nook.Wood, block != null ? block.position : (Vector3?)null, 1.2f);
            if (block != null && !nooks.Any(n => n.nook == Nook.Wood)) Near(Nook.Wood, block.position, 1.6f, 3.2f); // the woodcutter stands there himself
            Near(Nook.Forge, Module("Castle_Smithy")?.TransformPoint(-1.5f, 0, -0.6f), 1.5f, 1.6f);
            Near(Nook.Well, Module("Castle_Well")?.position, 1.9f);
            foreach (var one in Modules("Castle_Stores").Take(2)) Near(Nook.Stall, one.position, 6, 2.5f);
            foreach (var one in Modules("Castle_WallDamaged").Take(2)) Near(Nook.Mend, one.position, 3.2f, 3);

            Garrison(gate, inner, stop, last);
            Gate();
            nooks.RemoveAll(n => n.nook != Nook.Outside && WorldLayout.CastleDistance(n.at.x, n.at.z) > -1);
            group.gameObject.AddComponent<CastleSpots>().Assign(nooks.ToArray());
            var many = new System.Text.StringBuilder("places");
            foreach (var kind in nooks.GroupBy(n => n.nook)) many.Append(" ").Append(kind.Key).Append(" ").Append(kind.Count());
            Debug.Log(many);
            Evening += many.ToString();
        }

        /// Those who are out in the evening: the priest, bakers and maids between kitchen, stores and hall, the lamplighter on his round.
        static void MorePeople(int stop, int gate, int last)
        {
            Vector3 Before_(Transform house, float far, Vector3 otherwise) => house != null ? house.position + Toward(house.position, Nearest(house.position)) * far : otherwise;
            var chapel = Module("Castle_Chapel");
            Vector3 porch = Before_(chapel, 7, Beside(stop - 4, 9));
            Person("Priest", Role.Elder, Trade.Pray, Held.None, -1, new[] { porch, porch + Toward(porch, anchor) * 4, Beside(stop - 3, -9) }, new[] { chapel != null ? chapel.position : anchor, anchor, anchor }, 3, FigureBody.Own + 1);
            var pot = group.Find("Cauldron");
            Vector3 kitchen = pot != null ? pot.position : Beside(stop - 22, 7.5f), hall = Before_(Module("Castle_GreatHall"), 6, Beside(stop + 5, 7)), stores = Before_(Module("Castle_Stores"), 5, Beside(stop - 30, 8));
            void Fetch(string name, Role role, int variant, Held what, Vector3 from, Vector3 to)
            {
                if (!Free(from, 4.5f, 0.7f, out var a) || !Free(to, 6, 0.7f, out var b)) { missing.Add(name); return; }
                Make(name, role, variant, Trade.Carry, what, -1, new List<Vector3> { a, b }, new List<Vector3> { a + Toward(anchor, a), b + Toward(anchor, b) });
            }
            Fetch("Baker", Role.Worker, 4, Held.Bread, stores, kitchen + Vector3.right * 1.6f);
            Fetch("Kitchen maid", Role.Villager, 3, Held.Basket, kitchen + Vector3.forward * 1.8f, hall);
            Fetch("Scullion", Role.Child, 1, Held.Basket, kitchen - Vector3.forward * 1.8f, hall + Vector3.right * 1.5f);
            Vector3 well = Well(anchor);
            Person("Laundress", Role.Peasant, Trade.Stroll, Held.Basket, -1, new[] { well + Toward(well, anchor) * 2.6f, Door(well), Around(well, 9) }, new[] { well, well, well }, 3, 1);
            var way = new List<Vector3>();
            for (int i = gate + 12; i < stop + 6; i += 9) way.Add(Beside(i, i % 2 == 0 ? 5.5f : -5.5f));
            Person("Lamplighter", Role.Worker, Trade.Stroll, Held.Lantern, -1, way.ToArray(), way.Select(p => p + Toward(Nearest(p), p) * 4).ToArray(), 3, 1);
            var broken = Module("Castle_WallDamaged");
            if (broken != null) { Vector3 gap = Before_(broken, 3.5f, anchor); Person("Wall mason", Role.Worker, Trade.Smith, Held.Hammer, -1, new[] { gap, gap + Toward(gap, anchor) * 3 }, new[] { broken.position, anchor }, 3, 3); }
        }

        /// The castle's own guards: two at each gate, two before the keep, and three with torches on their rounds.
        static void Garrison(int gate, int inner, int stop, int last)
        {
            string[] names = { "Alrik", "Hartmut", "Lorenz", "Veit", "Berthold", "Emmerich", "Dietrich", "Gernot", "Ulrich", "Wolfram" };
            int n = 0;
            foreach (var (index, side, look) in new[] { (gate + 6, 3.6f, gate - 8), (gate + 6, -3.6f, gate - 8), (inner - 5, -4.4f, inner - 22), (inner - 4, 4.6f, inner - 22), (stop + 10, -4.4f, stop - 14), (stop + 11, 4.4f, stop - 14), (gate + 13, 6.5f, gate) })
            {
                if (!Free(Beside(index, side), 2.2f, 1, out var at) && !Free(Beside(index, side * 1.5f), 5, 1, out at)) { missing.Add("a guard"); continue; }
                taken.Add((at, 0.9f));
                Sentry_(names[n], Duty.Outer, n++, false, new[] { at }, new[] { road[Mathf.Clamp(look, 0, last)] });
            }
            // Three rounds: the lower ward, the upper ward, and before the keep.
            foreach (var (from, to, out_) in new[] { (gate + 9, inner - 6, 9f), (inner + 5, stop - 4, 10f), (inner - 12, stop + 6, 14f) })
            {
                var way = new List<Vector3>();
                for (int k = 0; k <= 4; k++) if (Free(Beside(Mathf.RoundToInt(Mathf.Lerp(from, to, k / 4f)), out_ - k % 2 * 3), 4, 0.6f, out var at)) way.Add(at);
                for (int k = 4; k >= 0; k--) if (Free(Beside(Mathf.RoundToInt(Mathf.Lerp(from, to, k / 4f)), -out_ + k % 2 * 3), 4, 0.6f, out var at)) way.Add(at);
                if (way.Count < 4) { missing.Add("a round"); continue; }
                Sentry_(names[n], Duty.Torch, n++, true, way.ToArray(), way.Select(p => p + (p - Nearest(p))).ToArray());
            }
            Evening += ", " + n + " castle guards";
        }

        static void Sentry_(string name, Duty duty, int which, bool rounds, Vector3[] places, Vector3[] towards)
        {
            var go = new GameObject("Castle Guard " + name);
            go.transform.SetParent(group, false);
            go.transform.SetPositionAndRotation(places[0], Quaternion.LookRotation(Toward(places[0], towards[0])));
            var figure = go.AddComponent<Figure>();
            figure.Setup(Role.Guard, duty, FigureBody.Own + which);
            figure.Build(looks);
            go.AddComponent<NavMeshAgent>().enabled = false;
            go.AddComponent<Walker>();
            go.AddComponent<Life>().Setup(Who.Guard, 120);
            var one = go.AddComponent<Sentry>();
            one.Setup(name, duty, rounds, places, towards);
            if (duty == Duty.Torch) go.AddComponent<CarriedLight>().Setup(true);
        }

        /// How many places there are, for the report.
        internal static string Evening = "";

        /// Horses in a row at a bar of wood. Returns how many.
        static int Rail(Nook nook, Vector3[] wishes, int many, Vector3 seen)
        {
            const float Apart = 1.75f;
            foreach (var wish in wishes)
                for (int turn = 0; turn < 6; turn++)
                {
                    if (!Free(wish + Quaternion.Euler(0, turn * 60, 0) * Vector3.forward * (turn > 0 ? 3 : 0), 1, 1.6f, out var middle)) continue;
                    for (int k = 0; k < 6; k++)
                    {
                        Vector3 way = Quaternion.Euler(0, k * 60 + turn * 17, 0) * -Toward(middle, seen), across = new Vector3(way.z, 0, -way.x);
                        bool fits = true;
                        for (int i = 0; i < many && fits; i++)
                        {
                            Vector3 at = middle + across * ((i - (many - 1) * 0.5f) * Apart);
                            fits = Free(at, 0.1f, 1.45f, out _) && Free(at - way * 1.3f, 0.2f, 1, out _) && Free(at + way * 1.3f, 0.2f, 1, out _);
                        }
                        if (!fits) continue;
                        for (int i = 0; i < many; i++)
                        {
                            Vector3 at = On(middle + across * ((i - (many - 1) * 0.5f) * Apart)), man = at + way * 0.95f + across * (i == 0 && nook == Nook.Rail ? -0.95f : 0.88f);
                            nooks.Add(new CastleSpots.Spot { nook = nook, at = On(man), look = Ground(at), turn = way });
                            for (int z = -1; z <= 1; z++) taken.Add((at + way * z, 1));
                        }
                        Vector3 bar = middle + way * 1.85f;
                        Prop("Hitching Rail", bar, 0.3f, HitchingRail, false, bar + way, 0.6f);
                        return many;
                    }
                }
            missing.Add("horses");
            return 0;
        }

        /// The leaves of the outer gate, as wide and as high as the passage is there.
        static void Gate()
        {
            var way = new Vector3(OuterGate.Direction.x, 0, OuterGate.Direction.y);
            Vector3 middle = new Vector3(OuterGate.Position.x, 0, OuterGate.Position.y), across = new Vector3(way.z, 0, -way.x);
            middle.y = Nearest(middle).y;
            middle -= way * 5.3f;
            Vector3 ground = Ground(middle + Vector3.up * 0.3f);
            float right = Wide(across), left = Wide(-across);
            float Wide(Vector3 side) { float least = 6; foreach (float y in new[] { 0.6f, 1.4f, 2.2f }) if (Physics.Raycast(ground + Vector3.up * y, side, out var hit, 6, ~0, QueryTriggerInteraction.Ignore)) least = Mathf.Min(least, hit.distance); return least; }
            float high = Physics.Raycast(ground + Vector3.up, Vector3.up, out var roof, 9, ~0, QueryTriggerInteraction.Ignore) ? roof.distance + 1 : 5;
            Vector3 centre = ground + across * ((right - left) / 2);
            float half = (right + left) / 2;
            high = Mathf.Clamp(high - 0.05f, 3, 5.4f);

            var go = new GameObject("Castle Gate");
            go.transform.SetParent(group.parent, false); // not a part of what is looked for near the eye
            go.transform.SetPositionAndRotation(centre, Quaternion.LookRotation(way));
            string name = "Gate Leaf";
            if (!Figure.Meshes.TryGetValue(name, out var mesh) || mesh == null) { mesh = Leaf(half - 0.02f, high); mesh.name = name; Figure.Meshes[name] = mesh; }
            var leaves = new Transform[2];
            for (int i = 0; i < 2; i++)
            {
                int side = i * 2 - 1;
                var hinge = new GameObject(i == 0 ? "Left Leaf" : "Right Leaf").transform;
                hinge.SetParent(go.transform, false);
                hinge.localPosition = new Vector3(side * half, 0, 0);
                var leaf = new GameObject("Wood");
                leaf.transform.SetParent(hinge, false);
                leaf.transform.localRotation = Quaternion.Euler(0, i == 0 ? 0 : 180, 0);
                Show(leaf, mesh, looks[0]);
                leaves[i] = hinge;
            }
            var box = go.AddComponent<BoxCollider>();
            box.center = new Vector3(0, high / 2, 0);
            box.size = new Vector3(half * 2, high, 0.24f);
            box.enabled = false;
            var obstacle = go.AddComponent<NavMeshObstacle>();
            obstacle.shape = NavMeshObstacleShape.Box;
            obstacle.center = box.center;
            obstacle.size = new Vector3(half * 2 + 0.8f, high, 0.5f);
            obstacle.carving = true;
            obstacle.carveOnlyStationary = false;
            obstacle.enabled = false;
            go.AddComponent<CastleGate>().Assign(leaves[0], leaves[1], box, obstacle, way);
            Evening += ", gate " + (half * 2).ToString("0.0") + " x " + high.ToString("0.0");
        }

        // ---------------------------------------------------------------- Things

        /// Half a trunk on two stones, to sit on.
        static Mesh Log()
        {
            var s = new Shape(true);
            s.Rod(V(-0.95f, 0.26f, 0), V(0.95f, 0.27f, 0), 0.19f, 0.175f, Ink.Bark, 10);
            foreach (float x in new[] { -0.955f, 0.955f }) s.Rod(V(x, 0.265f, 0), V(x + Mathf.Sign(x) * 0.004f, 0.265f, 0), 0.165f, 0.165f, Ink.Straw, 10, -0.1f);
            s.Box(V(0, 0.445f, 0), V(1.8f, 0.03f, 0.25f), Ink.Wood, null, 0.05f);
            foreach (float x in new[] { -0.6f, 0.62f }) s.Ball(V(x, 0.04f, 0), V(0.17f, 0.12f, 0.24f), Ink.Grey, -60, 7, 4, -0.1f);
            return s.Finish("Log Bench", null);
        }

        static Mesh HitchingRail()
        {
            var s = new Shape(true);
            foreach (float x in new[] { -1.7f, 0, 1.7f }) s.Rod(V(x, -0.2f, 0), V(x * 1.01f, 1.12f, 0), 0.07f, 0.06f, Ink.Bark, 7);
            s.Rod(V(-1.95f, 0.98f, 0.02f), V(1.95f, 1.01f, 0), 0.05f, 0.045f, Ink.Wood, 7);
            foreach (float x in new[] { -1.2f, 0.7f }) s.Rod(V(x, 0.99f, 0), V(x + 0.05f, 0.66f, 0.07f), 0.012f, 0.01f, Ink.Rope, 5);
            return s.Finish("Hitching Rail", null);
        }

        static Mesh Grindstone()
        {
            var s = new Shape(true);
            for (int i = 0; i < 4; i++) s.Rod(V(i % 2 * 0.5f - 0.25f, 0, i / 2 * 0.56f - 0.28f), V(i % 2 * 0.36f - 0.18f, 0.78f, i / 2 * 0.3f - 0.15f), 0.035f, 0.03f, Ink.Wood, 6);
            foreach (float x in new[] { -0.18f, 0.18f }) s.Rod(V(x, 0.77f, -0.3f), V(x, 0.77f, 0.3f), 0.032f, 0.032f, Ink.Wood, 6);
            s.Rod(V(-0.055f, 0.8f, 0), V(0.055f, 0.8f, 0), 0.3f, 0.3f, Ink.Grey, 16, 0.05f);
            s.Rod(V(-0.32f, 0.8f, 0), V(0.3f, 0.8f, 0), 0.017f, 0.017f, Ink.Iron, 6);
            s.Rod(V(-0.32f, 0.8f, 0), V(-0.33f, 0.98f, 0.04f), 0.014f, 0.014f, Ink.Iron, 5);
            s.Box(V(0, 0.42f, 0), V(0.26f, 0.12f, 0.5f), Ink.Umber);
            return s.Finish("Grindstone", null);
        }

        /// Chests, sacks and a roll of blankets for the road.
        static Mesh Baggage()
        {
            var s = new Shape(true);
            void Trunk(Vector3 at, Vector3 size, float yaw, Ink ink)
            {
                var turn = Quaternion.Euler(0, yaw, 0);
                s.Box(at + Vector3.up * size.y * 0.36f, V(size.x, size.y * 0.72f, size.z), ink, turn);
                s.Box(at + Vector3.up * size.y * 0.86f, V(size.x * 1.03f, size.y * 0.26f, size.z * 1.04f), ink, turn, 0.05f, 0.9f);
                foreach (float x in new[] { -0.32f, 0.32f }) s.Box(at + Vector3.up * size.y * 0.5f + turn * V(x * size.x, 0, 0), V(0.05f, size.y * 1.01f, size.z * 1.07f), Ink.Iron, turn);
            }
            Trunk(V(-0.38f, 0, 0.05f), V(0.85f, 0.5f, 0.5f), 8, Ink.Wood);
            Trunk(V(-0.33f, 0.5f, 0.02f), V(0.66f, 0.36f, 0.42f), -9, Ink.Leather);
            Trunk(V(0.52f, 0, -0.18f), V(0.7f, 0.42f, 0.46f), 24, Ink.Umber);
            for (int i = 0; i < 3; i++) s.Ball(V(0.35f + i * 0.33f, 0.18f, 0.42f - i * 0.1f), V(0.19f, 0.27f, 0.17f), i == 1 ? Ink.Sack : Ink.Straw, -50, 9, 6, 0, Quaternion.Euler(0, i * 50, i * 7 - 6));
            s.Rod(V(0.25f, 0.53f, -0.2f), V(0.82f, 0.54f, -0.05f), 0.1f, 0.1f, Ink.DeepRed, 9);
            return s.Finish("Baggage", null);
        }

        /// One leaf, its hinge at 0, planks with three bands of iron and nails.
        static Mesh Leaf(float wide, float high)
        {
            var s = new Shape(true);
            int planks = 7;
            for (int i = 0; i < planks; i++) { float w = wide / planks; s.Box(V((i + 0.5f) * w, high / 2 + 0.03f, 0), V(w * 0.965f, high - 0.06f, 0.1f), i % 3 == 1 ? Ink.Bark : Ink.Wood, null, (i * 37 % 5 - 2) * 0.025f); }
            foreach (float y in new[] { 0.16f, 0.5f, 0.84f })
            {
                s.Box(V(wide * 0.48f, high * y, 0), V(wide * 0.93f, 0.13f, 0.135f), Ink.Iron);
                for (int i = 0; i < 6; i++) foreach (float z in new[] { -0.07f, 0.07f }) s.Ball(V(wide * (0.1f + i * 0.155f), high * y, z), V(0.03f, 0.03f, 0.02f), Ink.Steel, -90, 5, 3);
            }
            foreach (float z in new[] { -0.075f, 0.075f }) s.Rod(V(wide * 0.06f, high * 0.18f, z), V(wide * 0.94f, high * 0.82f, z), 0.06f, 0.06f, Ink.Wood, 4, -0.08f);
            s.Rod(V(wide - 0.2f, high * 0.36f, -0.09f), V(wide - 0.2f, high * 0.27f, -0.1f), 0.02f, 0.02f, Ink.Iron, 6);
            return s.Finish("Gate Leaf", null);
        }
    }
}
