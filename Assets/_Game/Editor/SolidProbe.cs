using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEngine;

namespace ProtectTheKing.EditorTools
{
    /// Throws enemies against trees and roots and measures whether any part of them ends up in the wood. Words: solid throw, solid tell, solid walk (who stands in a root just now?).
    static class SolidProbe
    {
        static readonly FieldInfo bones = typeof(CreatureBody).GetField("bones", BindingFlags.NonPublic | BindingFlags.Instance);
        static readonly Solids.Solid[] near = new Solids.Solid[12];
        static readonly List<Creature> thrown = new List<Creature>();

        internal static string Do(string what)
        {
            if (what == "walk")
            {
                int all = 0, inside = 0;
                foreach (var at in Creature.All.Where(c => c.Lives && !c.OffGround).Select(c => c.Position).Concat(Guard.All.Select(g => g.Position)).Append(Camera.main.transform.position - Vector3.up * 1.6f)) { all++; if (Deep(at + Vector3.up * 0.5f) > 0.05f) inside++; }
                return "WOOD " + inside + " of " + all + " stand in a trunk or root";
            }
            var eye = Camera.main.transform.position;
            if (what == "throw")
            {
                thrown.Clear();
                var free = new List<Vector3>();
                for (int ring = 1; ring < 9; ring++) for (int a = 0; a < 12; a++) free.Add(eye + Quaternion.Euler(0, a * 30, 0) * Vector3.forward * (ring * 2.6f));
                var used = new List<Vector3>();
                foreach (var c in Creature.All.Where(c => c.Lives && !c.OffGround && (c.Kind == Kind.Thief || c.Kind == Kind.Zombie)).Take(6))
                    foreach (var spot in free)
                    {
                        int many = Solids.Near(spot, 2.5f, near);
                        if (many == 0) continue;
                        Vector3 trunk = near[0].from.GetColumn(3), at = trunk + Walker.Flat(eye - trunk).normalized * 1.55f;
                        if (used.Any(u => (u - trunk).sqrMagnitude < 4) || !c.GetComponent<Walker>().Stand(at, 1)) continue;
                        used.Add(trunk);
                        thrown.Add(c);
                        Vector3 way = Walker.Flat(trunk - c.Position).normalized;
                        c.transform.rotation = Quaternion.LookRotation(-way);
                        c.Threat.TakeHit(999, c.Position + Vector3.up * 1.2f, way, Weapon.Gun, true);
                        break;
                    }
                return "thrown against wood: " + thrown.Count;
            }
            var words = new List<string>();
            foreach (var c in thrown)
            {
                float worst = 0; int inside = 0; string where = "";
                foreach (var b in (Transform[])bones.GetValue(c.GetComponent<CreatureBody>()))
                {
                    if (b == null) continue;
                    float deep = Deep(b.position);
                    if (deep > 0.03f) inside++;
                    if (deep > worst) { worst = deep; where = b.name; }
                }
                words.Add(c.Kind + " bones inside " + inside + ", deepest " + worst.ToString("0.00") + " " + where);
            }
            return "WOOD " + string.Join("; ", words);
        }

        static float Deep(Vector3 at)
        {
            int many = Solids.Near(at, 3.5f, near);
            float worst = 0;
            for (int i = 0; i < many; i++) { Vector3 p = at; if (Solids.Out(near[i], ref p, 0, true)) worst = Mathf.Max(worst, (p - at).magnitude); }
            return worst;
        }
    }
}
