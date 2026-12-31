using System;
using System.Collections.Generic;
using UnityEngine;

namespace ProtectTheKing
{
    /// Draws what the shop sells, and what blows leave on the carriage: glass, dents, holes, iron. The builder (WareBuilder) saves all of it once in WareModels, so nothing is drawn while the game runs.
    static class WareShape
    {
        static readonly Vector3 Middle = new Vector3(0, 0.9f, 0); // where the soft shading of Shape has room on every side
        static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

        static Mesh Moved(Mesh mesh)
        {
            var spots = mesh.vertices;
            for (int i = 0; i < spots.Length; i++) spots[i] -= Middle;
            mesh.vertices = spots;
            mesh.RecalculateBounds();
            return mesh;
        }

        static Shape Begin() { var s = new Shape(true) { Group = 1 }; s.At(Middle); return s; }

        // ---- Blades, held as the sword is: along z, the leading edge along y

        internal static Mesh Blade(int number)
        {
            var s = Begin();
            if (number == 1) Sabre(s); else if (number == 2) Axe(s); else if (number == 3) Hammer(s); else Moon(s);
            SwordShape.Glove(s);
            return Moved(s.Finish("Ware Blade " + number, null));
        }

        static void Grip(Shape s, Ink wrap, Ink ring, float low = -0.07f, float top = 0.06f)
        {
            s.Rod(V(0, 0, low), V(0, 0, top), 0.0135f, 0.015f, wrap, 8);
            for (int i = 0; i < 5; i++) s.Rod(V(0, 0, -0.062f + i * 0.026f), V(0, 0, -0.056f + i * 0.026f), 0.0162f, 0.0162f, ring, 8, -0.1f);
        }

        /// A blade in pieces along a line that may bend. line: for 0 to 1 its middle (y), half its width and half its thickness.
        static void Bent(Shape s, float from, float to, int parts, Func<float, Vector3> line, Ink ink, Ink edge)
        {
            for (int i = 0; i < parts; i++)
            {
                float a = i / (float)parts, b = (i + 1f) / parts, za = Mathf.Lerp(from, to, a), zb = Mathf.Lerp(from, to, b);
                Vector3 p = line(a), q = line(b);
                for (int side = -1; side <= 1; side += 2)
                {
                    var outside = V(side, 0, 0);
                    float shade = side * 0.04f;
                    // The back, the flat, and the ground edge.
                    s.Facet(outside, ink, shade - 0.05f, V(side * p.z, p.x - p.y, za), V(side * p.z, p.x + p.y * 0.3f, za), V(side * q.z, q.x + q.y * 0.3f, zb), V(side * q.z, q.x - q.y, zb));
                    s.Facet(outside, edge, shade + 0.12f, V(side * p.z, p.x + p.y * 0.3f, za), V(0, p.x + p.y, za), V(0, q.x + q.y, zb), V(side * q.z, q.x + q.y * 0.3f, zb));
                }
                s.Facet(V(0, -1, 0), ink, -0.15f, V(-p.z, p.x - p.y, za), V(p.z, p.x - p.y, za), V(q.z, q.x - q.y, zb), V(-q.z, q.x - q.y, zb));
            }
        }

        static void Sabre(Shape s)
        {
            Grip(s, Ink.Boot, Ink.Steel);
            s.Ball(V(0, -0.006f, -0.09f), V(0.018f, 0.026f, 0.022f), Ink.Gold, -90, 10, 6);
            s.Box(V(0, 0, 0.07f), V(0.034f, 0.07f, 0.014f), Ink.Gold);
            // The bow that guards the knuckles.
            var bow = new[] { V(0, 0.034f, 0.07f), V(0, 0.066f, 0.05f), V(0, 0.076f, 0f), V(0, 0.064f, -0.055f), V(0, 0.018f, -0.092f) };
            for (int i = 1; i < bow.Length; i++) s.Rod(bow[i - 1], bow[i], 0.0075f, 0.0075f, Ink.Gold, 6);
            s.Rod(V(0, -0.03f, 0.07f), V(0, -0.07f, 0.082f), 0.008f, 0.006f, Ink.Gold, 6);
            s.Ball(V(0, -0.074f, 0.083f), V(0.011f, 0.011f, 0.011f), Ink.Gold, -90, 7, 4);
            Bent(s, 0.076f, 0.87f, 12, k => new Vector3(0.012f + 0.052f * k - 0.17f * k * k, Mathf.Lerp(0.021f, 0.024f, k) * (k > 0.8f ? (1 - k) * 5 : 1) + 0.0006f, Mathf.Lerp(0.0055f, 0.002f, k)), Ink.Steel, Ink.Pale);
        }

        static void Axe(Shape s)
        {
            s.Rod(V(0, 0, -0.2f), V(0, 0, 0.79f), 0.0145f, 0.0165f, Ink.Umber, 9);
            s.Rod(V(0, 0, -0.215f), V(0, 0, -0.18f), 0.02f, 0.018f, Ink.Iron, 8);
            for (int i = 0; i < 6; i++) s.Rod(V(0, 0, -0.075f + i * 0.027f), V(0, 0, -0.063f + i * 0.027f), 0.018f, 0.018f, Ink.Leather, 8, i % 2 * 0.08f);
            foreach (float z in new[] { 0.3f, 0.5f, 0.77f }) s.Rod(V(0, 0, z), V(0, 0, z + 0.024f), 0.021f, 0.021f, Ink.Iron, 8);
            s.Box(V(0, 0, 0.65f), V(0.044f, 0.058f, 0.11f), Ink.Iron);
            // The great bearded blade: narrow at the shaft, wide at the edge.
            const int parts = 8;
            Vector3 Root(float k, int side) => V(side * 0.014f, 0.028f, Mathf.Lerp(0.6f, 0.7f, k));
            Vector3 Belly(float k, int side) => V(side * 0.008f, 0.125f + 0.018f * Mathf.Sin(k * Mathf.PI), Mathf.Lerp(0.5f, 0.765f, k));
            Vector3 Rim(float k) => V(0, 0.155f + 0.05f * Mathf.Sin(k * Mathf.PI), Mathf.Lerp(0.46f, 0.8f, k));
            for (int i = 0; i < parts; i++)
            {
                float a = i / (float)parts, b = (i + 1f) / parts;
                for (int side = -1; side <= 1; side += 2)
                {
                    s.Facet(V(side, 0, 0), Ink.Iron, side * 0.03f + 0.02f, Root(a, side), Root(b, side), Belly(b, side), Belly(a, side));
                    s.Facet(V(side, 0, 0), Ink.Pale, side * 0.03f + 0.05f, Belly(a, side), Belly(b, side), Rim(b), Rim(a));
                }
            }
            foreach (float k in new[] { 0f, 1f })
            {
                var out_ = V(0, 0, k < 0.5f ? -1 : 1);
                s.Facet(out_, Ink.Iron, -0.1f, Root(k, -1), Root(k, 1), Belly(k, 1), Belly(k, -1));
                s.Facet(out_, Ink.Steel, -0.05f, Belly(k, -1), Belly(k, 1), Rim(k));
            }
            // A spike behind, and one on top.
            s.Rod(V(0, -0.028f, 0.65f), V(0, -0.125f, 0.63f), 0.02f, 0.001f, Ink.Steel, 5);
            s.Rod(V(0, 0, 0.79f), V(0, 0, 0.89f), 0.014f, 0.001f, Ink.Steel, 5);
            // A red tassel below the head.
            for (int i = 0; i < 5; i++) s.Rod(V(0, -0.012f, 0.53f), V((i - 2) * 0.012f, -0.075f - i % 2 * 0.015f, 0.5f - i * 0.006f), 0.005f, 0.004f, Ink.Crimson, 4, i * 0.04f);
        }

        static void Hammer(Shape s)
        {
            s.Rod(V(0, 0, -0.17f), V(0, 0, 0.6f), 0.015f, 0.0165f, Ink.Umber, 9);
            s.Ball(V(0, 0, -0.185f), V(0.024f, 0.024f, 0.026f), Ink.Gold, -90, 9, 5);
            for (int i = 0; i < 6; i++) s.Rod(V(0, 0, -0.075f + i * 0.027f), V(0, 0, -0.063f + i * 0.027f), 0.018f, 0.018f, Ink.DeepBlue, 8, i % 2 * 0.1f);
            foreach (float z in new[] { 0.28f, 0.44f }) s.Rod(V(0, 0, z), V(0, 0, z + 0.03f), 0.021f, 0.021f, Ink.Gold, 8);
            // The head: a block with bevelled faces, golden bands and signs that glow.
            const float at = 0.67f;
            s.Box(V(0, 0, at), V(0.105f, 0.17f, 0.115f), Ink.Steel, null, -0.05f);
            for (int side = -1; side <= 1; side += 2)
            {
                s.Box(V(0, side * 0.1f, at), V(0.12f, 0.032f, 0.13f), Ink.Gold);
                s.Loft(8, Ink.Steel, side > 0
                    ? new[] { new Ring(0.115f, 0.062f, 0.067f, 0.067f, at), new Ring(0.15f, 0.058f, 0.063f, 0.063f, at), new Ring(0.162f, 0.044f, 0.048f, 0.048f, at), new Ring(0.163f, 0.002f, 0.002f, 0.002f, at) }
                    : new[] { new Ring(-0.163f, 0.002f, 0.002f, 0.002f, at), new Ring(-0.162f, 0.044f, 0.048f, 0.048f, at), new Ring(-0.15f, 0.058f, 0.063f, 0.063f, at), new Ring(-0.115f, 0.062f, 0.067f, 0.067f, at) });
                float x = side * 0.0545f;
                Vector3[] bolt = { V(x, 0.055f, at - 0.022f), V(x, 0.012f, at + 0.014f), V(x, 0.006f, at - 0.016f), V(x, -0.055f, at + 0.024f) };
                for (int i = 1; i < bolt.Length; i++) s.Rod(bolt[i - 1], bolt[i], 0.006f, 0.005f, Ink.EmberGlow, 4, 0.3f);
            }
            s.Rod(V(0, 0, at + 0.05f), V(0, 0, at + 0.1f), 0.024f, 0.012f, Ink.Gold, 8);
        }

        static void Moon(Shape s)
        {
            Grip(s, Ink.DeepBlue, Ink.Steel);
            s.Ball(V(0, 0, -0.095f), V(0.02f, 0.022f, 0.022f), Ink.GhostGlow, -90, 10, 6, 0.1f);
            // A guard like a lying crescent.
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 last = V(0, 0, 0.066f);
                for (int i = 1; i <= 6; i++) { float k = i / 6f; var next = V(0, side * 0.115f * Mathf.Sin(k * 1.35f), 0.066f + 0.062f * k * k); s.Rod(last, next, Mathf.Lerp(0.015f, 0.003f, (i - 1) / 6f), Mathf.Lerp(0.015f, 0.003f, k), Ink.Steel, 7); last = next; }
            }
            s.Ball(V(0.015f, 0, 0.072f), V(0.008f, 0.012f, 0.012f), Ink.GhostGlow, -90, 8, 4, 0.2f);
            s.Ball(V(-0.015f, 0, 0.072f), V(0.008f, 0.012f, 0.012f), Ink.GhostGlow, -90, 8, 4, 0.2f);
            s.Blade(0.08f, 0.95f, 1.12f, 0.027f, 0.0062f, Ink.Pale, 0.62f);
            for (int side = -1; side <= 1; side += 2) // light in the fuller
                s.Facet(V(side, 0, 0), Ink.GhostGlow, 0.2f, V(side * 0.0075f, 0.0062f, 0.1f), V(side * 0.0075f, -0.0062f, 0.1f), V(side * 0.0056f, -0.0025f, 0.86f), V(side * 0.0056f, 0.0025f, 0.86f));
        }

        // ---- Bows, upright around the grip, shooting along z. The string hangs between Tip(up) and Tip(down)

        /// Half its height, and how far its tips stand back.
        internal static Vector2 BowSize(int number) => number == 1 ? new Vector2(0.43f, 0.13f) : number == 3 ? new Vector2(0.6f, 0.2f) : new Vector2(ArmsShape.Limb, ArmsShape.Bent);

        internal static Mesh Bow(int number)
        {
            var s = Begin();
            float limb = BowSize(number).x, bent = BowSize(number).y;
            const int parts = 16;
            Vector3 On(float k, float x = 0, float ahead = 0) => V(x, k * limb, ahead * (1 - k * k) - bent * k * k + (Mathf.Abs(k) > 0.84f ? (Mathf.Abs(k) - 0.84f) * 0.35f : 0));
            for (int i = 0; i < parts; i++)
            {
                float a = i * 2f / parts - 1, b = (i + 1) * 2f / parts - 1, ka = Mathf.Abs(a), kb = Mathf.Abs(b);
                if (number == 1) s.Rod(On(a), On(b), Mathf.Lerp(0.021f, 0.008f, ka), Mathf.Lerp(0.021f, 0.008f, kb), i % 3 == 0 ? Ink.Hide : Ink.Umber, 8, ka * 0.05f);
                else if (number == 2)
                {
                    foreach (float x in new[] { -0.02f, 0.02f }) s.Rod(On(a, x * (1 - ka * ka)), On(b, x * (1 - kb * kb)), Mathf.Lerp(0.013f, 0.006f, ka), Mathf.Lerp(0.013f, 0.006f, kb), x < 0 ? Ink.Wood : Ink.Umber, 7);
                }
                else s.Rod(On(a), On(b), Mathf.Lerp(0.02f, 0.009f, ka), Mathf.Lerp(0.02f, 0.009f, kb), ka > 0.55f ? Ink.OldBone : Ink.Antler, 8, i % 2 * 0.05f);
            }
            s.Rod(V(0, -0.055f, 0), V(0, 0.06f, 0), number == 2 ? 0.029f : 0.021f, number == 2 ? 0.029f : 0.021f, number == 3 ? Ink.DeepRed : Ink.Leather, 9);
            Ink trim = number == 1 ? Ink.Iron : number == 2 ? Ink.Steel : Ink.Gold;
            foreach (float y in new[] { -0.062f, 0.062f }) s.Rod(V(0, y - 0.006f, 0), V(0, y + 0.006f, 0), number == 2 ? 0.031f : 0.0235f, number == 2 ? 0.031f : 0.0235f, trim, 9);
            for (int side = -1; side <= 1; side += 2)
            {
                s.Ball(On(side * 0.985f), V(0.011f, 0.015f, 0.011f), number == 2 ? Ink.Steel : Ink.OldBone, -90, 7, 4);
                if (number == 1) for (int i = 0; i < 4; i++) s.Rod(On(side * 0.52f), On(side * 0.52f) + V(-0.01f + i * 0.008f, -0.075f, -0.015f - i * 0.006f), 0.005f, 0.003f, i % 2 == 0 ? Ink.Fur : Ink.MattedFur, 4);
                if (number == 2) foreach (float k in new[] { 0.3f, 0.62f }) s.Rod(On(side * k) - V(0, 0.008f, 0), On(side * k) + V(0, 0.008f, 0), 0.024f * (1 - k * 0.45f), 0.024f * (1 - k * 0.45f), Ink.Steel, 8);
                if (number != 3) continue;
                for (int i = 0; i < 4; i++) { float k = 0.24f + i * 0.17f; var foot = On(side * k); s.Rod(foot, foot + V(0, side * 0.03f, 0.05f - i * 0.007f), 0.009f, 0.001f, Ink.Claw, 5); } // a comb of horn
                s.Ball(On(side * 0.16f) + V(0, 0, 0.018f), V(0.011f, 0.013f, 0.008f), Ink.BloodGlow, -90, 7, 4, 0.2f);
            }
            return Moved(s.Finish("Ware Bow " + number, null));
        }

        // ---- Guns, around the grip behind the lock, along z

        internal static float Barrel(int number) => number == 1 ? 0.56f : number == 2 ? 0.7f : number == 3 ? 0.98f : ArmsShape.Barrel;

        internal static Mesh Gun(int number)
        {
            var s = Begin();
            float barrel = Barrel(number);
            Ink wood = number == 1 ? Ink.Wood : number == 2 ? Ink.Brown : Ink.Black, metal = number == 1 ? Ink.Gold : number == 2 ? Ink.Steel : Ink.Gold;
            s.Box(V(0, -0.075f, -0.31f), V(0.046f, 0.135f, 0.2f), wood, Quaternion.Euler(-9, 0, 0));
            s.Box(V(0, -0.078f, -0.415f), V(0.05f, 0.145f, 0.018f), metal, Quaternion.Euler(-9, 0, 0));
            s.Rod(V(0, -0.05f, -0.23f), V(0, -0.004f, 0.02f), 0.04f, 0.026f, wood, 7);
            s.Box(V(0, 0.01f, 0.12f), V(number == 2 ? 0.07f : 0.05f, 0.056f, 0.24f), wood);
            s.Rod(V(0, 0.008f, 0.22f), V(0, 0.018f, barrel * 0.8f), number == 2 ? 0.03f : 0.024f, 0.018f, wood, 7);
            if (number == 1)
            {
                s.Rod(V(0, 0.047f, 0.03f), V(0, 0.047f, barrel - 0.16f), 0.027f, 0.024f, Ink.Gold, 9);
                // The bell, seen into from before.
                var turn = Quaternion.FromToRotation(Vector3.up, Vector3.forward);
                s.At(Middle + V(0, 0.047f, barrel - 0.17f), turn);
                s.Loft(14, Ink.Gold, new[] { new Ring(0, 0.0245f), new Ring(0.07f, 0.029f), new Ring(0.125f, 0.043f), new Ring(0.17f, 0.064f), new Ring(0.176f, 0.066f) }, true, 0, 2, null, Ink.Night);
                s.At(Middle);
                foreach (float z in new[] { 0.2f, 0.33f }) s.Rod(V(0, 0.034f, z), V(0, 0.034f, z + 0.022f), 0.038f, 0.037f, Ink.Iron, 8);
            }
            else if (number == 2)
            {
                foreach (float x in new[] { -0.0185f, 0.0185f })
                {
                    s.Rod(V(x, 0.045f, 0.03f), V(x, 0.045f, barrel), 0.0195f, 0.016f, Ink.Iron, 8);
                    s.Rod(V(x, 0.045f, barrel - 0.025f), V(x, 0.045f, barrel + 0.004f), 0.02f, 0.02f, Ink.Steel, 8);
                    s.Rod(V(x * 1.7f, 0.03f, 0.05f), V(x * 1.7f, 0.088f, 0.028f), 0.009f, 0.006f, Ink.Steel, 5);
                }
                foreach (float z in new[] { 0.3f, 0.52f }) s.Box(V(0, 0.036f, z), V(0.082f, 0.058f, 0.02f), Ink.Steel);
            }
            else
            {
                s.Rod(V(0, 0.046f, 0.03f), V(0, 0.046f, barrel), 0.025f, 0.018f, Ink.Iron, 8);
                s.Rod(V(0, 0.046f, barrel - 0.05f), V(0, 0.046f, barrel + 0.006f), 0.026f, 0.027f, Ink.Gold, 8);
                foreach (float z in new[] { 0.3f, 0.5f, 0.72f }) s.Rod(V(0, 0.036f, z), V(0, 0.036f, z + 0.025f), 0.036f, 0.035f, Ink.Gold, 8);
                for (int i = 0; i < 4; i++) s.Rod(V(0, 0.046f, 0.36f + i * 0.032f), V(0, 0.046f, 0.372f + i * 0.032f), 0.03f, 0.03f, Ink.GhostGlow, 8, 0.2f); // something hums in it
                s.Rod(V(0, 0.092f, 0.06f), V(0, 0.092f, 0.27f), 0.013f, 0.013f, Ink.Gold, 8); // a spyglass
                foreach (float z in new[] { 0.09f, 0.23f }) s.Rod(V(0, 0.06f, z), V(0, 0.09f, z), 0.006f, 0.006f, Ink.Iron, 5);
            }
            s.Rod(V(0, -0.008f, 0.26f), V(0, 0.0f, barrel * 0.93f), 0.005f, 0.005f, Ink.Wood, 4);
            s.Box(V(number == 2 ? 0.038f : 0.028f, 0.02f, 0.08f), V(0.01f, 0.036f, 0.13f), Ink.Steel);
            if (number != 2) { s.Rod(V(0.034f, 0.03f, 0.05f), V(0.034f, 0.085f, 0.03f), 0.01f, 0.007f, Ink.Steel, 5); s.Box(V(0.034f, 0.088f, 0.045f), V(0.014f, 0.016f, 0.03f), Ink.Iron); }
            s.Rod(V(0, -0.02f, 0.02f), V(0, -0.052f, 0.06f), 0.006f, 0.006f, metal, 4);
            s.Rod(V(0, -0.052f, 0.06f), V(0, -0.016f, 0.13f), 0.006f, 0.006f, metal, 4);
            return Moved(s.Finish("Ware Gun " + number, null));
        }

        // ---- A small bottle, for the shop and for the hand

        internal static Mesh Potion()
        {
            var s = Begin();
            s.Loft(12, Ink.BloodGlow, new[] { new Ring(-0.05f, 0.004f), new Ring(-0.048f, 0.034f), new Ring(-0.02f, 0.043f), new Ring(0.008f, 0.036f), new Ring(0.026f, 0.017f), new Ring(0.034f, 0.014f) });
            s.Loft(10, Ink.Pale, new[] { new Ring(0.03f, 0.0145f), new Ring(0.055f, 0.013f), new Ring(0.06f, 0.018f), new Ring(0.066f, 0.018f), new Ring(0.067f, 0.002f) });
            s.Rod(V(0, 0.062f, 0), V(0, 0.085f, 0), 0.0105f, 0.0125f, Ink.Wood, 8);
            s.Loft(12, Ink.Gold, new[] { new Ring(0.004f, 0.0395f), new Ring(0.012f, 0.037f) }, true);
            return Moved(s.Finish("Ware Potion", null));
        }

        static readonly Mesh[] flasks = new Mesh[Brews.Kinds];

        /// Every potion has a bottle of its own form, so that one knows it by its outline too. Made when it is needed first.
        internal static Mesh Flask(Brew brew)
        {
            ref var made = ref flasks[(int)brew];
            if (made != null) return made;
            var s = Begin();
            void Neck(float from, float wide) { s.Loft(10, Ink.Pale, new[] { new Ring(from, wide), new Ring(from + 0.024f, wide * 0.9f), new Ring(from + 0.029f, wide * 1.3f), new Ring(from + 0.035f, wide * 1.3f), new Ring(from + 0.036f, 0.002f) }); s.Rod(V(0, from + 0.031f, 0), V(0, from + 0.053f, 0), wide * 0.74f, wide * 0.86f, Ink.Wood, 8); }
            void Band(float y, float wide, Ink ink) => s.Loft(12, ink, new[] { new Ring(y, wide), new Ring(y + 0.008f, wide) }, true);
            switch (brew)
            {
                case Brew.Healing: return made = Potion();
                case Brew.Light: // a ball in a golden ring
                    s.Ball(V(0, -0.008f, 0), V(0.042f, 0.042f, 0.042f), Ink.EmberGlow, -90, 14, 9);
                    Band(-0.012f, 0.0445f, Ink.Gold); Neck(0.03f, 0.014f);
                    break;
                case Brew.Seer: // flat, with an eye on it
                    s.Loft(14, Ink.Violet, new[] { new Ring(-0.05f, 0.004f), new Ring(-0.047f, 0.03f), new Ring(-0.008f, 0.046f), new Ring(0.026f, 0.018f), new Ring(0.032f, 0.013f) });
                    foreach (int side in new[] { -1, 1 }) { s.Ball(V(0, -0.008f, side * 0.04f), V(0.022f, 0.012f, 0.008f), Ink.Bone, -90, 12, 6); s.Ball(V(0, -0.008f, side * 0.047f), V(0.008f, 0.009f, 0.004f), Ink.Night, -90, 9, 5); }
                    Neck(0.028f, 0.0135f);
                    break;
                case Brew.Swift: // tall and thin
                    s.Loft(10, Ink.SapGlow, new[] { new Ring(-0.052f, 0.004f), new Ring(-0.05f, 0.02f), new Ring(0, 0.024f), new Ring(0.03f, 0.016f), new Ring(0.04f, 0.011f) });
                    Band(-0.03f, 0.0245f, Ink.Leather); Band(0.004f, 0.025f, Ink.Leather); Neck(0.037f, 0.0115f);
                    break;
                case Brew.Stone: // a heavy jug
                    s.Loft(7, Ink.Grey, new[] { new Ring(-0.05f, 0.004f), new Ring(-0.05f, 0.04f), new Ring(-0.028f, 0.049f), new Ring(0.006f, 0.046f), new Ring(0.026f, 0.022f), new Ring(0.034f, 0.018f) });
                    Band(-0.018f, 0.0505f, Ink.Iron); Neck(0.03f, 0.018f);
                    break;
                case Brew.Courage: // with two handles, as a cup for a winner
                    s.Loft(12, Ink.Crimson, new[] { new Ring(-0.05f, 0.026f), new Ring(-0.042f, 0.016f), new Ring(-0.03f, 0.03f), new Ring(0, 0.04f), new Ring(0.022f, 0.03f), new Ring(0.034f, 0.0145f) });
                    foreach (int side in new[] { -1, 1 }) { s.Rod(V(side * 0.026f, 0.022f, 0), V(side * 0.057f, 0.018f, 0), 0.0045f, 0.0045f, Ink.Gold, 6); s.Rod(V(side * 0.057f, 0.018f, 0), V(side * 0.036f, -0.016f, 0), 0.0045f, 0.0045f, Ink.Gold, 6); }
                    Band(-0.004f, 0.0405f, Ink.Gold); Neck(0.03f, 0.014f);
                    break;
                case Brew.Hush: // a drop
                    s.Loft(12, Ink.DeepBlue, new[] { new Ring(-0.052f, 0.004f), new Ring(-0.046f, 0.028f), new Ring(-0.026f, 0.04f), new Ring(-0.004f, 0.034f), new Ring(0.018f, 0.018f), new Ring(0.036f, 0.01f) });
                    s.Loft(12, Ink.White, new[] { new Ring(-0.03f, 0.0405f), new Ring(-0.026f, 0.041f) }, true); Neck(0.033f, 0.0105f);
                    break;
                default: // cut like ice
                    s.Loft(6, Ink.GhostGlow, new[] { new Ring(-0.052f, 0.012f), new Ring(-0.03f, 0.036f), new Ring(0.004f, 0.038f), new Ring(0.026f, 0.016f), new Ring(0.032f, 0.013f) });
                    Band(0.02f, 0.024f, Ink.Steel); Neck(0.028f, 0.013f);
                    break;
            }
            return made = Moved(s.Finish("Flask " + brew, null));
        }

        // ---- What blows leave on the carriage. Everything lies in the y-z plane and looks along x

        internal const float PaneWide = 1.06f, PaneHigh = 0.82f;

        /// A window: 0 whole, 1 cracked, 2 broken. Unlit and seen through, drawn with the glow material, its foot at zero, from -PaneWide / 2 to PaneWide / 2.
        internal static Mesh Pane(int state)
        {
            var spots = new List<Vector3>();
            var tints = new List<Color32>();
            var tris = new List<int>();
            const float w = PaneWide / 2, h = PaneHigh;
            Color glass = new Color(0.5f, 0.62f, 0.72f, 0.03f), shine = new Color(0.75f, 0.85f, 0.95f, 0.065f), crack = new Color(0.7f, 0.78f, 0.88f, 0.36f);
            void Tri(Vector2 a, Vector2 b, Vector2 c, Color ca, Color cb, Color cc) { int f = spots.Count; foreach (var p in new[] { a, b, c }) spots.Add(V(0, p.y, p.x)); tints.Add(ca); tints.Add(cb); tints.Add(cc); tris.Add(f); tris.Add(f + 1); tris.Add(f + 2); }
            void Quad(Vector2 a, Vector2 b, Vector2 c, Vector2 d, Color colour) { Tri(a, b, c, colour, colour, colour); Tri(a, c, d, colour, colour, colour); }
            void Line(Vector2 a, Vector2 b, float thick, Color colour) { Vector2 n = new Vector2(a.y - b.y, b.x - a.x).normalized * thick; Quad(a - n, a + n, b + n * 0.4f, b - n * 0.4f, colour); }
            var dice = new System.Random(11 + state);
            float R(float a, float b) => a + (float)dice.NextDouble() * (b - a);
            var hit = new Vector2(-0.12f, 0.46f);
            if (state < 2)
            {
                Quad(new Vector2(-w, 0), new Vector2(w, 0), new Vector2(w, h), new Vector2(-w, h), glass);
                Quad(new Vector2(-0.34f, 0), new Vector2(-0.2f, 0), new Vector2(0.12f, h), new Vector2(-0.02f, h), shine);
                Quad(new Vector2(-0.15f, 0), new Vector2(-0.11f, 0), new Vector2(0.21f, h), new Vector2(0.17f, h), shine);
            }
            // Out to the frame in every direction.
            Vector2 Rim(float a) { Vector2 way = new Vector2(Mathf.Cos(a), Mathf.Sin(a)); float t = 9; if (way.x > 0.001f) t = Mathf.Min(t, (w - hit.x) / way.x); if (way.x < -0.001f) t = Mathf.Min(t, (-w - hit.x) / way.x); if (way.y > 0.001f) t = Mathf.Min(t, (h - hit.y) / way.y); if (way.y < -0.001f) t = Mathf.Min(t, -hit.y / way.y); return hit + way * t; }
            if (state == 1)
            {
                const int rays = 11;
                var before = new Vector2[2];
                for (int i = 0; i <= rays; i++)
                {
                    float a = (i % rays + R(-0.25f, 0.25f) * (i % rays == 0 ? 0 : 1)) * Mathf.PI * 2 / rays;
                    Vector2 end = Rim(a), way = end - hit, bend = hit + way * R(0.35f, 0.6f) + new Vector2(-way.y, way.x) * R(-0.07f, 0.07f);
                    if (i < rays) { Line(hit, bend, 0.0032f, crack); Line(bend, end, 0.0022f, crack); }
                    for (int ring = 0; ring < 2; ring++)
                    {
                        var at = hit + way.normalized * Mathf.Min(way.magnitude, 0.07f + ring * 0.1f);
                        if (i > 0 && (i + ring) % 4 != 0) Line(before[ring], at, 0.0018f, crack);
                        before[ring] = at;
                    }
                }
                Quad(hit + new Vector2(-0.018f, -0.012f), hit + new Vector2(0.016f, -0.018f), hit + new Vector2(0.02f, 0.014f), hit + new Vector2(-0.012f, 0.02f), new Color(0.8f, 0.86f, 0.94f, 0.4f));
            }
            else if (state == 2)
            {
                // Only teeth of glass are left in the frame.
                const int teeth = 17;
                for (int i = 0; i < teeth; i++)
                {
                    float a = i * Mathf.PI * 2 / teeth, b = (i + 1) * Mathf.PI * 2 / teeth;
                    Vector2 p = Rim(a), q = Rim(b), top = Vector2.Lerp(Vector2.Lerp(p, q, R(0.2f, 0.8f)), hit, i % 3 == 0 ? R(0.5f, 0.68f) : R(0.12f, 0.36f));
                    var body = new Color(0.55f, 0.68f, 0.78f, R(0.08f, 0.15f));
                    Tri(p, q, top, body, body, shine);
                    Line(p, top, 0.0028f, crack);
                    Line(top, q, 0.0022f, crack);
                }
            }
            var mesh = new Mesh { name = "Ware Pane " + state };
            mesh.SetVertices(spots);
            mesh.SetColors(tints);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateBounds();
            return mesh;
        }

        /// The mark of a blow on a wall: 0 claws, 1 a dent, 2 a hole. About half a metre wide, around zero. steel: on a plated wall.
        internal static Mesh Scar(int kind, bool steel)
        {
            var s = new Shape(true) { Group = 1 };
            s.At(V(0, 1, 0));
            var dice = new System.Random(5 + kind * 7);
            float R(float a, float b) => a + (float)dice.NextDouble() * (b - a);
            Ink skin = steel ? Ink.Steel : Ink.DeepRed, under = steel ? Ink.Iron : Ink.Wood;
            var out_ = Vector3.right;
            if (kind == 0)
            {
                for (int i = 0; i < 4; i++)
                {
                    float z = -0.18f + i * 0.115f + R(-0.015f, 0.015f), top = 0.24f - Mathf.Abs(i - 1.4f) * 0.05f, low = -0.2f + R(0, 0.09f), slant = 0.12f, wide = R(0.012f, 0.02f);
                    Vector3 a = V(0.004f, top, z), b = V(0.004f, low, z + slant), m = Vector3.Lerp(a, b, 0.4f);
                    s.Facet(out_, under, 0.12f, a, m + V(-0.001f, 0, -wide * 1.7f), b, m + V(-0.001f, 0, wide * 1.7f));
                    s.Facet(out_, Ink.Night, 0.2f, a + V(0.003f, -0.03f, 0.008f), m + V(0.003f, 0, -wide), b + V(0.003f, 0.03f, -0.006f), m + V(0.003f, 0, wide * 0.8f));
                    if (!steel) s.Box(m + V(0.012f, -0.05f - i * 0.02f, wide * 1.6f), V(0.006f, 0.11f, 0.012f), Ink.Straw, Quaternion.Euler(R(-20, 20), 0, R(8, 24))); // splinters
                }
            }
            else if (kind == 1)
            {
                // A hollow: dark at its upper rim, bright where the light falls on its lower one.
                const int sides = 14;
                var rim = new Vector2[sides];
                for (int i = 0; i < sides; i++) { float a = i * Mathf.PI * 2 / sides; rim[i] = new Vector2(Mathf.Cos(a) * 0.23f, Mathf.Sin(a) * 0.19f) * R(0.86f, 1.12f); }
                for (int i = 0; i < sides; i++)
                {
                    Vector2 p = rim[i], q = rim[(i + 1) % sides];
                    float up = (p.y + q.y) * 2.4f;
                    s.Facet(out_, skin, 0.16f - Mathf.Max(0, up) * 0.2f, V(0.006f, p.y, p.x), V(0.006f, q.y, q.x), V(0.003f, q.y * 0.78f, q.x * 0.78f), V(0.003f, p.y * 0.78f, p.x * 0.78f));
                    s.Facet(out_, skin, -0.24f - up * 0.5f, V(0.003f, p.y * 0.78f, p.x * 0.78f), V(0.003f, q.y * 0.78f, q.x * 0.78f), V(0.002f, q.y * 0.3f, q.x * 0.3f), V(0.002f, p.y * 0.3f, p.x * 0.3f));
                    s.Facet(out_, skin, -0.4f, V(0.002f, p.y * 0.3f, p.x * 0.3f), V(0.002f, q.y * 0.3f, q.x * 0.3f), V(0.002f, 0, 0));
                }
                foreach (float turn in new[] { 20f, 145f, 250f })
                {
                    var way = Quaternion.Euler(turn, 0, 0) * Vector3.forward;
                    var side = Vector3.Cross(out_, way) * 0.006f;
                    s.Facet(out_, Ink.Night, 0.15f, V(0.008f, 0, 0) + way * 0.05f - side, V(0.008f, 0, 0) + way * 0.05f + side, V(0.008f, 0, 0) + way * 0.27f);
                }
            }
            else
            {
                const int sides = 13;
                var rim = new Vector3[sides];
                for (int i = 0; i < sides; i++) { float a = i * Mathf.PI * 2 / sides; rim[i] = V(0.006f, Mathf.Sin(a) * R(0.13f, 0.2f), Mathf.Cos(a) * R(0.15f, 0.25f)); }
                for (int i = 0; i < sides; i++) s.Facet(out_, Ink.Night, 0, rim[i], rim[(i + 1) % sides], V(0.006f, 0, 0));
                // The torn edge stands out in splinters.
                for (int i = 0; i < sides; i++)
                {
                    Vector3 at = rim[i], inward = -new Vector3(0, at.y, at.z).normalized, edge = Vector3.Cross(out_, inward) * R(0.02f, 0.04f);
                    s.Facet(out_, i % 3 == 0 ? skin : under, R(-0.1f, 0.15f), at - inward * 0.03f - edge, at - inward * 0.03f + edge, at + inward * R(0.05f, 0.12f) + V(R(0.02f, 0.07f), 0, 0));
                }
                for (int i = 0; i < 3; i++) s.Box(V(0.02f + i * 0.012f, -0.05f + i * 0.07f, -0.03f + i * 0.04f), V(0.022f, 0.05f, 0.36f - i * 0.07f), under, Quaternion.Euler(-24 + i * 27, R(-9, 9), 0), i * 0.05f - 0.05f); // a broken plank
            }
            var mesh = s.Finish("Ware Scar " + kind + (steel ? " Steel" : ""), null);
            var spots = mesh.vertices;
            for (int i = 0; i < spots.Length; i++) spots[i].y -= 1;
            mesh.vertices = spots;
            mesh.RecalculateBounds();
            return mesh;
        }

        /// Iron on the walls of the carriage, in its own space: 1 bands, 2 plates.
        internal static Mesh Iron(int number)
        {
            var s = new Shape(true) { Group = 1 };
            float a = CartBody.CabinRear, b = CartBody.CabinHead, middle = (a + b) / 2, length = b - a, low = CartBody.Floor, sill = CartBody.SillHigh, lintel = CartBody.LintelHigh, top = CartBody.CeilingHigh;
            for (int side = -1; side <= 1; side += 2)
            {
                float x = side * (CartBody.WallHalf + 0.058f);
                void Rivet(float y, float z) => s.Ball(V(x + side * 0.012f, y, z), V(0.012f, 0.017f, 0.017f), Ink.Iron, -90, 6, 3, 0.1f);
                if (number == 2) for (int i = 0; i < 4; i++) s.Box(V(x - side * 0.004f, (low + sill) / 2, middle + (i - 1.5f) * length / 4), V(0.014f, sill - low - 0.12f, length / 4 - 0.03f), Ink.Steel, null, i % 2 * 0.06f - 0.1f);
                foreach (float y in new[] { low + 0.1f, sill - 0.09f, lintel + 0.09f, top - 0.08f })
                {
                    s.Box(V(x, y, middle), V(0.016f, 0.055f, length + 0.02f), Ink.Iron);
                    for (int i = 0; i < 9; i++) Rivet(y, Mathf.Lerp(a + 0.08f, b - 0.08f, i / 8f));
                }
                for (int i = 0; i < 5; i++) s.Box(V(x - side * 0.002f, (low + sill) / 2, Mathf.Lerp(a + 0.03f, b - 0.03f, i / 4f)), V(0.014f, sill - low - 0.06f, 0.05f), Ink.Iron, null, -0.05f);
                if (number == 2) for (int i = 0; i < 8; i++) { float z = a + 0.2f + i * 0.29f; if (Mathf.Abs(z - middle) > 0.06f) s.Rod(V(x + side * 0.004f, sill - 0.06f, z), V(x + side * 0.004f, lintel + 0.06f, z), 0.011f, 0.011f, Ink.Iron, 5); } // bars before the windows
            }
            foreach (float x in new[] { -0.55f, 0.55f }) s.Box(V(x, top + 0.17f, middle), V(0.07f, 0.02f, length + 0.24f), Ink.Iron, Quaternion.Euler(0, 0, x > 0 ? -9 : 9));
            return s.Finish("Ware Iron " + number, null);
        }
    }
}
