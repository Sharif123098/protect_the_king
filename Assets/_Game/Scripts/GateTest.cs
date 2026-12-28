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
                    var words = "gate wide " + CastleGate.Wide.ToString("0.00") + (CastleGate.Shut ? " shut" : CastleGate.Half ? " half open" : " open") + (CastleGate.LeafOpen(0) ? " left" : "") + (CastleGate.LeafOpen(1) ? " right" : "") + ", open for " + Gatehouse.OpenFor.ToString("0") + ", tower " + Tower.Up + " busy " + Tower.Busy + " front " + Tower.AtFront + ", visitor " + comes + ", trust " + GateParley.Trust + ", choice " + Choice.Open + ", fog " + RenderSettings.fogDensity.ToString("0.0000") + ", me " + From(player.position).ToString("0.0");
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
                case "world": Put(new Vector3(F(1), F(2) + 1.1f, F(3)), 0, F(5)); player.rotation = Quaternion.Euler(0, F(4), 0); return "in the world at " + player.position.ToString("0.0"); // gate world,x,y,z,yaw,pitch: anywhere, as on a map
                case "what": // gate what: what stands before the eyes, high and low
                {
                    string seen = "";
                    for (int i = 0; i < 5; i++) if (Physics.Raycast(player.position + Vector3.up * (0.7f - 0.35f * i), player.forward, out var hit, 9)) seen += "\n    " + (0.7f - 0.35f * i).ToString("0.00") + " " + hit.collider.name + " of " + (hit.collider.transform.parent != null ? hit.collider.transform.parent.name : "-") + " after " + hit.distance.ToString("0.0") + (hit.collider is MeshCollider body && body.sharedMesh != null ? ", mesh " + body.sharedMesh.name + " top " + body.sharedMesh.bounds.max.y.ToString("0.0") : "") + ", at " + hit.collider.transform.position.ToString("0.0");
                    return "I am at " + player.position.ToString("0.0") + seen;
                }
                case "up": Tower.Instance.PutUp(F(1), F(2), F(3)); Look(0, F(3), part.Length > 4 ? F(4) : 0); return "up at " + From(player.position).ToString("0.0");
                case "feast": return Revels.Instance.Hold((int)F(1), (int)F(2)); // gate feast,site,quiet site
                case "above": return RoundWatch.Instance.Tell();
                case "revel": return Revels.Instance.Tell();
                case "beside": case "calm": // gate beside,x,z,yaw,pitch: at the feast (calm: at the quiet place), z towards the stage
                {
                    bool calm = part[0] == "calm";
                    Vector3 spot = Revels.Instance.From(F(1), 0, F(2), calm);
                    if (Terrain.activeTerrain != null) spot.y = Terrain.activeTerrain.SampleHeight(spot) + Terrain.activeTerrain.transform.position.y;
                    Put(spot + Vector3.up * 1.1f, Revels.Instance.Turn(calm) - Quaternion.LookRotation(CastleGate.Inward).eulerAngles.y + F(3), part.Length > 4 ? F(4) : 0);
                    return "beside at " + player.position.ToString("0.0");
                }
                case "seen": // gate seen,x,y,wide: what is drawn at a place of the picture (0 to 1, from below), without the great things
                {
                    var view = Camera.main;
                    string found = "";
                    foreach (var one in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
                    {
                        var ray = view.ViewportPointToRay(new Vector3(F(1), F(2), 0)); if (!one.bounds.IntersectRay(ray, out float far) || far > F(3)) continue;
                        if (one.enabled && one.isVisible) found += one.name + " in " + (one.transform.parent != null ? one.transform.parent.name + " of " + one.transform.root.name : "-") + " " + far.ToString("0.0") + " m, size " + one.bounds.size.ToString("0.0") + "; ";
                    }
                    return found;
                }
                case "hide": // gate hide,name: nothing below it is drawn any more
                {
                    var one = GameObject.Find(part[1].Replace('_', ' '));
                    if (one == null) return "no " + part[1];
                    var all = one.GetComponentsInChildren<Renderer>();
                    foreach (var skin in all) skin.enabled = false;
                    return "hidden " + all.Length;
                }
                case "ward": // gate ward,x,z,yaw,pitch: on the ground, metres across and into the castle from the gate
                {
                    Vector3 spot = CastleGate.Instance.transform.position + CastleGate.Inward * F(2) + Right * F(1);
                    if (Terrain.activeTerrain != null) spot.y = Terrain.activeTerrain.SampleHeight(spot) + Terrain.activeTerrain.transform.position.y;
                    Put(spot + Vector3.up * 1.1f, F(3), part.Length > 4 ? F(4) : 0);
                    return "in the ward at " + player.position.ToString("0.0");
                }
                case "round": Put(Tower.Instance.transform.TransformPoint(F(1), F(2) + 1.1f, F(3)), F(4), part.Length > 5 ? F(5) : 0); return "round at " + From(player.position).ToString("0.0"); // gate round,x,height,z,yaw,pitch
                case "house": return HouseLife.Instance == null ? "no houses" : HouseLife.Instance.Test(part, (at, yaw, pitch) => { Put(at, yaw, pitch); player.rotation = Quaternion.Euler(0, yaw, 0); }); // see HouseLife.Test; yaw as on a map
                case "look": Look(0, F(1), F(2)); return "looks";
                case "climb": Tower.Instance.TestClimb(int.Parse(part[1])); return "climbs";
                case "see": return Tower.Instance.Show(part[1]);
                case "aim": return Tower.Instance.TestAim(part.Length > 1 ? part[1] : "");
                case "come": return "comes: " + (comes == Comes.Nobody && Come(now, part.Length > 1));
                case "talk": if (near == null) return "nobody near"; string who = near.Title; Talk(near, now); return "talks to " + who + ", choice " + Choice.Open;
                case "ask": if (comes != Comes.Waits) return "nobody waits"; AskGuest(); return "asked " + guest.name;
                case "pick": if (!Choice.Open) return "no choice is open"; Choice.Choose(int.Parse(part[1])); return "picked";
                case "open": Gatehouse.SetOpen(part[1] == "1"); return "wants " + part[1];
                case "leaf": Gatehouse.SetLeaf(int.Parse(part[1]), part[2] == "1"); return "leaf " + part[1] + " wants " + part[2]; // gate leaf,0,1: the left one opens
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
