using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

namespace ProtectTheKing
{
    /// So that nobody gets lost in the castle: knows its places and the ways between them, sets up signposts and painted signs (CastleSigns), and leads the small arrow on the screen along the ways.
    /// Everything is found when the world is there: what stands where is asked from those who live there, and the ways from the walkable ground. CastlePlan draws the plan from it.
    [DefaultExecutionOrder(80)] // when everybody has found his place
    public sealed partial class CastleWays : MonoBehaviour
    {
        internal sealed class Quarter { public string Name; public Color Colour; }
        internal sealed class Place { public string Name; public WayPicture Picture; public int Quarter; public Vector3 At; public bool Main; } // Main: its sign is the mast of the quarter

        /// Each quarter has a colour of its own: its banner and its lantern.
        internal static readonly Quarter[] Quarters =
        {
            new Quarter { Name = "Gate", Colour = new Color(0.13f, 0.15f, 0.19f) }, new Quarter { Name = "Smithy", Colour = new Color(0.55f, 0.2f, 0.03f) }, new Quarter { Name = "Stables", Colour = new Color(0.1f, 0.4f, 0.13f) },
            new Quarter { Name = "Barracks", Colour = new Color(0.1f, 0.2f, 0.58f) }, new Quarter { Name = "Kitchen", Colour = new Color(0.46f, 0.31f, 0.03f) }, new Quarter { Name = "Keep", Colour = new Color(0.56f, 0.03f, 0.05f) },
            new Quarter { Name = "Great Hall", Colour = new Color(0.05f, 0.42f, 0.45f) }, new Quarter { Name = "Chapel", Colour = new Color(0.36f, 0.14f, 0.52f) }, new Quarter { Name = "Garden", Colour = new Color(0.36f, 0.46f, 0.08f) },
            new Quarter { Name = "Lodgings", Colour = new Color(0.5f, 0.14f, 0.28f) }
        };

        const float Arrived = 6, Other = 7; // metres: he is there, and so much nearer another quarter has to be before it counts
        const int Carriage = 0; // in Places: the only one that moves

        static CastleWays one;
        /// Its plan can be opened: the commander is within the walls.
        internal static bool Ready => one != null && one.built && CastleGlow.Now > 0.2f;
        internal static readonly List<Place> Places = new List<Place>();
        /// The ways, one after the other, for the plan. w: half as wide as the way.
        internal static readonly List<List<Vector4>> Ways = new List<List<Vector4>>();
        internal static int Here { get; private set; } = -1;

        Transform player;
        bool built, wasHome;
        NavMeshPath path;
        readonly Vector3[] corners = new Vector3[96];
        float looksAt, namedAt;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Watch() { SceneManager.sceneLoaded -= Loaded; SceneManager.sceneLoaded += Loaded; Loaded(default, default); }
        static void Loaded(Scene scene, LoadSceneMode mode)
        {
            if (one != null || CastleSpots.Instance == null || RoyalPath.Instance == null) return;
            new GameObject("Castle Ways").AddComponent<CastleWays>();
        }

        void Awake() { one = this; Places.Clear(); Ways.Clear(); Here = -1; wish = sent = -1; path = new NavMeshPath(); }
        void OnDestroy() { if (one == this) one = null; Clear(); }

        IEnumerator Start()
        {
            var found = GameObject.FindWithTag("Player");
            if (found == null || CastleGate.Instance == null) yield break;
            player = found.transform;
            yield return null;
            // On the road nobody needs it: it is built when he comes home.
            while (!CastleLife.Home && (player.position - CastleGate.Place).sqrMagnitude > 260 * 260) yield return new WaitForSeconds(1);
            yield return Build();
            built = true;
            gameObject.AddComponent<CastlePlan>();
        }

        // ---- Where the arrow leads

        static int wish, sent; // numbers in Places; sent: somebody has sent him to a spot, which is no number
        static Vector3 sentTo;
        static float sentUntil;
        static string sentName;

        /// From the plan: the arrow leads there until he arrives.
        internal static void Wish(int place) => wish = place;
        internal static int Wished => wish;

        /// Somebody has sent him there. Counts for a while, or as long as it is said again; what he has chosen himself goes first.
        internal static void Send(Vector3 place, string name = "Go there", float seconds = 30) { if (one == null || !CastleLife.Home) return; sentTo = place; sentName = name; sentUntil = Time.time + seconds; sent = 0; }
        internal static void Done() => sent = -1;

        /// What the arrow should point to now, and how it is called. False: as on the road. When the king has set off, what is chosen from the plan still counts, but a king in the hands of robbers goes first.
        internal static bool Goal(out Vector3 to, out string name)
        {
            to = default; name = null;
            if (!Ready || !CastleLife.Home && Ambushes.KingAway) return false;
            Vector3 me = one.player.position;
            if (wish >= 0)
            {
                to = At(wish); name = Places[wish].Name;
                if (Walker.Flat(to - me).sqrMagnitude > Arrived * Arrived || Mathf.Abs(to.y - me.y) > 4) return true;
                wish = -1;
                CommandScreen.Say(name == "Carriage" ? "Here stands the carriage" : "Here you are: " + name);
            }
            if (sent < 0 || !CastleLife.Home) return false;
            if (Time.time > sentUntil || Walker.Flat(sentTo - me).sqrMagnitude < 9 && Mathf.Abs(sentTo.y - me.y) < 4) { sent = -1; return false; }
            to = sentTo; name = sentName;
            return true;
        }

        internal static Vector3 At(int place) => place == Carriage && Cart.Instance != null ? Cart.Instance.transform.position : Places[place].At;

        /// Nobody walks through walls: where the next bend of the way to a place is, and how long the way is. turns: the place itself is not straight ahead.
        internal static Vector3 Toward(Vector3 to, out float far, out bool turns)
        {
            Vector3 me = one != null && one.player != null ? one.player.position + Vector3.down : Vector3.zero;
            far = Walker.Flat(to - me).magnitude; turns = false;
            if (!Ready || Tower.Up || !NavMesh.SamplePosition(to, out var end, 3, NavMesh.AllAreas)) return to;
            if (HouseLife.Leave(me, out var step)) { turns = true; return step; }
            if (!NavMesh.SamplePosition(me, out var start, 1.6f, NavMesh.AllAreas)) return HouseLife.Out(me, out var below) ? below : to;
            if (!NavMesh.CalculatePath(start.position, end.position, NavMesh.AllAreas, one.path) || one.path.status != NavMeshPathStatus.PathComplete) return HouseLife.Instance != null && me.y > start.position.y - 1 && HouseLife.Out(me, out var door) ? door : to;
            int many = one.path.GetCornersNonAlloc(one.corners);
            float way = 0;
            int next = -1;
            for (int i = 1; i < many; i++)
            {
                way += Vector3.Distance(one.corners[i], one.corners[i - 1]);
                if (next < 0 && (Walker.Flat(one.corners[i] - me).sqrMagnitude > 2.4f * 2.4f || i == many - 1)) next = i;
            }
            if (next < 0) return to;
            far = way; turns = next < many - 1;
            return one.corners[next];
        }

        // ---- Where he is

        void Update()
        {
            if (!built || Time.time < looksAt) return;
            looksAt = Time.time + 0.3f;
            bool home = CastleLife.Home;
            if (wasHome && !home || !home && !Ready) wish = -1; // the king sets off, or he is out of the castle: the arrow is for the carriage again
            wasHome = home;
            Shine();
            if (!Ready || Tower.Up) return;
            float least = float.MaxValue, mine = float.MaxValue;
            int next = -1;
            Vector3 me = player.position;
            for (int i = 0; i < Places.Count; i++)
            {
                float d = Walker.Flat(At(i) - me).magnitude;
                if (Places[i].Quarter == Here) mine = Mathf.Min(mine, d);
                if (d < least) { least = d; next = Places[i].Quarter; }
            }
            if (next == Here || mine < least + Other || next < 0) return;
            bool first = Here < 0;
            Here = next;
            if (first || !CastleLife.Home || CastleLife.Raided || Story.Plays || Time.time < namedAt) return;
            namedAt = Time.time + 5;
            CastlePlan.Name(Quarters[Here]);
        }

        // ---- For tests

        internal static string Test(string with)
        {
            if (one == null || !one.built) return "no ways yet";
            var p = with.Split(',');
            switch (p[0])
            {
                case "wish": wish = Places.FindIndex(x => x.Name.Replace(" ", "") == p[1]); return "wishes " + wish;
                case "send": Send(Places.Find(x => x.Name.Replace(" ", "") == p[1]).At); return "sent";
                case "off": case "on": foreach (var part in one.GetComponentsInChildren<MeshRenderer>(true)) part.forceRenderingOff = p[0] == "off"; return "signs " + p[0]; // what they cost
                case "where": return "commander at " + one.player.position.ToString("0.0") + ", quarter " + (Here < 0 ? "none" : Quarters[Here].Name) + ", arrow " + (Goal(out var g, out var n) ? n + " by " + Toward(g, out float way, out _).ToString("0.0") + ", " + way.ToString("0") + " m" : "-") + ", ready " + Ready;
                case "plan": CastlePlan.Turn(); return "plan " + CastlePlan.Open;
                case "sign": // sign,Smithy,9: before that sign, so many metres away
                    foreach (var s in one.stands) if (s.Name.Replace(" ", "") == p[1]) { one.Before(s, float.Parse(p[2], System.Globalization.CultureInfo.InvariantCulture)); return "before the sign " + s.Name; }
                    return "no such sign";
                default:
                    var words = new System.Text.StringBuilder(one.told);
                    for (int i = 0; i < Places.Count; i++) words.Append("\n   ").Append(Places[i].Name).Append(' ').Append(At(i).ToString("0"));
                    foreach (var s in one.stands) words.Append("\n   ").Append(s.Post ? "post " : "sign ").Append(s.Name).Append(' ').Append(s.At.ToString("0.0")).Append(s.Post ? ": " + string.Join(", ", s.Boards.ConvertAll(b => b.word)) : "");
                    return words.ToString();
            }
        }

        void Before(Stand s, float far)
        {
            Vector3 best = s.At; float most = -1;
            for (int i = 0; i < 36; i++)
            {
                Vector3 way = Quaternion.Euler(0, i * 10, 0) * s.Facing, at = s.At + way * far;
                if (!NavMesh.SamplePosition(at, out var hit, 1, NavMesh.AllAreas) || Physics.Linecast(hit.position + Vector3.up * 1.7f, s.At + Vector3.up * 2.4f + way * 0.5f, ~0, QueryTriggerInteraction.Ignore)) continue;
                float good = s.Post ? 1 : Mathf.Abs(Vector3.Dot(way, s.Facing));
                if (good > most) { most = good; best = hit.position; }
            }
            var body = player.GetComponent<CharacterController>();
            body.enabled = false;
            player.SetPositionAndRotation(best + Vector3.up * 1.1f, Quaternion.LookRotation(Walker.Flat(s.At - best)));
            body.enabled = true;
        }
    }
}
