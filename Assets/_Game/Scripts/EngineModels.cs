using UnityEngine;

namespace ProtectTheKing
{
    /// The meshes of the steam engine, made by the command "wares". They have an asset of their own in Resources, so that whoever drives with horses never loads them.
    public sealed class EngineModels : ScriptableObject
    {
        internal const string At = "Engine";

        /// The carriage as it looks behind the engine, and the engine: what stands still, the driving wheels, the small ones, a rod.
        [SerializeField] internal Mesh body, hull, great, small, rod;
        /// The closed one: its hull, and the glass of its cab. Everything that turns is the same.
        [SerializeField] internal Mesh closed, glass;
        /// The long carriage behind the closed one, its windows, and what moves on it: the sliding doors, the lid of the hatch, the covered passage.
        [SerializeField] internal Mesh saloon, windows, tail, sides, lid, bellows;

        static EngineModels one;
        static readonly Mesh[] wholes = new Mesh[2];
        internal static EngineModels Now => one != null ? one : one = Resources.Load<EngineModels>(At);

        /// All of it in one piece, for its picture in the shop.
        internal static Mesh Whole(int number)
        {
            int i = number == 2 ? 1 : 0;
            if (wholes[i] != null || Now == null) return wholes[i];
            wholes[i] = EngineShape.Picture(i == 1 ? one.closed : one.hull, one.great, one.small, one.rod);
            wholes[i].hideFlags = HideFlags.DontSave;
            return wholes[i];
        }
    }
}
