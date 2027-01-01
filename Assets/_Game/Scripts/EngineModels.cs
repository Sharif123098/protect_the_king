using UnityEngine;

namespace ProtectTheKing
{
    /// The meshes of the steam engine, made by the command "wares". They have an asset of their own in Resources, so that whoever drives with horses never loads them.
    public sealed class EngineModels : ScriptableObject
    {
        internal const string At = "Engine";

        /// The carriage as it looks behind the engine, and the engine: what stands still, the driving wheels, the small ones, a rod.
        [SerializeField] internal Mesh body, hull, great, small, rod;

        static EngineModels one;
        static Mesh whole;
        internal static EngineModels Now => one != null ? one : one = Resources.Load<EngineModels>(At);

        /// All of it in one piece, for its picture in the shop.
        internal static Mesh Whole
        {
            get
            {
                if (whole != null || Now == null) return whole;
                whole = EngineShape.Picture(one.hull, one.great, one.small, one.rod);
                whole.hideFlags = HideFlags.DontSave;
                return whole;
            }
        }
    }
}
