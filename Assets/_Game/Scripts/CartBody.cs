using UnityEngine;

namespace ProtectTheKing
{
    /// Draws the king's carriage: a closed cabin with windows and two doors, the coachman's bench in front, a balcony with steps behind, a pole for two horses, and its wheels.
    public static class CartBody
    {
        public const float Front = 1.78f, Rear = -1.72f, FrontWheel = 0.5f, RearWheel = 0.62f, Half = 1.08f; // axles along z, wheels, how far out they stand
        public const float Floor = 0.95f, Bench = Floor + 0.52f, Hitch = 2.3f, HorseAhead = Hitch + 2.4f, Apart = 0.5f; // heights, where the pole turns, the middle of the horses and how far each is aside
        public const float Side = 1.2f, Tail = -3.05f, Nose = 2.8f; // how far it reaches from its middle, wheels and steps included
        const float Wall = 0.96f, CabinBack = -1.25f, CabinFront = 1.2f, Sill = Floor + 0.92f, Lintel = Floor + 1.74f, Ceiling = Floor + 2.12f, DoorSide = 0.42f, DoorHalf = 0.34f;
        /// The cabin, for what is fixed to its walls later: iron, glass, and the marks of blows.
        internal const float DoorFrom = DoorSide - DoorHalf, DoorTo = DoorSide + DoorHalf, WallHalf = Wall, CabinRear = CabinBack, CabinHead = CabinFront, SillHigh = Sill, LintelHigh = Lintel, CeilingHigh = Ceiling;

        /// The king sits by the left window, the coachman on the left of the bench, the commander beside him when he drives.
        public static readonly Vector3 KingSeat = new Vector3(-0.52f, Bench, -0.42f), CoachSeat = new Vector3(-0.62f, Bench + 0.04f, 1.62f), GuestSeat = new Vector3(-0.1f, Bench + 0.04f, 1.62f);
        public static readonly Vector3 Lamp = new Vector3(1.08f, Floor + 1.35f, 1.5f), CabinLamp = new Vector3(0.1f, Ceiling - 0.3f, 0.1f);
        /// Where the doors hang: their hinge, which is at the right of each doorway.
        public static readonly Vector3 BackHinge = new Vector3(DoorSide + DoorHalf, Floor, CabinBack), FrontHinge = new Vector3(DoorSide + DoorHalf, Floor, CabinFront);

        /// Where one can stand: x from, x to, z from, z to.
        static readonly Vector4[] Deck =
        {
            new Vector4(-0.7f, 0.7f, -2.5f, -1.52f), // balcony
            new Vector4(DoorSide - 0.12f, DoorSide + 0.12f, -1.6f, -0.9f), // back door
            new Vector4(0.1f, 0.7f, -0.98f, 0.93f), new Vector4(-0.68f, 0.7f, 0.42f, 0.93f), // cabin
            new Vector4(DoorSide - 0.12f, DoorSide + 0.12f, 0.85f, 1.6f), // front door
            new Vector4(0.3f, 0.72f, 1.45f, 2.45f), new Vector4(-0.72f, 0.72f, 2.02f, 2.45f), // before the bench
        };

        /// The same with the steam engine: no bench, so the whole front is a balcony, and a plate leads from it into the cab. The last ones are seen from the hinge and turn with the engine.
        const int Within = 5; // so many of Deck are the same with both
        static readonly Vector4[] Porch = { new Vector4(-0.72f, 0.72f, 1.45f, 2.5f), new Vector4(-0.26f, 0.26f, 2.4f, 2.8f) };
        static readonly Vector4[] Cab = { new Vector4(-0.24f, 0.24f, 0.1f, 1.2f), new Vector4(-0.12f, 0.42f, 1.1f, 1.8f), new Vector4(0.3f, 0.6f, 1.5f, 1.8f) };

        /// A place on the deck as one sees it from the hinge, looking where the engine looks. turned: how far it is turned against the carriage, in degrees.
        internal static Vector2 FromHinge(Vector2 at, float turned) => Turn(new Vector2(at.x, at.y - Hitch), -turned);
        internal static Vector2 ToDeck(Vector2 at, float turned) { var to = Turn(at, turned); to.y += Hitch; return to; }
        static Vector2 Turn(Vector2 at, float by) { by *= Mathf.Deg2Rad; float s = Mathf.Sin(by), c = Mathf.Cos(by); return new Vector2(at.x * c + at.y * s, at.y * c - at.x * s); }

        /// One step on the deck (x to the right, y ahead). Along the walls he slides. engine: how far the engine is turned, or nothing when horses pull. saloon: the long carriage behind the closed engine.
        public static Vector2 Walk(Vector2 from, Vector2 step, float? engine = null, bool saloon = false)
        {
            bool OnDeck(Vector2 at) => engine == null ? In(Deck, at, Deck.Length) : (saloon ? In(SaloonShape.Rooms, at, SaloonShape.Rooms.Length) : In(Deck, at, Within) || In(Porch, at, Porch.Length)) || In(Cab, FromHinge(at, engine.Value), Cab.Length);
            if (OnDeck(from + step)) return from + step;
            var x = new Vector2(from.x + step.x, from.y);
            var z = new Vector2(from.x, from.y + step.y);
            if (Mathf.Abs(step.y) > 0.0001f && OnDeck(z)) return z;
            // Before a doorway he is led into it rather than stopped by the post.
            // The way to the engine lies in the middle.
            float way = engine != null && from.y > 1.8f ? ToDeck(new Vector2(0, FromHinge(from, engine.Value).y), engine.Value).x : DoorSide;
            var led = new Vector2(Mathf.MoveTowards(from.x, way, Mathf.Abs(step.y)), from.y);
            if (Mathf.Abs(step.y) > Mathf.Abs(step.x) && Mathf.Abs(from.x - way) < 0.55f && OnDeck(led)) return led;
            return OnDeck(x) ? x : from;
        }

        /// The same on the roof of the long carriage.
        internal static Vector2 WalkAbove(Vector2 from, Vector2 step)
        {
            var zones = SaloonShape.Above;
            if (In(zones, from + step, zones.Length)) return from + step;
            Vector2 x = new Vector2(from.x + step.x, from.y), z = new Vector2(from.x, from.y + step.y);
            return In(zones, z, zones.Length) ? z : In(zones, x, zones.Length) ? x : from;
        }

        static bool In(Vector4[] zones, Vector2 at, int first) { for (int i = 0; i < first; i++) { var d = zones[i]; if (at.x >= d.x && at.x <= d.y && at.y >= d.z && at.y <= d.w) return true; } return false; }

        public static bool InCabin(float z) => z > CabinBack && z < CabinFront;
        /// 0 to 1: how wide a door stands open for someone who is there.
        public static float Opens(Vector2 at, bool back) => Mathf.InverseLerp(1.05f, 0.6f, Vector2.Distance(at, new Vector2(DoorSide, back ? CabinBack : CabinFront)));

        static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

        /// engine: with a balcony in front instead of the bench.
        public static Mesh Body(string name, bool fine, bool engine = false)
        {
            var s = new Shape(fine) { Group = 1 };
            Chassis(s);
            // The floor: planks along the whole length.
            for (int i = 0; i < 7; i++) s.Box(V(-0.84f + i * 0.28f, Floor - 0.04f, -0.05f), V(0.272f, 0.07f, 5.2f), Ink.Wood, null, i % 2 * 0.06f - 0.05f);

            Cabin(s);
            Roof(s);
            Inside(s);
            Balcony(s);
            if (engine) Gangway(s); else CoachBench(s);
            Lamps(s);
            return s.Finish(name, null);
        }

        /// Frame, axles and springs.
        internal static void Chassis(Shape s)
        {
            foreach (float x in new[] { -0.6f, 0.6f }) s.Box(V(x, Floor - 0.16f, -0.05f), V(0.12f, 0.16f, 5.1f), Ink.Umber);
            foreach (float z in new[] { Front, Rear })
            {
                float y = z > 0 ? FrontWheel : RearWheel;
                s.Rod(V(-Half - 0.06f, y, z), V(Half + 0.06f, y, z), 0.055f, 0.055f, Ink.Iron, 7);
                s.Box(V(0, (y + Floor - 0.2f) * 0.5f + 0.02f, z), V(1.4f, Mathf.Max(0.05f, Floor - 0.24f - y), 0.16f), Ink.Umber);
                foreach (float x in new[] { -0.72f, 0.72f }) for (int i = 0; i < 3; i++) s.Box(V(x, y + 0.08f + i * 0.035f, z), V(0.09f, 0.03f, 0.95f - i * 0.22f), Ink.Iron, null, i * 0.05f);
            }
        }

        static void Cabin(Shape s)
        {
            s.Group = 2;
            float middle = (CabinBack + CabinFront) * 0.5f, length = CabinFront - CabinBack;
            for (int side = -1; side <= 1; side += 2)
            {
                float x = side * Wall;
                Panel(s, V(x, (Floor + Sill) * 0.5f, middle), V(0.07f, Sill - Floor, length), side);
                s.Box(V(x, (Lintel + Ceiling) * 0.5f, middle), V(0.07f, Ceiling - Lintel, length), Ink.DeepRed, null, -0.05f);
                foreach (float z in new[] { CabinBack + 0.05f, middle, CabinFront - 0.05f }) s.Box(V(x, (Sill + Lintel) * 0.5f, z), V(0.09f, Lintel - Sill, 0.1f), Ink.Umber);
                // Frames, a bar across every window, and curtains tied to the sides.
                foreach (float y in new[] { Sill, Lintel }) s.Rod(V(x + side * 0.045f, y, CabinBack), V(x + side * 0.045f, y, CabinFront), 0.024f, 0.024f, Ink.Gold, 6);
                for (int w = 0; w < 2; w++)
                {
                    float a = w == 0 ? CabinBack + 0.1f : middle + 0.05f, b = w == 0 ? middle - 0.05f : CabinFront - 0.1f;
                    s.Box(V(x, Sill + 0.6f, (a + b) * 0.5f), V(0.025f, 0.022f, b - a), Ink.Umber);
                    foreach (float z in new[] { a + 0.07f, b - 0.07f })
                        for (int k = 0; k < 3; k++) s.Box(V(x - side * 0.055f, Sill + 0.42f, z + (k - 1) * 0.04f), V(0.03f, Lintel - Sill - 0.04f, 0.042f), Ink.Crimson, null, k * 0.06f - 0.08f, 1.15f);
                }
                foreach (float z in new[] { CabinBack, CabinFront }) s.Rod(V(x + side * 0.02f, Floor - 0.05f, z), V(x + side * 0.02f, Ceiling, z), 0.045f, 0.04f, Ink.Gold, 7, -0.05f);
                Crown(s, V(side * (Wall + 0.052f), Floor + 0.38f, middle), side);
            }
            // The end walls with their doorways. Each has a small window on the left.
            foreach (float z in new[] { CabinBack, CabinFront })
            {
                float left = DoorSide - DoorHalf, right = DoorSide + DoorHalf;
                s.Box(V((left - Wall) * 0.5f, (Floor + Sill) * 0.5f, z), V(left + Wall, Sill - Floor, 0.07f), Ink.DeepRed, null, -0.03f);
                s.Box(V((left - Wall) * 0.5f, (Lintel + Ceiling) * 0.5f, z), V(left + Wall, Ceiling - Lintel, 0.07f), Ink.DeepRed, null, -0.05f);
                s.Box(V((right + Wall) * 0.5f, (Floor + Ceiling) * 0.5f, z), V(Wall - right, Ceiling - Floor, 0.07f), Ink.DeepRed, null, -0.03f);
                s.Box(V(DoorSide, Ceiling - 0.07f, z), V(DoorHalf * 2, 0.14f, 0.07f), Ink.DeepRed, null, -0.05f);
                foreach (float x in new[] { left - 0.03f, right + 0.03f }) s.Box(V(x, (Floor + Ceiling) * 0.5f - 0.03f, z), V(0.06f, Ceiling - Floor - 0.06f, 0.1f), Ink.Umber);
                s.Box(V((left - Wall) * 0.5f - 0.05f, (Sill + Lintel) * 0.5f, z), V(0.024f, Lintel - Sill, 0.03f), Ink.Umber);
                foreach (float y in new[] { Sill, Lintel }) s.Rod(V(-Wall, y, z + Mathf.Sign(z) * 0.045f), V(left, y, z + Mathf.Sign(z) * 0.045f), 0.022f, 0.022f, Ink.Gold, 6);
            }
        }

        /// A wall below the windows: red fields in a dark frame, seen from outside, and plain wood inside.
        static void Panel(Shape s, Vector3 middle, Vector3 size, int side)
        {
            s.Box(middle, size, Ink.Umber, null, -0.04f);
            for (int i = 0; i < 4; i++) s.Box(middle + V(side * 0.03f, 0, (i - 1.5f) * size.z * 0.25f), V(0.045f, size.y - 0.18f, size.z * 0.25f - 0.09f), Ink.DeepRed, null, i % 2 * 0.03f);
        }

        static void Roof(Shape s)
        {
            s.Group = 3;
            float middle = (CabinBack + CabinFront) * 0.5f, length = CabinFront - CabinBack;
            s.Box(V(0, Ceiling + 0.03f, middle), V(2.12f, 0.07f, length + 0.34f), Ink.Umber);
            // Three layers, each smaller, make it look vaulted.
            for (int i = 0; i < 3; i++) s.Box(V(0, Ceiling + 0.1f + i * 0.075f, middle), V(1.98f - i * 0.36f, 0.08f, length + 0.2f - i * 0.3f), Ink.DeepRed, null, i * 0.05f - 0.04f, 0.93f);
            for (int side = -1; side <= 1; side += 2)
            {
                s.Rod(V(side * 1.05f, Ceiling + 0.07f, CabinBack - 0.17f), V(side * 1.05f, Ceiling + 0.07f, CabinFront + 0.17f), 0.03f, 0.03f, Ink.Gold, 6);
                s.Rod(V(-1.05f, Ceiling + 0.07f, middle + side * (length * 0.5f + 0.17f)), V(1.05f, Ceiling + 0.07f, middle + side * (length * 0.5f + 0.17f)), 0.03f, 0.03f, Ink.Gold, 6);
                foreach (float z in new[] { CabinBack - 0.15f, CabinFront + 0.15f }) s.Ball(V(side * 1.04f, Ceiling + 0.16f, z), V(0.06f, 0.09f, 0.06f), Ink.Gold, -90, 8, 5);
            }
            // The crown on top.
            float top = Ceiling + 0.3f;
            s.Loft(10, Ink.Gold, new[] { new Ring(top, 0.17f, 0.17f, 0.17f, middle), new Ring(top + 0.09f, 0.19f, 0.19f, 0.19f, middle), new Ring(top + 0.1f, 0.15f, 0.15f, 0.15f, middle) });
            for (int i = 0; i < 6; i++) { float a = i * Mathf.PI / 3; var foot = V(Mathf.Sin(a) * 0.17f, top + 0.08f, middle + Mathf.Cos(a) * 0.17f); s.Rod(foot, foot + V(Mathf.Sin(a) * 0.05f, 0.13f, Mathf.Cos(a) * 0.05f), 0.035f, 0.008f, Ink.Gold, 4); }
            s.Ball(V(0, top + 0.1f, middle), V(0.11f, 0.1f, 0.11f), Ink.Crimson, 0, 8, 4);
        }

        static void Inside(Shape s)
        {
            Armchair(s);
            // A carpet, a small table with a map at the front window, a chest of powder and a quiver on the right.
            s.Group = 5;
            s.Box(V(0.28f, Floor + 0.006f, -0.1f), V(0.86f, 0.014f, 1.9f), Ink.Crimson, null, -0.08f); s.Box(V(0.28f, Floor + 0.012f, -0.1f), V(0.68f, 0.014f, 1.72f), Ink.DeepBlue, null, 0.02f);
            s.Box(V(-0.5f, Floor + 0.66f, 1.03f), V(0.76f, 0.05f, 0.28f), Ink.Wood); foreach (float leg in new[] { -0.82f, -0.18f }) s.Box(V(leg, Floor + 0.33f, 1.06f), V(0.05f, 0.64f, 0.05f), Ink.Umber);
            s.Box(V(-0.5f, Floor + 0.69f, 1.02f), V(0.42f, 0.008f, 0.22f), Ink.Pale, Quaternion.Euler(0, 6, 0)); s.Rod(V(-0.78f, Floor + 0.69f, 1.02f), V(-0.78f, Floor + 0.85f, 1.02f), 0.03f, 0.024f, Ink.Gold, 7); s.Ball(V(-0.78f, Floor + 0.9f, 1.02f), V(0.018f, 0.045f, 0.018f), Ink.EmberGlow, -90, 6, 4, 0.3f);
            s.Box(V(0.83f, Floor + 0.15f, -0.75f), V(0.24f, 0.3f, 0.5f), Ink.Leather); s.Box(V(0.83f, Floor + 0.32f, -0.75f), V(0.25f, 0.06f, 0.52f), Ink.Leather, null, 0.08f, 0.9f);
            foreach (float at in new[] { -0.9f, -0.6f }) s.Box(V(0.83f, Floor + 0.17f, at), V(0.26f, 0.37f, 0.04f), Ink.Iron);
            for (int i = 0; i < (s.Fine ? 7 : 3); i++) { float a = i * 2.4f; var foot = V(0.84f + Mathf.Sin(a) * 0.04f, Floor + 0.03f, -0.3f + Mathf.Cos(a) * 0.045f); s.Rod(foot, foot + V(0.01f, 0.68f, 0.03f), 0.007f, 0.007f, Ink.Wood, 4); s.Box(foot + V(0.01f, 0.62f, 0.028f), V(0.03f, 0.1f, 0.004f), i % 2 == 0 ? Ink.Pale : Ink.Crimson, Quaternion.Euler(-5, i * 40, 0)); }
            s.Rod(V(0.84f, Floor, -0.3f), V(0.84f, Floor + 0.4f, -0.3f), 0.075f, 0.085f, Ink.Leather, 8);
            Lantern(s, V(CabinLamp.x, Ceiling, CabinLamp.z));
        }

        /// The king's armchair, with its back to the rear wall.
        internal static void Armchair(Shape s)
        {
            s.Group = 4;
            float x = KingSeat.x, z = KingSeat.z;
            s.Box(V(x, Floor + 0.2f, z), V(0.74f, 0.4f, 0.68f), Ink.Umber, null, -0.05f);
            s.Box(V(x, Bench - 0.05f, z + 0.03f), V(0.62f, 0.12f, 0.62f), Ink.Crimson, null, 0.04f, 0.95f);
            s.Box(V(x, Bench + 0.36f, z - 0.35f), V(0.7f, 0.86f, 0.1f), Ink.Umber, Quaternion.Euler(-7, 0, 0));
            s.Box(V(x, Bench + 0.36f, z - 0.29f), V(0.56f, 0.72f, 0.07f), Ink.Crimson, Quaternion.Euler(-7, 0, 0), 0.02f, 0.95f);
            for (int side = -1; side <= 1; side += 2)
            {
                s.Box(V(x + side * 0.35f, Bench + 0.18f, z + 0.02f), V(0.075f, 0.07f, 0.6f), Ink.Umber);
                s.Rod(V(x + side * 0.35f, Bench - 0.1f, z + 0.28f), V(x + side * 0.35f, Bench + 0.18f, z + 0.28f), 0.03f, 0.03f, Ink.Gold, 6);
                s.Ball(V(x + side * 0.33f, Bench + 0.84f, z - 0.41f), V(0.045f, 0.055f, 0.045f), Ink.Gold, -90, 7, 4);
            }
        }

        static void Balcony(Shape s)
        {
            // A railing around three sides, open where the steps are.
            s.Group = 6;
            const float end = -2.66f, high = Floor + 0.92f;
            for (int side = -1; side <= 1; side += 2)
            {
                s.Rod(V(side * 0.9f, high, CabinBack), V(side * 0.9f, high, end), 0.035f, 0.035f, Ink.Umber, 7);
                for (int i = 0; i < 5; i++) Post(s, V(side * 0.9f, Floor, CabinBack - 0.22f - i * 0.28f), high, i == 4);
            }
            s.Rod(V(-0.9f, high, end), V(-0.08f, high, end), 0.035f, 0.035f, Ink.Umber, 7);
            for (int i = 0; i < 4; i++) Post(s, V(-0.9f + i * 0.27f, Floor, end), high, i == 0 || i == 3);
            Post(s, V(0.86f, Floor, end), high, true);
            // Steps down.
            for (int i = 0; i < 3; i++) s.Box(V(0.4f, Floor - 0.12f - i * 0.24f, end - 0.1f - i * 0.1f), V(0.74f, 0.05f, 0.24f), Ink.Wood, null, i * 0.04f);
            foreach (float x in new[] { 0.02f, 0.78f }) s.Box(V(x, Floor - 0.36f, end - 0.2f), V(0.05f, 0.72f, 0.12f), Ink.Umber, Quaternion.Euler(22, 0, 0));
            // Half a roof over it, on two iron arms, with the banner's colours.
            for (int i = 0; i < 6; i++) s.Box(V(-0.85f + i * 0.34f, Ceiling + 0.0f, CabinBack - 0.42f), V(0.345f, 0.03f, 0.62f), i % 2 == 0 ? Ink.Crimson : Ink.Pale, Quaternion.Euler(-12, 0, 0));
        }

        static void Post(Shape s, Vector3 foot, float high, bool big)
        {
            s.Rod(foot, V(foot.x, high, foot.z), big ? 0.04f : 0.024f, big ? 0.04f : 0.02f, Ink.Umber, 6, 0.04f);
            if (big) s.Ball(V(foot.x, high + 0.06f, foot.z), V(0.055f, 0.065f, 0.055f), Ink.Gold, -90, 7, 4);
        }

        static void CoachBench(Shape s)
        {
            s.Group = 7;
            float y = CoachSeat.y - 0.05f;
            s.Box(V(-0.36f, (Floor + y) * 0.5f, 1.6f), V(1.12f, y - Floor, 0.42f), Ink.Umber, null, -0.05f);
            s.Box(V(-0.36f, y, 1.6f), V(1.14f, 0.1f, 0.44f), Ink.Leather, null, 0.03f, 0.96f);
            // The foot board, and low sides.
            s.Box(V(0, Floor + 0.2f, 2.66f), V(1.8f, 0.46f, 0.06f), Ink.DeepRed, Quaternion.Euler(24, 0, 0)); s.Rod(V(-0.9f, Floor + 0.41f, 2.76f), V(0.9f, Floor + 0.41f, 2.76f), 0.03f, 0.03f, Ink.Gold, 6);
            s.Box(V(-0.92f, Floor + 0.2f, 1.93f), V(0.05f, 0.42f, 1.4f), Ink.DeepRed); s.Rod(V(-0.92f, Floor + 0.42f, CabinFront), V(-0.92f, Floor + 0.42f, 2.64f), 0.026f, 0.026f, Ink.Gold, 6);
            s.Box(V(0.98f, Floor - 0.42f, 2.42f), V(0.22f, 0.04f, 0.3f), Ink.Iron); s.Rod(V(0.88f, Floor, 2.42f), V(0.98f, Floor - 0.42f, 2.42f), 0.018f, 0.018f, Ink.Iron, 5); // the step
        }

        /// Before the cabin when the engine pulls: one walks over it to the cab. A railing around it, in the middle the way ahead, and steps down on both sides behind the lanterns.
        static void Gangway(Shape s)
        {
            s.Group = 7;
            const float end = 2.62f, high = Floor + 0.92f, open = 0.42f, from = 2.1f;
            for (int side = -1; side <= 1; side += 2)
            {
                s.Rod(V(side * 0.9f, high, CabinFront), V(side * 0.9f, high, from), 0.035f, 0.035f, Ink.Umber, 7);
                for (int i = 0; i < 4; i++) Post(s, V(side * 0.9f, Floor, CabinFront + 0.24f + i * 0.22f), high, i == 3);
                s.Rod(V(side * 0.9f, high, end), V(side * open, high, end), 0.035f, 0.035f, Ink.Umber, 7);
                for (int i = 0; i < 3; i++) Post(s, V(side * Mathf.Lerp(open, 0.9f, i * 0.5f), Floor, end), high, i != 1);
                s.Box(V(side * 0.66f, Floor + 0.14f, end), V(0.46f, 0.24f, 0.03f), Ink.DeepRed);
                for (int i = 0; i < 3; i++) s.Box(V(side * (0.96f + i * 0.07f), Floor - 0.14f - i * 0.22f, 2.45f), V(0.2f, 0.04f, 0.26f), Ink.Wood, null, i * 0.04f);
                foreach (float z in new[] { 2.31f, 2.59f }) s.Rod(V(side * 0.88f, Floor - 0.04f, z), V(side * 1.13f, Floor - 0.62f, z), 0.02f, 0.02f, Ink.Iron, 5);
            }
        }

        static void Lamps(Shape s)
        {
            foreach (float x in new[] { -Half, Half }) s.Box(V(x, FrontWheel * 2 + 0.12f, Front), V(0.2f, 0.04f, 0.8f), Ink.Umber); // mudguards
            foreach (float x in new[] { -Lamp.x, Lamp.x })
            {
                s.Rod(V(Mathf.Sign(x) * Wall, Lamp.y + 0.12f, CabinFront + 0.02f), V(x, Lamp.y + 0.2f, Lamp.z), 0.02f, 0.016f, Ink.Iron, 5);
                Lantern(s, V(x, Lamp.y + 0.2f, Lamp.z));
            }
        }

        internal static void Lantern(Shape s, Vector3 hook)
        {
            s.At(hook);
            s.Loft(6, Ink.Iron, new[] { new Ring(-0.09f, 0.075f, 0.075f, 0.075f, 0, -0.1f), new Ring(-0.078f, 0.068f), new Ring(-0.03f, 0.014f), new Ring(0, 0.004f) });
            s.Loft(6, Ink.Iron, new[] { new Ring(-0.27f, 0.055f), new Ring(-0.26f, 0.066f), new Ring(-0.235f, 0.064f), new Ring(-0.23f, 0.004f) });
            for (int i = 0; i < 6; i++) { float a = i * Mathf.PI / 3; s.Rod(V(Mathf.Sin(a) * 0.058f, -0.24f, Mathf.Cos(a) * 0.058f), V(Mathf.Sin(a) * 0.058f, -0.08f, Mathf.Cos(a) * 0.058f), 0.006f, 0.006f, Ink.Iron, 4); }
            s.Ball(V(0, -0.165f, 0), V(0.022f, 0.045f, 0.022f), Ink.EmberGlow, -90, 6, 4, 0.3f);
            s.AtFeet();
        }

        internal static void Crown(Shape s, Vector3 at, int side)
        {
            Vector3 P(float z, float y) => at + V(side * 0.004f, y, z);
            s.Facet(V(side, 0, 0), Ink.Gold, 0.05f, P(-0.15f, -0.08f), P(0.15f, -0.08f), P(0.15f, 0), P(-0.15f, 0));
            for (int i = -1; i <= 1; i++) s.Facet(V(side, 0, 0), Ink.Gold, 0.08f, P(i * 0.105f - 0.045f, 0), P(i * 0.105f + 0.045f, 0), P(i * 0.125f, i == 0 ? 0.15f : 0.11f));
        }

        /// A door, drawn from its hinge to the left.
        public static Mesh Door(string name, bool fine)
        {
            var s = new Shape(fine) { Group = 1 };
            float wide = DoorHalf * 2 - 0.02f, high = Ceiling - Floor - 0.16f, middle = -wide * 0.5f;
            s.Box(V(middle, 0.02f + (Sill - Floor) * 0.5f, 0), V(wide, Sill - Floor, 0.045f), Ink.Umber);
            s.Box(V(middle, 0.02f + (Sill - Floor) * 0.5f, 0), V(wide - 0.16f, Sill - Floor - 0.2f, 0.06f), Ink.DeepRed);
            foreach (float x in new[] { -0.04f, -wide + 0.04f }) s.Box(V(x, high * 0.5f, 0), V(0.08f, high, 0.045f), Ink.Umber);
            s.Box(V(middle, high - 0.05f, 0), V(wide, 0.12f, 0.045f), Ink.Umber);
            s.Box(V(middle, (Sill - Floor + high) * 0.5f, 0), V(0.022f, high - Sill + Floor, 0.03f), Ink.Umber);
            foreach (float z in new[] { -0.045f, 0.045f }) s.Ball(V(-wide + 0.06f, Sill - Floor - 0.12f, z), V(0.028f, 0.028f, 0.02f), Ink.Gold, -90, 7, 4);
            foreach (float y in new[] { 0.3f, high - 0.3f }) s.Box(V(-0.1f, y, 0), V(0.2f, 0.035f, 0.055f), Ink.Iron);
            return s.Finish(name, null);
        }

        /// The pole between the horses, and the bars their traces hang on. Drawn around its hinge at the front of the carriage.
        public static Mesh Shafts(string name, bool fine)
        {
            var s = new Shape(fine) { Group = 1 };
            const float up = 1.2f; // so that Shape has room below
            float ahead = HorseAhead - Hitch;
            s.Rod(V(0, up - 0.12f, -0.6f), V(0, up + 0.05f, ahead + 0.95f), 0.05f, 0.032f, Ink.Umber, 8);
            s.Ball(V(0, up + 0.05f, ahead + 0.97f), V(0.045f, 0.045f, 0.06f), Ink.Gold, -90, 7, 4);
            s.Rod(V(-0.92f, up - 0.06f, 0.62f), V(0.92f, up - 0.06f, 0.62f), 0.035f, 0.035f, Ink.Umber, 7);
            s.Rod(V(-0.42f, up + 0.1f, ahead + 0.85f), V(0.42f, up + 0.1f, ahead + 0.85f), 0.026f, 0.026f, Ink.Umber, 7); // the yoke
            for (int side = -1; side <= 1; side += 2)
            {
                foreach (float x in new[] { -0.34f, 0.34f }) s.Rod(V(side * Apart + x, up - 0.05f, 0.64f), V(side * Apart + x * 0.97f, up + 0.18f, ahead + 0.5f), 0.012f, 0.012f, Ink.Leather, 4); // traces
            }
            return Moved(s.Finish(name, null), V(0, -up, 0));
        }

        /// Around its middle, turning about x. sort: 0 oak, 1 with broad iron tyres, 2 light, with many thin spokes (see Goods).
        public static Mesh Wheel(string name, float radius, bool fine, int sort = 0)
        {
            var s = new Shape(fine) { Group = 1 };
            Round(s, V(0, 1, 0), radius, sort, (radius > 0.5f ? 10 : 8) + (sort == 2 ? 6 : 0));
            return Moved(s.Finish(name, null), V(0, -1, 0));
        }

        internal static void Round(Shape s, Vector3 middle, float radius, int sort, int spokes)
        {
            int parts = s.Fine ? 20 : 12;
            float deep = sort == 1 ? 0.095f : sort == 2 ? 0.05f : 0.075f, half = sort == 1 ? 0.05f : sort == 2 ? 0.026f : 0.034f, side_ = half - 0.004f, thick = sort == 1 ? 0.032f : sort == 2 ? 0.014f : 0.026f;
            Ink rim = sort == 1 ? Ink.Iron : Ink.Wood;
            Vector3 On(float a, float r, float x) => middle + V(x, Mathf.Cos(a) * r, Mathf.Sin(a) * r);
            for (int i = 0; i < parts; i++)
            {
                float a = i * Mathf.PI * 2 / parts, b = (i + 1) * Mathf.PI * 2 / parts, inner = radius - deep;
                for (int side = -1; side <= 1; side += 2) s.Facet(V(side, 0, 0), rim, i % 2 * 0.04f, On(a, inner, side * side_), On(b, inner, side * side_), On(b, radius, side * half), On(a, radius, side * half));
                Vector3 way = On((a + b) * 0.5f, 1, 0) - middle;
                s.Facet(way, Ink.Iron, 0.04f, On(a, radius, -half), On(b, radius, -half), On(b, radius, half), On(a, radius, half));
                s.Facet(-way, Ink.Wood, -0.1f, On(a, inner, -side_), On(b, inner, -side_), On(b, inner, side_), On(a, inner, side_));
                if (sort == 1 && i % 2 == 0) for (int side = -1; side <= 1; side += 2) s.Ball(On(a, radius - deep * 0.5f, side * half), V(0.01f, 0.016f, 0.016f), Ink.Steel, -90, 6, 3);
            }
            for (int i = 0; i < spokes; i++) { float a = (i + 0.5f) * Mathf.PI * 2 / spokes; s.Rod(On(a, 0.05f, 0), On(a, radius - deep + 0.015f, 0), thick, thick * 0.77f, Ink.DeepRed, 5); }
            s.Rod(middle - V(0.08f, 0, 0), middle + V(0.08f, 0, 0), 0.075f, 0.075f, Ink.Wood, 10);
            for (int side = -1; side <= 1; side += 2) s.Rod(middle + V(side * 0.075f, 0, 0), middle + V(side * 0.115f, 0, 0), 0.05f, 0.03f, Ink.Gold, 8);
        }

        internal static Mesh Moved(Mesh mesh, Vector3 by)
        {
            var spots = mesh.vertices;
            for (int i = 0; i < spots.Length; i++) spots[i] += by;
            mesh.vertices = spots;
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
