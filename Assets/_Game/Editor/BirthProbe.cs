using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace ProtectTheKing.EditorTools
{
    /// Measures where enemies begin to exist: how far from the king and from the commander, and whether he could have seen it. Words: birth begin, birth tell, birth camps.
    static class BirthProbe
    {
        static readonly Dictionary<Creature, Vector3> there = new Dictionary<Creature, Vector3>();
        static readonly List<string> lines = new List<string>();
        static bool on;
        static int born, near, seen;
        static float closest;

        internal static string Do(string what)
        {
            if (what == "begin") { there.Clear(); lines.Clear(); born = near = seen = 0; closest = 999; on = true; foreach (var c in Creature.All) there[c] = c.Position; return "watching"; }
            if (what == "camps")
            {
                int king = King.Instance.PathIndex;
                var ahead = Ambushes.Instance.Lairs.Where(l => l.At > king && !l.Passed && !l.Cleared).ToArray();
                return "CAMPS ahead " + ahead.Length + ", somebody sits in " + ahead.Count(l => l.peopled) + ": " + string.Join("; ", ahead.Take(8).Select(l => "+" + (l.At - king) + " " + l.Sort + (l.kin != null ? " with kin" : "") + " " + (l.peopled ? l.Left + " of " + l.Size : "empty yet")));
            }
            return "BIRTHS " + born + ", nearer than 30 m to the king or the commander " + near + ", before his eyes " + seen + ", closest " + closest.ToString("0") + " m: " + string.Join("; ", lines.Take(14));
        }

        internal static void Frame()
        {
            if (!on || King.Instance == null || Ambushes.Eye == null) return;
            foreach (var c in Creature.All)
            {
                bool knew = there.TryGetValue(c, out var was);
                there[c] = c.Position;
                if (knew && (was - c.Position).sqrMagnitude < 36) continue;
                float king = Walker.Flat(c.Position - King.Instance.Position).magnitude, eye = Walker.Flat(c.Position - Ambushes.Eye.position).magnitude, least = Mathf.Min(king, eye);
                bool view = c.Kind != Kind.Wraith && Ambushes.InView(c.Position, 1);
                born++;
                if (least < 30) near++;
                if (view) seen++;
                closest = Mathf.Min(closest, least);
                lines.Add(Time.time.ToString("0") + " s " + c.Kind + " king " + king.ToString("0") + " eye " + eye.ToString("0") + (view ? " SEEN" : ""));
            }
        }
    }
}
