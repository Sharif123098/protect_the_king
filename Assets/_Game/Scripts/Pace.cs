using UnityEngine;

namespace ProtectTheKing
{
    /// How fast people go. The whole escort and the commander walk alike; only running is faster. Everybody goes slower uphill and on bad ground.
    public static class Pace
    {
        /// Metres per second on level, good ground.
        public const float Walk = 1.9f, Hurry = 3.1f, Run = 4.8f;

        /// The share of his speed that is left to someone at a place who goes in a level direction (0.6 to 1.1).
        public static float At(Vector3 place, Vector3 way)
        {
            var path = RoyalPath.Instance;
            if (path == null || path.Count < 3 || way.sqrMagnitude < 0.0001f) return 1;
            int i = path.Nearest(place, Last(path, place), 14);
            last = i;
            Vector3 up = path[i + 2] - path[i - 2];
            float flat = Mathf.Max(1, new Vector2(up.x, up.z).magnitude), climb = up.y / flat * Mathf.Sign(Vector3.Dot(path.Direction(i), way));
            return Mathf.Clamp((climb > 0 ? 1 - climb * 1.5f : 1 - climb * 0.35f) * path.Going(i), 0.6f, 1.1f);
        }

        static int last;
        static int Last(RoyalPath path, Vector3 place) => (path[last] - place).sqrMagnitude < 1600 ? last : King.Instance != null && (path[King.Instance.PathIndex] - place).sqrMagnitude < 2500 ? King.Instance.PathIndex : -1;
    }
}
