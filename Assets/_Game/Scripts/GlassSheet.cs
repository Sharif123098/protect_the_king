using System.Collections.Generic;
using UnityEngine;

namespace ProtectTheKing
{
    /// Panes that become one mesh, drawn with the glass of the carriage and seen from both sides: hardly there, with a stroke of light across each.
    sealed class GlassSheet
    {
        readonly List<Vector3> spots = new List<Vector3>();
        readonly List<Color32> tints = new List<Color32>();
        readonly List<int> tris = new List<int>();

        void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color colour)
        {
            int f = spots.Count;
            spots.AddRange(new[] { a, b, c, d }); for (int i = 0; i < 4; i++) tints.Add(colour);
            tris.AddRange(new[] { f, f + 1, f + 2, f, f + 2, f + 3 });
        }

        /// From a lower corner, along its foot, and so high. faint: as clear as can be, for somebody who has to see the road through it.
        internal void Pane(Vector3 low, Vector3 along, float high, bool faint = false)
        {
            var up = new Vector3(0, high, 0);
            Color glass = new Color(0.3f, 0.45f, 0.54f, faint ? 0.03f : 0.1f), shine = new Color(0.58f, 0.72f, 0.82f, faint ? 0.03f : 0.09f);
            Quad(low, low + along, low + along + up, low + up, glass);
            Quad(low + along * 0.16f, low + along * 0.3f, low + along * 0.62f + up, low + along * 0.48f + up, shine);
            Quad(low + along * 0.36f, low + along * 0.4f, low + along * 0.72f + up, low + along * 0.68f + up, shine);
        }

        internal Mesh Done(string name)
        {
            var mesh = new Mesh { name = name };
            mesh.SetVertices(spots); mesh.SetColors(tints); mesh.SetTriangles(tris, 0);
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
