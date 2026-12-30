using System.Collections.Generic;
using UnityEngine;

namespace ProtectTheKing
{
    public enum RealmKind { Fire, Mushrooms, Crystal, BlindFog, Blackwood }

    /// A stretch of road that is another world: its own light, fog, trees and air.
    public sealed class Realm
    {
        public RealmKind Kind;
        /// What the commander thinks when he comes in.
        public string Greeting;
        /// Where on the map it begins and ends, both beside the Forest road.
        public Vector2 From, To;

        /// The colours of the air and of the light from above, from the side and from below, as they are painted.
        public Color Fog, Sky, Side, Ground, Moon;
        /// Moonlight, stars, size of the moon's disc.
        public float Light, Stars, Disc;
        /// How thick the fog is: one sees about 37 m divided by this.
        public float Thick = 1;
        /// What is left of the lamps beside the road (0: none burns), their colour, and how much of it they take on.
        public float Lamps = 1, LampShare;
        public Color LampColour = Color.white;
        /// What is left of every light, torches and lanterns too: below 1 the dark eats them.
        public float Torches = 1;
        /// Colours the ground; its alpha says how much.
        public Color Soil;
        /// Other things stand here instead of trees and bushes.
        public bool Changes;
        /// A roof of rock lies over it: no sky, no lightning, no surge of fog.
        public bool Roofed;
        /// What floats in the air: its colour (above 1 it glows), size in metres, how fast it rises, how many of 140.
        public Color Motes;
        public float MoteSize, MoteRise, MoteShare;

        /// The points of the road that lie in it.
        internal Vector3[] Line;
        internal Bounds Around;

        /// Metres to its stretch of road, seen from above.
        internal float Away(Vector3 place)
        {
            float best = float.MaxValue;
            foreach (var p in Line) { float dx = p.x - place.x, dz = p.z - place.z, d = dx * dx + dz * dz; if (d < best) best = d; }
            return Mathf.Sqrt(best);
        }
    }

    /// Knows which realm the eye is in. NightMoods, FogWeather and NightLights ask here, ForestRenderer hands over the trees that turn into something else, RealmPainter draws them.
    /// Nothing is stored in the scene: the trunks, the ground and the walkable ground stay as they were built, so a realm can be moved or changed here alone.
    [DefaultExecutionOrder(-60)]
    public sealed class Realms : MonoBehaviour
    {
        /// Metres from its road over which a realm takes over.
        const float Whole = 9, Edge = 42;
        /// The same for its trees: up to the first all of them, up to the second fewer and fewer.
        internal const float AllTrees = 30, SomeTrees = 58;

        static Color C(float r, float g, float b, float a = 1) => new Color(r, g, b, a);

        // On the way out of the castle they come in this order; between them lies the old jungle.
        static readonly Realm[] book =
        {
            new Realm
            {
                Kind = RealmKind.Fire, Greeting = "The ground is warm. It breathes.", From = new Vector2(1445, 1428), To = new Vector2(1585, 1412),
                Fog = C(0.135f, 0.040f, 0.016f), Sky = C(0.085f, 0.030f, 0.020f), Side = C(0.165f, 0.055f, 0.022f), Ground = C(0.300f, 0.085f, 0.028f), Moon = C(1, 0.32f, 0.14f), Light = 0.16f, Stars = 0.1f, Disc = 0,
                Thick = 1.05f, Lamps = 0.8f, LampColour = C(1, 0.30f, 0.08f), LampShare = 0.85f, Soil = C(0.42f, 0.34f, 0.32f, 1), Changes = true,
                Motes = C(3.2f, 0.85f, 0.14f), MoteSize = 0.022f, MoteRise = 0.75f, MoteShare = 1
            },
            new Realm
            {
                Kind = RealmKind.Mushrooms, Greeting = "They light up when you come near.", From = new Vector2(1652, 1338), To = new Vector2(1602, 1228),
                Fog = C(0.018f, 0.074f, 0.080f), Sky = C(0.022f, 0.058f, 0.082f), Side = C(0.030f, 0.115f, 0.115f), Ground = C(0.050f, 0.190f, 0.165f), Moon = C(0.45f, 0.85f, 0.95f), Light = 0.12f, Stars = 0.5f, Disc = 0.7f,
                Thick = 1.15f, Lamps = 0.6f, LampColour = C(0.25f, 1, 0.80f), LampShare = 0.9f, Soil = C(0.55f, 0.85f, 0.80f, 1), Changes = true,
                Motes = C(0.35f, 1.9f, 1.45f), MoteSize = 0.026f, MoteRise = 0.10f, MoteShare = 1
            },
            new Realm
            {
                Kind = RealmKind.Crystal, Greeting = "Stone over your head. The walls are humming.", From = new Vector2(1468, 1190), To = new Vector2(1318, 1262),
                Fog = C(0.066f, 0.042f, 0.125f), Sky = C(0.075f, 0.055f, 0.155f), Side = C(0.065f, 0.085f, 0.185f), Ground = C(0.085f, 0.050f, 0.150f), Moon = C(0.6f, 0.5f, 1), Light = 0.05f, Stars = 0, Disc = 0,
                Thick = 0.92f, Lamps = 0.55f, LampColour = C(0.62f, 0.36f, 1), LampShare = 0.92f, Soil = C(0.60f, 0.56f, 0.80f, 1), Changes = true, Roofed = true,
                Motes = C(1.1f, 0.9f, 2.4f), MoteSize = 0.015f, MoteRise = -0.05f, MoteShare = 0.6f
            },
            new Realm
            {
                Kind = RealmKind.BlindFog, Greeting = "You cannot see your own horse. Stay close.", From = new Vector2(1236, 1236), To = new Vector2(1210, 1128),
                Fog = C(0.150f, 0.168f, 0.182f), Sky = C(0.135f, 0.150f, 0.165f), Side = C(0.105f, 0.118f, 0.130f), Ground = C(0.050f, 0.056f, 0.062f), Moon = C(0.7f, 0.8f, 0.9f), Light = 0.08f, Stars = 0, Disc = 0,
                Thick = 5.2f, Lamps = 0.45f, LampColour = C(0.72f, 0.86f, 1), LampShare = 0.7f, Soil = C(0.85f, 0.92f, 0.95f, 0.6f)
            },
            new Realm
            {
                Kind = RealmKind.Blackwood, Greeting = "No lamp has ever burned here for long.", From = new Vector2(1312, 1012), To = new Vector2(1322, 880),
                Fog = C(0.005f, 0.006f, 0.009f), Sky = C(0.011f, 0.013f, 0.018f), Side = C(0.008f, 0.009f, 0.013f), Ground = C(0.004f, 0.004f, 0.006f), Moon = C(0.5f, 0.6f, 0.8f), Light = 0.012f, Stars = 0.12f, Disc = 0,
                Thick = 1.25f, Lamps = 0, Torches = 0.32f, Soil = C(0.6f, 0.62f, 0.7f, 0.7f)
            }
        };

        public static IReadOnlyList<Realm> All { get { Ready(); return book; } }
        static RoyalPath readyFor;

        /// The realm the eye is in or comes near to, and how much of it one sees: 0 to 1.
        public static Realm Here { get; private set; }
        public static float Share { get; private set; }
        /// The light has to be painted anew.
        internal static bool Changed { get; private set; }
        /// A place that swallows the light of crystals and mushrooms, and how far it reaches (0: none). Events move it.
        public static Vector3 DarkPlace;
        public static float DarkReach;
        /// Everything that glows by itself flares up: 1 is usual.
        public static float Flare = 1;
        internal static float Torches => Here == null ? 1 : Mathf.Lerp(1, Here.Torches, Share);

        static readonly int Soils = Shader.PropertyToID("_PtkRealmSoil"), Dark = Shader.PropertyToID("_PtkRealmDark"), Glow = Shader.PropertyToID("_PtkRealmGlow"), Roof = Shader.PropertyToID("_PtkRoof"), Blind = Shader.PropertyToID("_PtkBlind");

        float to, looksAt;
        bool first = true;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void NewGame() { readyFor = null; Quiet(); }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Watch() { UnityEngine.SceneManagement.SceneManager.sceneLoaded -= Loaded; UnityEngine.SceneManagement.SceneManager.sceneLoaded += Loaded; Loaded(default, default); }
        static void Loaded(UnityEngine.SceneManagement.Scene scene, UnityEngine.SceneManagement.LoadSceneMode mode)
        {
            if (!Ready() || FindFirstObjectByType<Realms>() != null) return;
            new GameObject("Realms", typeof(Realms), typeof(RealmPainter), typeof(RealmEvents));
        }

        static void Quiet()
        {
            Here = null; Share = 0; Changed = false; DarkReach = 0; Flare = 1;
            Shader.SetGlobalVector(Soils, Vector4.zero); Shader.SetGlobalVector(Dark, Vector4.zero); Shader.SetGlobalFloat(Glow, 1); Shader.SetGlobalFloat(Roof, 0); Shader.SetGlobalFloat(Blind, 0);
        }

        void OnDestroy() => Quiet();

        /// Finds the stretches on the Forest road, which comes first among the points of all roads. False: there is no such world, as in the menu.
        static bool Ready()
        {
            var path = RoyalPath.Instance;
            if (path == null) return false;
            if (path == readyFor) return true;
            var all = path.Everything;
            int end = 1;
            while (end < all.Length && Flat(all[end] - all[end - 1]) < 36) end++;
            if (end < 1500) return false; // a small test world
            foreach (var realm in book)
            {
                int a = Near(all, end, realm.From), b = Near(all, end, realm.To), low = Mathf.Min(a, b), many = Mathf.Abs(a - b) + 1;
                realm.Line = new Vector3[many];
                System.Array.Copy(all, low, realm.Line, 0, many);
                realm.Around = new Bounds(realm.Line[0], Vector3.zero);
                foreach (var p in realm.Line) realm.Around.Encapsulate(p);
                realm.Around.Expand(new Vector3(SomeTrees * 2, 1000, SomeTrees * 2));
            }
            readyFor = path;
            return true;
        }

        static float Flat(Vector3 v) => v.x * v.x + v.z * v.z;
        static int Near(Vector3[] all, int end, Vector2 to)
        {
            int best = 0;
            for (int i = 1; i < end; i++) if (Flat(all[i] - new Vector3(to.x, 0, to.y)) < Flat(all[best] - new Vector3(to.x, 0, to.y))) best = i;
            return best;
        }

        /// The realm around a place, and the metres to its road. Null: the old jungle.
        public static Realm At(Vector3 place, out float away)
        {
            away = float.MaxValue;
            if (!Ready()) return null;
            Realm found = null;
            foreach (var realm in book)
            {
                if (!realm.Around.Contains(new Vector3(place.x, realm.Around.center.y, place.z))) continue;
                float d = realm.Away(place);
                if (d < away) { away = d; found = realm; }
            }
            return found;
        }

        /// How much a realm has taken over so many metres from its road.
        public static float Grip(float away) => 1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(Whole, Edge, away));

        void Update()
        {
            var eye = Camera.main;
            Changed = false;
            if (eye == null) return;
            if (Time.time >= looksAt)
            {
                looksAt = Time.time + 0.12f;
                var realm = At(eye.transform.position, out float away);
                float share = realm == null ? 0 : Grip(away);
                if (share > 0 && realm != Here) { Here = realm; first = true; } // they never touch each other: here the share is still small
                to = share;
            }
            float before = Share;
            Share = first ? to : Mathf.MoveTowards(Share, to, Time.deltaTime * 0.6f);
            first = false;
            if (Share <= 0 && before > 0) Here = null;
            Changed = Share != before;
            if (Changed || Here != null)
            {
                Shader.SetGlobalVector(Soils, Here == null ? Vector4.zero : new Vector4(Here.Soil.r, Here.Soil.g, Here.Soil.b, Here.Soil.a * Share));
                Shader.SetGlobalFloat(Roof, Here != null && Here.Roofed ? Share : 0);
                Shader.SetGlobalFloat(Blind, Here != null && Here.Kind == RealmKind.BlindFog ? Share : 0);
                Shader.SetGlobalVector(Dark, new Vector4(DarkPlace.x, DarkPlace.y, DarkPlace.z, DarkReach));
                Shader.SetGlobalFloat(Glow, Flare);
            }
        }

        /// Where the realms lie on tonight's road, for tests.
        public static string Tell()
        {
            if (!Ready()) return "no realms";
            var words = new System.Text.StringBuilder("in " + (Here == null ? "the jungle" : Here.Kind + " " + Share.ToString("0.00")) + "; on this road of " + RoyalPath.Instance.Count + ":");
            foreach (var realm in book)
            {
                int first = RoyalPath.Instance.Nearest(realm.Line[0]), last = RoyalPath.Instance.Nearest(realm.Line[realm.Line.Length - 1]);
                bool on = Mathf.Sqrt(Flat(RoyalPath.Instance[first] - realm.Line[0])) < 4;
                words.Append(' ').Append(realm.Kind).Append(on ? " " + Mathf.Min(first, last) + "-" + Mathf.Max(first, last) : " not").Append(" (").Append(realm.Line.Length * 2).Append(" m)");
            }
            return words.ToString();
        }
    }
}
