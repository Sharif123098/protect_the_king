using System.Collections.Generic;
using System.Linq;
using System.Text;
using Unity.AI.Navigation;
using UnityEngine;
using UnityEngine.AI;

namespace ProtectTheKing.EditorTools
{
    /// Looks at every place where somebody of castle, village and the ends of the roads may stand: does he stand in a wall, in a stall, in the air, or in somebody else?
    static class TownProbe
    {
        struct Stand { public string who; public Vector3 at; public int circle; public Object owner; public bool first, counter; }

        [BridgeCommand("townprobe")]
        static string All()
        {
            var surface = Object.FindAnyObjectByType<NavMeshSurface>();
            var loaded = NavMesh.AddNavMeshData(surface.navMeshData);
            Physics.SyncTransforms();
            try { return People() + Stalls(); } finally { loaded.Remove(); }
        }

        static string People()
        {
            var stands = new List<Stand>();
            foreach (var one in Object.FindObjectsByType<Townsman>(FindObjectsInactive.Include, FindObjectsSortMode.InstanceID))
                for (int i = 0; i < one.Places.Length; i++) stands.Add(new Stand { who = one.transform.parent.name + "/" + one.Title + (i > 0 ? " " + i : ""), at = one.Places[i], circle = one.Circle, owner = one, first = i == 0, counter = one.Planted });
            foreach (var one in Object.FindObjectsByType<Sentry>(FindObjectsInactive.Include, FindObjectsSortMode.InstanceID)) stands.Add(new Stand { who = one.name, at = one.transform.position, circle = -1, owner = one, first = true });
            foreach (var place in Object.FindObjectsByType<PlaceSpots>(FindObjectsInactive.Include, FindObjectsSortMode.InstanceID))
                for (int i = 0; i < place.Count; i++)
                {
                    var spot = place[i];
                    if (spot.deed == Activity.Rails || spot.deed == Activity.Gap) continue; // where the cart itself stands; and the end of the way of the stones
                    stands.Add(new Stand { who = place.name + " " + spot.deed, at = spot.at, circle = -1, owner = place, first = true });
                    if ((spot.aside - spot.at).sqrMagnitude > 0.1f) stands.Add(new Stand { who = place.name + " " + spot.deed + " aside", at = spot.aside, circle = -1, owner = place, first = true });
                }
            foreach (var spots in Object.FindObjectsByType<CastleSpots>(FindObjectsInactive.Include, FindObjectsSortMode.InstanceID))
                for (int i = 0; i < spots.Count; i++) if (spots[i].nook == Nook.King) { stands.Add(new Stand { who = "King " + spots[i].deed, at = spots[i].at, circle = -1, owner = spots, first = true }); if (spots[i].aside != Vector3.zero) stands.Add(new Stand { who = "King " + spots[i].deed + " aside", at = spots[i].aside, circle = -1, owner = spots, first = true }); }
            var words = new StringBuilder();
            int walls = 0, air = 0, close = 0;
            foreach (var s in stands)
            {
                foreach (var c in Physics.OverlapCapsule(s.at + Vector3.up * 0.5f, s.at + Vector3.up * 1.5f, 0.2f, ~0, QueryTriggerInteraction.Ignore))
                    if (!(c is CharacterController) && !(c is TerrainCollider)) { walls++; words.AppendLine("in " + c.name + ": " + s.who + " " + s.at.ToString("0.0")); break; }
                if (!s.counter && (!NavMesh.SamplePosition(s.at, out var hit, 0.6f, NavMesh.AllAreas) || (hit.position - s.at).magnitude > 0.35f)) { air++; words.AppendLine("off the ground: " + s.who + " " + s.at.ToString("0.0")); }
            }
            for (int i = 0; i < stands.Count; i++)
                for (int k = i + 1; k < stands.Count; k++)
                {
                    Stand a = stands[i], b = stands[k];
                    if (a.owner == b.owner && !(a.owner is PlaceSpots) || a.circle >= 0 && a.circle == b.circle) continue;
                    float far = Walker.Flat(a.at - b.at).magnitude;
                    if (far < (a.first && b.first ? 0.72f : 0.55f) && Mathf.Abs(a.at.y - b.at.y) < 1.6f) { close++; words.AppendLine("too close, " + far.ToString("0.00") + ": " + a.who + " and " + b.who); }
                }
            return stands.Count + " places of people: " + walls + " in walls, " + air + " off the ground, " + close + " too close\n" + words;
        }

        static string Stalls()
        {
            var words = new StringBuilder();
            foreach (var stall in Object.FindObjectsByType<Transform>(FindObjectsSortMode.InstanceID).Where(t => t.name.StartsWith("Village_Stall")))
            {
                words.Append(stall.name + " " + stall.position.ToString("0.0") + ":");
                foreach (float z in new[] { -0.75f, -0.35f, 0, 1.4f, 1.8f })
                {
                    Vector3 at = stall.TransformPoint(0, 0, z), foot = Physics.Raycast(at + Vector3.up * 0.9f, Vector3.down, out var ground, 3, ~0, QueryTriggerInteraction.Ignore) ? ground.point : at;
                    var hits = Physics.OverlapCapsule(foot + Vector3.up * 0.55f, foot + Vector3.up * 1.5f, 0.25f, ~0, QueryTriggerInteraction.Ignore);
                    words.Append(" z " + z + " mesh " + (NavMesh.SamplePosition(at, out var hit, 3, NavMesh.AllAreas) ? Walker.Flat(hit.position - at).magnitude.ToString("0.00") : "none") + (hits.Length > 0 ? " in " + hits[0].name : " free") + ";");
                }
                if (Physics.Raycast(stall.TransformPoint(0.47f, 2, 0.7f), Vector3.down, out var top, 3)) words.Append(" table " + (top.point.y - stall.position.y).ToString("0.00"));
                words.AppendLine();
            }
            return words.ToString();
        }
    }
}
