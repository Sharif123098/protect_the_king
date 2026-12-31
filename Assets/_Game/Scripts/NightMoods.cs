using UnityEngine;

namespace ProtectTheKing
{
    public enum NightMood { Moonlight, BloodMoon, GreenHaze, Starry, Overcast, Thunderstorm }

    /// The night changes its mood every few minutes, in another order in every game: moonlight, a blood moon, green haze, stars, black clouds, a far thunderstorm.
    /// Sets the colour of fog, sky and moon, the wind with its gusts, and the lightning. Always dark, never pitch black.
    public sealed class NightMoods : MonoBehaviour
    {
        /// Seconds: how long a mood lasts, and how slowly the next one takes over.
        const float Shortest = 150, Longest = 300, Change = 45;
        /// How much of their light the moods below keep: the forest itself is dark, so that every lamp and torch counts.
        const float Dim = 0.6f;

        struct Look
        {
            public Color Fog, Sky, Side, Ground, Moon;
            /// Moonlight, strength of the lamps, thickness of the fog, stars, size of the moon's disc, steady wind in m/s, how often the wind gusts, and lightning.
            public float Light, Lamps, Thick, Stars, Disc, Breeze, Gusts, Storm;
        }

        static readonly Look[] Looks =
        {
            new Look { Fog = C(0.050f, 0.069f, 0.104f), Sky = C(0.066f, 0.090f, 0.146f), Side = C(0.046f, 0.061f, 0.094f), Ground = C(0.020f, 0.026f, 0.038f), Moon = C(0.50f, 0.64f, 0.90f),
                       Light = 0.34f, Lamps = 1, Thick = 1, Stars = 1, Disc = 1, Breeze = 1.2f, Gusts = 0.45f },
            new Look { Fog = C(0.106f, 0.034f, 0.031f), Sky = C(0.145f, 0.050f, 0.047f), Side = C(0.084f, 0.042f, 0.040f), Ground = C(0.034f, 0.019f, 0.019f), Moon = C(1, 0.27f, 0.19f),
                       Light = 0.42f, Lamps = 0.92f, Thick = 0.95f, Stars = 0.6f, Disc = 2.1f, Breeze = 0.8f, Gusts = 0.35f },
            new Look { Fog = C(0.044f, 0.070f, 0.044f), Sky = C(0.060f, 0.095f, 0.062f), Side = C(0.046f, 0.077f, 0.050f), Ground = C(0.020f, 0.033f, 0.020f), Moon = C(0.62f, 0.86f, 0.55f),
                       Light = 0.2f, Lamps = 0.92f, Thick = 1.28f, Stars = 0.3f, Disc = 0.7f, Breeze = 0.7f, Gusts = 0.2f },
            new Look { Fog = C(0.037f, 0.047f, 0.080f), Sky = C(0.060f, 0.078f, 0.130f), Side = C(0.041f, 0.051f, 0.086f), Ground = C(0.018f, 0.022f, 0.034f), Moon = C(0.64f, 0.72f, 0.95f),
                       Light = 0.3f, Lamps = 0.95f, Thick = 0.7f, Stars = 2.4f, Disc = 0.8f, Breeze = 1, Gusts = 0.4f },
            new Look { Fog = C(0.050f, 0.055f, 0.063f), Sky = C(0.070f, 0.078f, 0.090f), Side = C(0.052f, 0.058f, 0.067f), Ground = C(0.025f, 0.028f, 0.032f), Moon = C(0.6f, 0.65f, 0.72f),
                       Light = 0.09f, Lamps = 1.15f, Thick = 1.12f, Stars = 0.06f, Disc = 0, Breeze = 1.9f, Gusts = 0.7f },
            new Look { Fog = C(0.046f, 0.055f, 0.076f), Sky = C(0.058f, 0.070f, 0.100f), Side = C(0.042f, 0.050f, 0.072f), Ground = C(0.020f, 0.023f, 0.032f), Moon = C(0.55f, 0.63f, 0.8f),
                       Light = 0.12f, Lamps = 1.05f, Thick = 1, Stars = 0.1f, Disc = 0, Breeze = 3, Gusts = 1, Storm = 1 }
        };

        static readonly int SkyTint = Shader.PropertyToID("_PtkSky"), MoonDisc = Shader.PropertyToID("_PtkMoon"), Bolt = Shader.PropertyToID("_PtkBolt");

        public static NightMood Now { get; private set; }

        [SerializeField] Light moon;

        readonly int[] order = new int[6];
        System.Random random;
        Look from, look;
        int at;
        float changesAt, blend, gustStart, gustLength, gustPower;
        float nextBolt, boltAt = -99, thunderAt = float.MaxValue, boltPower;
        Vector3 boltPlace, boltWay = Vector3.up;
        int pulses;
        bool lit;
        float quick = 1;

        static Color C(float r, float g, float b) => new Color(r, g, b);

        public void Assign(Light moonLight) => moon = moonLight;

        float Between(float low, float high) => Mathf.Lerp(low, high, (float)random.NextDouble());

        void OnEnable()
        {
            random = new System.Random(System.Environment.TickCount * 31 + 7);
            for (int i = 0; i < order.Length; i++) order[i] = i;
            Shuffle();
            at = 0;
            from = look = Looks[order[0]];
            Now = (NightMood)order[0];
            blend = 1;
            changesAt = Time.time + Between(Shortest, Longest) * 0.7f;
            nextBolt = Time.time + Between(5, 15);
            PlanGust();
            Paint(look, 0);
        }

        void OnDisable()
        {
            Shader.SetGlobalVector(Bolt, Vector4.zero);
            // Without a mood the sky shader falls back to its own look.
            Shader.SetGlobalVector(SkyTint, Vector4.zero);
            Shader.SetGlobalVector(MoonDisc, Vector4.zero);
        }

        void Shuffle()
        {
            for (int i = order.Length - 1; i > 0; i--)
            {
                int k = random.Next(i + 1);
                (order[i], order[k]) = (order[k], order[i]);
            }
        }

        void Update()
        {
            if (Time.deltaTime <= 0) return;
            float now = Time.time;
            bool changed = blend < 1;
            if (now > changesAt) Next(now);
            if (blend < 1)
            {
                blend = Mathf.Min(1, blend + Time.deltaTime * quick / Change);
                look = Mix(from, Looks[order[at]], Mathf.SmoothStep(0, 1, blend));
            }
            Blow(now);
            float flash = Lightning(now);
            if (changed || flash > 0 || lit || CastleGlow.Changed || Realms.Changed || Woods.Changed || Brews.Changed) Paint(look, flash);
            lit = flash > 0;
        }

        /// Changes to a mood within some seconds, and stays for a while.
        public void Turn(NightMood mood)
        {
            from = look;
            at = System.Array.IndexOf(order, (int)mood);
            Now = mood;
            blend = 0;
            quick = 5;
            changesAt = Time.time + 170;
        }

        /// A bolt right now. Only while the sky is stormy.
        public void Strike() => nextBolt = 0;

        void Next(float now)
        {
            quick = 1;
            from = look;
            int last = order[at];
            if (++at == order.Length)
            {
                do Shuffle(); while (order[0] == last);
                at = 0;
            }
            Now = (NightMood)order[at];
            blend = 0;
            changesAt = now + Change + Between(Shortest, Longest);
        }

        // ---- Wind

        void PlanGust()
        {
            gustStart = Time.time + Between(16, 70) / Mathf.Max(0.2f, look.Gusts * 1.6f);
            gustLength = Between(3.5f, 8);
            gustPower = Between(0.35f, 0.65f) + 0.4f * look.Gusts;
        }

        void Blow(float now)
        {
            FogWeather.Breeze = look.Breeze;
            float t = (now - gustStart) / gustLength;
            if (t > 1) { PlanGust(); t = -1; }
            FogWeather.Gust = t <= 0 ? 0 : gustPower * Mathf.SmoothStep(0, 1, t * 5) * Mathf.SmoothStep(0, 1, (1 - t) * 2) * (0.75f + 0.35f * Mathf.PerlinNoise(now * 1.7f, 3));
        }

        // ---- Lightning

        /// How bright the sky is lit up by a far bolt. The thunder follows later, the further away the later.
        float Lightning(float now)
        {
            if (look.Storm > 0.4f && now > nextBolt)
            {
                nextBolt = now + Between(9, 30);
                boltAt = now;
                boltPower = Between(0.25f, 0.5f); // a glow behind the clouds, no flash in the eyes
                pulses = random.Next(1, 3);
                var eye = Camera.main != null ? Camera.main.transform.position : Vector3.zero;
                float angle = Between(0, Mathf.PI * 2), away = Between(30, 105);
                boltWay = new Vector3(Mathf.Cos(angle), Between(0.35f, 1.1f), Mathf.Sin(angle)).normalized;
                boltPlace = eye + new Vector3(Mathf.Cos(angle) * away, 25, Mathf.Sin(angle) * away);
                thunderAt = now + 0.3f + away * 0.035f;
            }
            if (now > thunderAt)
            {
                thunderAt = float.MaxValue;
                Sounds.Play(Noise.Thunder, boltPlace, 3);
            }
            float bright = 0;
            for (int i = 0; i < pulses; i++)
            {
                float since = now - boltAt - i * 0.45f;
                if (since >= 0) bright = Mathf.Max(bright, Mathf.SmoothStep(0, 1, since / 0.18f) * Mathf.Exp(-since * 3.5f) * (1 - 0.25f * i));
            }
            bright *= boltPower;
            return bright < 0.004f ? 0 : bright;
        }

        // ---- Colours

        static Look Mix(Look a, Look b, float t) => new Look
        {
            Fog = Color.Lerp(a.Fog, b.Fog, t), Sky = Color.Lerp(a.Sky, b.Sky, t), Side = Color.Lerp(a.Side, b.Side, t), Ground = Color.Lerp(a.Ground, b.Ground, t), Moon = Color.Lerp(a.Moon, b.Moon, t),
            Light = Mathf.Lerp(a.Light, b.Light, t), Lamps = Mathf.Lerp(a.Lamps, b.Lamps, t), Thick = Mathf.Lerp(a.Thick, b.Thick, t), Stars = Mathf.Lerp(a.Stars, b.Stars, t),
            Disc = Mathf.Lerp(a.Disc, b.Disc, t), Breeze = Mathf.Lerp(a.Breeze, b.Breeze, t), Gusts = Mathf.Lerp(a.Gusts, b.Gusts, t), Storm = Mathf.Lerp(a.Storm, b.Storm, t)
        };

        /// Half way between two colours as the eye feels it, not as the lamp counts it: else a dark place would come all at its end, and a bright one all at its beginning.
        static Color Soft(Color a, Color b, float t)
        {
            float One(float x, float y) { x = Mathf.Lerp(Mathf.Sqrt(Mathf.Max(0, x)), Mathf.Sqrt(Mathf.Max(0, y)), t); return x * x; }
            return new Color(One(a.r, b.r), One(a.g, b.g), One(a.b, b.b));
        }

        /// A wood only tints the light of the night. A realm has a light of its own, whatever the night is like. Under a roof nobody sees the lightning. Between two realms both are felt a little.
        static Look Within(Look l, ref float flash)
        {
            flash *= 1 - Realms.Roof;
            l.Fog *= Woods.Fog; l.Sky *= Woods.Sky; l.Side *= Woods.Sky; l.Moon *= Woods.Moon; l.Light *= Woods.Light;
            float have = 1;
            foreach (var realm in Realms.Near) have -= realm.Now * Realms.Evened;
            foreach (var realm in Realms.Near)
            {
                float share = realm.Now * Realms.Evened;
                if (share <= 0) continue;
                have = Mathf.Max(0, have) + share;
                float t = share / have;
                l.Fog = Soft(l.Fog, realm.Fog / Dim, t); l.Sky = Soft(l.Sky, realm.Sky / Dim, t); l.Side = Soft(l.Side, realm.Side / Dim, t); l.Ground = Soft(l.Ground, realm.Ground / Dim, t); l.Moon = Soft(l.Moon, realm.Moon, t);
                l.Light = Mathf.Lerp(l.Light, realm.Light / Dim, t); l.Stars = Mathf.Lerp(l.Stars, realm.Stars, t); l.Disc = Mathf.Lerp(l.Disc, realm.Disc, t); l.Lamps = Mathf.Lerp(l.Lamps, 1, t);
            }
            return l;
        }

        void Paint(Look l, float flash)
        {
            l = Within(l, ref flash);
            // The clouds light up where the bolt is.
            Shader.SetGlobalVector(Bolt, new Vector4(boltWay.x, boltWay.y, boltWay.z, flash));
            var bolt = new Color(0.62f, 0.72f, 1);
            FogWeather.MoodColour = l.Fog * Dim + bolt * (0.16f * flash) + CastleGlow.Haze;
            FogWeather.MoodThickness = l.Thick;
            NightLights.Mood = l.Lamps;
            RenderSettings.ambientSkyColor = l.Sky * Dim + bolt * (0.5f * flash) + Brews.Dawn(1);
            RenderSettings.ambientEquatorColor = l.Side * Dim + bolt * (0.3f * flash) + Brews.Dawn(0.85f);
            RenderSettings.ambientGroundColor = l.Ground * Dim + bolt * (0.08f * flash) + Brews.Dawn(0.5f);
            CastleGlow.Warm(1);
            if (moon != null)
            {
                moon.color = Color.Lerp(Color.Lerp(l.Moon, new Color(0.66f, 0.76f, 0.9f), Brews.Clearly * 0.75f), bolt, flash);
                moon.intensity = Mathf.Max(l.Light * Dim, Brews.Moon) + 1.5f * flash;
            }
            Shader.SetGlobalVector(SkyTint, new Vector4(l.Stars * Mathf.Lerp(1, l.Moon.r, 0.4f), l.Stars * Mathf.Lerp(1, l.Moon.g, 0.4f), l.Stars * Mathf.Lerp(1, l.Moon.b, 0.4f), 1));
            Shader.SetGlobalVector(MoonDisc, new Vector4(l.Moon.r, l.Moon.g, l.Moon.b, l.Disc));
        }

        /// Changes to a mood at once, for tests.
        public void Begin(NightMood mood)
        {
            at = System.Array.IndexOf(order, (int)mood);
            from = look = Looks[(int)mood];
            Now = mood;
            blend = 1;
            changesAt = Time.time + Shortest;
            nextBolt = Time.time + 1; // a storm soon shows itself
            Paint(look, 0);
        }

        /// For the editor's test pictures: shows one mood at once.
        public void Show(NightMood mood)
        {
            Paint(Looks[(int)mood], 0);
        }

        /// Back to the scene's own look, after the test pictures.
        public static void Hide()
        {
            FogWeather.MoodColour = default;
            FogWeather.MoodThickness = NightLights.Mood = 1;
            Shader.SetGlobalVector(SkyTint, Vector4.zero);
            Shader.SetGlobalVector(MoonDisc, Vector4.zero);
        }
    }
}
