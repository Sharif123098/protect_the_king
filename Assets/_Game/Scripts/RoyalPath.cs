using UnityEngine;

namespace ProtectTheKing
{
    /// The king's way as points on the ground about 2 m apart. Drawn from the village to the throne; on the way out it is turned round, so that everybody always counts forward.
    [DefaultExecutionOrder(-300)] // before anybody asks for a point
    public sealed class RoyalPath : MonoBehaviour
    {
        [SerializeField] Vector3[] points = new Vector3[0];
        [SerializeField] float[] going = new float[0]; // how well one walks there: 1 on a good road, less in mud and among roots

        public static RoyalPath Instance { get; private set; }
        public int Count => points.Length;
        public Vector3 this[int i] => points[Mathf.Clamp(i, 0, points.Length - 1)];

        void Awake()
        {
            Instance = this;
            if (Game.Homeward) return;
            System.Array.Reverse(points);
            System.Array.Reverse(going);
        }

        public void Assign(Vector3[] ground) => points = ground;
        public void AssignGoing(float[] how) => going = how;
        public float Going(int i) => going.Length == 0 ? 1 : going[Mathf.Clamp(i, 0, going.Length - 1)];

        /// Level direction of travel at a point.
        public Vector3 Direction(int i)
        {
            var d = this[i + 2] - this[i - 2];
            d.y = 0;
            return d.sqrMagnitude > 0.001f ? d.normalized : Vector3.forward;
        }

        /// Nearest point of the path. With a guess it only looks near that index, which is cheap enough for every frame.
        public int Nearest(Vector3 position, int guess = -1, int reach = 12)
        {
            int from = guess < 0 ? 0 : Mathf.Max(0, guess - reach), to = guess < 0 ? Count - 1 : Mathf.Min(Count - 1, guess + reach), best = from;
            float closest = float.MaxValue;
            for (int i = from; i <= to; i++)
            {
                float dx = points[i].x - position.x, dz = points[i].z - position.z, d = dx * dx + dz * dz;
                if (d < closest) { closest = d; best = i; }
            }
            return best;
        }
    }
}
