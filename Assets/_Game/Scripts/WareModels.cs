using UnityEngine;

namespace ProtectTheKing
{
    /// The meshes of everything that can be bought, and of what blows do to the carriage. One asset in Resources, made by the command "wares". It is only loaded when somebody needs something of it.
    public sealed class WareModels : ScriptableObject
    {
        internal const string At = "Wares";

        /// By the Number of the Goods. The first of each shelf is empty: the scene has it.
        [SerializeField] internal Mesh[] blades, bows, guns, irons, panes, scars; // scars: claws, dent, hole, and the same on steel
        /// What is fixed to the carriage, see Fitting.
        [SerializeField] internal Mesh[] fittings;
        [SerializeField] internal Mesh shoe; // stands for the horses in the shop
        [SerializeField] internal Mesh potion, sword, bow, gun; // the last three: the usual ones, for the pictures in the shop
        [SerializeField] internal Material figure, glass, hand; // the palette of all figures, what glows, and what is held before the eye

        static WareModels one;
        internal static WareModels Now => one != null ? one : one = Resources.Load<WareModels>(At);

        /// The place of a fitting in the row: four for each shelf from Wheels on, by its number, and the second kinds after all of them.
        internal static int PlaceOf(Shelf shelf, int number, bool second) => (shelf - Shelf.Wheels) * 4 + number + (second ? 24 : 0);
        internal const int Places = 48;
        /// second: the greater wheel, or the part of a roof that moves. Null: there is nothing to see.
        internal Mesh Fitting(Shelf shelf, int number, bool second = false) { int i = PlaceOf(shelf, number, second); return fittings != null && i < fittings.Length ? fittings[i] : null; }

        internal static Mesh MeshOf(Goods ware)
        {
            var now = Now;
            if (now == null) return null;
            if (ware.Shelf == Shelf.Pull) return ware.Number == 0 ? now.shoe : EngineModels.Whole(ware.Number);
            if (ware.Shelf >= Shelf.Wheels) return now.Fitting(ware.Shelf, ware.Number, ware.Shelf == Shelf.Wheels || ware.Shelf == Shelf.Roof);
            var shelf = ware.Shelf == Shelf.Blades ? now.blades : ware.Shelf == Shelf.Bows ? now.bows : ware.Shelf == Shelf.Guns ? now.guns : ware.Shelf == Shelf.Walls ? now.irons : null;
            if (shelf == null) return null;
            if (ware.Number == 0) return ware.Shelf == Shelf.Blades ? now.sword : ware.Shelf == Shelf.Bows ? now.bow : ware.Shelf == Shelf.Guns ? now.gun : null;
            return ware.Number < shelf.Length ? shelf[ware.Number] : null;
        }
    }
}
