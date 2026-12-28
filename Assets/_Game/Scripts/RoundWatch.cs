using UnityEngine;
using Random = UnityEngine.Random;

namespace ProtectTheKing
{
    /// The men on the round towers. Those on the big one beside the gate can be visited; the others look down into the yard, call to the commander, and answer when he calls up to them.
    /// They sleep while he is far away.
    [DefaultExecutionOrder(67)] // after Tower
    public sealed class RoundWatch : MonoBehaviour
    {
        const float Wakes = 62, Hears = 27;

        [SerializeField] Transform tower;
        [SerializeField] TowerMan[] posts = new TowerMan[0], others = new TowerMan[0];
        [SerializeField] Light lamp;
        [SerializeField] Vector3 top, bell; // as seen from the tower

        public static RoundWatch Instance { get; private set; }

        Transform player;
        NightLights.FarGlow[] glows;
        float ticksAt, callsAgain, greetAgain, ringAgain, reportAt;
        bool wasUp;
        TowerMan above;
        string ring;
        readonly System.Collections.Generic.Dictionary<TowerMan, string> asks = new System.Collections.Generic.Dictionary<TowerMan, string>();

        public void Assign(Transform tower, TowerMan[] posts, TowerMan[] others, Light lamp, Vector3 top, Vector3 bell) { this.tower = tower; this.posts = posts; this.others = others; this.lamp = lamp; this.top = top; this.bell = bell; }

        /// The commander stands on top of the big round tower.
        public static bool Up => Instance != null && Instance.wasUp;

        void Awake() => Instance = this;

        void Start()
        {
            var found = GameObject.FindWithTag("Player");
            if (found == null) { enabled = false; return; }
            player = found.transform;
            glows = new NightLights.FarGlow[others.Length + 1];
            for (int i = 0; i < glows.Length; i++) glows[i] = new NightLights.FarGlow { place = i == 0 ? lamp.transform.position : others[i - 1].transform.parent.position + Vector3.up * 1.2f, radius = i == 0 ? 3.4f : 2.6f, bright = 0.26f, colour = new Color(1, 0.4f, 0.1f) };
            ring = Controls.Tell(Act.Use, "ring the bell");
        }

        void OnDestroy() { if (Instance == this) Instance = null; if (glows != null) foreach (var one in glows) NightLights.Far.Remove(one); }

        void Update()
        {
            if (Time.timeScale == 0) return;
            float now = Time.time;
            if (now >= ticksAt) { ticksAt = now + 0.35f; Tick(now); }
            if (!CastleLife.Home || CastleLife.Raided || Journey.Over || Story.Plays || Choice.Open || Tower.Busy || !Campaign.AtCastle || Campaign.Asking) return;
            if (wasUp && now > ringAgain)
            {
                Vector3 to = Walker.Flat(tower.TransformPoint(bell) - player.position);
                if (to.sqrMagnitude < 2.9f && Vector3.Dot(to.normalized, player.forward) > 0.6f)
                {
                    if (Prompts.Offer(ring, -1, 1.1f) && Controls.Down(Act.Use)) Ring(now);
                    return;
                }
            }
            if (above != null && now > callsAgain)
            {
                if (!asks.TryGetValue(above, out string words)) asks[above] = words = Controls.Tell(Act.Use, "call up to " + above.Title);
                if (Prompts.Offer(words, -1, -0.5f) && Controls.Down(Act.Use))
                {
                    callsAgain = now + 6;
                    Sounds.Play(Noise.ManShout, 0.45f);
                    above.Call(Report(), true);
                }
            }
        }

        /// For tests.
        internal string Tell() => "up " + wasUp + ", above " + (above != null ? above.Title : "nobody") + ", rang " + (Time.time < ringAgain) + ", called " + (Time.time < callsAgain) + ", others awake " + System.Array.FindAll(others, o => o.gameObject.activeSelf).Length;

        void Ring(float now)
        {
            ringAgain = now + 25;
            Vector3 at = tower.TransformPoint(bell) + Vector3.up * 1.8f;
            WorkHands.Show(Labour.Pull, at - Vector3.up * 0.7f);
            Sounds.Play(Noise.Bell, at, 2.2f);
            var one = posts[Random.Range(0, posts.Length)];
            one.Call(Gatehouse.Danger ? "That wakes them all! Good!" : Any(rung), false);
        }

        void Tick(float now)
        {
            bool home = CastleLife.Home;
            Vector3 me = player.position, here = tower.InverseTransformPoint(me);
            bool near = home && (me - lamp.transform.position).sqrMagnitude < Wakes * Wakes;
            foreach (var one in posts) if (one.gameObject.activeSelf != near) one.gameObject.SetActive(near);
            bool up = near && here.y > top.y - 1 && Walker.Flat(here - top).sqrMagnitude < 90, shines = near && here.y > 16;
            if (lamp.enabled != shines) lamp.enabled = shines;
            Glow(0, near);
            if (up && !wasUp && now > greetAgain) { greetAgain = now + 60; posts[Random.Range(0, posts.Length)].Greet(CastleLife.Raided ? "They are at the gate! Shoot, Captain, shoot!" : Any(hellos)); }
            wasUp = up;

            above = null;
            float least = Hears * Hears;
            Vector3 eye = Ambushes.Eye != null ? Ambushes.Eye.forward : player.forward;
            for (int i = 0; i < others.Length; i++)
            {
                var one = others[i];
                Vector3 to = one.transform.parent.position - me;
                bool awake = home && Walker.Flat(to).sqrMagnitude < Wakes * Wakes;
                if (one.gameObject.activeSelf != awake) one.gameObject.SetActive(awake);
                Glow(i + 1, awake);
                float away = Walker.Flat(to).sqrMagnitude;
                if (!awake || away > least || Vector3.Dot(eye, (one.Position + Vector3.up - (me + Vector3.up * 0.7f)).normalized) < 0.88f) continue;
                least = away;
                above = one;
            }
            for (int i = 0; above == null && i < posts.Length && !up; i++) // those above the gate hear him too
            {
                Vector3 to = posts[i].Position + Vector3.up - me;
                if (near && !Tower.Up && Walker.Flat(to).sqrMagnitude < 34 * 34 && Vector3.Dot(eye, to.normalized) > 0.9f) above = posts[i];
            }
            // Now and then one of them calls down by himself.
            if (above != null && now > reportAt && !CastleLife.Raided && !Campaign.Asking && above.Free) { if (reportAt > 0) above.Call(Random.value < 0.5f ? Any(calls) : Report(), true); reportAt = now + Random.Range(45f, 100f); }
        }

        void Glow(int i, bool on)
        {
            NightLights.Far.Remove(glows[i]);
            if (on) NightLights.Far.Add(glows[i]);
        }

        /// What one sees from up there just now.
        internal static string Report()
        {
            if (Gatehouse.Danger) return Gatehouse.Coming > 0 ? "Something comes along the road! " + (Gatehouse.Coming > 5 ? "Many of them!" : "A handful, no more!") : "They are close! Look to the gate!";
            if (Gatehouse.Open && Random.value < 0.6f) return CastleGate.Half ? "One wing of the gate stands open, Captain. Is that on purpose?" : "The gate stands wide open, Captain. I see every shadow twice.";
            if (Random.value < 0.4f) switch (NightMoods.Now)
            {
                case NightMood.Thunderstorm: return "Thunder in the hills! I would rather stand lower!";
                case NightMood.Overcast: return "I see my own hands, Captain, and on good days the wall!";
                case NightMood.BloodMoon: return "The moon is red, Captain. My mother would have locked the door!";
                case NightMood.Starry: return "Stars from one end to the other! I have counted up to four hundred!";
            }
            if (Revels.Merry && Random.value < 0.6f) return Any(feast);
            return Any(seen);
        }

        static readonly string[] hellos =
        {
            "Captain! All the way up here? Then you shall have the best place, beside the fire.", "Look over the edge, but hold on to your hat.", "From here the whole castle fits into one hand.", "Ninety steps. I count them every night, and every night there is one more.",
            "Welcome to the top. The glass over there shows you the whole road.", "Down there they dance, up here we watch. Somebody has to."
        };
        static readonly string[] rung = { "One stroke, all is well! They will turn over in their beds now.", "Ha! The cook thinks that supper is ready.", "She has a fine voice, hasn't she? Older than the wall.", "Gently, Captain! The dogs will howl for an hour." };
        static readonly string[] calls = { "All quiet up here, Captain!", "Captain! You have mud on your back!", "Send somebody up with soup, Captain!", "I see you, Captain! Nobody creeps past me!", "The wind turns. It will be cold before morning!", "Greetings from above!" };
        static readonly string[] feast = { "From up here the dancers look like a wheel that has come loose!", "They play my song down there, and I stand up here!", "Dance once for me, Captain! My watch lasts until dawn!", "Everybody laughs in the yard. That is how it should be." };
        static readonly string[] seen =
        {
            "Lights in the wood, far out. They do not move.", "Nothing on the road but fog.", "An owl on the north wall. She watches better than I do.", "The road is empty as far as the bend.", "I heard wolves, but on the other side of the hill.",
            "The yard is quiet and the wood is quiet. I like the one and not the other.", "Something crossed the road an hour ago. A deer, I hope.", "Smoke from the kitchen, light in the hall, all is well."
        };
        static readonly string[] said = new string[6];
        static int next;
        static string Any(string[] all) { string one = all[0]; for (int i = 0; i < 9; i++) { one = all[Random.Range(0, all.Length)]; if (System.Array.IndexOf(said, one) < 0) break; } said[next = (next + 1) % said.Length] = one; return one; }
    }
}
