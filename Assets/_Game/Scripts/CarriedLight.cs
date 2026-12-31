using System.Collections.Generic;
using UnityEngine;

namespace ProtectTheKing
{
    /// The light of a torch or lantern that someone carries. NightLights draws its glow in the fog.
    [RequireComponent(typeof(Figure))]
    public sealed class CarriedLight : MonoBehaviour
    {
        const float Reach = 60, Torch = 13;
        internal const float TorchReach = 19;

        public static readonly List<CarriedLight> All = new List<CarriedLight>();

        [SerializeField] Light lamp;
        [SerializeField] float strength;
        Figure figure;
        Transform view;
        float seed, burning = 1, dip;
        MeshFilter fire; // what burns in his hand
        Mesh usual;
        Material yellow; // the glow of all figures is tinted
        Color deep, bright; // of the flame when it is low, and when it flares up

        public Light Light => lamp;
        /// Share of its strength: 1 in his hand, less while it lies on the ground, 0 when it has gone out.
        public float Burn { get; set; } = 1;
        public Vector3 Place => lamp.transform.position;

        /// torch: a big open flame. Otherwise a scout's small lantern.
        public void Setup(bool torch)
        {
            if (lamp == null)
            {
                lamp = new GameObject("Light").AddComponent<Light>();
                lamp.transform.SetParent(transform, false);
                lamp.transform.localPosition = Vector3.up * 2;
            }
            lamp.type = LightType.Point;
            lamp.shadows = LightShadows.None;
            Look(torch);
        }

        /// A torch lights a wide circle in which one sees well, a lantern only the few steps around a man.
        void Look(bool torch)
        {
            bright = torch ? new Color(1, 0.53f, 0.2f) : new Color(1, 0.66f, 0.34f);
            deep = torch ? new Color(1, 0.39f, 0.1f) : new Color(1, 0.56f, 0.24f);
            open = torch;
            lamp.color = bright;
            lamp.range = torch ? TorchReach : 9.5f;
            lamp.intensity = strength = torch ? Torch : 3.2f;
        }

        void Awake() { figure = GetComponent<Figure>(); seed = transform.position.x * 3.7f + transform.position.z; if (lamp != null) Look(lamp.range > 12); }
        void OnEnable() { if (lamp != null) { All.Add(this); Kindle(); } }
        void OnDisable() => All.Remove(this);

        bool open; // an open flame, no lantern
        static readonly Color usualFire = new Color(1, 0.53f, 0.2f);

        /// The colour that the player has bought for the torches. Lanterns stay as they are.
        internal void Kindle()
        {
            if (!open || !Application.isPlaying) return;
            Color glow = Paints.Fire(transform.GetSiblingIndex());
            var ware = Purse.Worn(Shelf.Torches);
            strength = Torch * Balance(glow) * ware.Bright;
            lamp.range = TorchReach * ware.Far;
            if (glow == bright) return;
            bright = glow;
            deep = glow == usualFire ? new Color(1, 0.39f, 0.1f) : new Color(glow.r * 0.9f, glow.g * 0.72f, glow.b * 0.9f);
            tries = 0;
            Dye();
        }

        static float Eye(Color c) => c.r * 0.3f + c.g * 0.59f + c.b * 0.11f;
        /// An eye takes blue and red for darker than yellow: they burn stronger, so that one sees as much by them.
        static float Balance(Color glow) => Mathf.Clamp(Eye(usualFire) / Eye(glow), 0.75f, 1.5f);
        /// How bright a torch of this colour looks, measured by plain pitch.
        internal static float Seen(Color glow) => Eye(glow) * Balance(glow) / Eye(usualFire);

        /// For tests.
        internal string TellFlame()
        {
            string words = name + " strength " + strength.ToString("0.0") + " reach " + lamp.range.ToString("0.0") + " open " + open + " bright " + bright + " tries " + tries + " fire " + (fire != null ? fire.sharedMesh.name + " " + fire.sharedMesh.GetInstanceID() + (fire.sharedMesh == usual ? " usual" : " dyed") + " first tints " + string.Join(" ", System.Array.ConvertAll(new[] { 0, 40, 60, 80, 100 }, i => i < fire.sharedMesh.vertexCount ? fire.sharedMesh.colors32[i].ToString() : "-")) : "none");
            foreach (var part in GetComponentsInChildren<MeshFilter>(true)) if (part.name.Contains("Flame")) words += " | " + part.name + " " + part.gameObject.activeInHierarchy + " " + part.GetComponent<MeshRenderer>().sharedMaterial;
            return words;
        }

        int tries; // the figure makes its flame a little later than this light wakes up

        void Dye()
        {
            tries++;
            if (fire == null) foreach (var part in GetComponentsInChildren<MeshFilter>(true)) if (part.name == "Flame") { fire = part; usual = part.sharedMesh; }
            if (fire == null) return;
            var drawn = fire.GetComponent<MeshRenderer>();
            if (yellow == null) yellow = drawn.sharedMaterial;
            fire.sharedMesh = bright == usualFire ? usual : Paints.Flame(usual, bright);
            drawn.sharedMaterial = bright == usualFire ? yellow : Paints.Clear;
        }

        void LateUpdate()
        {
            if (view == null)
            {
                if (Camera.main == null) return;
                view = Camera.main.transform;
            }
            if (fire == null && open && tries < 6 && bright != usualFire) Dye();
            Vector3 at = figure.LightPoint;
            burning = Mathf.MoveTowards(burning, Burn, Time.deltaTime);
            lamp.enabled = burning > 0.01f && (at - view.position).sqrMagnitude < Reach * Reach;
            if (!lamp.enabled) { lamp.transform.position = at; return; }
            float flame = Flame(out float sway);
            lamp.intensity = strength * burning * flame * NightLights.Left(at) * Missions.Lamps;
            lamp.color = Color.LerpUnclamped(deep, bright, Mathf.Clamp01((flame - 0.55f) * 2));
            lamp.transform.position = at + new Vector3(sway * 0.05f, (flame - 0.9f) * 0.12f, 0); // shadows and shine on the trunks tremble with it
        }

        /// How high the flame burns, about 0.5 to 1.2: it breathes slowly, flutters quickly, now and then it ducks and flares up again, and the wind tears at it.
        float Flame(out float sway)
        {
            float t = Time.time, wind = FogWeather.Gust, slow = Mathf.PerlinNoise(t * 0.9f, seed), quick = Mathf.PerlinNoise(t * 7.5f, seed + 20), ducks = Mathf.PerlinNoise(t * 0.55f, seed + 40);
            dip = Mathf.MoveTowards(dip, ducks > 0.72f ? 1 : 0, Time.deltaTime * (ducks > 0.72f ? 5 : 2.4f));
            sway = quick * 2 - 1;
            return 0.78f + 0.2f * slow + 0.16f * quick - 0.24f * dip * (0.6f + 0.8f * Mathf.PerlinNoise(t * 13, seed + 60)) - wind * 0.3f * Mathf.PerlinNoise(t * 11, seed + 80);
        }

        /// Fades the glow out with distance, so that it does not pop.
        public float Edge(Vector3 eye, float range) => burning <= 0.01f ? 0 : 1 - Mathf.InverseLerp(range * 0.8f, range, Vector3.Distance(Place, eye));
    }
}
