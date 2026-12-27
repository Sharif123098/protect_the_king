using UnityEngine;

namespace ProtectTheKing
{
    /// The place where a road ends and the king is needed: who receives him, where he stands, and what changes there when he has done his errand. One for each Goal in the world.
    public class Destination : MonoBehaviour
    {
        [SerializeField] protected Goal goal;
        [SerializeField] protected string host; // the title of the Townsman who receives the king
        [SerializeField] protected Vector3 kingAt, hostAt, work; // where the king stands, where the host stands, and the thing it is all about
        public Goal Goal => goal;
        public string Host => host;
        public Vector3 KingAt => kingAt;
        public Vector3 HostAt => hostAt;
        /// The bell, the beacon, the gate of the mine: what the camera looks at when the errand is done.
        public Vector3 Work => work;

        /// For the builder.
        public void Setup(Goal goal, string host, Vector3 king, Vector3 stands, Vector3 thing) { this.goal = goal; this.host = host; kingAt = king; hostAt = stands; work = thing; }

        public static Destination Of(Goal goal) { foreach (var one in FindObjectsByType<Destination>(FindObjectsInactive.Include, FindObjectsSortMode.None)) if (one.goal == goal) return one; return null; }

        /// The errand is done: the bell rings, the beacon burns, the mine opens. atOnce: it was done some time ago.
        public virtual void Fulfil(bool atOnce) { }
    }
}
