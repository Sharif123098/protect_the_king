using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using UnityEngine;

namespace ProtectTheKing.EditorTools
{
    /// Helps PlayTest to judge the escort: measures who overlaps whom, writes down where everybody is, and leads the commander about.
    static class EscortProbe
    {
        static readonly Dictionary<Guard, Vector3> was = new Dictionary<Guard, Vector3>();
        static float sampledAt;
        static bool measures;
        static float nextSample, lead, askew, metres;
        static bool leads, crouches;
        static Vector3Int cared;
        static Guard faced;
        static bool hears;
        static int heardLines;
        static readonly StringBuilder lines = new StringBuilder();
        static float caredAt;
        static int samples, manPairs, manClose, horsePairs, inCart;
        static float leastMen, leastHorse, deepest, paces, slowestMan, fastestMan;
        static int paceCount, runs;
        static readonly Dictionary<string, int> who = new Dictionary<string, int>();

        /// Every frame of a test.
        public static void Frame()
        {
            if (leads) Lead();
            if (faced != null) { var me = GameObject.FindWithTag("Player").transform; me.rotation = Quaternion.LookRotation(Walker.Flat(faced.Position - me.position)); }
            if (hears && Speech.Lines != heardLines) { heardLines = Speech.Lines; Debug.Log("SAID " + (Speech.Speaker != null ? Speech.Speaker.Title + " (" + Speech.Speaker.Temper + ", " + (Speech.Speaker.Position - GameObject.FindWithTag("Player").transform.position).magnitude.ToString("0") + " m)" : "") + ": " + Speech.Last); lines.AppendLine("    " + Time.time.ToString("0.0", CultureInfo.InvariantCulture) + " " + (Speech.Speaker != null ? Speech.Speaker.Title + " (" + Speech.Speaker.Temper + ", " + Speech.Speaker.Doing + ")" : "") + ": " + Speech.Last); }
            if (!measures || Time.time < nextSample) return;
            nextSample = Time.time + 0.1f;
            Sample();
        }

        public static void Reset() { measures = leads = crouches = hears = false; faced = null; lines.Clear(); }

        /// Answers what is written into the log, or null if it does not know the word.
        public static string Do(string what, string with)
        {
            float number = float.TryParse(with, NumberStyles.Float, CultureInfo.InvariantCulture, out float n) ? n : 0;
            var player = GameObject.FindWithTag("Player").transform;
            var king = King.Instance;
            var path = RoyalPath.Instance;
            switch (what)
            {
                case "measure":
                    string found = measures ? Result() : "";
                    measures = with != "off";
                    samples = manPairs = manClose = horsePairs = inCart = paceCount = runs = 0;
                    leastMen = leastHorse = 99; deepest = paces = fastestMan = 0; slowestMan = 99;
                    who.Clear();
                    return "measure " + with + " " + found;
                case "care": // care on ... care off: how often the guards cared for him meanwhile
                    string cares = "looks " + (Guard.Looks - cared.x) + ", signs " + (Guard.Signs - cared.y) + ", lines " + (Speech.Lines - cared.z) + ", caught " + Guard.Caught + ", warned " + Guard.Warned + ", bound " + Guard.Bound + " in " + (Time.time - caredAt).ToString("0") + " s";
                    cared = new Vector3Int(Guard.Looks, Guard.Signs, Speech.Lines); caredAt = Time.time;
                    if (lines.Length > 0) cares += "\n" + lines; lines.Clear();
                    return "CARE " + cares;
                case "map": return Map(with);
                case "place": Put(player, path[king.PathIndex + Mathf.RoundToInt(number / 2)] + Vector3.up * 1.1f, king.Heading); return "commander placed " + with + " m ahead";
                case "lead": leads = with != "off"; lead = number; metres = -1; Hold(player, leads); return "commander walks " + with + " m ahead";
                case "stare": player.rotation = Quaternion.LookRotation(Quaternion.Euler(0, number, 0) * king.Heading); askew = number; return "commander looks " + with + " degrees aside";
                case "crouch": crouches = with == "on"; return "crouch " + with;
                case "order": // order FollowMe, or ProtectKing, FallBack, Scout, HoldHere: to everybody
                    var order = (Order)System.Enum.Parse(typeof(Order), with);
                    foreach (var g in Guard.All.ToArray()) g.Give(order, order == Order.HoldHere ? player.position + player.forward * 8 + Vector3.down : default);
                    return "order " + with;
                case "stick": return "stuck: " + Cart.Instance.Stick();
                case "who": // who Bram: where exactly he is, wants to go, and how the ground is there
                    var man = Guard.All.First(g => g.Title == with);
                    var foot = man.GetComponent<UnityEngine.AI.NavMeshAgent>();
                    var box = Cart.Instance.transform;
                    UnityEngine.AI.NavMesh.FindClosestEdge(man.Position, out var edge, foot.areaMask);
                    return "who " + with + " in the cart's measure " + box.InverseTransformPoint(man.Position).ToString("0.00") + " goes to " + box.InverseTransformPoint(foot.destination).ToString("0.00") + " corner " + box.InverseTransformPoint(foot.steeringTarget).ToString("0.00") + " velocity " + foot.velocity.ToString("0.00") + " enabled " + foot.enabled + " on ground " + foot.isOnNavMesh + " edge " + box.InverseTransformPoint(edge.position).ToString("0.00") + " way " + foot.pathStatus + " " + man.Doing;
                case "trap": // trap Bram: into the middle of the carriage, to see how he gets out
                    Guard.All.First(g => g.Title == with).GetComponent<UnityEngine.AI.NavMeshAgent>().Warp(Cart.Instance.transform.position);
                    return "trap " + with;
                case "earn": Renown.Earn(20, "Test"); return "earned";
                case "face": // face Bram: the commander looks at him all the time from now on
                    faced = with == "off" ? null : Guard.All.FirstOrDefault(g => g.Title == with); return "faces " + with;
                case "says": hears = with == "on"; return "listening " + with;
                case "hurt": player.GetComponent<Life>().TakeHit(number, player.position + player.forward); return "commander hurt";
                default: return null;
            }
        }

        static void Hold(Transform player, bool held)
        {
            player.GetComponent<PlayerMovement>().enabled = !held;
            player.GetComponent<CharacterController>().enabled = !held;
        }

        static void Put(Transform player, Vector3 at, Vector3 way)
        {
            var body = player.GetComponent<CharacterController>();
            bool was = body.enabled;
            body.enabled = false;
            player.SetPositionAndRotation(at, Quaternion.LookRotation(way));
            body.enabled = was;
        }

        /// So many metres of road before the king, at a man's pace.
        static void Lead()
        {
            var player = GameObject.FindWithTag("Player").transform;
            var king = King.Instance;
            var path = RoyalPath.Instance;
            float to = king.PathIndex * 2 + lead;
            metres = metres < 0 ? king.PathIndex * 2 + Mathf.Clamp(lead, -4, 4) : Mathf.MoveTowards(metres, to, 3.1f * Time.deltaTime);
            int i = Mathf.FloorToInt(metres / 2);
            Vector3 way = path.Direction(i);
            player.position = Vector3.Lerp(path[i], path[i + 1], metres / 2 - i) + new Vector3(way.z, 0, -way.x) * 1.3f + Vector3.up * 1.1f;
            player.rotation = Quaternion.Slerp(player.rotation, Quaternion.LookRotation(Quaternion.Euler(0, askew, 0) * way), 4 * Time.deltaTime);
            typeof(PlayerMovement).GetProperty("Crouching")?.SetValue(player.GetComponent<PlayerMovement>(), crouches);
        }

        static void Sample()
        {
            samples++;
            float at = Time.time;
            var men = Guard.All;
            var king = King.Instance;
            for (int i = 0; i < men.Count; i++)
            {
                var a = men[i];
                was.TryGetValue(a, out var from);
                was[a] = a.Position;
                float speed = samples < 2 ? 0 : Walker.Flat(a.Position - from).magnitude / Mathf.Max(0.05f, Time.time - sampledAt);
                if (speed > (a.Rides ? 9 : 6)) Count(a.Title + " at " + Mathf.Round(speed) + " m/s, " + a.Doing);
                if (!a.Rides && speed > 0.5f) { paces += speed; paceCount++; if (speed > 3.4f) runs++; fastestMan = Mathf.Max(fastestMan, speed); }
                float inside = Walker.Flat(Cart.Outside(a.Position, a.Rides ? 0.2f : 0.05f) - a.Position).magnitude;
                if (king.Rides && inside > 0.05f) { inCart++; deepest = Mathf.Max(deepest, inside); Count(a.Title + " in the cart, " + a.Doing); }
                for (int k = i + 1; k < men.Count; k++)
                {
                    var b = men[k];
                    float d = Between(a, b);
                    if (a.Rides || b.Rides) { leastHorse = Mathf.Min(leastHorse, d); if (d < 0.6f) { horsePairs++; Count(a.Title + "+" + b.Title); } continue; }
                    leastMen = Mathf.Min(leastMen, d);
                    if (d < 0.45f) { manPairs++; Count(a.Title + "+" + b.Title); } else if (d < 0.7f) manClose++;
                }
            }
            sampledAt = at;
        }

        static void Count(string pair) => who[pair] = who.TryGetValue(pair, out int n) ? n + 1 : 1;

        /// Riders are as long as their horses.
        static float Between(Guard a, Guard b)
        {
            float least = 99;
            for (int i = 0; i < (a.Rides ? 5 : 1); i++)
                for (int k = 0; k < (b.Rides ? 5 : 1); k++)
                {
                    Vector3 from = a.Rides ? a.Position + a.transform.forward * (i * 0.6f - 1.2f) : a.Position, to = b.Rides ? b.Position + b.transform.forward * (k * 0.6f - 1.2f) : b.Position;
                    least = Mathf.Min(least, (to - from).magnitude);
                }
            return least;
        }

        static string Result() => "MEASURED " + samples + " samples: men overlapping (<0.45 m) " + Each(manPairs) + ", close (<0.7) " + Each(manClose) + ", least " + leastMen.ToString("0.00") + " | with horses (<0.6 m) " + Each(horsePairs) + ", least " + leastHorse.ToString("0.00")
            + " | in the cart " + Each(inCart) + ", deepest " + deepest.ToString("0.00") + " | walking " + (paces / Mathf.Max(1, paceCount)).ToString("0.00") + " m/s, running " + (100f * runs / Mathf.Max(1, paceCount)).ToString("0.0") + "%, fastest " + fastestMan.ToString("0.0")
            + " | " + string.Join(", ", who.OrderByDescending(p => p.Value).Take(8).Select(p => p.Key + " x" + p.Value));

        static string Each(int count) => (count / (float)Mathf.Max(1, samples)).ToString("0.000") + " per sample";

        /// Everybody's place in metres right and ahead of the king.
        static string Map(string name)
        {
            var king = King.Instance;
            var log = new StringBuilder("MAP " + name + " ");
            void Add(string kind, Vector3 at, Vector3 way)
            {
                Vector3 off = at - king.Position, right = new Vector3(king.Heading.z, 0, -king.Heading.x);
                log.Append(kind).Append(',').Append(Vector3.Dot(off, right).ToString("0.00", CultureInfo.InvariantCulture)).Append(',').Append(Vector3.Dot(off, king.Heading).ToString("0.00", CultureInfo.InvariantCulture)).Append(',').Append(Vector3.SignedAngle(king.Heading, Walker.Flat(way), Vector3.up).ToString("0")).Append(';');
            }
            foreach (var g in Guard.All) Add((g.Rides ? "R" : "G") + ":" + g.Title + "/" + g.Duty + "/" + g.Doing, g.Position, g.transform.forward);
            foreach (var g in Guard.Fallen) Add("F:" + g.Title, g.Position, g.transform.forward);
            foreach (var t in Threat.All) if (t.Alive && (t.Position - king.Position).sqrMagnitude < 1600) Add((t.Hidden ? "H:" : "E:") + t.Title, t.Position, t.transform.forward);
            var player = GameObject.FindWithTag("Player").transform;
            Add("P:me", player.position, player.forward);
            var path = RoyalPath.Instance;
            for (int i = -14; i <= 14; i++) Add("W:", path[king.PathIndex + i], Vector3.forward);
            var cart = Cart.Instance;
            if (cart != null && king.Rides) { var horse = cart.GetComponentInChildren<Horse>(); Add("C:" + CartBody.Side.ToString(CultureInfo.InvariantCulture) + "/" + CartBody.Tail.ToString(CultureInfo.InvariantCulture) + "/" + CartBody.Nose.ToString(CultureInfo.InvariantCulture), cart.transform.position, cart.transform.forward); if (horse != null) Add("K:", horse.transform.position, horse.transform.forward); }
            return log.ToString();
        }
    }
}
