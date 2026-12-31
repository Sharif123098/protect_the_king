using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using ProtectTheKing;

/// How a lamp burns.
public enum LampHabit : byte { Steady, Breathing, Nervous, Gusty, Dying, Strobe, Ghost }

/// Keeps lamps cheap: only the ones near the camera are on. Each burns in its own way and at its own pace, and gusts of wind put some out for a while.
/// Also draws the glow each lamp throws into the fog, which can be seen a little further than the lamp's own light.
[ExecuteAlways]
public class NightLights : MonoBehaviour
{
    const int MostGlows = 64;
    const float FadeIn = 9; // metres over which a far lamp comes on

    [SerializeField] Light[] lights = new Light[0];
    [SerializeField] LampHabit[] habits = new LampHabit[0];
    [Tooltip("How fast each lamp flickers, 1 = normal")]
    [SerializeField] float[] paces = new float[0];
    [SerializeField] float range = 55;
    [SerializeField] Material glow;
    [SerializeField] Mesh card;
    [SerializeField] float glowRange = 85, glowSize = 0.55f, glowStrength = 0.17f;
    [Tooltip("Makes all lamps stronger, in the game only")]
    [SerializeField] float boost = 1;

    struct Gust { public Vector3 place; public float reach, start, end; }
    static readonly List<Gust> gusts = new List<Gust>();

    public static NightLights Instance { get; private set; }
    /// The most lamps that shine at once; a phone manages fewer. The far ones fade out first, their glow in the fog stays.
    public static int Most { get; set; } = 64;
    readonly float[] nearest = new float[65];
    float cut = 999;
    /// Fires, eyes and lanterns far out, which only glow. Whoever adds one takes it away again.
    public sealed class FarGlow { public Vector3 place; public float radius, bright; public Color colour; }
    public static readonly List<FarGlow> Far = new List<FarGlow>();
    /// From the watchtower glows are seen further.
    float GlowRange => glowRange * (1 + 0.8f * Mathf.Clamp01(FogWeather.Lookout));
    /// The mood of the night makes all lamps a little stronger or weaker.
    public static float Mood { get; set; } = 1;

    /// Something passes that light cannot bear: lamps, torches and lanterns around a place die down for some seconds, then come back.
    public static void Snuff(Vector3 place, float reach, float seconds)
    {
        if (gusts.Count > 6) gusts.RemoveAt(0);
        gusts.Add(new Gust { place = place, reach = reach, start = Time.time, end = Time.time + seconds });
    }

    /// Somebody lights them again.
    public static void Relight(Vector3 place, float within)
    {
        for (int i = 0; i < gusts.Count; i++) { var g = gusts[i]; if ((g.place - place).sqrMagnitude > within * within) continue; g.end = Mathf.Min(g.end, Time.time + 1.5f); gusts[i] = g; }
    }

    /// How much of a light at a place is left, from 0.04 to 1.
    public static float Left(Vector3 place)
    {
        float left = Realms.Torches, now = Time.time;
        foreach (var g in gusts)
        {
            if (now > g.end || now < g.start) continue;
            float near = 1 - Mathf.InverseLerp(g.reach * 0.6f, g.reach, Vector3.Distance(place, g.place));
            float dark = Mathf.Min(Mathf.Clamp01((now - g.start) / 0.7f), Mathf.Clamp01((g.end - now) / 1.6f));
            float flutter = dark < 1 ? 0.35f * Mathf.PerlinNoise(now * 14, place.x) : 0;
            left = Mathf.Min(left, 1 - near * Mathf.Clamp01(dark - flutter) * 0.96f);
        }
        return left;
    }

    /// A lamp stands so near to a place, seen from above.
    public static bool Beside(Vector3 place, float within) { if (Instance != null && Instance.places != null) foreach (var one in Instance.places) if (Mathf.Abs(one.y - place.y) < 6 && new Vector2(one.x - place.x, one.z - place.z).sqrMagnitude < within * within) return true; return false; }

    /// The nearest lamp to a place that burns just now, seen from above.
    public static bool Nearest(Vector3 place, float within, out Vector3 lamp)
    {
        lamp = default;
        if (Instance == null || Instance.places == null) return false;
        float least = within * within;
        foreach (int i in Instance.near)
        {
            Vector3 off = Instance.places[i] - place;
            float d = off.x * off.x + off.z * off.z;
            if (d >= least || Mathf.Abs(off.y) > 5 || Instance.shine[i] < 0.3f) continue;
            least = d;
            lamp = Instance.places[i];
        }
        return least < within * within;
    }

    readonly Matrix4x4[] matrices = new Matrix4x4[MostGlows];
    readonly List<int> near = new List<int>(128);
    float[] strength, reach, shine, alight; // shine: how brightly it burns now; alight: 0 while the wind has put it out
    Color[] colours;
    Vector3[] places;
    Transform view;
    float nextLook;

    public void Assign(Light[] all, LampHabit[] habits, float[] paces, Material glowMaterial, Mesh glowCard)
    {
        lights = all;
        this.habits = habits;
        this.paces = paces;
        glow = glowMaterial;
        card = glowCard;
        Remember();
    }

    void Remember()
    {
        int n = lights.Length;
        strength = new float[n];
        reach = new float[n];
        shine = new float[n];
        alight = new float[n];
        colours = new Color[n];
        places = new Vector3[n];
        for (int i = 0; i < n; i++)
        {
            shine[i] = alight[i] = 1;
            if (lights[i] == null) continue;
            strength[i] = lights[i].intensity * (Application.isPlaying ? boost : 1);
            reach[i] = lights[i].range;
            places[i] = lights[i].transform.position;
            if (Application.isPlaying && Realms.At(places[i], out float away) is Realm realm)
            {
                // In a realm the lamps burn in its colour, weaker, or not at all.
                float grip = realm.Grip(away);
                strength[i] *= Mathf.Lerp(1, realm.Lamps, grip);
                lights[i].color = Color.Lerp(lights[i].color, realm.LampColour, realm.LampShare * grip);
            }
            colours[i] = Halo(lights[i].color);
        }
        nextLook = 0;
    }

    /// Fog drinks the pale part of a light: its glow is deeper in colour than what it shines on.
    static Color Halo(Color c) => new Color(Mathf.Pow(c.r, 1.9f), Mathf.Pow(c.g, 1.9f), Mathf.Pow(c.b, 1.9f));

    void OnEnable()
    {
        Instance = this;
        Remember();
        RenderPipelineManager.beginCameraRendering += DrawGlows;
    }

    /// How strongly a carried light glows in the fog, and how wide.
    public static float GlowOf(Light light) => Mathf.Sqrt(light.intensity);

    void OnDisable()
    {
        RenderPipelineManager.beginCameraRendering -= DrawGlows;
        if (Instance == this) Instance = null;
    }

    void Start()
    {
        if (!Application.isPlaying) return;
        gusts.Clear();
        Mood = 1;
        Look();
    }

    void Update()
    {
        if (!Application.isPlaying) return;
        if (Time.time >= nextLook) Look();
        if (view == null) return;
        var eye = view.position;
        float far = LightRange;
        foreach (int i in near)
        {
            if (lights[i] == null) continue;
            shine[i] = Burn(i) * Left(places[i]) * Mood;
            if (!lights[i].enabled) continue;
            float away = Vector3.Distance(places[i], eye), edge = Mathf.Clamp01((far + 2 - away) / FadeIn); // comes on softly, far away in the fog
            edge *= Mathf.Lerp(0.12f, 1, Mathf.InverseLerp(0.4f, 2.2f, away)); // whoever stands with his nose at a lamp post is not blinded by it
            lights[i].intensity = strength[i] * shine[i] * edge;
        }
    }

    /// Lamps the fog hides anyway need not shine.
    float LightRange => Mathf.Min(Mathf.Min(range, FogWeather.VisibleDistance + 16), cut);

    /// Finds the lamps around the camera, a few times a second.
    void Look()
    {
        if (view == null)
        {
            if (Camera.main == null) return;
            view = Camera.main.transform;
        }
        nextLook = Time.time + 0.2f;
        near.Clear();
        var eye = view.position;
        Cut(eye);
        float on = LightRange + 2;
        for (int i = 0; i < lights.Length; i++)
        {
            if (lights[i] == null || !lights[i].gameObject.activeInHierarchy) continue; // some are lit only later
            float away = (places[i] - eye).sqrMagnitude;
            bool wanted = away < on * on && strength[i] > 0.05f;
            if (lights[i].enabled != wanted)
            {
                if (wanted) lights[i].intensity = 0;
                lights[i].enabled = wanted;
            }
            if (away < GlowRange * GlowRange) near.Add(i);
        }
    }

    /// How far lamps may shine so that no more than Most of them do. Changes slowly, so that none goes out suddenly.
    void Cut(Vector3 eye)
    {
        int found = 0, most = Mathf.Min(Most, 64);
        float widest = range * range;
        for (int i = 0; i < places.Length; i++)
        {
            float away = (places[i] - eye).sqrMagnitude;
            if (strength[i] <= 0.05f || away > widest || found > most && away >= nearest[most]) continue;
            int at = found <= most ? found++ : most;
            for (; at > 0 && nearest[at - 1] > away; at--) nearest[at] = nearest[at - 1];
            nearest[at] = away;
        }
        float to = found > most ? Mathf.Sqrt(nearest[most]) - 2 : range;
        cut = cut > 900 ? to : Mathf.MoveTowards(cut, to, to < cut ? 2.5f : 1);
    }

    static float Wave(float a, float b) => Mathf.PerlinNoise(a, b);
    static float Step(float from, float to, float value) => Mathf.SmoothStep(0, 1, Mathf.InverseLerp(from, to, value));

    /// How brightly a lamp burns at this moment, from 0 to about 1.1.
    float Burn(int i)
    {
        var habit = i < habits.Length ? habits[i] : LampHabit.Gusty;
        float seed = i * 7.31f, own = i * 0.6180339f % 1, t = Time.time * (i < paces.Length ? paces[i] : 1) + own * 400, light;
        switch (habit)
        {
            case LampHabit.Steady: light = 0.93f + 0.12f * Wave(t * 1.2f, seed); break;
            case LampHabit.Breathing: light = 0.76f + 0.24f * Mathf.Sin(t * 0.85f + Wave(t * 0.2f, seed) * 4) + 0.08f * Wave(t * 3, seed); break;
            case LampHabit.Nervous: light = 0.55f + 0.62f * Wave(t * 7.5f, seed); break;
            case LampHabit.Ghost: light = 0.62f + 0.3f * Mathf.Sin(t * 0.5f + seed) + 0.25f * Wave(t * 1.7f, seed); break;
            case LampHabit.Dying:
            {
                // Burns badly, and every so often goes dark for a while. Sputters before and after.
                float off = Wave(t * 0.17f, seed + 90);
                light = 0.6f + 0.5f * Wave(t * 5, seed);
                if (off > 0.5f) light *= Mathf.Lerp(1, 0.5f + 0.5f * Wave(t * 6, seed), Step(0.5f, 0.56f, off)) * (1 - 0.97f * Step(0.57f, 0.61f, off));
                break;
            }
            case LampHabit.Strobe:
            {
                // Quiet for a long time, then a short fit.
                float fit = Step(0.62f, 0.66f, Wave(t * 0.23f, seed + 40));
                light = 0.95f - 0.4f * fit * Step(0.35f, 0.65f, Wave(t * 4, seed)); // gentle: a lamp close by lights half the screen, and that must not flash
                break;
            }
            default: light = 0.78f + 0.34f * Wave(t * 3, seed); break;
        }
        float wind = FogWeather.Gust;
        if (habit == LampHabit.Ghost) return light; // no wind touches these
        if (wind > 0.02f) light *= 1 - wind * (habit == LampHabit.Gusty ? 0.75f : 0.45f) * Wave(Time.time * 11, seed);
        bool blownOut = wind > 0.55f + own * (habit == LampHabit.Gusty || habit == LampHabit.Dying ? 1.1f : 2.2f);
        alight[i] = Mathf.MoveTowards(alight[i], blownOut ? 0.02f : 1, Time.deltaTime * (blownOut ? 3 : 0.45f));
        return light * alight[i];
    }

    /// Adds what the lamps and torches around a patch of mist give it: a colour that fades with distance.
    public void Warm(Vector3 place, float radius, ref Color sum)
    {
        if (places == null) return;
        bool playing = Application.isPlaying;
        for (int k = 0, all = playing ? near.Count : places.Length; k < all; k++)
        {
            int i = playing ? near[k] : k;
            float share = Share(places[i] - place, reach[i] * 0.8f + radius);
            if (share > 0) sum += colours[i] * (share * Mathf.Sqrt(strength[i]) * (playing ? shine[i] : 1));
        }
        foreach (var carried in CarriedLight.All)
        {
            float share = Share(carried.Place - place, carried.Light.range * 0.8f + radius);
            if (share > 0 && carried.Light.enabled) sum += Halo(carried.Light.color) * (share * GlowOf(carried.Light));
        }
    }

    static float Share(Vector3 way, float far)
    {
        float left = 1 - way.sqrMagnitude / (far * far);
        return left <= 0 ? 0 : left * left;
    }

    void DrawGlows(ScriptableRenderContext context, Camera camera)
    {
        if (glow == null || card == null || places == null || camera.cameraType == CameraType.Preview || camera.cameraType == CameraType.Reflection) return;
        var eye = camera.transform.position;
        int count = 0;
        float thick = 0.0126f + 0.42f * RenderSettings.fogDensity; // as in LampGlow.shader
        bool playing = Application.isPlaying;
        for (int k = 0, all = playing ? near.Count : places.Length; k < all && count < MostGlows; k++)
        {
            int i = playing ? near[k] : k;
            float away = (places[i] - eye).sqrMagnitude;
            if (away > GlowRange * GlowRange || strength[i] <= 0) continue;
            away = Mathf.Sqrt(away);
            float edge = 1 - Mathf.InverseLerp(GlowRange * 0.8f, GlowRange, away); // No popping in.
            float bright = Mathf.Sqrt(strength[i]) * glowStrength * edge * (playing ? shine[i] : 1);
            if (bright * Mathf.Exp(-away * thick) > 0.004f) Glow(ref matrices[count++], places[i], reach[i] * glowSize, bright, colours[i]);
        }
        foreach (var carried in CarriedLight.All)
        {
            if (count == MostGlows) break;
            Glow(ref matrices[count++], carried.Place, carried.Light.range * glowSize * 0.75f, GlowOf(carried.Light) * glowStrength * 0.75f * carried.Edge(eye, GlowRange), Halo(carried.Light.color));
        }
        foreach (var one in Far)
        {
            if (count == MostGlows) break;
            Glow(ref matrices[count++], one.place, one.radius, one.bright, one.colour);
        }
        if (count == 0) return;
        var settings = new RenderParams(glow)
        {
            layer = gameObject.layer,
            camera = camera,
            shadowCastingMode = ShadowCastingMode.Off,
            receiveShadows = false,
            worldBounds = new Bounds(eye, Vector3.one * GlowRange * 2.5f)
        };
        Graphics.RenderMeshInstanced(settings, card, 0, matrices, count);
    }

    /// The matrix carries everything the shader needs: x of the first column = radius, y of the second = strength, the third = colour.
    static void Glow(ref Matrix4x4 m, Vector3 place, float radius, float bright, Color colour)
    {
        m = Matrix4x4.identity;
        m.m00 = radius;
        m.m11 = Mathf.Max(0.0001f, bright);
        m.m02 = colour.r;
        m.m12 = colour.g;
        m.m22 = colour.b;
        m.m03 = place.x;
        m.m13 = place.y;
        m.m23 = place.z;
    }
}
