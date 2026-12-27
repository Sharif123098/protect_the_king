using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.AI;

namespace ProtectTheKing.EditorTools
{
    /// Those who live at the end of the other roads: the one who receives the king, and a few who have work there. The same kind of people as in the village.
    static class PlacePeople
    {
        static Material[] looks;
        static Transform group;
        static PlaceBuilder.Spot spot;
        static readonly List<Townsman> made = new List<Townsman>();
        static readonly List<string> missing = new List<string>();

        /// circles: how many rings of talkers there are already. Needs the walkable ground to be loaded.
        public static List<Townsman> Fill(Transform town, Material[] palette, int circles, IEnumerable<Townsman> others)
        {
            looks = palette;
            made.Clear();
            missing.Clear();
            Begin(town, Goal.Abbey);
            // Peasants, ladies and healers are women, villagers and workers are men.
            Host("Abbot", Role.Elder, 1, Held.Staff);
            Person("Brother Anselm", Role.Elder, 2, Trade.Pray, Held.None, -1, (-2.6f, 15, -1.4f, 17), (-4.6f, 19.5f, -4, 24));
            Person("Brother Till", Role.Villager, 1, Trade.Sweep, Held.Broom, -1, (-13.6f, 2, -9, 2), (-13.4f, 8.5f, -9, 9));
            Person("Pilgrim", Role.Villager, 3, Trade.Watch, Held.Lantern, -1, (9.6f, 12.4f, 13, 18), (15.6f, 4, 7, 0));
            Person("Grave digger", Role.Worker, 2, Trade.Fork, Held.Pitchfork, -1, (13, -8.4f, 16, -12), (12, -11, 16, -12));

            Begin(town, Goal.Mine);
            Host("Foreman", Role.Worker, 3, Held.None);
            Person("Miner's wife", Role.Peasant, 5, Trade.Watch, Held.Lantern, -1, (12.4f, 11.4f, 9, 21), (12, 8, 9, 21));
            Person("Miner", Role.Worker, 4, Trade.Warm, Held.None, -1, (-7.4f, 1.6f, -9, 1.2f), (-6.4f, 4, -9, 1.2f));
            Person("Old miner", Role.Villager, 4, Trade.Warm, Held.None, -1, (-9.4f, 3, -9, 1.2f), (-8, 5, -9, 1.2f));
            Person("Hewer", Role.Worker, 1, Trade.Chop, Held.Axe, -1, (6.2f, 16.6f, 9, 20.6f), (11.6f, 17.6f, 9, 20.6f));
            Person("Miner's boy", Role.Child, 1, Trade.Carry, Held.Bucket, -1, (-5, 9, -9, 9), (-13, -4, -19, -1));

            Begin(town, Goal.Fort);
            Host("Castellan", Role.Villager, 2, Held.None);
            Person("Quartermaster", Role.Worker, 4, Trade.Cook, Held.Ladle, -1, (-6.4f, 4.4f, -8, 3.6f), (-9, 6.4f, -8, 3.6f));
            Person("Tired watchman", Role.Worker, 2, Trade.Warm, Held.None, -1, (12.8f, -7, 14.4f, -8), (11.4f, -9.6f, 14.4f, -8));
            Person("Old soldier", Role.Villager, 4, Trade.Warm, Held.None, -1, (13.2f, -9.4f, 14.4f, -8), (12, -5, 14.4f, -8));
            Person("Groom", Role.Worker, 0, Trade.Fork, Held.Pitchfork, -1, (-12, 1, -17, 1), (-12, -3, -17, -2));
            Person("Lookout", Role.Villager, 1, Trade.Watch, Held.Lantern, -1, (4.6f, -18.4f, 0, -30), (-5, -18, 0, -30));

            Begin(town, Goal.Harbour);
            Host("Harbour mistress", Role.Lady, 1, Held.None);
            Person("Fisherman", Role.Villager, 0, Trade.Carry, Held.Crate, -1, (-5.6f, 15.6f, -6, 24), (-10.6f, -4.4f, -18, -3), (13, 1, 17, -1));
            Person("Net maker", Role.Peasant, 4, Trade.Watch, Held.None, -1, (-10.4f, 6.4f, -12, 7.5f), (-12.4f, 3.6f, -14.5f, 4.6f));
            Person("Boat builder", Role.Worker, 0, Trade.Smith, Held.Hammer, -1, (-15.4f, 8.8f, -17.5f, 11), (-14, 7.4f, -17.5f, 11));
            Person("Skipper", Role.Elder, 3, Trade.Watch, Held.Lantern, -1, (3.2f, 15.2f, 2, 40), (9, 14, 12, 17));
            Person("Fishwife", Role.Peasant, 3, Trade.Warm, Held.None, -1, (-7.2f, -7, -8.5f, -8), (-6, -4.6f, -8.5f, -8));

            string village = Village(others.Where(o => o != null).ToList());
            Debug.Log("People at the end of the other roads: " + made.Count + (missing.Count > 0 ? ", no place for " + string.Join(", ", missing) : "") + "; " + village);
            return new List<Townsman>(made);
        }

        static void Begin(Transform town, Goal goal)
        {
            group = new GameObject(goal.ToString()).transform;
            group.SetParent(town, false);
            spot = new PlaceBuilder.Spot(goal, null);
        }

        /// He waits where the king will meet him, and walks up and down there.
        static void Host(string title, Role role, int variant, Held tool)
        {
            var place = Destination.Of(spot.Yard.Goal);
            if (place == null) { missing.Add(title); return; }
            Vector3 aside = Quaternion.Euler(0, 90, 0) * Walker.Flat(place.HostAt - place.KingAt).normalized;
            Make(title, role, variant, Trade.Watch, tool, -1, new List<Vector3> { place.HostAt, place.HostAt + aside * 2.6f }, new List<Vector3> { place.KingAt, place.Work });
        }

        static void Person(string title, Role role, int variant, Trade trade, Held tool, int circle, params (float x, float z, float lookX, float lookZ)[] stands)
        {
            var places = new List<Vector3>();
            var towards = new List<Vector3>();
            foreach (var s in stands)
            {
                if (!Sample(spot.Above(s.x, s.z), 2.2f, out var place)) continue;
                places.Add(place);
                towards.Add(spot.Above(s.lookX, s.lookZ));
            }
            if (places.Count == 0) { missing.Add(title); return; }
            Make(title, role, variant, trade, tool, circle, places, towards);
        }

        static bool Sample(Vector3 wish, float reach, out Vector3 place)
        {
            place = wish;
            for (float r = 0; r <= reach; r += 0.3f)
                for (int i = 0; i < (r == 0 ? 1 : 10); i++)
                {
                    var at = wish + Quaternion.Euler(0, i * 36, 0) * Vector3.forward * r;
                    if (!NavMesh.SamplePosition(at, out var hit, 2.6f, NavMesh.AllAreas) || Walker.Flat(hit.position - at).magnitude > 0.15f) continue;
                    place = hit.position;
                    return true;
                }
            return false;
        }

        static void Make(string title, Role role, int variant, Trade trade, Held tool, int circle, List<Vector3> places, List<Vector3> towards)
        {
            var go = new GameObject(title);
            go.transform.SetParent(group, false);
            Vector3 way = Walker.Flat(towards[0] - places[0]);
            go.transform.SetPositionAndRotation(places[0], Quaternion.LookRotation(way.sqrMagnitude > 0.01f ? way : Vector3.forward));
            var figure = go.AddComponent<Figure>();
            figure.Setup(role, Duty.Shield, variant);
            figure.Build(looks);
            var one = go.AddComponent<Townsman>();
            one.Setup(title, trade, tool, circle, false, FigureBody.Woman(role, variant % FigureBody.Kinds(role)), role == Role.Child, Vector3.zero, places.ToArray(), towards.ToArray());
            made.Add(one);
        }

        /// Where the king meets the elder: near the carriage, on free ground, and nobody else in the way.
        static string Village(List<Townsman> people)
        {
            var place = Destination.Of(Goal.Village);
            if (place == null) return "no lanterns in the village";
            Vector2 flat = WorldLayout.Route[Cart.VillageStop];
            Vector3 stop = new Vector3(flat.x, Kit.GroundAt(flat.x, flat.y), flat.y), best = place.KingAt, hosts = place.HostAt;
            float most = float.MinValue;
            // The carriage takes up a stretch of the road, from its hind wheels to the horses.
            bool Blocked(Vector3 p) => WorldLayout.PathDistance(p.x, p.z, out _) < 2.4f && Walker.Flat(p - stop).magnitude < 11;
            float Free(Vector3 eye, Vector3 to, float far)
            {
                if (Physics.SphereCast(eye, 0.3f, to, out var wall, far, ~0, QueryTriggerInteraction.Ignore)) far = wall.distance;
                for (float d = 0.5f; d < far; d += 0.5f) if (Blocked(eye + to * d)) return d;
                return far;
            }
            var lanterns = place.GetComponentsInChildren<MeshRenderer>(true).Where(r => r.name.StartsWith("Lantern")).Select(r => r.transform.position).DefaultIfEmpty(place.Work).ToArray();
            Vector3 work = place.Work;
            for (int i = 0; i < 48; i++)
                for (float far = 5.4f; far < 9.4f; far += 0.8f)
                {
                    Vector3 wish = stop + Quaternion.Euler(0, i * 7.5f, 0) * Vector3.forward * far;
                    if (!NavMesh.SamplePosition(wish, out var hit, 1.5f, NavMesh.AllAreas) || Walker.Flat(hit.position - wish).magnitude > 0.2f) continue;
                    Vector3 king = hit.position;
                    if (WorldLayout.PathDistance(king.x, king.z, out _) < 4) continue;
                    foreach (var lantern in lanterns)
                    {
                        Vector3 way = Walker.Flat(lantern - king);
                        if (way.magnitude < 6 || way.magnitude > 16) continue;
                        way.Normalize();
                        float worth = -Mathf.Abs(far - 6.8f) * 0.4f;
                        // The way he comes, the place of the host, and one free side for the camera.
                        if (NavMesh.Raycast(king, king - way * 2.6f, out _, NavMesh.AllAreas) || NavMesh.Raycast(king, king + way * 1.8f, out _, NavMesh.AllAreas)) worth -= 12;
                        Vector3 side = new Vector3(way.z, 0, -way.x), eye = king + way * 0.8f + Vector3.up * 1.7f;
                        worth += Mathf.Max(Free(eye, side, 7), Free(eye, -side, 7)) + Free(eye, (-way * 3.4f + side * 1.3f).normalized, 4.5f) + 0.7f * Free(eye, way, 6);
                        foreach (var one in people) { float d = Walker.Flat(one.transform.position - king - way * 0.6f).magnitude; if (d < 3.4f && one.Title != "Elder") worth -= (3.4f - d) * 3; }
                        if (worth > most) { most = worth; best = king; hosts = king + way * 1.6f; work = lantern; }
                    }
                }
            place.Setup(Goal.Village, "Elder", best, hosts, work);
            UnityEditor.EditorUtility.SetDirty(place);
            return "the king meets the elder " + Walker.Flat(best - stop).magnitude.ToString("0.0") + " m from the carriage (" + most.ToString("0.0") + ")";
        }
    }
}
