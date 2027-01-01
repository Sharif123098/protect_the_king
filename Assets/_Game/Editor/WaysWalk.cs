using System.Collections.Generic;
using UnityEngine;

namespace ProtectTheKing.EditorTools
{
    /// Sends the commander somewhere by the arrow alone: he always walks where it points just now, as a player would. Tells how he got on.
    static class WaysWalk
    {
        static readonly Queue<string> still = new Queue<string>();
        static string to;
        static float began, stuckAt, looksAt, far;
        static Vector3 was, aim, from;

        /// Names with a comma between them: one after the other.
        public static void Begin(string with) { still.Clear(); foreach (var name in with.Split(',')) still.Enqueue(name); to = null; }

        static string Next()
        {
            PlayerMovement.TestPush = Vector2.zero; to = null;
            return null;
        }

        public static string Frame()
        {
            if (to == null)
            {
                if (still.Count == 0 || !CastleWays.Ready) return null;
                to = still.Dequeue();
                CastleWays.Test("wish," + to);
                if (CastleWays.Wished < 0) { string unknown = to; Next(); return "no such place: " + unknown; }
                began = stuckAt = Time.time; looksAt = 0; PlayerMovement.TestRun = true;
                was = from = Camera.main.transform.position;
                CastleWays.Toward(CastleWays.At(CastleWays.Wished), out far, out _);
            }
            var man = GameObject.FindWithTag("Player").transform;
            if (CastleWays.Wished < 0) { string there = "ARRIVED at " + to + " after " + (Time.time - began).ToString("0") + " s, way " + far.ToString("0") + " m, as the crow flies " + Walker.Flat(man.position - from).magnitude.ToString("0") + " m"; Next(); return there; }
            if (Time.time > looksAt) { looksAt = Time.time + 0.25f; aim = CastleWays.Toward(CastleWays.At(CastleWays.Wished), out _, out _); } // as often as the screen asks
            Vector3 way = Walker.Flat(aim - man.position);
            if (way.sqrMagnitude > 0.04f) man.rotation = Quaternion.RotateTowards(man.rotation, Quaternion.LookRotation(way), 260 * Time.deltaTime);
            PlayerMovement.TestPush = new Vector2(0, Vector3.Angle(man.forward, way) < 40 ? 1 : 0); // first he turns, then he goes
            if ((man.position - was).sqrMagnitude > 1) { was = man.position; stuckAt = Time.time; }
            if (Time.time > stuckAt + 5 || Time.time > began + 90) { string before = ""; for (int i = 0; i < 4; i++) if (Physics.SphereCast(man.position + Vector3.up * (0.5f - i * 0.4f), 0.2f, man.forward, out var hit, 2)) before += " " + hit.collider.name + " " + hit.distance.ToString("0.0");
                string lost = "STUCK on the way to " + to + " at " + man.position.ToString("0.0") + ", arrow to " + aim.ToString("0.0") + ", left " + Walker.Flat(CastleWays.At(CastleWays.Wished) - man.position).magnitude.ToString("0") + " m, before him" + before; CastleWays.Wish(-1); Next(); return lost; }
            return null;
        }
    }
}
