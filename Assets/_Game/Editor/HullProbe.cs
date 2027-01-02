using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace ProtectTheKing.EditorTools
{
    /// Measures whether men and enemies walk through the carriage and what pulls it. Words: hull begin, hull tell.
    static class HullProbe
    {
        const float Body = 0.2f; // half a man without his arms

        sealed class One { internal float deepest, seconds, longest, now; internal string where = ""; }
        static readonly Dictionary<string, One> all = new Dictionary<string, One>();
        static bool on;
        static float watched;

        internal static string Do(string what)
        {
            if (what == "begin") { all.Clear(); watched = 0; on = true; return "watching the walls"; }
            on = false;
            return "HULL " + watched.ToString("0") + " s, seen within 3 m " + all.Count + ", in the walls " + all.Count(p => p.Value.seconds > 0) + ": " + string.Join("; ", all.Where(p => p.Value.seconds > 0).OrderByDescending(p => p.Value.deepest).Take(12).Select(p => p.Key + " " + (p.Value.deepest * 100).ToString("0") + " cm deep, " + p.Value.seconds.ToString("0.0") + " s in all, " + p.Value.longest.ToString("0.0") + " s at once, " + p.Value.where));
        }

        internal static void Frame()
        {
            var cart = Cart.Instance;
            if (!on || cart == null || Time.deltaTime <= 0) return;
            watched += Time.deltaTime;
            foreach (var g in Guard.All) Look(cart, g.name, g.Position, g.Doing);
            foreach (var s in Sentry.All) Look(cart, "sentry " + s.Title, s.Position, s.Down ? "down" : "");
            foreach (var t in Townsman.All) Look(cart, "townsman " + t.Title, t.Position, "");
            foreach (var g in Guard.Fallen) Look(cart, g.name + " (fallen)", g.Middle, "");
            foreach (var c in Creature.All) if (c.Lives && !c.OffGround) Look(cart, c.Kind + " " + c.GetInstanceID(), c.Position, c.State + " " + c.Trick);
        }

        static void Look(Cart cart, string name, Vector3 at, string doing)
        {
            if (Mathf.Abs(at.y - cart.transform.position.y) > 1.5f || Cart.Gap(at) > 3) return;
            if (!all.TryGetValue(name, out var one)) all[name] = one = new One();
            float deep = Walker.Flat(Cart.Outside(at, Body) - at).magnitude;
            if (deep < 0.02f) { one.now = 0; return; }
            one.seconds += Time.deltaTime;
            one.longest = Mathf.Max(one.longest, one.now += Time.deltaTime);
            if (deep <= one.deepest) return;
            one.deepest = deep;
            one.where = doing + " at " + cart.transform.InverseTransformPoint(at).ToString("0.0");
        }
    }
}
