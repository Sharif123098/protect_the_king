using UnityEngine;

namespace ProtectTheKing
{
    /// Work that several guards do together, and with their hands in the right places.
    public sealed partial class Guard
    {
        float heavedAt = -9;
        float calledAt, barredUntil; // when he was called to the carriage; until when somebody else is taken, because he found no way
        bool atWood; // he stands at his place and has hold of it

        /// His hands are on the carriage: nobody pushes him about.
        bool AtWork => atWood && Time.time < heavedAt + 0.6f || jobHeld && Time.time < jobUntil;
        /// Torches, banners and bows stay where they are needed: those men have one hand at most.
        bool TwoHands => duty != Duty.Torch && duty != Duty.Banner && duty != Duty.Monk && duty != Duty.Archer && duty != Duty.Scout && duty != Duty.Alchemist && duty != Duty.Drummer;
        /// He has been on his way for too long: another one shall come.
        internal bool Lost { get { if (atWood || Time.time < calledAt + 5.5f) return false; barredUntil = Time.time + 12; return true; } }
        internal bool CanHeave => !down && !rides && opponent == null && Life.Standing && gameObject.activeInHierarchy && patient == null && bears == null && leansOn == null && Order == Order.ProtectKing;

        /// The one who is best placed to help at the carriage, strong men first; null: nobody.
        internal static Guard ForHeaving(Cart cart, Vector3 stand)
        {
            Guard best = null;
            float least = 45;
            foreach (var g in All)
            {
                if (!g.CanHeave || Time.time < g.barredUntil || cart.PlaceOf(g) >= 0) continue;
                float d = (g.Position - stand).magnitude + (g.duty == Duty.Axeman ? -14 : g.TwoHands ? 0 : g.duty == Duty.Torch || g.duty == Duty.Banner ? 60 : 24);
                if (d < least) { least = d; best = g; }
            }
            if (best != null) best.calledAt = Time.time;
            return best;
        }

        /// Every beat while he belongs to those who push: he goes to his place.
        void Heave(Cart cart)
        {
            int place = cart.PlaceOf(this);
            if (place < 0) return;
            Say("Pushing the carriage");
            heavedAt = Time.time;
            if (atWood) return;
            Vector3 stand = cart.StandAt(place, out var way), off = Walker.Flat(stand - Position);
            float away = off.magnitude;
            if (away > 0.55f && !(There && away < 1.1f)) { Go(stand, Mathf.Clamp(1.3f + away * 0.7f, 1.6f, Jog), 0.2f); return; }
            walker.Stop();
            walker.Face(way);
            if (Vector3.Dot(transform.forward, way) < 0.9f) return;
            atWood = true;
            Firm(true);
        }

        /// Nobody pushes him from his place, and small steps do not turn him.
        void Firm(bool on) { walker.Strafes = on; walker.Yield(!on); }

        /// Every frame from the carriage. True while he pushes.
        internal bool Heaves(Cart cart, int place, float dt)
        {
            if (!atWood) return false;
            if (Time.time > heavedAt + 0.6f) { LetGo(); return false; }
            Vector3 stand = cart.StandAt(place, out var way), off = Walker.Flat(stand - Position);
            if (off.sqrMagnitude > 2.5f) { LetGo(); return false; }
            walker.Drift(Vector3.zero);
            walker.Strafes = true; // Think takes it back
            if (off.sqrMagnitude > 0.0004f) walker.Nudge(Vector3.ClampMagnitude(off * 5, 0.9f) * dt);
            walker.Face(way);
            if (figure == null || off.sqrMagnitude > 0.03f || Vector3.Dot(transform.forward, way) < 0.85f) return false;
            var kind = cart.WorkAt(place, out var left, out var right);
            figure.Work(kind, cart.Hull, left, right, 0.75f + 0.25f * Mathf.Clamp01(cart.Freed) + (number % 3 - 1) * 0.08f, cart.HeaveBeat + (number * 7 % 5 - 2) * 0.012f); // nobody is quite in time
            return figure.Gripped > 0.5f;
        }

        /// For test plays.
        internal string TellWork(Vector3 stand) => number + (atWood ? " holds" : " comes") + " " + Walker.Flat(stand - Position).magnitude.ToString("0.00") + " m off, turned " + Vector3.Angle(transform.forward, Cart.Instance.WayAt(this)).ToString("0") + ", grip " + (figure != null ? figure.Gripped.ToString("0.00") : "-");

        internal void LetGo()
        {
            if (jobTool != Held.None && figure != null) figure.Hold(Held.None);
            jobTool = Held.None;
            jobHeld = false;
            jobUntil = 0;
            if (!atWood && (figure == null || figure.Labour == Labour.None)) return;
            if (atWood) Firm(false);
            atWood = false;
            if (figure != null) figure.Rest();
            resting = false;
        }

        // ---- Any other piece of work beside the road or in the castle

        Labour job;
        Held jobTool;
        Vector3 jobStand, jobWay, jobLeft, jobRight;
        float jobUntil;
        bool jobHeld;

        /// Calls the man who is best placed to do something with his hands: at the place, looking along way, for so many seconds. spread: from the middle to his right hand.
        /// Null if nobody is free. It ends by itself, with LetGo, or when an enemy comes.
        internal static Guard Hire(Labour kind, Vector3 at, Vector3 way, Vector3 spread, float seconds, Held tool = Held.None, float within = 30)
        {
            Guard best = null;
            float least = within;
            way = Walker.Flat(way).normalized;
            Vector3 stand = at - way * Figure.Room(kind);
            foreach (var g in All)
            {
                if (!g.CanHeave || Time.time < g.jobUntil || Cart.Instance != null && Cart.Instance.PlaceOf(g) >= 0) continue;
                float d = (g.Position - stand).magnitude + (g.duty == Duty.Axeman ? kind == Labour.Chop ? -20 : 0 : g.TwoHands ? 4 : 50);
                if (d < least) { least = d; best = g; }
            }
            if (best == null) return null;
            best.job = kind; best.jobStand = stand; best.jobWay = way; best.jobLeft = at - spread; best.jobRight = at + spread;
            best.jobUntil = Time.time + seconds;
            best.jobTool = kind == Labour.Chop && best.duty == Duty.Axeman ? Held.None : tool;
            best.jobHeld = false;
            return best;
        }

        /// Every beat, before his usual duty. True while he works.
        bool AtJob()
        {
            if (jobUntil <= 0) return false;
            if (Time.time > jobUntil || Alarmed || opponent != null) { LetGo(); return false; }
            Say("Working");
            Vector3 off = Walker.Flat(jobStand - Position);
            float away = off.magnitude;
            if (away > (jobHeld ? 0.7f : 0.3f) && !(There && away < 0.9f)) { if (jobHeld) figure.Rest(); jobHeld = false; Go(jobStand, Mathf.Clamp(0.9f + away * 0.6f, 1, Jog), 0.15f); return true; }
            walker.Stop();
            walker.Drift(Vector3.zero);
            walker.Strafes = true;
            walker.Face(jobWay);
            if (jobHeld || figure == null || Vector3.Dot(transform.forward, jobWay) < 0.85f) return true;
            jobHeld = true;
            if (jobTool != Held.None) figure.Hold(jobTool);
            figure.Work(job, jobLeft, jobRight, 0.8f);
            return true;
        }

        /// Kneels beside a fallen man and binds his chest.
        void TendWith(Guard hurt)
        {
            if (figure == null) return;
            Vector3 along = hurt.transform.forward * 0.05f, at = hurt.Middle + Vector3.up * 0.27f, side = Vector3.Dot(transform.right, along) > 0 ? along : -along;
            figure.Work(Labour.Bandage, at - side, at + side, 0.5f);
        }

        /// Winds linen around the commander's arm. on: false when it is over.
        static void BindArm(Guard g, bool on)
        {
            if (g.figure == null) return;
            if (!on) { if (g.figure.Labour == Labour.Bandage) g.figure.Rest(); return; }
            Vector3 to = Walker.Flat(g.Position - player.position).normalized, at = player.position + Vector3.up * 0.12f + to * 0.3f + player.right * -0.1f;
            Vector3 step = Walker.Flat(player.position + to * 0.78f - g.Position);
            if (step.sqrMagnitude > 0.01f) g.walker.Nudge(Vector3.ClampMagnitude(step * 3, 0.8f) * Time.deltaTime);
            g.walker.Face(-to);
            g.figure.Work(Labour.Bandage, at, at, 0.4f);
        }
    }
}
