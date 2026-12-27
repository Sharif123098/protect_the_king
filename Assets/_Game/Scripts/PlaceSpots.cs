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
        /// The strokes of whoever fishes, see Labour.Fish: the float flies out, swims, is pulled down and comes back with the line. Null: it only swims.
        public Func<float> Rhythm;
        Transform fish;
        float slipped, was;
        Vector3 floats;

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
            if (Rhythm != null) Under = 0;
            float c = Rhythm == null ? 0.5f : Rhythm(), turn = Mathf.Floor(c), dip = 0;
            c -= turn;
            if (c > 0.55f && c < 0.8f) dip = c > 0.77f ? 1 : Mathf.Max(0, Mathf.Sin((c - 0.55f) * 95)) * 0.35f; // it nibbles, then it bites
            Vector3 from = tip(), at = Water + new Vector3(0, Mathf.Sin(t * 2.1f) * 0.02f - Mathf.Max(Under, dip) * 0.16f, 0);
            if (Rhythm != null) at = Plays(c, (int)turn, from, at);
            cork.SetPositionAndRotation(at, Quaternion.Euler(Mathf.Sin(t * 1.7f) * 9, 0, Mathf.Cos(t * 1.3f) * 9 + Under * 20));
            Vector3 way = at + Vector3.up * 0.1f - from;
            if (way.sqrMagnitude < 0.01f) return;
            thread.SetPositionAndRotation(from, Quaternion.LookRotation(way));
            thread.localScale = new Vector3(1.6f, 1.6f, way.magnitude);
        }

        /// Where the float is in the course of one cast.
        Vector3 Plays(float c, int turn, Vector3 from, Vector3 swims)
        {
            Vector3 hangs = from + Vector3.down * 0.75f, near = Vector3.Lerp(swims, new Vector3(from.x, swims.y, from.z), 0.8f), at;
            float flies = Mathf.Clamp01((c - 0.076f) / 0.035f), comes = Mathf.Clamp01((c - 0.815f) / 0.125f), lifts = Mathf.SmoothStep(0, 1, (c - 0.945f) / 0.03f);
            if (c < 0.076f) { floats = Vector3.Lerp(floats, hangs, 1 - Mathf.Exp(-9 * Time.deltaTime)); at = floats; } // it trails behind the rod
            else if (flies < 1) at = Vector3.Lerp(floats, swims, flies) + Vector3.up * (1.3f * Mathf.Sin(flies * Mathf.PI));
            else at = floats = Vector3.Lerp(Vector3.Lerp(swims, near, comes), hangs, lifts);
            bool heard = Town.Heard(Water, 30);
            if (c > 0.111f && was <= 0.111f && heard) Sounds.Play(Noise.Release, Water, 0.35f);
            if (c > 0.8f && was <= 0.8f && heard) Sounds.Play(Noise.Release, Water, 0.7f);
            // Sometimes one hangs on it, and sometimes it gets away again.
            bool hangsOn = turn % 3 != 1 && c > 0.93f && c < 0.985f;
            if (hangsOn && fish == null) { fish = Part(LoadShape.Of(Cargo.Fish), cork.GetComponent<MeshRenderer>().sharedMaterial); fish.localScale = Vector3.one * 0.6f; }
            if (fish != null)
            {
                if (hangsOn) { fish.gameObject.SetActive(true); slipped = 0; fish.SetPositionAndRotation(at + Vector3.down * 0.16f, Quaternion.Euler(80 + 12 * Mathf.Sin(Time.time * 19), Mathf.Sin(Time.time * 13) * 40, 0)); }
                else if (fish.gameObject.activeSelf)
                {
                    slipped += Time.deltaTime;
                    fish.position += Vector3.down * (9.8f * slipped * Time.deltaTime);
                    if (fish.position.y < Water.y - 0.1f || slipped > 2) { fish.gameObject.SetActive(false); if (heard) Sounds.Play(Noise.Release, Water, 0.6f); }
                }
            }
            was = c;
            return at;
        }
    }
}
