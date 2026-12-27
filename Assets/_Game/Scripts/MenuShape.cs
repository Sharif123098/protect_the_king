using System.Collections.Generic;
using UnityEngine;

namespace ProtectTheKing
{
    /// Draws flat signs on the ground of the army designer: discs, rings, lines and arrows, all in one mesh.
    sealed class MenuShape
    {
        readonly List<Vector3> spots = new List<Vector3>();
        readonly List<Color32> tints = new List<Color32>();
        readonly List<int> tris = new List<int>();

        int Spot(Vector2 at, Color colour) { spots.Add(new Vector3(at.x, 0, at.y)); tints.Add(colour); return spots.Count - 1; }
        void Side(int a, int b, int c, int d) { tris.Add(a); tris.Add(b); tris.Add(c); tris.Add(c); tris.Add(b); tris.Add(d); }

        static Vector2 Round(int i, int sides) { float a = i * Mathf.PI * 2 / sides; return new Vector2(Mathf.Sin(a), Mathf.Cos(a)); }

        /// From one radius to another; the colours flow from the inner to the outer edge.
        internal MenuShape Band(float inner, float outer, Color from, Color to, int sides = 40)
        {
            int first = spots.Count;
            for (int i = 0; i <= sides; i++)
            {
                var way = Round(i, sides);
                Spot(way * inner, from);
                Spot(way * outer, to);
                if (i < sides) Side(first + i * 2, first + i * 2 + 1, first + i * 2 + 2, first + i * 2 + 3);
            }
            return this;
        }

        internal MenuShape Line(Vector2 from, Vector2 to, float wide, Color colour)
        {
            Vector2 way = (to - from).normalized * (wide * 0.5f), side = new Vector2(way.y, -way.x);
            Side(Spot(from - side, colour), Spot(from + side, colour), Spot(to - side, colour), Spot(to + side, colour));
            return this;
        }

        /// A circle, but only the part of it inside a field.
        internal MenuShape Circle(float radius, float wide, Color colour, Rect field)
        {
            int sides = Mathf.Min(Mathf.CeilToInt(radius * 10), 240);
            for (int i = 0; i < sides; i++)
            {
                Vector2 a = Round(i, sides) * radius, b = Round(i + 1, sides) * radius;
                if (field.Contains(a) && field.Contains(b)) Line(a, b, wide, colour);
            }
            return this;
        }

        internal MenuShape Arrow(Vector2 from, Vector2 to, float wide, Color colour)
        {
            Vector2 way = (to - from).normalized, side = new Vector2(way.y, -way.x), neck = to - way * (wide * 2.6f);
            Line(from, neck, wide, colour);
            int a = Spot(neck - side * (wide * 1.5f), colour);
            Spot(to, colour);
            Spot(neck + side * (wide * 1.5f), colour);
            tris.Add(a); tris.Add(a + 1); tris.Add(a + 2);
            return this;
        }

        internal Mesh Finish(string name)
        {
            var mesh = new Mesh { name = name };
            mesh.SetVertices(spots);
            mesh.SetColors(tints);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
