using UnityEngine;

namespace ProtectTheKing
{
    /// The carriage behind the closed engine: a long car of blue steel, closed from end to end. Behind a room for the guard with a sliding door and a ladder, in the middle the king's saloon,
    /// in front a lobby with doors on both sides and a covered passage into the cab. Its roof is a deck with a railing: from there one keeps watch.
    /// Frame, wheels, the two walls with doors and the king's seat are where they are in the other carriages, so everything that is fixed to those fits.
    static class SaloonShape
    {
        const float Floor = CartBody.Floor, Wall = 1.16f, Rear = -2.66f, Head = 2.62f; // its walls: half its width, and where it ends behind and in front
        const float Sill = CartBody.SillHigh, Lintel = CartBody.LintelHigh, Ceiling = CartBody.CeilingHigh, Back = CartBody.CabinRear, Front = CartBody.CabinHead, Rail = Deck + 0.95f;
        /// The height of the deck on the roof.
        internal const float Deck = Ceiling + 0.1f;
        /// What is made for the walls of the common cabin stands so much further out here.
        internal const float Wider = Wall / CartBody.WallHalf;
        /// How far the doors slide: the one behind to the left, those of the lobby to the rear.
        internal const float TailSlides = 0.84f, SideSlides = 0.62f;
        const float TailLeft = 0, TailRight = 0.8f, SideFrom = 1.98f, SideTo = 2.57f, Way = 0.42f, High = Floor + 1.9f; // doorways
        const float HatchLeft = 0.28f, HatchRight = 0.98f, HatchRear = -2.44f, HatchHead = -1.78f;
        /// Around which the lid of the hatch turns, and where the covered passage begins.
        internal static readonly Vector3 Lid = V(HatchRight, Deck + 0.05f, (HatchRear + HatchHead) / 2);
        /// The ladder: where one stands before it, and where one steps from it onto the roof.
        internal static readonly Vector2 Foot = new Vector2(0.56f, -2.1f), Landing = new Vector2(0.02f, -2.05f);

        static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

        /// Where one can stand below: x from, x to, z from, z to. In front it goes on over the plate into the cab.
        internal static readonly Vector4[] Rooms =
        {
            new Vector4(-0.78f, 0.72f, -2.5f, -1.45f), new Vector4(0.3f, 0.54f, -1.6f, -0.9f), // the room of the guard, and the door to the king
            new Vector4(0.1f, 0.74f, -1, 0.97f), new Vector4(-0.9f, 0.74f, 0.42f, 0.82f), new Vector4(0.3f, 0.54f, 0.85f, 1.6f), // the saloon, and its front door
            new Vector4(-0.84f, 0.84f, 1.42f, 2.46f), new Vector4(-0.26f, 0.26f, 2.4f, 2.8f), // the lobby, and the passage
        };
        /// The same on the roof: around the hatch, and between what the shop puts up there.
        internal static readonly Vector4[] Above =
        {
            new Vector4(-0.86f, 0.12f, -2.48f, 0.45f), new Vector4(0, 0.86f, -1.6f, 0.45f), new Vector4(-0.52f, 0.52f, 0.4f, 1.65f), new Vector4(-0.86f, 0.86f, 1.6f, 2.44f)
        };

        internal static Mesh Body(string name)
        {
            var s = new Shape(true) { Group = 1, Steely = true };
            CartBody.Chassis(s);
            for (int i = 0; i < 9; i++) s.Box(V((i - 4) * 0.254f, Floor - 0.04f, (Rear + Head) / 2), V(0.246f, 0.07f, Head - Rear), Ink.Wood, null, i % 2 * 0.06f - 0.05f);
            for (int side = -1; side <= 1; side += 2) Side(s, side);
            Ends(s);
            foreach (float z in new[] { Back, Front }) Partition(s, z);
            Roof(s);
            Watch(s);
            Steps(s);
            CartBody.Armchair(s);
            King(s);
            Guards(s);
            Lobby(s);
            return s.Finish(name, null);
        }

        // ---- Outside

        /// One long wall: steel with painted fields below, windows between posts, a band of steel with a cornice above.
        static void Side(Shape s, int side)
        {
            s.Group = 2;
            float x = side * Wall, outer = x + side * 0.03f, from = Rear, to = SideFrom, middle = (from + to) / 2, length = to - from;
            s.Box(V(x, (Floor - 0.12f + Sill) / 2, middle), V(0.06f, Sill - Floor + 0.12f, length), Ink.DeepBlue, null, -0.03f);
            s.Box(V(x - side * 0.035f, (Floor + Sill) / 2, middle), V(0.02f, Sill - Floor - 0.04f, length - 0.06f), Ink.Wood, null, -0.12f); // panelling inside
            s.Box(V(x, (Lintel + Ceiling) / 2, (Rear + Head) / 2), V(0.06f, Ceiling - Lintel, Head - Rear), Ink.DeepBlue, null, 0.02f);
            s.Box(V(x - side * 0.035f, (Lintel + Ceiling) / 2, (Rear + Head) / 2), V(0.02f, Ceiling - Lintel - 0.02f, Head - Rear - 0.06f), Ink.Wood, null, -0.16f);
            // Fields of the king's colour, each in a frame with rivets.
            float[] posts = { Rear, -1.96f, Back, -0.02f, Front, SideFrom };
            for (int i = 0; i + 1 < posts.Length; i++)
            {
                float a = posts[i] + 0.09f, b = posts[i + 1] - 0.09f, z = (a + b) / 2;
                s.Box(V(outer, Floor + 0.45f, z), V(0.02f, 0.66f, b - a), Ink.DeepRed, null, i % 2 * 0.03f - 0.02f);
                foreach (float y in new[] { Floor + 0.11f, Floor + 0.79f }) s.Rod(V(outer + side * 0.008f, y, a), V(outer + side * 0.008f, y, b), 0.009f, 0.009f, Ink.Gold, 5);
                foreach (float end in new[] { a, b }) s.Rod(V(outer + side * 0.008f, Floor + 0.11f, end), V(outer + side * 0.008f, Floor + 0.79f, end), 0.009f, 0.009f, Ink.Gold, 5);
                // The window above it: a frame with round corners in spirit, and a curtain tied to its side.
                foreach (float end in new[] { posts[i] + 0.05f, posts[i + 1] - 0.05f }) s.Box(V(x, (Sill + Lintel) / 2, end), V(0.07f, Lintel - Sill, 0.1f), Ink.DeepBlue, null, 0.02f);
                foreach (float end in new[] { a + 0.03f, b - 0.03f }) s.Box(V(outer, (Sill + Lintel) / 2, end), V(0.016f, Lintel - Sill, 0.02f), Ink.Gold);
                if (i == 0 || i == 1 || i == 4) continue;
                foreach (float end in new[] { a + 0.07f, b - 0.07f }) for (int k = 0; k < 3; k++) s.Box(V(x - side * 0.06f, Sill + 0.42f, end + (k - 1) * 0.04f), V(0.03f, Lintel - Sill - 0.04f, 0.042f), Ink.Crimson, null, k * 0.06f - 0.08f, 1.15f);
            }
            foreach (float y in new[] { Sill, Lintel }) s.Box(V(outer, y, (Rear + Head) / 2 - (y == Sill ? (Head - SideFrom) / 2 : 0)), V(0.05f, 0.035f, y == Sill ? length : Head - Rear), Ink.Gold, null, -0.03f);
            for (int i = 0; i < 22; i++) s.Ball(V(outer + side * 0.003f, Ceiling - 0.09f, Rear + 0.12f + i * 0.24f), V(0.009f, 0.013f, 0.013f), Ink.Gold, -90, 5, 3);
            s.Box(V(x, Floor - 0.15f, middle), V(0.075f, 0.05f, length), Ink.Iron); // the beam it stands on
            // The doorway of the lobby.
            s.Box(V(x, (Floor + Lintel) / 2, Head - 0.02f), V(0.075f, Lintel - Floor, 0.06f), Ink.DeepBlue);
            s.Box(V(x, (Floor + Lintel) / 2, SideFrom), V(0.08f, Lintel - Floor, 0.05f), Ink.DeepBlue, null, 0.03f);
            s.Rod(V(outer + side * 0.035f, Lintel + 0.03f, SideFrom - SideSlides), V(outer + side * 0.035f, Lintel + 0.03f, Head), 0.014f, 0.014f, Ink.Iron, 6); // the rail the door hangs on
            s.Rod(V(outer + side * 0.05f, Floor + 0.35f, SideTo + 0.02f), V(outer + side * 0.05f, Floor + 1.15f, SideTo + 0.02f), 0.014f, 0.014f, Ink.Gold, 6); // to hold on to
            // The lantern on its bracket, and the crown on the door of the king's own room.
            s.Rod(V(outer, 2.5f, Front), V(side * 1.36f, 2.58f, Front), 0.02f, 0.016f, Ink.Iron, 5);
            CartBody.Lantern(s, V(side * 1.36f, 2.58f, Front));
            CartBody.Crown(s, V(side * (Wall + 0.046f), Floor + 0.4f, -0.64f), side);
            CartBody.Crown(s, V(side * (Wall + 0.046f), Floor + 0.4f, 0.59f), side);
        }

        /// Behind a wall with a sliding door, in front one with the way into the engine.
        static void Ends(Shape s)
        {
            s.Group = 3;
            void Piece(float a, float b, float low, float high, float z, bool painted)
            {
                s.Box(V((a + b) / 2, (low + high) / 2, z), V(b - a, high - low, 0.06f), Ink.DeepBlue, null, -0.02f);
                if (painted) s.Box(V((a + b) / 2, (low + high) / 2, z + Mathf.Sign(z) * 0.03f), V(b - a - 0.14f, high - low - 0.2f, 0.02f), Ink.DeepRed, null, -0.03f);
            }
            float rear = Rear + 0.02f, head = Head;
            // Behind: a window on the left, the doorway, a narrow piece, and all of it again closed above.
            Piece(-Wall, TailLeft, Floor - 0.1f, Sill, rear, true);
            Piece(-Wall, TailLeft - 0.86f, Sill, Lintel, rear, false); Piece(TailLeft - 0.1f, TailLeft, Sill, Lintel, rear, false);
            Piece(TailRight, Wall, Floor - 0.1f, Lintel, rear, false);
            Piece(-Wall, Wall, Lintel, Ceiling, rear, false);
            s.Box(V(-0.48f, Sill, rear - 0.035f), V(0.94f, 0.03f, 0.04f), Ink.Gold); s.Rod(V(-0.9f, Lintel + 0.03f, rear - 0.07f), V(TailRight + 0.05f, Lintel + 0.03f, rear - 0.07f), 0.014f, 0.014f, Ink.Iron, 6);
            foreach (float x in new[] { TailLeft, TailRight }) s.Box(V(x, (Floor + Lintel) / 2, rear), V(0.05f, Lintel - Floor, 0.085f), Ink.Umber);
            s.Rod(V(0.98f, Floor + 0.3f, rear - 0.08f), V(0.98f, Floor + 1.2f, rear - 0.08f), 0.016f, 0.016f, Ink.Gold, 6);
            // In front: two windows, and the frame the covered passage is sewn to.
            for (int side = -1; side <= 1; side += 2)
            {
                float a = side < 0 ? -Wall : Way, b = side < 0 ? -Way : Wall;
                Piece(a, b, Floor - 0.1f, Sill, head, true);
                Piece(side < 0 ? a : b - 0.14f, side < 0 ? a + 0.14f : b, Sill, Lintel, head, false); Piece(side < 0 ? b - 0.1f : a, side < 0 ? b : a + 0.1f, Sill, Lintel, head, false);
                s.Box(V((a + b) / 2, Sill, head + 0.03f), V(b - a, 0.03f, 0.04f), Ink.Gold);
                s.Box(V(side * Way, (Floor + High) / 2, head), V(0.07f, High - Floor, 0.1f), Ink.Umber);
            }
            Piece(-Wall, Wall, High, Ceiling, head, false);
            s.Box(V(0, High, head), V(Way * 2 + 0.07f, 0.07f, 0.1f), Ink.Umber);
            foreach (int side in new[] { -1, 1 }) Piece(side < 0 ? -Wall : Way, side < 0 ? -Way : Wall, Lintel, High, head, false);
            foreach (float x in new[] { -Wall, Wall }) foreach (float z in new[] { rear, head }) s.Rod(V(x, Floor - 0.12f, z), V(x, Ceiling + 0.02f, z), 0.05f, 0.05f, Ink.Steel, 9);
        }

        /// A deck of boards over the whole length, with a hatch, and a railing around it that one can lean on and shoot over.
        static void Roof(Shape s)
        {
            s.Group = 4;
            const float thick = Deck - Ceiling;
            // The ceiling, and the boards: the hatch is left out of both.
            void Slab(float a, float b, float rear, float head)
            {
                s.Box(V((a + b) / 2, Ceiling + thick * 0.35f, (rear + head) / 2), V(b - a, thick * 0.6f, head - rear), Ink.Umber, null, -0.1f);
                int boards = Mathf.Max(1, Mathf.RoundToInt((b - a) / 0.2f));
                float wide = (b - a) / boards;
                for (int i = 0; i < boards; i++) s.Box(V(a + (i + 0.5f) * wide, Deck - 0.018f, (rear + head) / 2), V(wide - 0.008f, 0.036f, head - rear), Ink.Wood, null, (i * 7 % 5) * 0.03f - 0.1f);
            }
            Slab(-Wall, HatchLeft, Rear, Head); Slab(HatchLeft, Wall, HatchHead, Head); Slab(HatchLeft, HatchRight, Rear, HatchRear); Slab(HatchRight, Wall, Rear, HatchHead);
            foreach (float z in new[] { HatchRear, HatchHead }) s.Box(V((HatchLeft + HatchRight) / 2, Deck + 0.01f, z), V(HatchRight - HatchLeft + 0.06f, 0.07f, 0.05f), Ink.Steel);
            foreach (float x in new[] { HatchLeft, HatchRight }) s.Box(V(x, Deck + 0.01f, (HatchRear + HatchHead) / 2), V(0.05f, 0.07f, HatchHead - HatchRear), Ink.Steel);
            for (int i = 0; i < 6; i++) { float z = Rear + 0.3f + i * 0.93f; if (z < HatchRear || z > HatchHead) s.Box(V(0, Ceiling - 0.035f, z), V(Wall * 2 - 0.1f, 0.07f, 0.07f), Ink.Umber); } // beams one sees from below
            // A gutter with a golden edge.
            for (int side = -1; side <= 1; side += 2) s.Box(V(side * (Wall + 0.03f), Ceiling + 0.04f, (Rear + Head) / 2), V(0.1f, 0.07f, Head - Rear + 0.05f), Ink.Steel);
            foreach (float z in new[] { Rear + 0.02f, Head }) s.Box(V(0, Ceiling + 0.04f, z), V(Wall * 2 + 0.1f, 0.07f, 0.09f), Ink.Steel);
            s.Group = 5;
            const float x0 = 1.09f, rear = Rear + 0.07f, head = Head - 0.05f;
            for (int side = -1; side <= 1; side += 2)
            {
                foreach (float y in new[] { Deck + 0.32f, Deck + 0.63f, Rail }) s.Rod(V(side * x0, y, rear), V(side * x0, y, head), y == Rail ? 0.028f : 0.013f, y == Rail ? 0.028f : 0.013f, y == Rail ? Ink.Umber : Ink.Steel, y == Rail ? 8 : 5);
                for (int i = 0; i < 7; i++) { float z = Mathf.Lerp(rear, head, i / 6f); s.Rod(V(side * x0, Deck - 0.02f, z), V(side * x0, Rail, z), 0.022f, 0.019f, Ink.Steel, 7); s.Ball(V(side * x0, Rail + 0.035f, z), V(0.034f, 0.04f, 0.034f), Ink.Gold, -90, 8, 5); }
            }
            foreach (float y in new[] { Deck + 0.32f, Deck + 0.63f, Rail }) s.Rod(V(-x0, y, rear), V(x0, y, rear), y == Rail ? 0.028f : 0.013f, y == Rail ? 0.028f : 0.013f, y == Rail ? Ink.Umber : Ink.Steel, y == Rail ? 8 : 5);
            foreach (float x in new[] { -0.36f, 0.36f }) s.Rod(V(x, Deck - 0.02f, rear), V(x, Rail, rear), 0.018f, 0.016f, Ink.Steel, 6);
        }

        /// The place of the lookout, in front: plates of steel to stand behind, a box for powder that is also a seat, and a lamp at every corner.
        static void Watch(Shape s)
        {
            s.Group = 6;
            const float head = Head - 0.05f;
            for (int i = -2; i <= 2; i++)
            {
                s.Box(V(i * 0.436f, Deck + 0.46f, head), V(0.424f, 0.88f, 0.03f), Ink.DeepBlue, null, (i + 2) % 2 * 0.03f - 0.02f);
                s.Box(V(i * 0.436f, Deck + 0.46f, head + 0.018f), V(0.28f, 0.6f, 0.014f), Ink.DeepRed, null, -0.03f);
                foreach (float x in new[] { -0.19f, 0.19f }) foreach (float y in new[] { 0.08f, 0.84f }) s.Ball(V(i * 0.436f + x, Deck + y, head + 0.016f), V(0.012f, 0.012f, 0.009f), Ink.Gold, -90, 6, 3);
            }
            s.Rod(V(-1.09f, Rail, head), V(1.09f, Rail, head), 0.03f, 0.03f, Ink.Umber, 8);
            for (int side = -1; side <= 1; side += 2)
            {
                s.Box(V(side * 1.09f, Deck + 0.46f, head - 0.42f), V(0.03f, 0.88f, 0.8f), Ink.DeepBlue, null, 0.01f);
                foreach (float z in new[] { Rear + 0.07f, head })
                {
                    float x = side * 1.09f;
                    s.Rod(V(x, Rail, z), V(x, Rail + 0.34f, z), 0.02f, 0.016f, Ink.Iron, 6);
                    s.Rod(V(x, Rail + 0.33f, z), V(x + side * 0.1f, Rail + 0.37f, z), 0.014f, 0.012f, Ink.Iron, 5);
                    CartBody.Lantern(s, V(x + side * 0.1f, Rail + 0.37f, z));
                }
            }
        }

        static void Steps(Shape s)
        {
            s.Group = 7;
            for (int i = 0; i < 3; i++) s.Box(V(0.4f, Floor - 0.12f - i * 0.24f, Rear - 0.1f - i * 0.1f), V(0.78f, 0.05f, 0.24f), Ink.Wood, null, i * 0.04f);
            foreach (float x in new[] { 0, 0.8f }) s.Box(V(x, Floor - 0.36f, Rear - 0.2f), V(0.05f, 0.72f, 0.12f), Ink.Iron, Quaternion.Euler(22, 0, 0));
            for (int side = -1; side <= 1; side += 2)
            {
                for (int i = 0; i < 3; i++) s.Box(V(side * (1 + i * 0.07f), Floor - 0.14f - i * 0.22f, 2.45f), V(0.22f, 0.04f, 0.28f), Ink.Wood, null, i * 0.04f);
                foreach (float z in new[] { 2.3f, 2.6f }) s.Rod(V(side * 0.92f, Floor - 0.1f, z), V(side * 1.16f, Floor - 0.62f, z), 0.02f, 0.02f, Ink.Iron, 5);
                s.Box(V(side * CartBody.Half, CartBody.FrontWheel * 2 + 0.03f, CartBody.Front), V(0.13f, 0.06f, 0.62f), Ink.Iron); // over the front wheels, inside
            }
        }

        // ---- Inside

        /// A wall between two rooms, with its doorway and a window on the left: as in the other carriages, only wider.
        static void Partition(Shape s, float z)
        {
            s.Group = 8;
            float left = CartBody.DoorFrom, right = CartBody.DoorTo, edge = Wall - 0.03f, way = Mathf.Sign(z);
            s.Box(V((left - edge) / 2, (Floor + Sill) / 2, z), V(left + edge, Sill - Floor, 0.06f), Ink.DeepRed, null, -0.05f);
            s.Box(V((left - edge) / 2, (Lintel + Ceiling) / 2, z), V(left + edge, Ceiling - Lintel, 0.06f), Ink.DeepRed, null, -0.07f);
            s.Box(V((right + edge) / 2, (Floor + Ceiling) / 2, z), V(edge - right, Ceiling - Floor, 0.06f), Ink.DeepRed, null, -0.05f);
            s.Box(V((left + right) / 2, Ceiling - 0.07f, z), V(right - left, 0.14f, 0.06f), Ink.DeepRed, null, -0.07f);
            foreach (float x in new[] { left - 0.03f, right + 0.03f }) s.Box(V(x, (Floor + Ceiling) / 2 - 0.03f, z), V(0.06f, Ceiling - Floor - 0.06f, 0.1f), Ink.Umber);
            foreach (float y in new[] { Sill, Lintel }) s.Rod(V(-edge, y, z + way * 0.04f), V(left, y, z + way * 0.04f), 0.02f, 0.02f, Ink.Gold, 6);
            s.Box(V(-edge + 0.05f, (Sill + Lintel) / 2, z), V(0.1f, Lintel - Sill, 0.06f), Ink.DeepRed, null, -0.05f);
        }

        /// The king's own room: a wide carpet, a table with a map, a table at his elbow, a long bench under the windows, lights on the walls.
        static void King(Shape s)
        {
            s.Group = 9;
            s.Box(V(0.1f, Floor + 0.006f, -0.03f), V(1.44f, 0.014f, 2.2f), Ink.Crimson, null, -0.08f); s.Box(V(0.1f, Floor + 0.012f, -0.03f), V(1.24f, 0.014f, 2), Ink.DeepBlue, null, 0.02f); s.Box(V(0.1f, Floor + 0.018f, -0.03f), V(0.7f, 0.014f, 1.2f), Ink.Crimson, null, -0.03f);
            // The map and its candle.
            s.Box(V(-0.58f, Floor + 0.66f, 1.01f), V(0.94f, 0.05f, 0.28f), Ink.Wood); foreach (float leg in new[] { -1, -0.16f }) s.Box(V(leg, Floor + 0.33f, 1.03f), V(0.05f, 0.64f, 0.05f), Ink.Umber);
            s.Box(V(-0.5f, Floor + 0.69f, 1), V(0.5f, 0.008f, 0.22f), Ink.Pale, Quaternion.Euler(0, 6, 0)); s.Rod(V(-0.92f, Floor + 0.69f, 1.02f), V(-0.92f, Floor + 0.85f, 1.02f), 0.03f, 0.024f, Ink.Gold, 7); s.Ball(V(-0.92f, Floor + 0.9f, 1.02f), V(0.014f, 0.035f, 0.014f), Ink.EmberGlow, -90, 6, 4);
            // At his elbow: a shelf under the window with a jug and a book.
            s.Box(V(-1.02f, Floor + 0.7f, -0.42f), V(0.2f, 0.04f, 0.7f), Ink.Umber); s.Loft(9, Ink.Gold, new[] { new Ring(Floor + 0.72f, 0.045f, 0.045f, 0.045f, -0.58f, 0, 0, 0, -1.02f), new Ring(Floor + 0.79f, 0.06f, 0.06f, 0.06f, -0.58f, 0, 0, 0, -1.02f), new Ring(Floor + 0.88f, 0.028f, 0.028f, 0.028f, -0.58f, 0, 0, 0, -1.02f), new Ring(Floor + 0.92f, 0.04f, 0.04f, 0.04f, -0.58f, 0, 0, 0, -1.02f) });
            s.Box(V(-1.02f, Floor + 0.74f, -0.26f), V(0.13f, 0.045f, 0.18f), Ink.DeepRed, Quaternion.Euler(0, 14, 0));
            // The bench: a chest for powder is its rear end, a quiver stands beside it.
            s.Box(V(0.98f, Floor + 0.19f, 0.2f), V(0.28f, 0.38f, 1.5f), Ink.Umber, null, -0.05f);
            for (int i = 0; i < 3; i++) { s.Box(V(0.97f, Floor + 0.43f, -0.3f + i * 0.5f), V(0.32f, 0.1f, 0.48f), Ink.Crimson, null, i % 2 * 0.04f, 0.93f); s.Box(V(1.09f, Floor + 0.68f, -0.3f + i * 0.5f), V(0.07f, 0.4f, 0.47f), Ink.Crimson, null, i % 2 * 0.04f - 0.03f, 0.92f); }
            s.Box(V(0.98f, Floor + 0.17f, -0.82f), V(0.26f, 0.34f, 0.46f), Ink.Leather); s.Box(V(0.98f, Floor + 0.36f, -0.82f), V(0.27f, 0.06f, 0.48f), Ink.Leather, null, 0.08f, 0.9f);
            foreach (float at in new[] { -0.96f, -0.68f }) s.Box(V(0.98f, Floor + 0.19f, at), V(0.28f, 0.41f, 0.04f), Ink.Iron);
            s.Rod(V(1.02f, Floor, -1.12f), V(1.02f, Floor + 0.4f, -1.12f), 0.06f, 0.07f, Ink.Leather, 8);
            for (int i = 0; i < 7; i++) { float a = i * 2.4f; var foot = V(1.02f + Mathf.Sin(a) * 0.035f, Floor + 0.03f, -1.12f + Mathf.Cos(a) * 0.035f); s.Rod(foot, foot + V(0, 0.66f, 0.02f), 0.007f, 0.007f, Ink.Straw, 4); }
            foreach (float z in new[] { Back + 0.05f, Front - 0.05f }) Sconce(s, V(-0.96f, Floor + 1.9f, z), -Mathf.Sign(z));
            CartBody.Lantern(s, V(CartBody.CabinLamp.x, Ceiling, CartBody.CabinLamp.z));
        }

        /// The room of the guard: the ladder to the roof, a bench over each rear wheel, spears and shields on the wall.
        static void Guards(Shape s)
        {
            s.Group = 10;
            for (int side = -1; side <= 1; side += 2)
            {
                float from = side > 0 ? -1.72f : -2.36f, to = Back - 0.04f;
                s.Box(V(side * 0.99f, Floor + 0.17f, (from + to) / 2), V(0.28f, 0.34f, to - from), Ink.Umber, null, -0.04f);
                s.Box(V(side * 0.98f, Floor + 0.38f, (from + to) / 2), V(0.31f, 0.08f, to - from), Ink.Leather, null, 0.02f, 0.95f);
            }
            s.Box(V(1.04f, Floor + 0.17f, -2.04f), V(0.18f, 0.34f, 0.62f), Ink.Iron, null, -0.05f); // the rear wheel turns behind it
            foreach (float z in new[] { -2.3f, -1.9f }) { s.Rod(V(0.9f, Floor, z), V(0.9f, Deck + 0.04f, z), 0.024f, 0.024f, Ink.Steel, 7); foreach (float y in new[] { Floor + 0.9f, Ceiling - 0.2f }) s.Rod(V(0.9f, y, z), V(Wall - 0.03f, y, z), 0.014f, 0.014f, Ink.Iron, 5); }
            for (int i = 0; i < 8; i++) s.Rod(V(0.9f, Floor + 0.2f + i * 0.26f, -2.3f), V(0.9f, Floor + 0.2f + i * 0.26f, -1.9f), 0.017f, 0.017f, Ink.Wood, 6);
            // Three spears lean in the corner behind the door, a round shield hangs on the inner wall.
            for (int i = 0; i < 3; i++) { Vector3 foot = V(-1.04f + i * 0.07f, Floor, -2.52f), top = foot + V(-0.02f, 1.86f, 0.02f); s.Rod(foot, top, 0.014f, 0.012f, Ink.Wood, 5); s.Rod(top, top + V(0, 0.17f, 0), 0.026f, 0.002f, Ink.Steel, 6); }
            s.Rod(V(0.96f, Floor + 1.3f, Back - 0.035f), V(0.96f, Floor + 1.3f, Back - 0.065f), 0.16f, 0.15f, Ink.DeepRed, 16); s.Rod(V(0.96f, Floor + 1.3f, Back - 0.06f), V(0.96f, Floor + 1.3f, Back - 0.075f), 0.165f, 0.165f, Ink.Steel, 16); s.Ball(V(0.96f, Floor + 1.3f, Back - 0.08f), V(0.045f, 0.045f, 0.035f), Ink.Gold, -90, 8, 5);
            CartBody.Lantern(s, V(-0.3f, Ceiling, -1.95f));
        }

        static void Lobby(Shape s)
        {
            s.Group = 11;
            for (int side = -1; side <= 1; side += 2) { s.Box(V(side * 1, Floor + 0.17f, 1.58f), V(0.26f, 0.34f, 0.62f), Ink.Umber, null, -0.04f); s.Box(V(side * 0.99f, Floor + 0.38f, 1.58f), V(0.29f, 0.08f, 0.64f), Ink.Leather, null, 0.02f, 0.95f); }
            s.Box(V(0, Floor + 0.006f, 1.95f), V(1, 0.014f, 1.1f), Ink.DeepRed, null, -0.1f);
            Sconce(s, V(-0.62f, Floor + 1.72f, Front + 0.05f), 1);
            CartBody.Lantern(s, V(0, Ceiling, 2));
        }

        /// A candle on a golden arm. way: to which side of its wall.
        static void Sconce(Shape s, Vector3 at, float way)
        {
            s.Ball(at, V(0.05f, 0.07f, 0.015f), Ink.Gold, -90, 9, 5);
            s.Tube(Ink.Gold, 5, new[] { at, at + V(0, -0.03f, way * 0.05f), at + V(0, 0.01f, way * 0.09f) }, new[] { 0.009f, 0.009f, 0.009f });
            s.Rod(at + V(0, 0.01f, way * 0.09f), at + V(0, 0.09f, way * 0.09f), 0.013f, 0.012f, Ink.Bone, 7);
            s.Ball(at + V(0, 0.115f, way * 0.09f), V(0.01f, 0.026f, 0.01f), Ink.EmberGlow, -90, 6, 4);
        }

        // ---- What moves

        /// The sliding door behind, closed, in the place of the carriage.
        internal static Mesh TailDoor(string name)
        {
            var s = new Shape(true) { Group = 1, Steely = true };
            Leaf(s, V((TailLeft + TailRight) / 2, 0, Rear - 0.055f), Quaternion.identity, TailRight - TailLeft + 0.06f);
            return s.Finish(name, null);
        }

        /// Both doors of the lobby, closed. They slide together.
        internal static Mesh SideDoors(string name)
        {
            var s = new Shape(true) { Group = 1, Steely = true };
            for (int side = -1; side <= 1; side += 2) Leaf(s, V(side * (Wall + 0.07f), 0, (SideFrom + SideTo) / 2), Quaternion.Euler(0, -90 * side, 0), SideTo - SideFrom + 0.05f);
            return s.Finish(name, null);
        }

        /// One leaf that hangs on two wheels: steel, a painted field, a window behind bars. It looks along -z.
        static void Leaf(Shape s, Vector3 at, Quaternion turn, float wide)
        {
            void Put(Vector3 middle, Vector3 size, Ink ink, float shade = 0) => s.Box(at + turn * middle, size, ink, turn, shade);
            const float low = Floor + 0.01f, high = Lintel + 0.01f, sill = Floor + 1.02f;
            Put(V(0, (low + sill) / 2, 0), V(wide, sill - low, 0.04f), Ink.DeepBlue, 0.02f);
            Put(V(0, (low + sill) / 2, -0.018f), V(wide - 0.18f, sill - low - 0.2f, 0.02f), Ink.DeepRed);
            foreach (float x in new[] { -wide / 2 + 0.06f, wide / 2 - 0.06f }) Put(V(x, (sill + high) / 2, 0), V(0.12f, high - sill, 0.04f), Ink.DeepBlue, 0.02f);
            Put(V(0, high - 0.06f, 0), V(wide, 0.12f, 0.04f), Ink.DeepBlue, 0.02f);
            Put(V(0, (sill + high) / 2 - 0.05f, 0.004f), V(wide - 0.24f, high - sill - 0.1f, 0.008f), Ink.Night, 0.1f); // dark glass
            for (int i = -1; i <= 1; i++) Put(V(i * (wide - 0.24f) * 0.27f, (sill + high) / 2 - 0.05f, -0.014f), V(0.014f, high - sill - 0.1f, 0.014f), Ink.Steel);
            Put(V(0, sill, -0.02f), V(wide, 0.03f, 0.03f), Ink.Gold);
            Put(V(wide / 2 - 0.07f, Floor + 0.86f, -0.035f), V(0.022f, 0.2f, 0.022f), Ink.Gold); Put(V(wide / 2 - 0.07f, Floor + 0.86f, 0.035f), V(0.022f, 0.2f, 0.022f), Ink.Gold);
            foreach (float x in new[] { -wide * 0.3f, wide * 0.3f }) { Vector3 hub = at + turn * V(x, Lintel + 0.045f, 0); s.Rod(hub - turn * V(0, 0, 0.014f), hub + turn * V(0, 0, 0.014f), 0.04f, 0.04f, Ink.Iron, 10); }
        }

        /// The lid of the hatch, closed, as seen from its hinge on the right.
        internal static Mesh LidMesh(string name)
        {
            var s = new Shape(true) { Group = 1, Steely = true };
            const float wide = HatchRight - HatchLeft, length = HatchHead - HatchRear;
            s.Box(V(-wide / 2, 1, 0), V(wide + 0.04f, 0.035f, length + 0.04f), Ink.DeepBlue);
            s.Box(V(-wide / 2, 1.022f, 0), V(wide - 0.14f, 0.016f, length - 0.14f), Ink.Steel, null, -0.05f);
            foreach (float z in new[] { -length * 0.32f, length * 0.32f }) s.Rod(V(0, 1, z - 0.06f), V(0, 1, z + 0.06f), 0.022f, 0.022f, Ink.Iron, 7);
            s.Tube(Ink.Gold, 5, new[] { V(-wide + 0.08f, 1.025f, -0.08f), V(-wide + 0.07f, 1.06f, -0.05f), V(-wide + 0.07f, 1.06f, 0.05f), V(-wide + 0.08f, 1.025f, 0.08f) }, new[] { 0.01f, 0.01f, 0.01f, 0.01f });
            return CartBody.Moved(s.Finish(name, null), V(0, -1, 0));
        }

        internal const float Gap = 0.7f, PassageFrom = Head + 0.03f; // so long the covered passage is drawn, SaloonParts stretches it; where it begins
        const int Folds = 9;

        /// The covered passage between carriage and engine: leather in folds over iron hoops, open below where the plate lies. z runs from 0 at the carriage to Gap at the engine.
        internal static Mesh Bellows(string name)
        {
            var s = new Shape(true) { Group = 1 };
            Vector3[] Hoop(int i, float in_)
            {
                float z = Gap * i / Folds, half = (i % 2 == 0 ? 0.5f : 0.585f) - in_, top = (i % 2 == 0 ? High - 0.02f : High + 0.07f) - in_, low = Floor - 0.1f;
                return new[] { V(-half, low, z), V(-half, top - 0.12f, z), V(-half + 0.12f, top, z), V(half - 0.12f, top, z), V(half, top - 0.12f, z), V(half, low, z) };
            }
            for (int i = 0; i < Folds; i++)
                for (int face = 0; face < 2; face++)
                {
                    Vector3[] a = Hoop(i, face * 0.012f), b = Hoop(i + 1, face * 0.012f);
                    for (int k = 0; k < 5; k++)
                    {
                        Vector3 outward = (a[k] + a[k + 1]) / 2 - V(0, Floor + 0.9f, a[k].z);
                        outward.z = 0;
                        s.Facet(face == 0 ? outward : -outward, face == 0 ? Ink.Leather : Ink.Umber, i % 2 * 0.07f - 0.1f - face * 0.05f, a[k], a[k + 1], b[k + 1], b[k]);
                    }
                }
            return s.Finish(name, null);
        }

        // ---- Glass

        /// The windows of the guard's room and of the lobby. Those of the king's room are the ones that can break, see CartWounds.
        internal static Mesh Glass(string name)
        {
            var sheet = new GlassSheet();
            const float low = Sill + 0.02f, high = Lintel - Sill - 0.04f;
            for (int side = -1; side <= 1; side += 2)
            {
                float x = side * Wall;
                sheet.Pane(V(x, low, Rear + 0.1f), V(0, 0, 0.5f), high); sheet.Pane(V(x, low, -1.86f), V(0, 0, 0.51f), high); sheet.Pane(V(x, low, Front + 0.1f), V(0, 0, 0.58f), high);
                sheet.Pane(V(side * 0.52f, low, Head), V(side * 0.5f, 0, 0), high);
            }
            sheet.Pane(V(-0.86f, low, Rear + 0.02f), V(0.76f, 0, 0), high);
            return sheet.Done(name);
        }
    }
}
