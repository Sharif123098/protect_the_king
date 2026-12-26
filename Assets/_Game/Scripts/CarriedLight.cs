using System.Collections.Generic;
using UnityEngine;

namespace ProtectTheKing
{
    /// The light of a torch or lantern that someone carries. NightLights draws its glow in the fog.
    [RequireComponent(typeof(Figure))]
    public sealed class CarriedLight : MonoBehaviour
    {
        const float Reach = 60;

        public static readonly List<CarriedLight> All = new List<CarriedLight>();

        [SerializeField] Light lamp;
        [SerializeField] float strength;
        Figure figure;
        Transform view;
        float seed, burning = 1;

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
            lamp.color = torch ? new Color(1, 0.55f, 0.22f) : new Color(1, 0.68f, 0.36f);
            lamp.range = torch ? 15 : 9;
            lamp.intensity = strength = torch ? 9 : 3;
        }

        void Awake() { figure = GetComponent<Figure>(); seed = transform.position.x; }
        void OnEnable() { if (lamp != null) All.Add(this); }
        void OnDisable() => All.Remove(this);

        void LateUpdate()
        {
            if (view == null)
            {
                if (Camera.main == null) return;
                view = Camera.main.transform;
            }
            lamp.transform.position = figure.LightPoint;
            burning = Mathf.MoveTowards(burning, Burn, Time.deltaTime);
            lamp.enabled = burning > 0.01f && (lamp.transform.position - view.position).sqrMagnitude < Reach * Reach;
            if (lamp.enabled) lamp.intensity = strength * burning * (0.75f + 0.4f * Mathf.PerlinNoise(Time.time * 4, seed)) * NightLights.Left(lamp.transform.position);
        }

        /// Fades the glow out with distance, so that it does not pop.
        public float Edge(Vector3 eye, float range) => burning <= 0.01f ? 0 : 1 - Mathf.InverseLerp(range * 0.8f, range, Vector3.Distance(Place, eye));
    }
}
