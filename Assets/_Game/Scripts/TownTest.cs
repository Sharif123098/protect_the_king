using System.Text;
using UnityEngine;

namespace ProtectTheKing
{
    /// Only for test plays: what the people of the castle are about to do, and what lies in their stores.
    public sealed partial class CastleLife
    {
        /// Nothing: everybody and every heap. see,Bread: the commander before that heap. plan,Meet,Baker: he does that next, and the commander looks on.
        string FolkTest(string[] part)
        {
            string what = part.Length > 1 ? part[1] : "";
            if (what == "see")
            {
                var store = TownStore.Of((Ware)System.Enum.Parse(typeof(Ware), part[2]));
                if (store == null) return "no " + part[2];
                Vector3 back = Walker.Flat(store.At - store.Look).normalized;
                Put(store.Look, back, part.Length > 3 ? float.Parse(part[3], System.Globalization.CultureInfo.InvariantCulture) : 3.2f);
                return store.Is + " " + store.Count + "/" + store.Most;
            }
            if (what == "room") // does anybody stand in a thing or in somebody else?
            {
                var bad = new StringBuilder();
                int seen = 0;
                foreach (var one in Town.Present)
                {
                    if (!one.InCastle) continue;
                    seen++;
                    foreach (var hit in Physics.OverlapCapsule(one.Position + Vector3.up * 0.5f, one.Position + Vector3.up * 1.4f, 0.12f, ~0, QueryTriggerInteraction.Ignore))
                        if (hit.GetComponentInParent<Life>() == null && hit.GetComponentInParent<Townsman>() == null && hit.GetComponentInParent<CharacterController>() == null) bad.Append(" ").Append(one.Title).Append(" in ").Append(hit.name).Append(";");
                    foreach (var other in Town.Present) if (other != one && string.CompareOrdinal(one.Title, other.Title) < 0 && Walker.Flat(other.Position - one.Position).magnitude < 0.45f) bad.Append(" ").Append(one.Title).Append(" and ").Append(other.Title).Append(" ").Append(Walker.Flat(other.Position - one.Position).magnitude.ToString("0.00")).Append(";");
                }
                return seen + " people near," + (bad.Length == 0 ? " all have room" : bad.ToString());
            }
            if (what == "plan")
            {
                var who = Townsman.Find(part[3]);
                foreach (var one in Townsman.All) if (one.InCastle && one.Title == part[3]) who = one;
                if (who == null) return "nobody";
                bool does = who.Order(part[2]);
                Put(who.Position, who.transform.forward, 4);
                return who.Called + (does ? " will " : " cannot ") + part[2] + ": " + who.Today;
            }
            var words = new StringBuilder("the people:");
            foreach (var one in Townsman.All) if (one.InCastle) words.Append("\n      ").Append(one.Called).Append(": ").Append(one.Acting ? "acts" : one.Today).Append(one.isActiveAndEnabled ? "" : " (far)").Append(" at ").Append(one.Position.ToString("0.0"));
            words.Append("\n      stores:");
            for (Ware ware = Ware.Wood; ware < Ware.Well; ware++) { var store = TownStore.Of(ware); words.Append(" ").Append(ware).Append(" ").Append(store == null ? "none" : store.Count + "/" + store.Most); }
            return words.ToString();
        }
    }
}
