using System;
using UnityEngine;

namespace ProtectTheKing
{
    /// What there is to do at the places where the roads end. The first are for the commander, the others for the king; whoever wants may join him.
    public enum Activity
    {
        None, Bell, Candle, Grave, Dress, Vein, Rails, Table, Straw, Stock, Gap, Angle, Net, Boat, Dance, Pail,
        Pray, Hammer, Inspect, Fish, Sea, Ring, Eat, Warm, Banner, Talk, Horses
    }

    /// The places of one village, abbey, mine, fort or harbour where king and commander can do something. TownBuilder looks for them, so that nobody stands in a wall or in somebody else.
    public sealed class PlaceSpots : MonoBehaviour
    {
        /// at: where one stands. look: what one works on. aside: where the commander stands when he joins the king. thing: what moves or burns there.
        [Serializable] public struct Spot { public Activity deed; public Vector3 at, look, aside; public Transform thing; }

        [SerializeField] Goal goal;
        [SerializeField] Spot[] spots = new Spot[0];

        public Goal Goal => goal;
        public int Count => spots.Length;
        public Spot this[int i] => spots[i];

        /// For the builder.
        public void Assign(Goal where, Spot[] all) { goal = where; spots = all; }

        public static PlaceSpots Of(Goal goal) { foreach (var one in FindObjectsByType<PlaceSpots>(FindObjectsInactive.Include, FindObjectsSortMode.None)) if (one.goal == goal) return one; return null; }

        /// The spot of that kind, number which, or -1.
        public int Find(Activity deed, int which = 0) { for (int i = 0; i < spots.Length; i++) if (spots[i].deed == deed && which-- == 0) return i; return -1; }
        public bool Has(Activity deed) => Find(deed) >= 0;
        public static bool Kings(Activity deed) => deed >= Activity.Pray;
    }

    /// A line from the tip of a rod down to a float on the water. Somebody else says where both are.
    sealed class FishingLine : MonoBehaviour
    {
        Transform thread, cork;
        Func<Vector3> tip;
        /// Where the float swims, and how deep it is pulled down.
        public Vector3 Water;
        public float Under;

        public static FishingLine Cast(Func<Vector3> tip, Vector3 water, Material material)
        {
            var line = new GameObject("Fishing Line").AddComponent<FishingLine>();
            line.tip = tip;
            line.Water = water;
            line.thread = line.Part(LoadShape.Thread, material);
            line.cork = line.Part(LoadShape.Float, material);
            line.LateUpdate();
            return line;
        }

        Transform Part(Mesh mesh, Material material)
        {
            var part = new GameObject("Part").transform;
            part.SetParent(transform, false);
            part.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            var skin = part.gameObject.AddComponent<MeshRenderer>();
            skin.sharedMaterial = material;
            skin.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return part;
        }

        void LateUpdate()
        {
            float t = Time.time;
            Vector3 from = tip(), at = Water + new Vector3(0, Mathf.Sin(t * 2.1f) * 0.02f - Under * 0.16f, 0);
            cork.SetPositionAndRotation(at, Quaternion.Euler(Mathf.Sin(t * 1.7f) * 9, 0, Mathf.Cos(t * 1.3f) * 9 + Under * 20));
            Vector3 way = at + Vector3.up * 0.1f - from;
            if (way.sqrMagnitude < 0.01f) return;
            thread.SetPositionAndRotation(from, Quaternion.LookRotation(way));
            thread.localScale = new Vector3(1.6f, 1.6f, way.magnitude);
        }
    }
}
