using System.Globalization;
using System.Reflection;
using UnityEngine;

namespace ProtectTheKing
{
    /// Words for tests by themselves: "gate tell", "gate at,x,z,yaw" and so on. The play itself does not use them.
    public sealed partial class GateLife
    {
        internal string Test(string with)
        {
            var part = with.Split(',');
            float F(int i) => float.Parse(part[i], CultureInfo.InvariantCulture);
            float now = Time.time;
            switch (part[0])
            {
                case "tell":
                    var words = "gate wide " + CastleGate.Wide.ToString("0.00") + (CastleGate.Shut ? " shut" : " open") + ", open for " + Gatehouse.OpenFor.ToString("0") + ", tower " + Tower.Up + " busy " + Tower.Busy + " front " + Tower.AtFront + ", visitor " + comes + ", trust " + GateParley.Trust + ", choice " + Choice.Open + ", fog " + RenderSettings.fogDensity.ToString("0.0000") + ", me " + From(player.position).ToString("0.0");
                    foreach (var one in Sentry.All) if (one.Outside || one.Keeper) words += "\n    " + one.Title + " " + From(one.Position).ToString("0.0") + (one.Borrowed ? " busy" : "") + (one.Down ? " down" : "");
                    foreach (var one in TowerMan.All) words += "\n    " + one.Title + " " + From(one.Position).ToString("0.0");
                    if (guestBody != null) words += "\n    " + guest.name + " " + From(guestBody.transform.position).ToString("0.0") + " honest " + honest;
                    return words;
                case "at": // gate at,x,z,yaw: on the ground
                {
                    Vector3 place = On(CastleGate.Place + CastleGate.Inward * (F(2) + 6.1f) + Right * F(1));
                    Put(place + Vector3.up * 1.1f, F(3), 0);
                    return "at " + From(player.position).ToString("0.0");
                }
                case "up": Tower.Instance.PutUp(F(1), F(2), F(3)); Look(0, F(3), part.Length > 4 ? F(4) : 0); return "up at " + From(player.position).ToString("0.0");
                case "look": Look(0, F(1), F(2)); return "looks";
                case "climb": Tower.Instance.TestClimb(int.Parse(part[1])); return "climbs";
                case "see": return Tower.Instance.Show(part[1]);
                case "aim": return Tower.Instance.TestAim(part.Length > 1 ? part[1] : "");
                case "come": return "comes: " + (comes == Comes.Nobody && Come(now, part.Length > 1));
                case "talk": if (near == null) return "nobody near"; string who = near.Title; Talk(near, now); return "talks to " + who + ", choice " + Choice.Open;
                case "ask": if (comes != Comes.Waits) return "nobody waits"; AskGuest(); return "asked " + guest.name;
                case "pick": if (!Choice.Open) return "no choice is open"; Choice.Choose(int.Parse(part[1])); return "picked";
                case "open": Gatehouse.SetOpen(part[1] == "1"); return "wants " + part[1];
                case "danger": Gatehouse.Approach(road[24], 4, F(1)); return "attackers are expected";
                default: return "unknown: " + with;
            }
        }

        internal void View(string with, Transform eye)
        {
            var part = with.Split(',');
            float F(int i) => float.Parse(part[i], CultureInfo.InvariantCulture);
            eye.SetPositionAndRotation(CastleGate.Place + CastleGate.Inward * (F(3) + 6.1f) + Right * F(1) + Vector3.up * F(2), Quaternion.LookRotation(CastleGate.Inward) * Quaternion.Euler(F(5), F(4), 0));
        }

        static Vector3 From(Vector3 place) => CastleGate.Instance == null ? place : new Vector3(Aside(place), place.y - CastleGate.Place.y, Side(place) - 6.1f);

        void Put(Vector3 place, float yaw, float pitch)
        {
            var body = player.GetComponent<CharacterController>();
            body.enabled = false;
            player.position = place;
            body.enabled = true;
            Look(0, yaw, pitch);
        }

        void Look(float _, float yaw, float pitch)
        {
            player.rotation = Quaternion.LookRotation(CastleGate.Inward) * Quaternion.Euler(0, yaw, 0);
            typeof(PlayerMovement).GetField("look", BindingFlags.NonPublic | BindingFlags.Instance)?.SetValue(player.GetComponent<PlayerMovement>(), pitch);
        }
    }

    public sealed partial class Tower
    {
        /// Turns the eye to the newest sight, or with a name to the sentry of that name.
        internal string TestAim(string name)
        {
            Vector3 at = Vector3.zero;
            if (name != "") { foreach (var one in Sentry.All) if (one.Title == name) at = one.Position + Vector3.up; }
            else if (sights.Count > 0) { var one = sights[sights.Count - 1]; at = one.place + Vector3.up * (one.kind == Seen.Owl ? 6 : 1.2f); }
            if (at == Vector3.zero) return "nothing to aim at";
            Vector3 way = at - eye.transform.position;
            player.rotation = Quaternion.LookRotation(Walker.Flat(way));
            typeof(PlayerMovement).GetField("look", BindingFlags.NonPublic | BindingFlags.Instance)?.SetValue(movement, Mathf.Atan2(-way.y, Walker.Flat(way).magnitude) * Mathf.Rad2Deg);
            return "aims at " + (name != "" ? name : sights[sights.Count - 1].kind.ToString()) + ", " + way.magnitude.ToString("0") + " m";
        }
    }
}
