using UnityEngine;

namespace ProtectTheKing
{
    /// Draws the steam engine that can pull the carriage instead of the horses. Its middle is the hinge before the carriage, its feet are the ground: z runs ahead from the hinge, and it takes just the room that the horses had, 1.0 to 4.1 m before the hinge and 0.95 m to each side.
    /// Cab behind, fire box, a boiler in its coat of boards, a tall chimney; the cylinders lie beside the fire box and turn the great wheels in front.
    static partial class EngineShape
    {
        const float Deck = CartBody.Floor, High = 1.5f, Round = 0.42f; // the floor of the cab, and the boiler: its middle and its half width
        internal const float Big = 0.72f, Small = 0.42f, Crank = 0.2f, RodLong = 0.55f, Aside = 0.84f; // wheels, and the rods that turn them
        /// The axles, and where the smoke comes out.
        internal static readonly Vector3 Driver = V(0, Big, 3.2f), Runner = V(0, Small, 1.5f), Chimney = V(0, 3.38f, 3.72f), Cock = V(0.9f, 0.95f, 2.1f), Whistle = V(-0.2f, 2.25f, 2.3f);
        /// The driver sits on the left of the cab, the commander stands on the right when he drives.
        internal static readonly Vector3 Seat = V(-0.42f, CartBody.CoachSeat.y, 1.4f), Stand = V(0.46f, Deck + 1, 1.55f);
        /// While he drives he leans out on the right, before the end of the roof: from the cab chimney and dome would stand in the middle of the road.
        internal static readonly Vector3 Lean = V(1.12f, Deck + 1, 2.2f);
        /// Out of the cylinder, towards the axle.
        internal static readonly Vector3 Pushes = V(0, -0.669f, 0.743f);

        static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

        /// Everything that stands still on it.
        internal static Mesh Hull(string name)
        {
            var s = new Shape(true) { Group = 1 };
            Frame(s);
            Cab(s);
            FireBox(s);
            Boiler(s);
            for (int side = -1; side <= 1; side += 2) Cylinder(s, side);
            return s.Finish(name, null);
        }

        static void Frame(Shape s)
        {
            foreach (float x in new[] { -0.56f, 0.56f }) { s.Box(V(x, 0.8f, 2.5f), V(0.1f, 0.17f, 3), Ink.Umber); foreach (float z in new[] { Driver.z, Runner.z }) s.Box(V(x, (z > 2 ? Big : Small) + 0.02f, z), V(0.13f, 0.24f, 0.2f), Ink.Iron); }
            foreach (float z in new[] { 1.12f, 2.55f }) s.Box(V(0, 0.8f, z), V(1.1f, 0.14f, 0.12f), Ink.Umber);
            foreach (float x in new[] { -0.56f, 0.56f }) for (int i = 0; i < 3; i++) s.Box(V(x, 0.93f + i * 0.035f, Driver.z), V(0.08f, 0.03f, 0.8f - i * 0.2f), Ink.Iron, null, i * 0.05f); // springs
            s.Box(V(0, 0.8f, 3.94f), V(1.72f, 0.24f, 0.11f), Ink.DeepRed);
            foreach (float x in new[] { -0.84f, 0.84f }) s.Box(V(x, 0.8f, 3.94f), V(0.04f, 0.26f, 0.13f), Ink.Gold);
            // Bars that sweep stones and branches from the way.
            for (int i = 0; i < 7; i++) { float x = (i - 3) * 0.2f; s.Rod(V(x, 0.7f, 3.95f), V(x * 1.12f, 0.17f, 4.06f), 0.02f, 0.016f, Ink.Iron, 5); }
            s.Rod(V(-0.7f, 0.2f, 4.05f), V(0.7f, 0.2f, 4.05f), 0.022f, 0.022f, Ink.Iron, 5);
            // The bar to the carriage, and the plate one walks over. It lies on the floor of the balcony and slides there when the way bends.
            s.Rod(V(0, 0.76f, -0.3f), V(0, 0.76f, 1.1f), 0.035f, 0.035f, Ink.Iron, 7);
            s.Box(V(0, Deck + 0.012f, 0.62f), V(0.68f, 0.022f, 0.9f), Ink.Iron);
            for (int i = 0; i < 5; i++) s.Box(V(0, Deck + 0.026f, 0.28f + i * 0.17f), V(0.6f, 0.012f, 0.05f), Ink.Steel, null, -0.1f);
            for (int side = -1; side <= 1; side += 2)
            {
                float x = side * 0.37f;
                s.Rod(V(x, Deck, 0.68f), V(x, Deck + 0.9f, 0.68f), 0.022f, 0.02f, Ink.Iron, 6);
                s.Ball(V(x, Deck + 0.93f, 0.68f), V(0.035f, 0.04f, 0.035f), Ink.Gold, -90, 7, 4);
                foreach (float y in new[] { 0.45f, 0.9f }) s.Rod(V(x, Deck + y, 0.68f), V(x, Deck + y, 1.06f), 0.018f, 0.018f, y > 0.5f ? Ink.Umber : Ink.Iron, 5);
            }
        }

        static void Cab(Shape s)
        {
            s.Group = 2;
            for (int i = 0; i < 6; i++) s.Box(V(-0.65f + i * 0.26f, Deck - 0.035f, 1.54f), V(0.252f, 0.07f, 1.02f), Ink.Wood, null, i % 2 * 0.06f - 0.05f);
            for (int side = -1; side <= 1; side += 2)
            {
                float x = side * 0.77f;
                s.Box(V(x, Deck + 0.42f, 1.56f), V(0.05f, 0.84f, 0.98f), Ink.Umber, null, -0.04f);
                for (int i = 0; i < 2; i++) s.Box(V(x + side * 0.02f, Deck + 0.42f, 1.32f + i * 0.48f), V(0.04f, 0.66f, 0.4f), Ink.DeepRed, null, i * 0.03f);
                s.Rod(V(x, Deck + 0.86f, 1.05f), V(x, Deck + 0.86f, 2.07f), 0.03f, 0.03f, Ink.Gold, 6);
                s.Box(V(side * 0.57f, Deck + 0.42f, 1.06f), V(0.36f, 0.84f, 0.05f), Ink.DeepRed, null, -0.03f); // beside the way in
                s.Rod(V(side * 0.39f, Deck + 0.86f, 1.06f), V(side * 0.77f, Deck + 0.86f, 1.06f), 0.026f, 0.026f, Ink.Gold, 6);
                s.Box(V(side * 0.62f, Deck + 0.5f, 2.05f), V(0.32f, 1, 0.05f), Ink.DeepRed, null, -0.05f); // beside the fire box
                foreach (float z in new[] { 1.07f, 2.05f }) s.Rod(V(x, Deck, z), V(x, 3.02f, z), 0.032f, 0.028f, Ink.Umber, 7);
            }
            s.Box(V(0, 2.94f, 2.05f), V(1.56f, 0.1f, 0.05f), Ink.Umber); s.Box(V(0, 2.94f, 1.07f), V(1.56f, 0.1f, 0.05f), Ink.Umber);
            // A roof of boards, bent over the beams.
            s.Group = 3;
            for (int i = 0; i < 7; i++)
            {
                float a = (i - 3) * 9.5f, x = Mathf.Sin(a * Mathf.Deg2Rad) * 1.85f, y = 3.1f - (1 - Mathf.Cos(a * Mathf.Deg2Rad)) * 1.85f;
                s.Box(V(x, y, 1.56f), V(0.32f, 0.04f, 1.28f), i % 2 == 0 ? Ink.DeepRed : Ink.Umber, Quaternion.Euler(0, 0, -a), i % 3 * 0.04f);
            }
            foreach (float z in new[] { 0.92f, 2.2f }) for (int i = -3; i < 3; i++) { Vector3 P(int k) { float a = k * 9.5f * Mathf.Deg2Rad; return V(Mathf.Sin(a) * 1.86f, 3.115f - (1 - Mathf.Cos(a)) * 1.86f, z); } s.Rod(P(i), P(i + 1), 0.022f, 0.022f, Ink.Gold, 5); }
            // The seat of the driver, and wood for the fire.
            s.Group = 4;
            s.Box(V(Seat.x, (Deck + Seat.y) * 0.5f - 0.03f, Seat.z - 0.03f), V(0.5f, Seat.y - Deck - 0.06f, 0.36f), Ink.Umber, null, -0.05f); s.Box(V(Seat.x, Seat.y - 0.05f, Seat.z - 0.03f), V(0.52f, 0.08f, 0.38f), Ink.Leather, null, 0.03f, 0.95f);
            for (int i = 0; i < 6; i++)
            {
                int row = i < 3 ? 0 : i < 5 ? 1 : 2;
                float x = 0.69f - (i - (row == 0 ? 0 : row == 1 ? 3 : 5)) * 0.1f - row * 0.05f, y = Deck + 0.055f + row * 0.088f;
                s.Rod(V(x, y, 1.1f), V(x, y, 1.42f + i % 2 * 0.03f), 0.05f, 0.046f, Ink.Bark, 7, i % 3 * 0.05f); s.Rod(V(x, y, 1.42f), V(x, y, 1.455f + i % 2 * 0.03f), 0.038f, 0.036f, Ink.Heartwood, 7);
            }
        }

        static void FireBox(Shape s)
        {
            s.Group = 5;
            s.Box(V(0, 1.17f, 2.29f), V(0.9f, 0.68f, 0.5f), Ink.Iron, null, -0.04f);
            s.Rod(V(0, High, 2.04f), V(0, High, 2.54f), 0.45f, 0.45f, Ink.Iron, 18, -0.02f);
            foreach (float z in new[] { 2.06f, 2.52f }) s.Rod(V(0, High, z - 0.012f), V(0, High, z + 0.012f), 0.465f, 0.465f, Ink.Gold, 18);
            // The mouth of the fire, a grate before it, and its door, which hangs open.
            const float face = 2.035f, mouth = 1.3f;
            s.Box(V(0, mouth, face), V(0.34f, 0.24f, 0.02f), Ink.EmberGlow, null, 0.1f);
            foreach (float y in new[] { -0.145f, 0.145f }) s.Box(V(0, mouth + y, face - 0.015f), V(0.42f, 0.05f, 0.05f), Ink.Iron, null, 0.05f);
            foreach (float x in new[] { -0.19f, 0.19f }) s.Box(V(x, mouth, face - 0.015f), V(0.05f, 0.3f, 0.05f), Ink.Iron, null, 0.05f);
            for (int i = 0; i < 5; i++) s.Rod(V(-0.13f + i * 0.065f, mouth - 0.13f, face - 0.02f), V(-0.13f + i * 0.065f, mouth + 0.13f, face - 0.02f), 0.009f, 0.009f, Ink.Night, 4);
            s.Box(V(0.32f, mouth, face - 0.13f), V(0.03f, 0.27f, 0.26f), Ink.Iron, Quaternion.Euler(0, 24, 0), 0.04f);
            s.Box(V(0, 0.9f, face), V(0.5f, 0.03f, 0.02f), Ink.EmberGlow, null, -0.1f); // where the ash falls
            // Gauges, cocks and the levers in the driver's fists.
            foreach (float x in new[] { 0.2f, 0.02f }) { s.Rod(V(x, 1.76f, 2.03f), V(x, 1.76f, 1.985f), 0.072f, 0.072f, Ink.Gold, 12); s.Rod(V(x, 1.76f, 1.987f), V(x, 1.76f, 1.98f), 0.055f, 0.055f, Ink.Bone, 12, -0.15f); s.Box(V(x, 1.775f, 1.976f), V(0.008f, 0.05f, 0.004f), Ink.Night, Quaternion.Euler(0, 0, x * 260)); }
            s.Rod(V(-0.16f, 1.6f, 2.03f), V(-0.305f, 1.93f, 1.86f), 0.014f, 0.012f, Ink.Steel, 6); s.Ball(V(-0.305f, 1.94f, 1.855f), V(0.03f, 0.03f, 0.03f), Ink.Umber, -90, 7, 4);
            s.Rod(V(-0.55f, Deck, 1.97f), V(-0.535f, 1.93f, 1.86f), 0.017f, 0.013f, Ink.Iron, 6); s.Ball(V(-0.535f, 1.94f, 1.855f), V(0.03f, 0.03f, 0.03f), Ink.Gold, -90, 7, 4);
            s.Rod(V(0.3f, 1.55f, 2.03f), V(0.3f, 1.55f, 1.93f), 0.014f, 0.014f, Ink.Gold, 6); s.Rod(V(0.23f, 1.55f, 1.93f), V(0.37f, 1.55f, 1.93f), 0.013f, 0.013f, Ink.Gold, 6);
            s.Rod(V(Whistle.x, 1.93f, Whistle.z), V(Whistle.x, 2.1f, Whistle.z), 0.018f, 0.018f, Ink.Gold, 7); s.Rod(V(Whistle.x, 2.1f, Whistle.z), V(Whistle.x, 2.25f, Whistle.z), 0.04f, 0.036f, Ink.Gold, 9); // the whistle
        }

        static void Boiler(Shape s)
        {
            s.Group = 6;
            const float from = 2.54f, to = 3.5f;
            const int boards = 18;
            for (int i = 0; i < boards; i++)
            {
                float a = i * 360f / boards;
                var turn = Quaternion.Euler(0, 0, -a);
                s.Box(V(0, High, (from + to) * 0.5f) + turn * V(0, Round - 0.012f, 0), V(0.143f, 0.035f, to - from), i % 2 == 0 ? Ink.DeepRed : Ink.Umber, turn, i * 7 % 5 * 0.025f - 0.05f);
            }
            foreach (float z in new[] { from + 0.03f, (from + to) * 0.5f, to - 0.03f }) s.Rod(V(0, High, z - 0.02f), V(0, High, z + 0.02f), Round + 0.02f, Round + 0.02f, Ink.Gold, 18);
            // The smoke box with its round door, and the chimney: wide at the top, where a net of wire holds back most of the sparks.
            s.Rod(V(0, High, to), V(0, High, 3.93f), 0.45f, 0.45f, Ink.Iron, 18, -0.04f);
            s.Rod(V(0, High, 3.92f), V(0, High, 3.965f), 0.36f, 0.34f, Ink.Iron, 18, 0.06f);
            s.Box(V(0, High, 3.985f), V(0.5f, 0.035f, 0.02f), Ink.Steel); s.Rod(V(0, High, 3.96f), V(0, High, 4.03f), 0.03f, 0.025f, Ink.Gold, 8);
            for (int i = 0; i < 12; i++) { float a = i * Mathf.PI / 6; s.Ball(V(Mathf.Sin(a) * 0.405f, High + Mathf.Cos(a) * 0.405f, 3.93f), V(0.016f, 0.016f, 0.012f), Ink.Steel, -90, 6, 3); }
            s.Group = 7;
            float z0 = Chimney.z;
            s.Loft(14, Ink.Iron, new[] { new Ring(1.86f, 0.19f, 0.19f, 0.19f, z0), new Ring(1.95f, 0.125f, 0.125f, 0.125f, z0), new Ring(2.1f, 0.095f, 0.095f, 0.095f, z0), new Ring(2.72f, 0.095f, 0.095f, 0.095f, z0), new Ring(3, 0.18f, 0.18f, 0.18f, z0), new Ring(3.2f, 0.195f, 0.195f, 0.195f, z0), new Ring(3.32f, 0.14f, 0.14f, 0.14f, z0), new Ring(3.325f, 0.115f, 0.115f, 0.115f, z0, -0.3f), new Ring(3.25f, 0.02f, 0.02f, 0.02f, z0, -0.4f) });
            foreach (float y in new[] { 2.12f, 2.7f }) s.Loft(14, Ink.Gold, new[] { new Ring(y - 0.025f, 0.098f, 0.098f, 0.098f, z0), new Ring(y, 0.111f, 0.111f, 0.111f, z0), new Ring(y + 0.025f, 0.098f, 0.098f, 0.098f, z0) });
            // The dome where the driest steam gathers, and pipes from it to the cylinders.
            const float dome = 2.92f;
            s.Loft(12, Ink.Gold, new[] { new Ring(1.86f, 0.19f, 0.19f, 0.19f, dome), new Ring(1.93f, 0.13f, 0.13f, 0.13f, dome), new Ring(2.05f, 0.125f, 0.125f, 0.125f, dome), new Ring(2.14f, 0.085f, 0.085f, 0.085f, dome), new Ring(2.17f, 0.01f, 0.01f, 0.01f, dome) });
            for (int side = -1; side <= 1; side += 2)
                s.Tube(Ink.Gold, 7, new[] { V(side * 0.1f, 2.02f, dome - 0.05f), V(side * 0.3f, 1.98f, dome - 0.15f), V(side * 0.55f, 1.86f, dome - 0.36f), V(side * 0.72f, 1.78f, 2.36f), V(side * Aside, 1.7f, 2.27f) }, new[] { 0.03f, 0.03f, 0.03f, 0.03f, 0.034f });
            // The lamp on the smoke box.
            s.Group = 8;
            s.Box(V(0, 1.99f, 3.97f), V(0.2f, 0.05f, 0.16f), Ink.Iron);
            s.Rod(V(0, 2.13f, 3.89f), V(0, 2.13f, 4.05f), 0.11f, 0.13f, Ink.Iron, 12); s.Rod(V(0, 2.13f, 4.04f), V(0, 2.13f, 4.065f), 0.138f, 0.138f, Ink.Gold, 12); s.Rod(V(0, 2.13f, 4.06f), V(0, 2.13f, 4.072f), 0.1f, 0.1f, Ink.EmberGlow, 12);
            s.Loft(8, Ink.Iron, new[] { new Ring(2.24f, 0.05f, 0.05f, 0.05f, 3.97f), new Ring(2.3f, 0.045f, 0.045f, 0.045f, 3.97f), new Ring(2.33f, 0.01f, 0.01f, 0.01f, 3.97f) });
            // Guards over the great wheels.
            s.Group = 9;
            for (int side = -1; side <= 1; side += 2)
                for (int i = -2; i <= 2; i++)
                {
                    var turn = Quaternion.Euler(i * 20, 0, 0);
                    Vector3 at = V(side * 0.75f, Driver.y, Driver.z) + turn * V(0, Big + 0.07f, 0);
                    s.Box(at, V(0.17f, 0.03f, 0.285f), Ink.DeepRed, turn, (i + 2) % 2 * 0.03f); s.Box(at + V(side * 0.088f, 0, 0), V(0.016f, 0.045f, 0.288f), Ink.Gold, turn);
                }
        }

        static void Cylinder(Shape s, int side)
        {
            s.Group = 10 + side;
            Vector3 axle = V(side * Aside, Driver.y, Driver.z);
            Vector3 On(float far) => axle - Pushes * far;
            s.Rod(On(0.99f), On(1.38f), 0.1f, 0.1f, Ink.Iron, 12, 0.03f);
            foreach (float far in new[] { 0.99f, 1.38f }) s.Rod(On(far - 0.02f), On(far + 0.02f), 0.108f, 0.108f, Ink.Gold, 12);
            s.Box(V(side * 0.6f, 1.42f, 2.34f), V(0.4f, 0.09f, 0.3f), Ink.Iron, Quaternion.Euler(-42, 0, 0)); // it rests on the fire box
            s.Rod(On(0.34f), On(1), 0.019f, 0.019f, Ink.Steel, 7);
            Vector3 up = V(0, 0.743f, 0.669f) * 0.052f;
            foreach (int k in new[] { -1, 1 }) s.Rod(On(0.33f) + up * k, On(0.98f) + up * k, 0.01f, 0.01f, Ink.Steel, 5);
            s.Box(On(0.33f), V(0.04f, 0.15f, 0.03f), Ink.Iron, Quaternion.Euler(42, 0, 0));
            s.Rod(On(0.33f), V(side * 0.56f, 0.86f, 2.9f), 0.02f, 0.02f, Ink.Iron, 5);
        }

        /// Both wheels of an axle and the axle itself, around its middle. great: those with the crank pins, the right one a quarter turn behind the left.
        internal static Mesh Wheels(string name, bool great)
        {
            var s = new Shape(true) { Group = 1 };
            float radius = great ? Big : Small, out_ = great ? 0.74f : 0.68f;
            s.Rod(V(-out_, 1, 0), V(out_, 1, 0), 0.045f, 0.045f, Ink.Iron, 8);
            for (int side = -1; side <= 1; side += 2)
            {
                s.Group++;
                CartBody.Round(s, V(side * out_, 1, 0), radius, 1, great ? 12 : 8);
                if (!great) continue;
                var pin = V(side * out_, 1, 0) + Pin(side, 0);
                s.Rod(pin, pin + V(side * 0.14f, 0, 0), 0.032f, 0.03f, Ink.Steel, 9); // the pin
                s.Box(V(side * out_, 1, 0) + Pin(side, 0) * 0.5f + V(side * 0.05f, 0, 0), V(0.04f, 0.11f, Crank + 0.12f), Ink.Iron, Quaternion.LookRotation(Pin(side, 0)));
                s.Box(V(side * out_, 1, 0) - Pin(side, 0) * 2.2f, V(0.05f, 0.34f, 0.16f), Ink.Iron, Quaternion.LookRotation(Pin(side, 0))); // its counterweight
            }
            return CartBody.Moved(s.Finish(name, null), V(0, -1, 0));
        }

        /// Where the crank pin of a side stands from the axle when the wheels have turned so far.
        internal static Vector3 Pin(int side, float turned) { float a = turned + (side > 0 ? Mathf.PI * 0.5f : 0); return V(0, Mathf.Cos(a) * Crank, Mathf.Sin(a) * Crank); }

        /// The rod, from the crank pin along z to the head that slides between its bars.
        internal static Mesh Rod(string name)
        {
            var s = new Shape(true) { Group = 1 };
            s.Box(V(0, 1, RodLong * 0.5f), V(0.022f, 0.045f, RodLong - 0.04f), Ink.Steel);
            foreach (float z in new[] { 0, RodLong }) { s.Rod(V(-0.022f, 1, z), V(0.022f, 1, z), 0.05f, 0.05f, Ink.Steel, 10, -0.03f); s.Rod(V(-0.028f, 1, z), V(0.028f, 1, z), 0.022f, 0.022f, Ink.Gold, 8); }
            s.Box(V(0, 1, RodLong + 0.01f), V(0.05f, 0.085f, 0.1f), Ink.Iron);
            return CartBody.Moved(s.Finish(name, null), V(0, -1, 0));
        }

        /// The whole engine in one piece, for its picture in the shop.
        internal static Mesh Picture(Mesh hull, Mesh great, Mesh small, Mesh rod)
        {
            var parts = new System.Collections.Generic.List<CombineInstance> { new CombineInstance { mesh = hull, transform = Matrix4x4.identity }, new CombineInstance { mesh = great, transform = Matrix4x4.Translate(Driver) }, new CombineInstance { mesh = small, transform = Matrix4x4.Translate(Runner) } };
            for (int side = -1; side <= 1; side += 2) { Lay(side, 0, out var at, out var way); parts.Add(new CombineInstance { mesh = rod, transform = Matrix4x4.TRS(at, way, Vector3.one) }); }
            var mesh = new Mesh { name = "Ware Engine" };
            mesh.CombineMeshes(parts.ToArray(), true, true);
            return mesh;
        }

        /// How a rod lies when the wheels have turned so far.
        internal static void Lay(int side, float turned, out Vector3 at, out Quaternion way)
        {
            Vector3 axle = V(side * Aside, Driver.y, Driver.z), pin = Pin(side, turned);
            float along = Vector3.Dot(pin, -Pushes), off = (pin + Pushes * along).sqrMagnitude; // on the line of the piston, and beside it
            at = axle + pin;
            way = Quaternion.LookRotation(axle - Pushes * (along + Mathf.Sqrt(RodLong * RodLong - off)) - at);
        }

        /// For the shelf with the horses: the shoe of one.
        internal static Mesh Shoe()
        {
            var s = new Shape(true) { Group = 1 };
            const int parts = 14;
            Vector3 P(int i) { float a = Mathf.Lerp(-142, 142, i / (float)parts) * Mathf.Deg2Rad; return V(Mathf.Sin(a) * 0.2f, 1 + Mathf.Cos(a) * 0.24f, 0); }
            for (int i = 0; i < parts; i++) { Vector3 a = P(i), b = P(i + 1); s.Box((a + b) * 0.5f, V(0.085f, 0.04f, (b - a).magnitude + 0.012f), Ink.Steel, Quaternion.LookRotation(b - a, V(0, 0, 1)), i % 2 * 0.02f); }
            for (int i = 1; i < parts; i += 2) s.Ball((P(i) + P(i + 1)) * 0.5f + V(0, 0, 0.022f), V(0.013f, 0.013f, 0.008f), Ink.Night, -90, 6, 3);
            return s.Finish("Ware Horseshoe", null);
        }
    }
}
