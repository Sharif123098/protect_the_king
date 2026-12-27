using UnityEngine;

namespace ProtectTheKing
{
    /// Two men who walk as one: whoever has been bandaged leans on the one who helped him up, and they go a little way back together.
    public sealed partial class Guard
    {
        const float LeanTime = 13, Slowly = 0.95f, Shoulder = 0.47f; // seconds, metres per second, metres between the two

        Guard leansOn, bears; // on whom he leans; whom he holds
        float leanUntil;

        void LeanOn(Guard friend)
        {
            if (rides || friend.rides || friend.opponent != null || friend.figure == null || figure == null) return;
            leansOn = friend;
            friend.bears = this;
            leanUntil = Time.time + 2.3f + LeanTime;
            friend.EndErrand();
            friend.patient = null;
            walker.Strafes = false;
            friend.Firm(true);
            Firm(true);
        }

        void PartPair()
        {
            var other = leansOn != null ? leansOn : bears;
            foreach (var g in new[] { this, other })
            {
                if (g == null) continue;
                g.leansOn = g.bears = null;
                if (g.figure != null && (g.figure.Labour == Labour.Leaned || g.figure.Labour == Labour.Support)) g.figure.Rest();
                if (!g.down) { g.Firm(false); g.walker.Face(Vector3.zero); }
                g.resting = false;
            }
        }

        /// Every frame while two belong together. True: nothing else to do.
        bool Paired(float now)
        {
            var hurt = leansOn != null ? this : bears;
            var friend = leansOn != null ? leansOn : this;
            var king = King.Instance;
            bool ends = hurt == null || friend == null || hurt.down || friend.down || hurt.leansOn != friend || Alarmed || now > hurt.leanUntil || hurt.opponent != null || friend.opponent != null
                || hurt.Order != Order.ProtectKing || friend.Order != Order.ProtectKing || king == null || king.Velocity.sqrMagnitude > 1.7f && now > hurt.upAt + 1;
            if (!ends && now > hurt.upAt + 1.5f) { Vector3 left = Walker.Flat(hurt.Post - hurt.Position); ends = left.sqrMagnitude < 2.5f; }
            if (ends) { PartPair(); return false; }

            StayOut();
            float dt = Time.deltaTime;
            Transform one = hurt.transform, two = friend.transform;
            if (hurt == this)
            {
                Say("Leaning on a comrade");
                walker.Drift(Vector3.zero);
                if (now > upAt + 0.4f)
                {
                    Vector3 to = Cart.Outside(Post, 0.9f);
                    walker.Strafes = false;
                    walker.Face(Vector3.zero);
                    walker.GoTo(AroundCart(to), Slowly, 0.5f);
                }
                else walker.Stop();
                figure.Work(Labour.Leaned, two, new Vector3(-0.17f, 1.43f, 0.05f), new Vector3(0, 1.1f, 0.2f), 0.5f);
                return true;
            }
            Say("Helping");
            // He steps to the left side of him and stays there, whatever way he goes.
            Vector3 beside = one.position - one.right * Shoulder - one.forward * 0.03f, off = Walker.Flat(beside - Position);
            walker.Stop();
            walker.Drift(Vector3.zero);
            walker.Strafes = true;
            walker.Nudge(Vector3.ClampMagnitude(off * 7, off.magnitude > 0.5f ? 1.5f : 1.25f) * dt);
            bool up = now > hurt.upAt - 0.5f;
            walker.Face(up || off.sqrMagnitude < 0.09f ? one.forward : hurt.Middle - Position);
            Vector3 back = hurt.figure.Waist(new Vector3(0.06f, 0.1f, -0.15f)), wrist = hurt.figure.Hand(false);
            figure.Work(Labour.Support, up ? wrist : hurt.figure.Chest(new Vector3(-0.2f, 0.12f, 0.05f)), up ? back : hurt.figure.Chest(new Vector3(-0.12f, 0.02f, -0.12f)), 0.6f);
            return true;
        }

        /// He holds the ground where he is, looks to where the danger is, and does not run around the carriage.
        void KeepHere()
        {
            walker.Stop();
            Vector3 way = Walker.Flat(DangerPlace - Position);
            if (way.sqrMagnitude > 1) walker.Face(way);
            Say("Holding");
        }
    }
}
