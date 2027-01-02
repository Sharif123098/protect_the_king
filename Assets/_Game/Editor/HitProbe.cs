using System;
using System.Linq;
using UnityEngine;

namespace ProtectTheKing.EditorTools
{
    /// Strikes one part of an enemy, when it runs or when it stands, to see what it does then. Words: hit LegR,run  hit Belly,stand  hit Head (whoever is nearest); then shot struck.
    static class HitProbe
    {
        static Creature last;
        static string waits;
        static float until;
        internal static Vector3 Place => last != null ? last.GetComponent<CreatureBody>().Middle : Vector3.zero;
        internal static Vector3 Side { get; private set; }

        internal static string Do(string with) { waits = with; until = Time.time + 6; return Try() ?? "waits for one"; }
        internal static void Frame(Action<string> tell)
        {
            if (waits == null) return;
            var done = Time.time > until ? "nobody to hit for " + waits : Try();
            if (done != null) { waits = null; tell(done); }
        }

        static string Try()
        {
            var parts = waits.Split(',');
            var part = (BodyPart)Enum.Parse(typeof(BodyPart), parts[0]);
            bool run = parts.Length > 1 && parts[1] == "run", stand = parts.Length > 1 && parts[1] == "stand";
            Vector3 eye = Camera.main.transform.position;
            var one = Creature.All.Where(c => c.Lives && !c.OffGround && c.Kind == Kind.Thief && c.State == CreatureState.Attacking && !c.GetComponent<CreatureBody>().Falls && (c.Position - eye).magnitude < 28)
                .Where(c => { float v = c.GetComponent<Walker>().Velocity.magnitude; return run ? v > 2.4f : !stand || v < 0.7f; }).OrderBy(c => (c.Position - eye).sqrMagnitude).FirstOrDefault();
            if (one == null) return null;
            last = one;
            waits = null;
            Vector3 speed = one.GetComponent<Walker>().Velocity, way = run ? -Walker.Flat(speed).normalized : -one.transform.forward;
            Side = Vector3.Cross(Vector3.up, way);
            one.Threat.TakeHit(one.Threat.Health * 0.4f, one.GetComponent<CreatureBody>().Spot(part) - way * 0.25f, way, Weapon.Bow, true);
            return "hit " + part + " at " + speed.magnitude.ToString("0.0") + " m/s, falls " + one.GetComponent<CreatureBody>().Falls;
        }
    }
}
