using System;
using UnityEngine;
using Random = UnityEngine.Random;

namespace ProtectTheKing
{
    /// The wooden watch on top of the gatehouse. One climbs the stairs beside the gate, by himself or led by one key, and looks out over the land: above the thickest fog there is something to see.
    /// Spyglass, horn, torches to throw down, a beacon. What one sees from there is in TowerSights.cs.
    [DefaultExecutionOrder(66)]
    public sealed partial class Tower : MonoBehaviour
    {
        const float Floor = 20.6f, Upstairs = 2.7f, Quick = 4.4f, GlassView = 15, BeaconBurns = 75, BeaconRests = 45, TorchBurns = 70;

        public static Tower Instance { get; private set; }
        /// The commander is on the platform or on the stairs, above the ground.
        public static bool Up { get; private set; }
        /// He is led up or down, or looks through the glass: nothing else is offered.
        public static bool Busy => Instance != null && (Instance.climbs != 0 || Instance.glass);
        /// At the front parapet, above the gate.
        public static bool AtFront => Up && Instance.climbs == 0 && Instance.here.y > Floor - 0.5f && Instance.here.z < -7.4f;
        /// Where its stairs begin.
        public static Vector3 Foot => Instance != null ? Instance.transform.TransformPoint(Instance.climb[0]) : CastleGate.Place;
        public static Vector3 Platform => Instance != null ? Instance.transform.TransformPoint(0.5f, Floor, -7) : Vector3.zero;
        /// A thrown torch has come to rest there.
        public static event Action<Vector3> TorchFell;
        /// The commander has made out through the glass what something is.
        public static event Action<string> Named;

        [SerializeField] Vector3[] climb = new Vector3[0]; // the way of his feet, from the door to the platform
        [SerializeField] Vector3 glassAt, hornAt, fireAt, beaconAt;
        [SerializeField] Light fire, beacon;
        [SerializeField] GameObject beaconFlames;
        [SerializeField] GameObject[] torches = new GameObject[0]; // each with a light
        [SerializeField] TowerMan[] men = new TowerMan[0];

        [SerializeField] Light[] lamps = new Light[0]; // on the stairs
        [SerializeField] Vector3 roundGlass = Vector3.up * 999, roundMiddle; // the second spyglass, on the round tower beside it
        public void AssignRound(Vector3 glass, Vector3 middle) { roundGlass = glass; roundMiddle = middle; }
        public void AssignLamps(Light[] all) => lamps = all;
        readonly NightLights.FarGlow fireGlow = new NightLights.FarGlow { radius = 3.4f, bright = 0.3f, colour = new Color(1, 0.4f, 0.1f) }, beaconGlow = new NightLights.FarGlow { radius = 12, colour = new Color(1, 0.4f, 0.1f) };

        Transform player;
        PlayerMovement movement;
        CharacterController body;
        Camera eye;
        Vector3 here; // his feet, as seen from the tower
        int climbs, leg;
        float along, pace, freeUntil, held, beaconUntil, beaconAgain, hornAgain, lookout, wide, sharp = 1, ticksAt, greetAgain;
        bool glass, menHere, wasUp, turns;
        Vector3 from;
        string climbUp, climbDown, useGlass, leaveGlass, blow, throwOne, light, walkSelf;

        public void Assign(Vector3[] climb, Vector3 glassAt, Vector3 hornAt, Vector3 fireAt, Vector3 beaconAt, Light fire, Light beacon, GameObject beaconFlames, GameObject[] torches, TowerMan[] men)
        {
            this.climb = climb; this.glassAt = glassAt; this.hornAt = hornAt; this.fireAt = fireAt; this.beaconAt = beaconAt;
            this.fire = fire; this.beacon = beacon; this.beaconFlames = beaconFlames; this.torches = torches; this.men = men;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void NewGame() { TorchFell = null; Named = null; Up = false; }

        void Awake() { Instance = this; Up = false; }

        void Start()
        {
            var found = GameObject.FindWithTag("Player");
            if (found == null) { enabled = false; return; }
            player = found.transform;
            movement = found.GetComponent<PlayerMovement>();
            body = found.GetComponent<CharacterController>();
            eye = found.GetComponentInChildren<Camera>();
            beacon.enabled = false;
            beaconFlames.SetActive(false);
            foreach (var one in torches) one.SetActive(false);
            foreach (var one in men) one.gameObject.SetActive(false);
            foreach (var one in beasts) one.gameObject.SetActive(false);
            flights = new Vector3[torches.Length];
            until = new float[torches.Length];
            climbUp = Controls.Tell(Act.Use, "climb the watchtower");
            climbDown = Controls.Tell(Act.Use, "climb down");
            useGlass = Controls.Tell(Act.Use, "look through the spyglass");
            leaveGlass = Controls.Tell(Act.Use, "put the spyglass down");
            blow = Controls.TellHold(Act.Use, "blow the horn");
            throwOne = Controls.Tell(Act.Use, "throw down a torch");
            light = Controls.TellHold(Act.Use, "light the beacon");
            walkSelf = Controls.Tell(Act.Jump, "walk by yourself");
        }

        void OnDestroy()
        {
            ClearSights();
            NightLights.Far.Remove(fireGlow);
            NightLights.Far.Remove(beaconGlow);
            if (Instance != this) return;
            Instance = null;
            Up = false;
            FogWeather.Lookout = 0;
        }

        // ---- Every frame

        void Update()
        {
            if (player == null || Time.timeScale == 0) return;
            float now = Time.time, dt = Time.deltaTime;
            here = transform.InverseTransformPoint(player.position) + Vector3.down;
            bool within = here.x > (here.y > Floor - 2 ? -21.5f : -6) && here.x < 12.5f && here.z > -10.5f && here.z < 11;
            Up = within && here.y > 5;
            bool up = Up && here.y > Floor - 1;
            // Above the thickest fog, but only for eyes that look from there.
            float to = !Up ? 0 : Mathf.InverseLerp(9, Floor, here.y) * (Controls.Touch ? 0.85f : 1) + (glass ? 0.7f : 0) + (now < beaconUntil && here.y > 15 ? 0.3f : 0);
            lookout = Mathf.MoveTowards(lookout, to, dt * (Up ? 0.45f : 1.5f));
            FogWeather.Lookout = lookout;
            if (now >= ticksAt) { ticksAt = now + 0.2f; Tick(now, up); }
            Fires(now, dt);
            if (up || sights.Count > 0) Sights(now, dt);
            if (climbs != 0) { Climb(dt); return; }
            if (glass) { Glass(now, dt); return; }
            if (Journey.Over || Story.Plays || Choice.Open || Campaign.Asking && !up) { held = 0; return; }
            if (!body.enabled || movement.seated || !within) return;
            Offers(now, dt, up);
        }

        void Tick(float now, bool up)
        {
            bool near = CastleLife.Home && (player.position - transform.position).sqrMagnitude < 75 * 75;
            if (near != menHere) { menHere = near; foreach (var one in men) one.gameObject.SetActive(near); }
            bool shines = near && here.y > 6;
            if (fire.enabled != shines) fire.enabled = shines;
            bool stairs = near && (new Vector3(here.x - 6, 0, here.z - 8.8f)).sqrMagnitude < 16 * 16;
            foreach (var one in lamps) if (one.enabled != stairs) one.enabled = stairs;
            fireGlow.place = fire.transform.position;
            NightLights.Far.Remove(fireGlow);
            if (near) NightLights.Far.Add(fireGlow);
            if (up && !wasUp && now > greetAgain && men.Length > 0 && near)
            {
                greetAgain = now + 45;
                men[Random.Range(0, men.Length)].Greet(CastleLife.Raided ? "Captain! Take your bow, there are plenty of them!" : Any(hellos));
                nextSight = Mathf.Min(nextSight, now + Random.Range(2f, 5f));
            }
            wasUp = up;
            if (up && Campaign.Asking && now > saidMessenger) { saidMessenger = now + 25; if (men.Length > 0) Speech.Say(men[0].Title, men[0].Position + Vector3.up * 1.6f, "The king's messenger stands down there, Captain. He waves!", 0.9f); }
        }

        float saidMessenger;
        static readonly string[] hellos =
        {
            "Mind the last step, Captain. It has taken two of us already.", "Company! We had only the owl so far.", "Welcome to the top, Captain. The air is better, the news is not.", "Look out with us. Four eyes are good, six are better.",
            "You came up at the right time. Something is moving out there.", "Quiet tonight. Too quiet for my ears.", "Come to the fire, Captain. The wind bites up here.", "The fog lies low tonight. One can see as far as the bend."
        };
        static readonly string[] said = new string[6];
        static int saidNext;
        static string Any(string[] all) { string one = all[0]; for (int i = 0; i < 9; i++) { one = all[Random.Range(0, all.Length)]; if (Array.IndexOf(said, one) < 0) break; } said[saidNext = (saidNext + 1) % said.Length] = one; return one; }

        bool At(Vector3 place, float within) { Vector3 to = place - here; to.y = 0; return to.sqrMagnitude < within * within; }
        bool Faces(Vector3 place, float least) { Vector3 to = transform.TransformPoint(place) - player.position; to.y = 0; return to.sqrMagnitude < 0.1f || Vector3.Dot(to.normalized, player.forward) > least; }

        void Offers(float now, float dt, bool up)
        {
            if (climb.Length < 2) return;
            if (!up)
            {
                bool foot = here.y < 2 && CastleLife.Home && (At(climb[0], 1.6f) || At(climb[1], 1)) && Faces(climb[2], 0.1f), stairs = here.y > 2;
                if ((foot || stairs) && Prompts.Offer(stairs && player.forward.y < -0.3f ? climbDown : climbUp, -1, stairs ? 0.5f : 1.6f) && Controls.Down(Act.Use)) Begin(stairs && Vector3.Dot(Ahead(), player.forward) < 0 ? -1 : 1);
                return;
            }
            if (here.x < 2.6f && here.z > -4.2f || here.x < -4.6f) { held = 0; if (CastleLife.Home && here.x < -4.6f && At(roundGlass, 1.3f) && Faces(roundGlass + (roundGlass - roundMiddle).normalized * 2, 0.2f) && Prompts.Offer(useGlass, -1, 1.2f) && Controls.Down(Act.Use)) Raise(true); return; } // on the bridge and on the round tower (RoundWatch)
            Vector3 top = climb[climb.Length - 2];
            if (here.z > top.z - 0.9f && Faces(climb[climb.Length - 3], 0.2f)) { if (Prompts.Offer(climbDown, -1, 1.6f) && Controls.Down(Act.Use)) Begin(-1); return; }
            if (!CastleLife.Home) return;
            if (At(hornAt, 1.25f) && Faces(hornAt, 0.3f) && now > hornAgain || AtFront && Gatehouse.Danger && !Gatehouse.Warned && now > hornAgain && (spotted || CastleLife.Raided)) { Horn(now, dt); return; }
            if (At(glassAt, 1.2f) && Faces(glassAt + Vector3.back, 0.2f)) { if (Prompts.Offer(useGlass, -1, 1.2f) && Controls.Down(Act.Use)) Raise(true); return; }
            if (At(fireAt, 1.5f) && Vector3.Dot(player.forward, -transform.forward) > -0.2f) { if (Prompts.Offer(throwOne, -1, 1.2f) && Controls.Down(Act.Use)) Throw(now); return; }
            if (At(beaconAt, 1.5f) && Faces(beaconAt, 0.2f) && now > beaconUntil && now > beaconAgain)
            {
                bool on = Prompts.Offer(light, Mathf.Clamp01(held / 1.6f), 1.2f) && Controls.Held(Act.Use);
                held = on ? held + dt : 0;
                if (on) WorkHands.Show(Labour.Light, transform.TransformPoint(beaconAt + Vector3.up * 1.3f));
                if (held < 1.6f) return;
                held = 0;
                beaconUntil = now + BeaconBurns;
                beaconAgain = beaconUntil + BeaconRests;
                Sounds.Play(Noise.FireUp, transform.TransformPoint(beaconAt), 1.4f);
                nextSight = Mathf.Min(nextSight, now + 3);
                if (men.Length > 0) men[0].Point(transform.TransformPoint(0, 0, -60), "Now one sees something! And everybody sees us.", 0.5f);
                return;
            }
            held = 0;
        }

        Vector3 Ahead() { Leg(here, out int i); return transform.TransformDirection((climb[Mathf.Min(i + 1, climb.Length - 1)] - climb[i]).normalized); }

        // ---- The stairs

        /// The part of the way that is nearest to a place, and how far along it.
        float Leg(Vector3 place, out int best)
        {
            best = 0;
            float least = float.MaxValue, part = 0;
            for (int i = 0; i < climb.Length - 1; i++)
            {
                Vector3 a = climb[i], way = climb[i + 1] - a;
                float t = Mathf.Clamp01(Vector3.Dot(place - a, way) / way.sqrMagnitude), off = (a + way * t - place).sqrMagnitude;
                if (off < least) { least = off; best = i; part = t * way.magnitude; }
            }
            return part;
        }

        /// He goes up or down by himself, one looks around meanwhile.
        void Begin(int way)
        {
            along = Leg(here, out leg);
            climbs = way;
            pace = 0;
            from = here;
            settles = 0;
            turns = true;
            freeUntil = 0;
            body.enabled = false;
            movement.seated = true;
            if (way > 0 && here.y < 2) Sounds.Play(Noise.ChestOpen, player.position, 0.4f);
        }

        float settles, creaks;

        void Climb(float dt)
        {
            Prompts.Offer(walkSelf, -1, 5);
            if (Controls.Down(Act.Jump) && settles >= 1) { Leave(); return; }
            if (Controls.Move.y < -0.6f && settles >= 1) climbs = -climbs; // he thinks better of it
            settles = Mathf.MoveTowards(settles, 1, dt * 2.5f);
            float wanted = Controls.Held(Act.Run) ? Quick : Upstairs;
            pace = Mathf.MoveTowards(pace, wanted, dt * 4);
            along += climbs * pace * dt;
            while (true)
            {
                float length = (climb[leg + 1] - climb[leg]).magnitude;
                if (along > length) { if (leg == climb.Length - 2) { along = length; Put(1); Leave(); return; } along -= length; leg++; }
                else if (along < 0) { if (leg == 0) { along = 0; Put(1); Leave(); return; } leg--; along += (climb[leg + 1] - climb[leg]).magnitude; }
                else break;
            }
            Put(Mathf.SmoothStep(0, 1, settles));
            // The head follows the way, unless he looks elsewhere.
            if (Mathf.Abs(Controls.Look.x) > 0.05f) freeUntil = Time.time + 1.4f;
            if (Time.time > freeUntil)
            {
                Vector3 way = climb[leg + 1] - climb[leg];
                float left = climbs > 0 ? way.magnitude - along : along;
                if (left < 0.8f) { int next = leg + climbs; if (next >= 0 && next < climb.Length - 1) way = climb[next + 1] - climb[next]; }
                way = Walker.Flat(transform.TransformDirection(way)) * climbs;
                if (way.sqrMagnitude > 0.01f) player.rotation = Quaternion.RotateTowards(player.rotation, Quaternion.LookRotation(way), dt * 150);
            }
            movement.OnDeck(pace * 0.75f, dt);
            creaks -= pace * dt;
            if (creaks < 0) { creaks = Random.Range(3f, 7f); Sounds.Play(Noise.CartRoll, player.position, 0.22f); }
        }

        void Put(float share)
        {
            Vector3 at = Vector3.Lerp(climb[leg], climb[leg + 1], along / (climb[leg + 1] - climb[leg]).magnitude);
            player.position = transform.TransformPoint(Vector3.Lerp(from, at, share) + Vector3.up * 1.08f);
        }

        void Leave()
        {
            climbs = 0;
            movement.seated = false;
            body.enabled = true;
        }

        /// At once down to the foot of the stairs.
        public static void ComeDown()
        {
            var it = Instance;
            if (it == null || it.player == null) return;
            it.Raise(false);
            it.body.enabled = false;
            it.player.position = it.transform.TransformPoint(it.climb[0] + Vector3.up * 1.1f);
            it.Leave();
            Up = false;
        }

        /// For tests: at once up.
        internal void PutUp(float x, float z, float yaw)
        {
            body.enabled = false;
            player.SetPositionAndRotation(transform.TransformPoint(x, Floor + 1.1f, z), transform.rotation * Quaternion.Euler(0, yaw, 0));
            body.enabled = true;
            lookout = 1;
        }
        internal void TestClimb(int way) => Begin(way);

        // ---- Horn, torches, beacon

        void Horn(float now, float dt)
        {
            bool on = Prompts.Offer(blow, Mathf.Clamp01(held / 0.8f), 3) && Controls.Held(Act.Use);
            held = on ? held + dt : 0;
            if (held < 0.8f) return;
            held = 0;
            hornAgain = now + 20;
            bool first = !Gatehouse.Warned;
            Gatehouse.Alarm(DangerPlace());
            if (men.Length < 2) return;
            if (Gatehouse.AlarmFalse)
            {
                falseAlarms++;
                men[1].Greet(falseAlarms == 1 ? "What was it, Captain? I saw nothing!" : falseAlarms == 2 ? "Again nothing? They are all awake now, that is something." : "Captain, please. The men begin to laugh at the horn.");
                if (falseAlarms > 1) GateParley.Trust = Mathf.Max(-5, GateParley.Trust - 1);
                return;
            }
            men[1].Point(DangerPlace(), "There they are! Shut the gate! To the gate!", 0.95f);
            if (first && !CastleLife.Raided) AdventureScreen.Tell("The guards run to the gate. Stay up here with your bow, or go down to them");
        }

        int falseAlarms;

        int thrown;
        Vector3[] flights;
        float[] until;

        void Throw(float now)
        {
            if (torches.Length == 0) return;
            int i = thrown = (thrown + 1) % torches.Length;
            torches[i].transform.position = eye.transform.position + eye.transform.forward * 0.7f;
            torches[i].SetActive(true);
            flights[i] = eye.transform.forward * 10.5f + Vector3.up * 2.4f;
            until[i] = now + TorchBurns;
            Sounds.Play(Noise.FireUp, 0.5f);
            Sounds.Play(Noise.Swing, 0.7f);
        }

        void Fires(float now, float dt)
        {
            if (fire.enabled) fire.intensity = 7 * (0.8f + 0.35f * Mathf.PerlinNoise(now * 4.5f, 11));
            bool burns = now < beaconUntil;
            if (beaconFlames.activeSelf != burns) { beaconFlames.SetActive(burns); beacon.enabled = burns; beaconGlow.place = beaconFlames.transform.GetChild(0).position + Vector3.up; if (burns) NightLights.Far.Add(beaconGlow); else NightLights.Far.Remove(beaconGlow); }
            if (burns) beaconGlow.bright = beacon.intensity / 260;
            if (burns) beacon.intensity = 95 * Mathf.Clamp01((beaconUntil - now) / 6) * Mathf.Clamp01((now - beaconUntil + BeaconBurns) / 2) * (0.86f + 0.25f * Mathf.PerlinNoise(now * 3, 31));
            for (int i = 0; i < torches.Length; i++)
            {
                if (until[i] == 0) continue;
                var one = torches[i].transform;
                if (now > until[i]) { until[i] = 0; torches[i].SetActive(false); continue; }
                if (flights[i] != Vector3.zero)
                {
                    Vector3 step = flights[i] * dt;
                    flights[i] += Vector3.down * (9.8f * dt);
                    one.Rotate(300 * dt, 90 * dt, 0);
                    if (Physics.Raycast(one.position, step.normalized, out var hit, step.magnitude + 0.05f, ~(1 << 2), QueryTriggerInteraction.Ignore) && hit.transform != player)
                    {
                        one.position = hit.point + hit.normal * 0.12f;
                        if (hit.normal.y > 0.5f)
                        {
                            flights[i] = Vector3.zero;
                            one.rotation = Quaternion.LookRotation(Vector3.Cross(hit.normal, transform.right), hit.normal);
                            Sounds.Play(Noise.TwigSnap, one.position);
                            TorchFell?.Invoke(one.position);
                        }
                        else flights[i] = Vector3.Reflect(flights[i], hit.normal) * 0.25f;
                    }
                    else one.position += step;
                    if (one.position.y < transform.position.y - 40) until[i] = 0.001f;
                }
                if (torches[i].TryGetComponent<Light>(out var glow)) glow.intensity = 13 * Mathf.Clamp01((until[i] - now) / 9) * (0.8f + 0.35f * Mathf.PerlinNoise(now * 6, i * 9));
            }
        }

        // ---- The spyglass

        GameObject sword, arms;
        float lookBefore;

        void Raise(bool on)
        {
            if (glass == on) return;
            glass = on;
            if (sword == null && eye.transform.Find("Sword") is Transform s) sword = s.gameObject;
            if (arms == null && eye.transform.Find("Arsenal") is Transform a) arms = a.gameObject;
            if (on) { wide = eye.fieldOfView; lookBefore = movement.lookSpeed; movement.lookSpeed = lookBefore * 0.3f; sharp = 0; }
            else { movement.lookSpeed = lookBefore; eye.fieldOfView = wide; }
            if (sword != null) sword.SetActive(!on);
            if (arms != null) arms.SetActive(!on);
            movement.seated = on;
            body.enabled = !on;
            Sounds.Play(Noise.Release, 0.4f);
            ShowGlass(on);
        }

        void Glass(float now, float dt)
        {
            movement.OnDeck(0, dt);
            Prompts.Offer(leaveGlass, -1, 5);
            sharp = Mathf.MoveTowards(sharp, 1, dt * 1.6f);
            eye.fieldOfView = Mathf.Lerp(wide, GlassView, Mathf.SmoothStep(0, 1, sharp));
            Name(now, dt);
            bool goes = Controls.Move.sqrMagnitude > 0.3f;
            if (sharp >= 0.5f && (Controls.Down(Act.Use) || Controls.Down(Act.Jump) || goes) || Journey.Over || Story.Plays) Raise(false);
        }
    }
}
