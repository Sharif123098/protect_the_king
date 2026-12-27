using UnityEngine;

namespace ProtectTheKing
{
    /// What the people of the castle make, fetch and use up. Well, Goods, Keep and Chapel never run out and are never full.
    public enum Ware { None, Wood, Fuel, Flour, Meal, Bread, Water, Soup, Table, Shoes, Shod, Linen, Stone, Well, Goods, Keep, Chapel }

    /// A heap that everybody can see growing and shrinking: whoever brings something puts a piece on it, whoever takes something takes one away. Has no Update.
    public sealed class TownStore : MonoBehaviour
    {
        [SerializeField] Ware ware;
        [SerializeField] Vector3 at, look; // where one stands to reach it
        [SerializeField] GameObject[] pieces = new GameObject[0];

        static readonly TownStore[] all = new TownStore[17];
        int count;

        /// Who is on his way to it or stands there: only one at a time.
        internal Townsman User;

        public static TownStore Of(Ware what) => all[(int)what];
        /// How much lies there. Somewhere without a heap: always enough.
        public static int Has(Ware what) { var one = all[(int)what]; return one == null ? 0 : one.Count; }

        public Ware Is => ware;
        public Vector3 At => at;
        public Vector3 Look => look;
        public bool Endless => ware >= Ware.Well;
        public int Most => Endless ? 99 : pieces.Length;
        public int Count => Endless ? 50 : count;
        public bool Full => count >= Most;
        /// 0 empty, 1 full.
        public float Filled => Endless ? 0.5f : pieces.Length == 0 ? 1 : (float)count / pieces.Length;

        /// For the builder.
        public void Assign(Ware what, Vector3 place, Vector3 towards, GameObject[] parts) { ware = what; at = place; look = towards; pieces = parts; }

        void Awake()
        {
            all[(int)ware] = this;
            count = Endless ? 0 : Random.Range(pieces.Length / 4, pieces.Length * 3 / 4 + 1); // no two evenings begin alike
            Show();
        }

        void OnDestroy() { if (all[(int)ware] == this) all[(int)ware] = null; }

        /// Takes as many away as there are, at most so many. Returns how many.
        public int Take(int many) { if (Endless) return many; many = Mathf.Min(many, count); count -= many; Show(); return many; }
        public void Put(int many) { if (Endless) return; count = Mathf.Min(count + many, pieces.Length); Show(); }

        internal bool Free(Townsman who) => User == null || User == who;
        internal void Leave(Townsman who) { if (User == who) User = null; }

        void Show() { for (int i = 0; i < pieces.Length; i++) if (pieces[i] != null && pieces[i].activeSelf != i < count) pieces[i].SetActive(i < count); }
    }
}
