using System.Collections.Generic;
using UnityEngine;

namespace ProtectTheKing
{
    public enum RealmKind { Fire, Mushrooms, Crystal, BlindFog, Blackwood, Graveyard, Swamp, Giants, Blossom, Dragons, Edge, Frozen, Sunken, Cathedral, Webs, War, Lanterns }

    /// A stretch of road that is another world: its own light, fog, trees and air.
    public sealed class Realm
    {
        public RealmKind Kind;
        /// What the commander thinks when he comes in.
        public string Greeting;
        /// What he thinks when it is the second one of its kind.
        internal string Again;
        /// Where on the map it is at home, both ends beside the same road. Only a visit goes there: on a journey each place lies elsewhere, see RealmPlaces.cs.
        public Vector2 From, Until;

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
        /// Lies upon the ground, as snow or petals or ash; its alpha says how much. The road is trodden, less of it lies there.
        public Color Cover;
        /// Other things stand here instead of trees and bushes.
        public bool Changes;
        /// What they are: Wide ones keep away from the road, Slim ones may stand close to it, Low ones stand where bushes were.
        internal Growth Wide, Slim;
        internal Growth[] Low;
        /// The nearest of these throw a little light of this colour into the fog, so many metres above their foot.
        internal Growth Shines;
        internal Color Gleam;
        internal float GleamHigh = 1;
        /// How far the sky disappears behind the fog: 1 where one sees none at all.
        public float Closed;
        /// Nothing green grows beside the road.
        public bool Barren;
        /// A roof of rock lies over it: no sky, no lightning, no surge of fog.
        public bool Roofed;
        /// What floats in the air: its colour (above 1 it glows), size in metres, how fast it rises, how many of 140.
        public Color Motes;
        public float MoteSize, MoteRise, MoteShare;

        /// It lies right before the gate of the castle.
        public bool AtGate;
        /// How far it reaches out into the jungle: 1 is usual, less where the next realm is near.
        internal float Reach = 1;
        /// How much of it one feels just now, and where that is going: its light and fog, and what floats in the air, which comes long before.
        internal float Now, To, Airs, AirsTo;
        /// Metres from the eye to its road.
        internal float Off;

        /// The points of the road that lie in it.
        internal Vector3[] Line;
        internal Bounds Around;

        /// The same kind of place, to be laid somewhere on tonight's roads.
        internal Realm Twin() => (Realm)MemberwiseClone();

        /// Each thing begins at its own distance, so that one is told of a realm long before one is in it: first what drifts in the air, then the ground and what grows, last light and fog.
        static float Ease(float near, float far, float away) => 1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(near, far, away));
        internal float Grip(float away)
        {
            // Even nearly all the way and round only at both ends: so a short border is hardly quicker anywhere than a long one that is steep in its middle.
            const float Round = 0.12f, Steep = 1 / (1 - Round);
            float t = Mathf.InverseLerp(5, 83 * Reach, away);
            return 1 - (t < Round ? Steep * t * t / (2 * Round) : t > 1 - Round ? 1 - Steep * (1 - t) * (1 - t) / (2 * Round) : Steep * (t - Round / 2));
        }
        internal float Seeps(float away) => Ease(8, 97 * Reach, away);
        internal float Drifts(float away) => Ease(15, Realms.Farthest, away);

        /// Metres to its stretch of road, seen from above.
        internal float Away(Vector3 place)
        {
            float best = float.MaxValue;
            foreach (var p in Line) { float dx = p.x - place.x, dz = p.z - place.z, d = dx * dx + dz * dz; if (d < best) best = d; }
            best = Mathf.Sqrt(best);
            // Behind the castle's gate every metre counts for many: the yard keeps its own light and ground.
            if (Gate != Vector3.zero) best += 4 * Mathf.Max(0, Vector3.Dot(Line[GateFirst ? 0 : Line.Length - 1] - place, Gate));
            return best;
        }
        /// For the one before the castle: the way out of the gate, and whether its Line begins there.
        internal Vector3 Gate;
        internal bool GateFirst;
    }

    /// Knows which realm the eye is in. NightMoods, FogWeather and NightLights ask here, ForestRenderer hands over the trees that turn into something else, RealmPainter draws them.
    /// Nothing is stored in the scene: the trunks, the ground and the walkable ground stay as they were built, so a realm can be moved or changed here alone.
    [DefaultExecutionOrder(-60)]
    public sealed partial class Realms : MonoBehaviour
    {
        /// Metres from its road where the first sign of a realm is met.
        internal const float Farthest = 125;
        /// Its trees: up to the first all of them, up to the second fewer and fewer.
        internal const float AllTrees = 22, SomeTrees = 106;

        static Color C(float r, float g, float b, float a = 1) => new Color(r, g, b, a);

        /// The places of this journey, see RealmPlaces.cs. Between them lies the jungle, see Woods.
        static Realm[] book = new Realm[0];

        /// All kinds there are.
        static readonly Realm[] kinds =
        {
            new Realm
            {
                Kind = RealmKind.Fire, Greeting = "The ground is warm. It breathes.", From = new Vector2(1445, 1428), Until = new Vector2(1585, 1412),
                Fog = C(0.135f, 0.040f, 0.016f), Sky = C(0.085f, 0.030f, 0.020f), Side = C(0.165f, 0.055f, 0.022f), Ground = C(0.300f, 0.085f, 0.028f), Moon = C(1, 0.32f, 0.14f), Light = 0.16f, Stars = 0.1f, Disc = 0,
                Thick = 1.05f, Wide = Growth.Basalt, Slim = Growth.Charred, Low = new[] { Growth.Fissure, Growth.EmberRock }, Shines = Growth.Basalt, Gleam = C(1, 0.16f, 0.02f), Barren = true, Lamps = 0.8f, LampColour = C(1, 0.30f, 0.08f), LampShare = 0.85f, Soil = C(0.42f, 0.34f, 0.32f, 1), Changes = true,
                Motes = C(3.2f, 0.85f, 0.14f), MoteSize = 0.022f, MoteRise = 0.75f, MoteShare = 1
            },
            new Realm
            {
                Kind = RealmKind.Mushrooms, Greeting = "They light up when you come near.", From = new Vector2(1652, 1338), Until = new Vector2(1602, 1228),
                Fog = C(0.018f, 0.074f, 0.080f), Sky = C(0.022f, 0.058f, 0.082f), Side = C(0.030f, 0.115f, 0.115f), Ground = C(0.050f, 0.190f, 0.165f), Moon = C(0.45f, 0.85f, 0.95f), Light = 0.12f, Stars = 0.5f, Disc = 0.7f,
                Thick = 1.15f, Wide = Growth.FlatCap, Slim = Growth.TallCap, Low = new[] { Growth.CapGroup, Growth.Puffs }, Shines = Growth.TallCap, Gleam = C(0.05f, 0.9f, 0.6f), GleamHigh = 4.8f, Lamps = 0.6f, LampColour = C(0.25f, 1, 0.80f), LampShare = 0.9f, Soil = C(0.55f, 0.85f, 0.80f, 1), Changes = true,
                Motes = C(0.35f, 1.9f, 1.45f), MoteSize = 0.026f, MoteRise = 0.10f, MoteShare = 1
            },
            new Realm
            {
                Kind = RealmKind.Crystal, Greeting = "Stone over your head. The walls are humming.", From = new Vector2(1468, 1190), Until = new Vector2(1318, 1262),
                Fog = C(0.066f, 0.042f, 0.125f), Sky = C(0.075f, 0.055f, 0.155f), Side = C(0.065f, 0.085f, 0.185f), Ground = C(0.085f, 0.050f, 0.150f), Moon = C(0.6f, 0.5f, 1), Light = 0.05f, Stars = 0, Disc = 0,
                Thick = 0.92f, Wide = Growth.Cluster, Slim = Growth.Column, Low = new[] { Growth.Shards, Growth.Spike }, Shines = Growth.Cluster, Gleam = C(0.38f, 0.16f, 1), Barren = true, Lamps = 0.55f, LampColour = C(0.62f, 0.36f, 1), LampShare = 0.92f, Soil = C(0.60f, 0.56f, 0.80f, 1), Changes = true, Roofed = true,
                Motes = C(1.1f, 0.9f, 2.4f), MoteSize = 0.015f, MoteRise = -0.05f, MoteShare = 0.6f
            },
            new Realm
            {
                Kind = RealmKind.BlindFog, Closed = 1, Greeting = "You cannot see your own horse. Stay close.", From = new Vector2(1236, 1236), Until = new Vector2(1210, 1128),
                Fog = C(0.150f, 0.168f, 0.182f), Sky = C(0.135f, 0.150f, 0.165f), Side = C(0.105f, 0.118f, 0.130f), Ground = C(0.050f, 0.056f, 0.062f), Moon = C(0.7f, 0.8f, 0.9f), Light = 0.08f, Stars = 0, Disc = 0,
                Thick = 5.2f, Lamps = 0.45f, LampColour = C(0.72f, 0.86f, 1), LampShare = 0.7f, Soil = C(0.85f, 0.92f, 0.95f, 0.6f)
            },
            new Realm
            {
                Kind = RealmKind.Blackwood, Greeting = "No lamp has ever burned here for long.", From = new Vector2(1312, 1012), Until = new Vector2(1322, 880),
                Fog = C(0.005f, 0.006f, 0.009f), Sky = C(0.011f, 0.013f, 0.018f), Side = C(0.008f, 0.009f, 0.013f), Ground = C(0.004f, 0.004f, 0.006f), Moon = C(0.5f, 0.6f, 0.8f), Light = 0.012f, Stars = 0.12f, Disc = 0,
                Thick = 1.25f, Lamps = 0, Torches = 0.32f, Soil = C(0.6f, 0.62f, 0.7f, 0.7f)
            },
            new Realm
            {
                Kind = RealmKind.Graveyard, Greeting = "Read no name aloud here.", From = new Vector2(1235, 632), Until = new Vector2(1379, 641),
                Fog = C(0.05f, 0.076f, 0.062f), Sky = C(0.05f, 0.07f, 0.074f), Side = C(0.062f, 0.088f, 0.08f), Ground = C(0.02f, 0.036f, 0.028f), Moon = C(0.75f, 0.95f, 0.85f), Light = 0.35f, Stars = 0.3f, Disc = 1.6f,
                Thick = 1.5f, Lamps = 0.4f, LampColour = C(0.45f, 1, 0.55f), LampShare = 0.8f, Torches = 1, Soil = C(0.62f, 0.66f, 0.58f, 1), Cover = C(0, 0, 0, 0), Changes = true, Barren = true,
                Wide = Growth.DeadOak, Slim = Growth.Obelisk, Low = new[] { Growth.Stones, Growth.OpenGrave }, Gleam = C(0.18f, 0.9f, 0.4f), Shines = Growth.Obelisk, GleamHigh = 1.5f,
                Motes = C(0.4f, 1.9f, 0.8f), MoteSize = 0.045f, MoteRise = 0.06f, MoteShare = 0.16f
            },
            new Realm
            {
                Kind = RealmKind.Swamp, Closed = 0.7f, Greeting = "Do not follow the little lights.", From = new Vector2(1520, 555), Until = new Vector2(1632, 426),
                Fog = C(0.055f, 0.078f, 0.018f), Sky = C(0.03f, 0.045f, 0.02f), Side = C(0.05f, 0.075f, 0.02f), Ground = C(0.03f, 0.06f, 0.015f), Moon = C(0.7f, 1, 0.4f), Light = 0.1f, Stars = 0, Disc = 0.5f,
                Thick = 2.1f, Lamps = 0.35f, LampColour = C(0.6f, 1, 0.2f), LampShare = 0.85f, Torches = 0.8f, Soil = C(0.45f, 0.55f, 0.3f, 1), Cover = C(0, 0, 0, 0), Changes = true, Barren = false,
                Wide = Growth.StiltTree, Slim = Growth.PodStalk, Low = new[] { Growth.Reeds, Growth.SlimePool }, Gleam = C(0.55f, 1, 0.1f), Shines = Growth.PodStalk, GleamHigh = 3.9f,
                Motes = C(1, 2, 0.25f), MoteSize = 0.022f, MoteRise = 0.08f, MoteShare = 0.5f
            },
            new Realm
            {
                Kind = RealmKind.Giants, Greeting = "They were not carved. They stopped.", From = new Vector2(1647, 816), Until = new Vector2(1609, 931),
                Fog = C(0.04f, 0.052f, 0.078f), Sky = C(0.045f, 0.06f, 0.1f), Side = C(0.08f, 0.085f, 0.1f), Ground = C(0.06f, 0.045f, 0.025f), Moon = C(0.85f, 0.9f, 1), Light = 0.5f, Stars = 1, Disc = 1.8f,
                Thick = 0.8f, Lamps = 0.9f, LampColour = C(1, 0.7f, 0.3f), LampShare = 0.5f, Torches = 1, Soil = C(0.7f, 0.72f, 0.78f, 1), Cover = C(0, 0, 0, 0), Changes = true, Barren = true,
                Wide = Growth.GiantHand, Slim = Growth.Colossus, Low = new[] { Growth.Rubble, Growth.FallenShield }, Gleam = C(1, 0.55f, 0.15f), Shines = Growth.Colossus, GleamHigh = 7.6f,
                Motes = C(0.5f, 0.48f, 0.42f), MoteSize = 0.012f, MoteRise = 0.04f, MoteShare = 0.4f
            },
            new Realm
            {
                Kind = RealmKind.Blossom, Greeting = "Spring, at midnight. Who planted this?", From = new Vector2(1752, 1212), Until = new Vector2(1766, 1353),
                Fog = C(0.115f, 0.052f, 0.085f), Sky = C(0.07f, 0.045f, 0.1f), Side = C(0.16f, 0.085f, 0.13f), Ground = C(0.1f, 0.05f, 0.065f), Moon = C(1, 0.8f, 0.88f), Light = 0.45f, Stars = 0.8f, Disc = 2.2f,
                Thick = 0.85f, Lamps = 0.9f, LampColour = C(1, 0.55f, 0.55f), LampShare = 0.6f, Torches = 1, Soil = C(1, 0.8f, 0.85f, 0.6f), Cover = C(0.42f, 0.16f, 0.23f, 0.6f), Changes = true, Barren = false,
                Wide = Growth.BlossomWide, Slim = Growth.BlossomTall, Low = new[] { Growth.StoneLantern, Growth.BlossomBush }, Gleam = C(1, 0.5f, 0.2f), Shines = Growth.StoneLantern, GleamHigh = 1.1f,
                Motes = C(0.85f, 0.36f, 0.5f), MoteSize = 0.035f, MoteRise = -0.35f, MoteShare = 0.8f
            },
            new Realm
            {
                Kind = RealmKind.Dragons, Greeting = "These are ribs. All of these are ribs.", From = new Vector2(1901, 1476), Until = new Vector2(1887, 1316),
                Fog = C(0.082f, 0.07f, 0.045f), Sky = C(0.05f, 0.042f, 0.055f), Side = C(0.11f, 0.095f, 0.07f), Ground = C(0.04f, 0.06f, 0.04f), Moon = C(1, 0.9f, 0.65f), Light = 0.32f, Stars = 0.2f, Disc = 1.4f,
                Thick = 1.1f, Lamps = 0.5f, LampColour = C(0.75f, 1, 0.35f), LampShare = 0.75f, Torches = 1, Soil = C(0.9f, 0.85f, 0.75f, 1), Cover = C(0.24f, 0.21f, 0.17f, 0.7f), Changes = true, Barren = true,
                Wide = Growth.DragonSkull, Slim = Growth.Rib, Low = new[] { Growth.Bones, Growth.Eggs }, Gleam = C(0.5f, 1, 0.15f), Shines = Growth.DragonSkull, GleamHigh = 1.4f,
                Motes = C(0.5f, 0.44f, 0.3f), MoteSize = 0.012f, MoteRise = 0.04f, MoteShare = 0.6f
            },
            new Realm
            {
                Kind = RealmKind.Edge, Greeting = "The world ends here. The road does not know it.", From = new Vector2(1859, 877), Until = new Vector2(1745, 800),
                Fog = C(0.02f, 0.012f, 0.045f), Sky = C(0.02f, 0.016f, 0.055f), Side = C(0.05f, 0.035f, 0.11f), Ground = C(0.015f, 0.03f, 0.08f), Moon = C(0.7f, 0.6f, 1), Light = 0.3f, Stars = 1, Disc = 2.6f,
                Thick = 0.7f, Lamps = 0.3f, LampColour = C(0.5f, 0.6f, 1), LampShare = 0.9f, Torches = 0.85f, Soil = C(0.5f, 0.5f, 0.7f, 1), Cover = C(0.045f, 0.04f, 0.07f, 0.85f), Changes = true, Barren = true,
                Wide = Growth.FloatRock, Slim = Growth.Monolith, Low = new[] { Growth.HoverStones, Growth.Rift }, Gleam = C(0.3f, 0.45f, 1), Shines = Growth.Monolith, GleamHigh = 2.2f,
                Motes = C(1.2f, 1.4f, 2.6f), MoteSize = 0.016f, MoteRise = 0.5f, MoteShare = 0.7f
            },
            new Realm
            {
                Kind = RealmKind.Frozen, Greeting = "Your breath freezes before it leaves you.", From = new Vector2(1506, 157), Until = new Vector2(1482, 305),
                Fog = C(0.1f, 0.135f, 0.185f), Sky = C(0.11f, 0.15f, 0.22f), Side = C(0.12f, 0.16f, 0.23f), Ground = C(0.1f, 0.13f, 0.18f), Moon = C(0.75f, 0.88f, 1), Light = 0.4f, Stars = 0.9f, Disc = 1.2f,
                Thick = 1.05f, Lamps = 0.7f, LampColour = C(0.6f, 0.82f, 1), LampShare = 0.6f, Torches = 0.9f, Soil = C(1, 1, 1, 0), Cover = C(0.55f, 0.62f, 0.72f, 1), Changes = true, Barren = true,
                Wide = Growth.SnowPine, Slim = Growth.IcePillar, Low = new[] { Growth.SnowRock, Growth.IceShards }, Gleam = C(0.35f, 0.65f, 1), Shines = Growth.IcePillar, GleamHigh = 1.5f,
                Motes = C(0.55f, 0.62f, 0.75f), MoteSize = 0.02f, MoteRise = -0.9f, MoteShare = 1
            },
            new Realm
            {
                Kind = RealmKind.Sunken, Closed = 1, Greeting = "It feels like walking under a lake.", From = new Vector2(1121, 209), Until = new Vector2(978, 285),
                Fog = C(0.010f, 0.085f, 0.125f), Sky = C(0.015f, 0.110f, 0.155f), Side = C(0.020f, 0.130f, 0.160f), Ground = C(0.015f, 0.075f, 0.080f), Moon = C(0.35f, 0.85f, 0.9f), Light = 0.25f, Stars = 0, Disc = 0,
                Thick = 1.6f, Lamps = 0.5f, LampColour = C(0.2f, 0.85f, 1), LampShare = 0.9f, Torches = 0.9f, Soil = C(0.6f, 0.85f, 0.9f, 1), Cover = C(0.16f, 0.19f, 0.16f, 0.6f), Changes = true, Barren = true,
                Wide = Growth.CoralTree, Slim = Growth.SunkenColumn, Low = new[] { Growth.SeaGrass, Growth.Anemones }, Gleam = C(1, 0.35f, 0.25f), Shines = Growth.CoralTree, GleamHigh = 2.4f,
                Motes = C(0.35f, 0.8f, 0.95f), MoteSize = 0.028f, MoteRise = 0.6f, MoteShare = 0.7f
            },
            new Realm
            {
                Kind = RealmKind.Cathedral, Greeting = "Somebody has lit the candles.", From = new Vector2(747, 1273), Until = new Vector2(777, 1365),
                Fog = C(0.06f, 0.028f, 0.04f), Sky = C(0.04f, 0.03f, 0.07f), Side = C(0.11f, 0.07f, 0.05f), Ground = C(0.07f, 0.045f, 0.025f), Moon = C(0.8f, 0.75f, 1), Light = 0.35f, Stars = 0.4f, Disc = 1,
                Thick = 1, Lamps = 1, LampColour = C(1, 0.62f, 0.25f), LampShare = 0.5f, Torches = 1, Soil = C(0.8f, 0.8f, 0.85f, 1), Cover = C(0.13f, 0.12f, 0.13f, 0.6f), Changes = true, Barren = true,
                Wide = Growth.GlassWindow, Slim = Growth.Pier, Low = new[] { Growth.Candles, Growth.Pew }, Gleam = C(1, 0.45f, 0.12f), Shines = Growth.Candles, GleamHigh = 0.5f,
                Motes = C(1.4f, 0.8f, 0.3f), MoteSize = 0.014f, MoteRise = 0.03f, MoteShare = 0.5f
            },
            new Realm
            {
                Kind = RealmKind.Webs, Greeting = "Silk. Whatever spun this was patient.", From = new Vector2(892, 278), Until = new Vector2(903, 403),
                Fog = C(0.080f, 0.084f, 0.094f), Sky = C(0.060f, 0.066f, 0.082f), Side = C(0.090f, 0.095f, 0.108f), Ground = C(0.040f, 0.042f, 0.050f), Moon = C(0.86f, 0.9f, 1), Light = 0.42f, Stars = 0.2f, Disc = 1.2f,
                Thick = 1.4f, Closed = 0.3f, Lamps = 0.5f, LampColour = C(0.86f, 0.88f, 1), LampShare = 0.6f, Soil = C(0.72f, 0.72f, 0.76f, 1), Cover = C(0.27f, 0.28f, 0.31f, 0.55f), Changes = true, Barren = true,
                Wide = Growth.SilkTree, Slim = Growth.WebPole, Low = new[] { Growth.Cocoons, Growth.SilkMound }, Gleam = C(0.55f, 0.7f, 1), Shines = Growth.Cocoons, GleamHigh = 0.5f,
                Motes = C(0.62f, 0.66f, 0.74f), MoteSize = 0.011f, MoteRise = -0.06f, MoteShare = 0.45f
            },
            new Realm
            {
                Kind = RealmKind.War, Greeting = "Two armies lie here. Nobody has buried them.", From = new Vector2(788, 947), Until = new Vector2(658, 998),
                Fog = C(0.092f, 0.056f, 0.046f), Sky = C(0.075f, 0.046f, 0.048f), Side = C(0.110f, 0.070f, 0.056f), Ground = C(0.045f, 0.032f, 0.026f), Moon = C(1, 0.62f, 0.45f), Light = 0.3f, Stars = 0.05f, Disc = 1.6f,
                Thick = 1.15f, Lamps = 0.6f, LampColour = C(1, 0.52f, 0.25f), LampShare = 0.5f, Soil = C(0.60f, 0.48f, 0.42f, 1), Cover = C(0.075f, 0.058f, 0.050f, 0.35f), Changes = true, Barren = true,
                Wide = Growth.WarEngine, Slim = Growth.BannerPole, Low = new[] { Growth.SpearField, Growth.FallenArms }, Gleam = C(1, 0.3f, 0.06f), Shines = Growth.WarEngine, GleamHigh = 0.6f,
                Motes = C(0.62f, 0.30f, 0.13f), MoteSize = 0.015f, MoteRise = 0.28f, MoteShare = 0.4f
            },
            new Realm
            {
                Kind = RealmKind.Lanterns, Greeting = "A feast. The tables are laid, and nobody is here.", From = new Vector2(544, 1378), Until = new Vector2(558, 1491),
                Fog = C(0.040f, 0.044f, 0.088f), Sky = C(0.050f, 0.046f, 0.115f), Side = C(0.105f, 0.068f, 0.050f), Ground = C(0.060f, 0.038f, 0.022f), Moon = C(0.78f, 0.8f, 1), Light = 0.3f, Stars = 1, Disc = 1,
                Thick = 0.95f, Lamps = 1, LampColour = C(1, 0.58f, 0.24f), LampShare = 0.7f, Soil = C(0.82f, 0.74f, 0.78f, 0.7f), Cover = C(0, 0, 0, 0), Changes = true, Barren = false,
                Wide = Growth.LanternTree, Slim = Growth.LanternPole, Low = new[] { Growth.FloatLantern, Growth.FeastTable }, Gleam = C(1, 0.45f, 0.13f), Shines = Growth.LanternTree, GleamHigh = 3.4f,
                Motes = C(1.5f, 1.0f, 0.3f), MoteSize = 0.018f, MoteRise = 0.07f, MoteShare = 0.35f
            }
        };
        static Realm KindOf(RealmKind kind) => System.Array.Find(kinds, r => r.Kind == kind);

        /// The one right before the castle is always there.
        static readonly Realm gate = Gate();
        static Realm Gate() { var one = KindOf(RealmKind.Blossom).Twin(); one.Greeting = "The queen's cherry trees. Beyond them the kingdom ends."; one.From = new Vector2(1460, 1582); one.Until = new Vector2(1413, 1526); one.AtGate = true; return one; }

        internal static IReadOnlyList<Realm> Kinds => kinds;
        public static IReadOnlyList<Realm> All { get { Ready(); return book; } }
        static RoyalPath readyFor;

        /// All realms of which one feels something here. At most two or three: each thins out where the next begins.
        internal static readonly List<Realm> Near = new List<Realm>();
        /// The strongest of them, and how much of it one sees: 0 to 1.
        public static Realm Here { get; private set; }
        public static float Share { get; private set; }
        /// What to multiply their Now with, so that all together are never more than 1.
        internal static float Evened { get; private set; } = 1;
        /// How much of a roof is overhead.
        internal static float Roof { get; private set; }
        /// The light has to be painted anew.
        internal static bool Changed { get; private set; }
        /// The eye was put somewhere else: all has to be there at once.
        internal static bool Jumped { get; private set; }
        /// A place that swallows the light of crystals and mushrooms, and how far it reaches (0: none). Events move it.
        public static Vector3 DarkPlace;
        public static float DarkReach;
        /// Everything that glows by itself flares up: 1 is usual.
        public static float Flare = 1;
        /// A squall: the fog is so many times thicker. 1 is usual.
        public static float Squall = 1;
        internal static float Torches { get; private set; } = 1;

        static readonly int Dark = Shader.PropertyToID("_PtkRealmDark"), Glow = Shader.PropertyToID("_PtkRealmGlow"), RoofId = Shader.PropertyToID("_PtkRoof"), Blind = Shader.PropertyToID("_PtkBlind"), Beside = Shader.PropertyToID("_PtkRealmNear");

        float roofTo, looksAt;
        Vector3 lookedFrom = Vector3.one * 1e6f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void NewGame() { readyFor = null; Wish = null; RealmGround.Clear(); Quiet(); }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Watch() { UnityEngine.SceneManagement.SceneManager.sceneLoaded -= Loaded; UnityEngine.SceneManagement.SceneManager.sceneLoaded += Loaded; Loaded(default, default); }
        static void Loaded(UnityEngine.SceneManagement.Scene scene, UnityEngine.SceneManagement.LoadSceneMode mode)
        {
            if (!Ready() || FindFirstObjectByType<Realms>() != null) return;
            new GameObject("Realms", typeof(Realms), typeof(RealmPainter), typeof(RealmEvents));
        }

        static void Quiet()
        {
            foreach (var realm in book) realm.Now = realm.To = realm.Airs = realm.AirsTo = 0;
            Near.Clear();
            Woods.Forget();
            Here = null; Share = Roof = 0; Evened = Torches = 1; Changed = Jumped = false; DarkReach = 0; Flare = 1; Squall = 1;
            Shader.SetGlobalVector(Dark, Vector4.zero); Shader.SetGlobalFloat(Glow, 1); Shader.SetGlobalFloat(RoofId, 0); Shader.SetGlobalFloat(Blind, 0); Shader.SetGlobalFloat(Beside, 0);
        }

        void OnDestroy() { Quiet(); foreach (var one in painted) Destroy(one); }

        Object[] painted = new Object[0];
        void Awake() => painted = Woods.Paint(Terrain.activeTerrain);

        /// Finds the stretches among the points of all roads. False: there is no such world, as in the menu.
        static bool Ready()
        {
            var path = RoyalPath.Instance;
            if (path == null) return false;
            if (path == readyFor) return true;
            var all = path.Everything;
            if (all.Length < 1500) return false; // a small test world
            Woods.Grow(Seed);
            book = Lay(Choose(path), path);
            RealmGround.Paint(book, all);
            readyFor = path;
            return true;
        }

        /// The chosen places as they lie on the land: their points, how far each reaches, and where the gate is.
        static Realm[] Lay(List<Spot> spots, RoyalPath path)
        {
            var all = path.Everything; var book = new Realm[spots.Count];
            for (int s = 0; s < book.Length; s++)
            {
                var realm = book[s] = spots[s].realm;
                realm.Line = new Vector3[spots[s].to - spots[s].from + 1];
                System.Array.Copy(all, spots[s].from, realm.Line, 0, realm.Line.Length);
                realm.Around = new Bounds(realm.Line[0], Vector3.zero);
                foreach (var p in realm.Line) realm.Around.Encapsulate(p);
                realm.Around.Expand(new Vector3(Farthest * 2, 1000, Farthest * 2));
            }
            // The one before the castle ends at the gate.
            var forest = path.PointsAlong(Road.Forest); // from the village to the castle
            var castle = forest.Length > 0 ? forest[forest.Length - 1] : all[0];
            foreach (var realm in book)
            {
                if (!realm.AtGate) continue;
                int last = realm.Line.Length - 1;
                realm.GateFirst = Flat(realm.Line[0] - castle) < Flat(realm.Line[last] - castle);
                Vector3 out3 = realm.GateFirst ? realm.Line[6] - realm.Line[0] : realm.Line[last - 6] - realm.Line[last]; out3.y = 0;
                realm.Gate = out3.normalized;
            }
            // Where two of them lie close together beside different roads, both reach out less, so that some of the jungle is left between them.
            foreach (var realm in book)
            {
                float gap = float.MaxValue;
                foreach (var other in book) if (other != realm) for (int i = 0; i < other.Line.Length; i += 3) gap = Mathf.Min(gap, realm.Away(other.Line[i]));
                realm.Reach = Mathf.Clamp(gap * 0.0062f, 0.55f, 1);
            }
            return book;
        }

        static float Flat(Vector3 v) => v.x * v.x + v.z * v.z;
        static int Closest(Vector3[] all, int begin, int end, Vector2 to)
        {
            int best = begin;
            for (int i = begin + 1; i < end; i++) if (Flat(all[i] - new Vector3(to.x, 0, to.y)) < Flat(all[best] - new Vector3(to.x, 0, to.y))) best = i;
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

        /// Seconds a realm needs at least to take over: whoever runs, or turns back, sees no jump either.
        const float Slowest = 11;

        void Update()
        {
            var eye = Camera.main;
            Changed = Jumped = false;
            if (eye == null) return;
            if (Time.time >= looksAt) { looksAt = Time.time + 0.12f; Look(eye.transform.position); }
            Woods.Look(eye.transform.position, Jumped);
            if (Near.Count == 0) return;
            float step = Jumped ? 2 : Time.deltaTime / Slowest, sum = 0;
            for (int i = Near.Count - 1; i >= 0; i--)
            {
                var realm = Near[i];
                if (realm.Now != realm.To) { realm.Now = Mathf.MoveTowards(realm.Now, realm.To, step); Changed = true; }
                realm.Airs = Mathf.MoveTowards(realm.Airs, realm.AirsTo, step);
                sum += realm.Now;
                if (realm.Now <= 0 && realm.Airs <= 0 && realm.AirsTo <= 0) Near.RemoveAt(i);
            }
            Evened = sum > 1 ? 1 / sum : 1;
            Realm most = Here != null && Here.Now > 0 ? Here : null;
            float blind = 0, torches = 1;
            foreach (var realm in Near)
            {
                if (realm.Now > (most == null ? 0 : most.Now + 0.03f)) most = realm;
                blind += realm.Closed * realm.Now * Evened;
                torches += (realm.Torches - 1) * realm.Now * Evened;
            }
            Here = most; Share = most == null ? 0 : most.Now * Evened; Torches = torches;
            if (Roof != roofTo) { Roof = Mathf.MoveTowards(Roof, roofTo, Jumped ? 2 : Time.deltaTime / 6); Changed = true; }
            Shader.SetGlobalFloat(RoofId, Roof);
            Shader.SetGlobalFloat(Blind, blind);
            Shader.SetGlobalVector(Dark, new Vector4(DarkPlace.x, DarkPlace.y, DarkPlace.z, DarkReach));
            Shader.SetGlobalFloat(Glow, Flare);
            Shader.SetGlobalFloat(Beside, Near.Count);
        }

        void Look(Vector3 from)
        {
            Jumped = (from - lookedFrom).sqrMagnitude > 144;
            lookedFrom = from;
            roofTo = 0;
            foreach (var realm in book)
            {
                bool inside = realm.Around.Contains(new Vector3(from.x, realm.Around.center.y, from.z));
                if (!inside && realm.AirsTo <= 0) continue;
                realm.Off = inside ? realm.Away(from) : 999;
                realm.To = realm.Grip(realm.Off); realm.AirsTo = realm.Drifts(realm.Off);
                if (realm.Roofed) roofTo = 1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0, 24, realm.Off));
                if (realm.AirsTo > 0 && !Near.Contains(realm)) Near.Add(realm);
            }
            Mow(1 - RealmGround.Bare(from));
        }

        // The grass of the terrain draws back as one comes into a barren realm, and that is less to draw there.
        Terrain mown;
        float usual, kept;
        void Mow(float left)
        {
            if (left > 0.99f && !cut) return;
            if (mown == null) { mown = Terrain.activeTerrain; if (mown == null) return; usual = mown.detailObjectDistance; }
            if (left > 0.99f) { mown.detailObjectDistance = usual; cut = false; return; }
            if (!cut || mown.detailObjectDistance != kept) usual = mown.detailObjectDistance; // the phone may have set it anew
            cut = true;
            float to = usual * left;
            if (mown.detailObjectDistance > to || mown.detailObjectDistance < to - 1) mown.detailObjectDistance = to < 1 ? 0 : to - 0.3f;
            kept = mown.detailObjectDistance;
        }
        bool cut;

        /// Where the realms lie on tonight's road, for tests.
        public static string Tell()
        {
            if (!Ready()) return "no realms";
            var words = new System.Text.StringBuilder("journey " + Seed + ", in " + (Here == null ? "the jungle" : Here.Kind + " " + Share.ToString("0.00")) + ", wood " + Woods.Tell() + "; on this road of " + RoyalPath.Instance.Count + ":");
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
