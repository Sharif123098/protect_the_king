using UnityEngine;

namespace ProtectTheKing
{
    /// The king's way as points on the ground about 2 m apart. All roads of the kingdom are stored here, but only one is his way tonight: see Use.
    /// A road is drawn from its far end to the throne; on the way out it is turned round, so that everybody always counts forward.
    [DefaultExecutionOrder(-300)] // before anybody asks for a point
    public sealed class RoyalPath : MonoBehaviour
    {
        /// The points of all roads that one road leads over, from the place to the throne.
        [System.Serializable]
        struct Line { public int[] along; }

        [SerializeField, UnityEngine.Serialization.FormerlySerializedAs("points")] Vector3[] all = new Vector3[0]; // of all roads together
        [SerializeField, UnityEngine.Serialization.FormerlySerializedAs("going")] float[] ease = new float[0]; // how well one walks there: 1 on a good road, less in mud and among roots
        [SerializeField] Line[] lines = new Line[0]; // one for each Road; empty in a small test world, which has only one way

        Vector3[] points = new Vector3[0];
        float[] going = new float[0];
        int[] places = new int[0]; // for each of all points its number on the road of tonight, or -1
        Road used;
        bool turned;

        public static RoyalPath Instance { get; private set; }
        public int Count { get { if (points.Length == 0 && all.Length > 0) Take(used); return points.Length; } }
        /// How many points a road has, also when it is not the one that is travelled now.
        public static int PointsOf(Road road) => Instance == null ? 0 : (int)road < Instance.lines.Length ? Instance.lines[(int)road].along.Length : Instance.all.Length;
        /// The road of tonight in metres.
        public float Length => Count * 2;
        public Vector3 this[int i] => points[Mathf.Clamp(i, 0, Count - 1)];

        void Awake()
        {
            Instance = this;
            Changed = null;
            Use(Campaign.Road);
        }

        /// The road has become another one: whoever has counted its points must count anew. Subscribe in Awake, OnEnable or Start.
        public static event System.Action Changed;

        /// Takes the points of one of the roads, in the direction in which the king travels now.
        public void Use(Road road)
        {
            if (points.Length > 0 && road == used && turned == !Game.Homeward) return;
            turned = !Game.Homeward;
            Take(road);
            Changed?.Invoke();
        }

        void Take(Road road)
        {
            used = road;
            int[] along = (int)road < lines.Length ? lines[(int)road].along : null;
            int n = along != null ? along.Length : all.Length;
            points = new Vector3[n];
            going = new float[ease.Length == 0 ? 0 : n];
            places = new int[all.Length];
            for (int i = 0; i < places.Length; i++) places[i] = -1;
            for (int i = 0; i < n; i++)
            {
                int from = along != null ? along[i] : i, to = turned ? n - 1 - i : i;
                points[to] = all[from];
                if (going.Length > 0) going[to] = ease[from];
                places[from] = to;
            }
        }

        /// The points of all roads together, the Forest road first.
        internal Vector3[] Everything => all;

        /// For each road the number of each of all points on it, counted from the castle, or -1 where it does not lead.
        internal int[][] Numbers()
        {
            var numbers = new int[Mathf.Max(1, lines.Length)][];
            for (int r = 0; r < numbers.Length; r++)
            {
                numbers[r] = new int[all.Length];
                int[] along = r < lines.Length ? lines[r].along : null;
                for (int i = 0; i < all.Length; i++) numbers[r][i] = along == null ? all.Length - 1 - i : -1;
                if (along != null) for (int i = 0; i < along.Length; i++) numbers[r][along[i]] = along.Length - 1 - i;
            }
            return numbers;
        }

        /// The number on the road of tonight of one of the points of all roads, or -1 if it does not lead there. For what the builders have baked beside the roads.
        public int NumberOf(int point) => Count > 0 && point >= 0 && point < places.Length ? places[point] : -1;

        /// The points of one road from its far end to the throne, whichever is used now. For the builders and checks.
        public Vector3[] PointsAlong(Road road) => (int)road < lines.Length ? System.Array.ConvertAll(lines[(int)road].along, i => all[i]) : (Vector3[])all.Clone();

        public void Assign(Vector3[] ground) { all = ground; points = new Vector3[0]; }
        public void AssignGoing(float[] how) { ease = how; points = new Vector3[0]; }
        /// For each Road the points it leads over, from the place to the throne.
        public void AssignRoads(int[][] roads) { lines = System.Array.ConvertAll(roads, r => new Line { along = r }); points = new Vector3[0]; }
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
            int last = Count - 1, from = guess < 0 ? 0 : Mathf.Max(0, guess - reach), to = guess < 0 ? last : Mathf.Min(last, guess + reach), best = from;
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
