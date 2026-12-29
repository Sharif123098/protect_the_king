using UnityEngine;

namespace ProtectTheKing
{
    /// What lies and grows beside the roads, close enough to look at: mushrooms, branches, bones, flowers, milestones and lost things.
    /// Only drawn, never touched. The places are worked out once by RoadsideBuilder.
    public sealed class RoadsideThings : ScriptableObject
    {
        public Mesh[] meshes;
        public Material look;
        [Tooltip("Where each square of 16 m begins in the list, one more at the end")] public int[] begins;
        public int across;
        [Tooltip("xyz place, w: kind + turn / 7 (0..1)")] public Vector4[] spots;
        [Tooltip("Size and how the ground leans there")] public Vector3[] stands;
    }
}
