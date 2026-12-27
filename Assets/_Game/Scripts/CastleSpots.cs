using System;
using UnityEngine;
using Object = UnityEngine.Object;
using Random = UnityEngine.Random;

namespace ProtectTheKing
{
    /// What one can do at a place in the castle. Seat: something to sit on lies behind it. Spar: always two after each other, face to face. Walk: one after the other round the wards.
    /// Horse and Rail: a man stands at the head of the horse, which stands at look and faces turn. Front: where one stands to hold the gate. Breach: where something may come over the wall. Hide: a dark corner that nobody looks into. Pit: a fire for a pot or a blaze, Rail: where the king's horses wait.
    public enum Nook { Fire, Seat, Spar, Dummy, Grind, Walk, Watch, Horse, King, Rail, Load, Front, Outside, Breach, Hide, Kitchen, Wood, Forge, Lamp, Mend, Well, Pit, Stall }

    /// The places of the castle where men, king and creatures find something to do. TownBuilder looks for them; everybody asks here and claims what he uses, so that no two stand in one spot.
    public sealed class CastleSpots : MonoBehaviour
    {
        [Serializable] public struct Spot { public Nook nook; public Vector3 at, look, turn; public Activity deed; public Vector3 aside; } // deed: what the king does there, aside: for whoever joins him

        [SerializeField] Spot[] spots = new Spot[0];
        Object[] owners;

        public static CastleSpots Instance { get; private set; }
        public int Count => spots.Length;
        public Spot this[int i] => spots[i];

        /// For the builder.
        public void Assign(Spot[] all) => spots = all;

        void Awake() { Instance = this; owners = new Object[spots.Length]; }
        void OnDestroy() { if (Instance == this) Instance = null; }

        public bool Free(int i) => owners[i] == null;
        public void Claim(int i, Object who) => owners[i] = who;
        public void Leave(int i, Object who) { if (i >= 0 && i < owners.Length && owners[i] == who) owners[i] = null; }
        public Vector3 Way(int i) { Vector3 way = Walker.Flat(spots[i].look - spots[i].at); return way.sqrMagnitude > 0.01f ? way.normalized : Vector3.forward; }

        /// A free place of a kind, rather a near one but not always the same, or -1. pair: the one after it must be free too.
        public int Find(Nook nook, Vector3 near, float reach, bool pair = false)
        {
            int best = -1;
            float least = float.MaxValue;
            for (int i = 0; i < spots.Length; i++)
            {
                if (spots[i].nook != nook || owners[i] != null || pair && (i + 1 >= spots.Length || spots[i + 1].nook != nook || owners[i + 1] != null || !First(i))) continue;
                float away = Walker.Flat(spots[i].at - near).magnitude;
                if (away > reach) continue;
                float worth = away * 0.4f + Random.Range(0f, 26f);
                if (worth < least) { least = worth; best = i; }
            }
            return best;
        }

        /// The first of a pair: an even number of the same kind stands before it.
        bool First(int i) { int n = 0; while (i - n - 1 >= 0 && spots[i - n - 1].nook == spots[i].nook) n++; return n % 2 == 0; }

        /// The nearest of a kind, whoever stands there, or -1.
        public int Nearest(Nook nook, Vector3 to)
        {
            int best = -1;
            float least = float.MaxValue;
            for (int i = 0; i < spots.Length; i++)
            {
                if (spots[i].nook != nook) continue;
                float away = (spots[i].at - to).sqrMagnitude;
                if (away < least) { least = away; best = i; }
            }
            return best;
        }

        /// Any of a kind that lies between two distances from a place, or -1.
        public int Some(Nook nook, Vector3 from, float nearest, float farthest)
        {
            int found = -1, many = 0;
            for (int i = 0; i < spots.Length; i++)
            {
                if (spots[i].nook != nook) continue;
                float away = (spots[i].at - from).magnitude;
                if (away >= nearest && away <= farthest && Random.Range(0, ++many) == 0) found = i;
            }
            return found;
        }
    }
}
