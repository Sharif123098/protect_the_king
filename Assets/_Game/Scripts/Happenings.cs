using UnityEngine;
using UnityEngine.Rendering;
using Random = UnityEngine.Random;

namespace ProtectTheKing
{
    /// Things that happen on the way besides the attacks, in another order in every game: crows fly up, a ghost light wanders beside the road,
    /// the lamps ahead go out, somebody's lost pack lies there, or the cart gets stuck.
    public sealed class Happenings : MonoBehaviour
    {
        enum What { Crows, Wisp, Darkness, Pack, Stuck }

        const int Kinds = 5, Flock = 16;
        const float CrowTime = 5.5f, WispNear = 7, PackNear = 2.1f;

        public static Happenings Instance { get; private set; }

        [SerializeField] Mesh crow, pack, glow;
        [SerializeField] Material body, shine;

        readonly Vector3[] crowAt = new Vector3[Flock], crowSpeed = new Vector3[Flock];
        readonly float[] crowBeat = new float[Flock];
        float next, crowsUntil, wispUntil, wispFade, wispSeed;
        What last = What.Stuck, lastButOne = What.Stuck;
        Vector3 wisp, packAt;
        Quaternion packWay;
        bool packLies;
        Light wispLight;
        Color wispColour;
        Transform player;
        MaterialPropertyBlock tint;
        static readonly int colourId = Shader.PropertyToID("_Color");
        static readonly Color[] wispColours = { new Color(0.35f, 0.8f, 1), new Color(0.45f, 1, 0.55f), new Color(0.75f, 0.5f, 1), new Color(1, 0.45f, 0.35f) };

        /// Makes the meshes; the builder saves them with those of the figures.
        public void Build(Material[] palette, Mesh disc)
        {
            body = palette[0];
            shine = palette[1];
            glow = disc;
            (TryGetComponent<Adventures>(out var adventures) ? adventures : gameObject.AddComponent<Adventures>()).Build(palette, disc);
            var s = new Shape(true) { Group = 1 };
            s.At(new Vector3(0, 1, 0));
            s.Rod(new Vector3(0, 0, -0.16f), new Vector3(0, 0, 0.02f), 0.012f, 0.045f, Ink.Night, 5);
            s.Rod(new Vector3(0, 0, 0.02f), new Vector3(0, 0.005f, 0.2f), 0.045f, 0.006f, Ink.Night, 5);
            for (int side = -1; side <= 1; side += 2)
                foreach (float up in new[] { 1f, -1f })
                {
                    s.Facet(new Vector3(0, up, 0), Ink.Night, 0, new Vector3(0, 0, 0.07f), new Vector3(0, 0, -0.08f), new Vector3(side * 0.22f, 0.12f, -0.1f), new Vector3(side * 0.22f, 0.12f, 0.09f));
                    s.Facet(new Vector3(0, up, 0), Ink.Night, 0, new Vector3(side * 0.22f, 0.12f, 0.09f), new Vector3(side * 0.22f, 0.12f, -0.1f), new Vector3(side * 0.45f, 0.3f, -0.13f));
                }
            crow = Down(s.Finish("Crow", null), 1);

            s = new Shape(true) { Group = 1 };
            s.At(new Vector3(0, 0.5f, 0));
            s.Ball(new Vector3(0, 0.13f, 0), new Vector3(0.2f, 0.17f, 0.14f), Ink.Leather, -90, 9, 6);
            s.Box(new Vector3(0, 0.2f, 0.09f), new Vector3(0.3f, 0.13f, 0.08f), Ink.Hide, Quaternion.Euler(-24, 0, 0), 0.05f);
            s.Rod(new Vector3(-0.21f, 0.29f, -0.02f), new Vector3(0.21f, 0.29f, -0.02f), 0.06f, 0.06f, Ink.Cloth, 8);
            s.Rod(new Vector3(0.28f, 0.05f, -0.2f), new Vector3(0.36f, 0.09f, 0.26f), 0.045f, 0.055f, Ink.Leather, 8);
            for (int i = 0; i < 5; i++) { var foot = new Vector3(0.355f + (i % 3 - 1) * 0.022f, 0.09f + i / 3 * 0.025f, 0.24f); s.Rod(foot, foot + new Vector3(0.03f, 0.015f, 0.2f), 0.005f, 0.005f, Ink.Wood, 4); s.Box(foot + new Vector3(0.026f, 0.013f, 0.17f), new Vector3(0.03f, 0.004f, 0.07f), i % 2 == 0 ? Ink.Pale : Ink.Crimson, Quaternion.Euler(0, 8, i * 50)); }
            s.Rod(new Vector3(-0.3f, 0.02f, 0.1f), new Vector3(-0.3f, 0.16f, 0.1f), 0.05f, 0.05f, Ink.Umber, 8);
            s.Ball(new Vector3(-0.3f, 0.2f, 0.1f), new Vector3(0.02f, 0.045f, 0.02f), Ink.EmberGlow, -90, 6, 4, 0.3f);
            pack = Down(s.Finish("Lost Pack", null), 0.5f);
            Figure.Meshes[crow.name] = crow;
            Figure.Meshes[pack.name] = pack;
        }

        internal static Mesh Down(Mesh mesh, float by)
        {
            var spots = mesh.vertices;
            for (int i = 0; i < spots.Length; i++) spots[i].y -= by;
            mesh.vertices = spots;
            mesh.RecalculateBounds();
            return mesh;
        }

        void Awake()
        {
            Instance = this;
            tint = new MaterialPropertyBlock();
            if (!TryGetComponent<Adventures>(out _)) gameObject.AddComponent<Adventures>();
            next = Time.time + Random.Range(30f, 60f);
            wispLight = new GameObject("Ghost Light").AddComponent<Light>();
            wispLight.transform.SetParent(transform, false);
            wispLight.type = LightType.Point;
            wispLight.shadows = LightShadows.None;
            wispLight.range = 9;
            wispLight.enabled = false;
        }

        void OnDestroy() { if (Instance == this) Instance = null; }

        void Update()
        {
            float now = Time.time;
            var king = King.Instance;
            if (king == null || RoyalPath.Instance == null || Journey.Over) return;
            if (player == null) { var found = GameObject.FindWithTag("Player"); if (found == null) return; player = found.transform; }
            if (now >= next)
            {
                bool calm = Campaign.Travels && !Guard.Alarmed && king.State == KingState.Walking && (Ambushes.Instance == null || !Ambushes.Instance.Fighting) && !Adventures.Busy && !Choices.Open;
                next = now + (calm ? Random.Range(55f, 130f) : 6);
                if (calm) Begin(king);
            }
            if (now < crowsUntil) FlyCrows(now);
            if (now < wispUntil || wispFade > 0) Wander(now);
            if (packLies) LiePack(king);
        }

        void Begin(King king)
        {
            What what;
            do what = (What)Random.Range(0, Kinds); while (what == last || what == lastButOne);
            if (!Begin(what, king)) { next = Time.time + 5; return; }
            lastButOne = last;
            last = what;
        }

        /// By name, for tests.
        public bool Begin(string what) => King.Instance != null && (System.Enum.TryParse(what, out What it) ? Begin(it, King.Instance) : Adventures.Instance != null && Adventures.Instance.Begin(what));

        bool Begin(What what, King king)
        {
            float now = Time.time;
            switch (what)
            {
                case What.Crows:
                    var tree = Beside(king, Random.Range(5, 10), Random.Range(6f, 12f)) + Vector3.up * Random.Range(1f, 5f);
                    Vector3 off = Walker.Flat(king.Position - tree).normalized;
                    for (int i = 0; i < Flock; i++)
                    {
                        crowAt[i] = tree + Vector3.Scale(Random.insideUnitSphere, new Vector3(2.5f, 1.5f, 2.5f));
                        crowSpeed[i] = Quaternion.Euler(0, Random.Range(-55f, 55f), 0) * off * Random.Range(3f, 7f) + Vector3.up * Random.Range(2f, 4.5f);
                        crowBeat[i] = Random.Range(17f, 26f);
                    }
                    crowsUntil = now + CrowTime;
                    Sounds.Play(Noise.Rustle, tree, 2.4f);
                    Sounds.Play(Noise.FarCall, tree + Vector3.up * 3, 1.2f);
                    Startle(tree);
                    return true;
                case What.Wisp:
                    wisp = Beside(king, Random.Range(6, 13), Random.Range(9f, 15f)) + Vector3.up * 1.4f;
                    wispColour = wispColours[Random.Range(0, wispColours.Length)];
                    wispUntil = now + Random.Range(16f, 34f);
                    wispSeed = Random.value * 100;
                    return true;
                case What.Darkness:
                    var ahead = RoyalPath.Instance[king.PathIndex + Random.Range(6, 12)];
                    NightLights.Snuff(ahead, Random.Range(26f, 48f), Random.Range(7f, 16f));
                    Sounds.Play(Noise.LightsDie, ahead + Vector3.up * 3, 2.5f);
                    CommandScreen.Say("The lamps go out!");
                    Startle(ahead);
                    return true;
                case What.Pack:
                    packAt = Beside(king, Random.Range(9, 16), Random.Range(3.6f, 7f));
                    packWay = Quaternion.Euler(0, Random.Range(0f, 360f), 0);
                    return packLies = true;
                default:
                    if (Cart.Instance == null || !Cart.Instance.Stick()) return false;
                    CommandScreen.Say("The carriage is stuck!");
                    return true;
            }
        }

        /// A place on the ground beside the road, so many points before the king.
        static Vector3 Beside(King king, int points, float aside)
        {
            var path = RoyalPath.Instance;
            int at = king.PathIndex + points;
            Vector3 way = path.Direction(at), place = path[at] + new Vector3(way.z, 0, -way.x) * (Random.value < 0.5f ? aside : -aside);
            if (Physics.Raycast(place + Vector3.up * 12, Vector3.down, out var hit, 30, ~(1 << 2), QueryTriggerInteraction.Ignore)) place.y = hit.point.y;
            return place;
        }

        static void Startle(Vector3 place)
        {
            foreach (var guard in Guard.All)
                if ((guard.Position - place).sqrMagnitude < 900 && Random.value < 0.7f) guard.Startled(place, Random.Range(1f, 2.6f));
        }

        void FlyCrows(float now)
        {
            float dt = Time.deltaTime;
            var look = new RenderParams(body) { shadowCastingMode = ShadowCastingMode.Off, receiveShadows = false };
            for (int i = 0; i < Flock; i++)
            {
                crowSpeed[i] += new Vector3(Mathf.Sin(now * 2.3f + i) * 3, 0.8f, Mathf.Cos(now * 1.9f + i * 2) * 3) * dt;
                crowAt[i] += crowSpeed[i] * dt;
                float wing = Mathf.Sin(now * crowBeat[i] + i);
                Graphics.RenderMesh(look, crow, 0, Matrix4x4.TRS(crowAt[i], Quaternion.LookRotation(crowSpeed[i]), new Vector3(1.15f - 0.25f * Mathf.Abs(wing), wing + 0.02f, 1.15f)));
            }
        }

        /// Drifts along beside the escort, and goes out when somebody comes to look.
        void Wander(float now)
        {
            float dt = Time.deltaTime;
            Vector3 off = Walker.Flat(player.position - wisp);
            if (now < wispUntil && off.sqrMagnitude < WispNear * WispNear) { wispUntil = now; Sounds.Play(Noise.Whisper, wisp, 1); }
            wispFade = Mathf.MoveTowards(wispFade, now < wispUntil ? 1 : 0, dt * (now < wispUntil ? 0.5f : 2.2f));
            wispLight.enabled = wispFade > 0;
            if (wispFade <= 0) return;
            float t = now * 0.35f + wispSeed;
            Vector3 drift = new Vector3(Mathf.PerlinNoise(t, 1) - 0.5f, 0, Mathf.PerlinNoise(1, t) - 0.5f) * 3.4f;
            if (off.sqrMagnitude > 24 * 24) drift += off.normalized * 1.6f; // it does not like to be left alone
            wisp += drift * dt;
            Vector3 at = wisp + Vector3.up * (0.35f * Mathf.Sin(now * 1.3f + wispSeed));
            float flicker = wispFade * (0.75f + 0.25f * Mathf.Sin(now * 7.3f) * Mathf.Sin(now * 3.1f));
            wispLight.transform.position = at;
            wispLight.color = wispColour;
            wispLight.intensity = 5 * flicker;
            var eye = Camera.main;
            if (eye == null) return;
            for (int i = 0; i < 2; i++)
            {
                var colour = Color.Lerp(wispColour, Color.white, i * 0.7f);
                colour.a = flicker * (i == 0 ? 0.3f : 0.95f);
                tint.SetColor(colourId, colour);
                Graphics.RenderMesh(new RenderParams(shine) { matProps = tint, shadowCastingMode = ShadowCastingMode.Off }, glow, 0, Matrix4x4.TRS(at, eye.transform.rotation, Vector3.one * (i == 0 ? 0.75f : 0.14f)));
            }
        }

        /// Arrows and powder of somebody who did not get further. The commander picks it up as he walks over it.
        void LiePack(King king)
        {
            Graphics.RenderMesh(new RenderParams(body) { shadowCastingMode = ShadowCastingMode.Off, receiveShadows = false }, pack, 0, Matrix4x4.TRS(packAt, packWay, Vector3.one));
            Vector3 off = Walker.Flat(player.position - packAt);
            if (off.sqrMagnitude < PackNear * PackNear)
            {
                packLies = false;
                if (Arsenal.Instance != null) Arsenal.Instance.Give(8, 3);
                Renown.Earn(8, "Found a lost pack");
                if (Commander.Instance != null && Commander.Instance.TryGetComponent<Life>(out var life) && life.Standing) life.Heal(life.Full * 0.3f);
                Sounds.Play(Noise.HelpUp, 0.8f);
                CommandScreen.Say("A lost pack: arrows, powder and bandages");
            }
            else if (Walker.Flat(king.Position - packAt).sqrMagnitude > 60 * 60) packLies = false;
        }
    }
}
