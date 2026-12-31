using UnityEngine;

namespace ProtectTheKing
{
    /// Whom the commander ought to notice: what comes at him from where he does not look.
    public sealed partial class Creature
    {
        const float Aside = 38, Feared = 11; // degrees beside his view; metres
        float breathAt;

        /// The one outside his view that he has most to fear from, or null. strikes: its blow at him is on its way.
        public static Creature FromAside(Transform eye, out bool strikes)
        {
            strikes = false;
            Creature worst = null;
            float most = 0;
            Vector3 ahead = Walker.Flat(eye.forward);
            foreach (var one in All)
            {
                if (one.State != CreatureState.Attacking || one.Threat.Hidden || one.prey == null || one.prey.Who != Who.Commander) continue;
                Vector3 to = Walker.Flat(one.Position - eye.position);
                float far = to.magnitude;
                if (far > Feared || Vector3.Angle(ahead, to) < Aside) continue;
                bool blow = one.landsAt > 0 && far < one.Reach + 2.5f;
                float worth = Feared + 1 - far + (blow ? 20 : 0);
                if (worth <= most) continue;
                most = worth; worst = one; strikes = blow;
            }
            // One hears its breath before it is there.
            if (worst != null && !strikes && Time.time > worst.breathAt) { worst.breathAt = Time.time + Random.Range(3.5f, 6f); worst.Cry(calls, 1.2f); }
            return worst;
        }
    }
}
