using UnityEngine;

namespace ProtectTheKing
{
    /// The reins of the two horses: from the fists of whoever drives, over a ring at the withers, to the bit. They follow every nod of a head.
    [DefaultExecutionOrder(80)] // after the horses and the coachman have moved
    public sealed class Reins : MonoBehaviour
    {
        static readonly Vector3 Hands = new Vector3(0, 1.93f, 2.05f), Ring = new Vector3(0.2f, 1.5f, 0.42f);

        [SerializeField] Transform[] straps; // two for each horse: to the ring, and on to the bit
        [SerializeField] Horse[] horses;
        [SerializeField] Figure coachman;
        [SerializeField] Transform body;

        public void Build(Transform carriage, Horse[] pair, Material material)
        {
            body = carriage;
            horses = pair;
            var s = new Shape(true) { Group = 1 };
            s.Rod(new Vector3(0, 1, 0), new Vector3(0, 1, 1), 0.008f, 0.008f, Ink.Leather, 4);
            var mesh = s.Finish("Rein", null);
            var spots = mesh.vertices;
            for (int i = 0; i < spots.Length; i++) spots[i].y -= 1;
            mesh.vertices = spots;
            mesh.RecalculateBounds();
            Figure.Meshes[mesh.name] = mesh;
            straps = new Transform[4];
            for (int i = 0; i < 4; i++)
            {
                var strap = new GameObject("Rein", typeof(MeshFilter), typeof(MeshRenderer));
                strap.transform.SetParent(transform, false);
                strap.GetComponent<MeshFilter>().sharedMesh = mesh;
                var drawn = strap.GetComponent<MeshRenderer>();
                drawn.sharedMaterial = material;
                drawn.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                straps[i] = strap.transform;
            }
        }

        public void Hold(Figure man) => coachman = man;

        /// Nobody holds them while an engine pulls.
        internal void Show(bool on) { enabled = on; foreach (var strap in straps) strap.gameObject.SetActive(on); }

        void LateUpdate()
        {
            if (straps == null || horses == null) return;
            var cart = Cart.Instance;
            bool mine = coachman == null || cart != null && cart.Driving;
            for (int i = 0; i < 2; i++)
            {
                if (horses[i] == null) continue;
                bool shown = cart == null || !cart.Loose(i);
                if (straps[i * 2].gameObject.activeSelf != shown) { straps[i * 2].gameObject.SetActive(shown); straps[i * 2 + 1].gameObject.SetActive(shown); }
                if (!shown) continue;
                int side = i * 2 - 1;
                Vector3 hand = mine ? body.TransformPoint(Hands + new Vector3(side * 0.11f, 0, 0)) : coachman.Hand(i == 1);
                Vector3 ring = horses[i].transform.TransformPoint(new Vector3(side * Ring.x, Ring.y, Ring.z));
                Lay(straps[i * 2], hand, ring);
                Lay(straps[i * 2 + 1], ring, horses[i].Bit + horses[i].transform.right * (side * 0.09f));
            }
        }

        static void Lay(Transform strap, Vector3 from, Vector3 to)
        {
            Vector3 way = to - from;
            float length = way.magnitude;
            if (length < 0.01f) return;
            strap.SetPositionAndRotation(from, Quaternion.LookRotation(way));
            strap.localScale = new Vector3(1, 1, length);
        }
    }
}
