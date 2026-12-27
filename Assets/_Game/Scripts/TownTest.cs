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
