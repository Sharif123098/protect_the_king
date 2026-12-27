using System.Linq;
using System.Text;
using UnityEngine;

namespace ProtectTheKing
{
    /// Only for test plays: puts the commander before somebody, begins a raid or a job, and tells what everybody does.
    public sealed partial class CastleLife
    {
        public string Test(string what)
        {
            var part = what.Split(',');
            string with = part.Length > 1 ? part[1] : "";
            switch (part[0])
            {
                case "raid": return "raid: " + StartRaid(with);
                case "over": EndRaid(false); return "the raid is over";
                case "job": // job,Hen: that one is asked for next, and he stands before who asks
                    if (chore != null) DropChore();
                    offers.Clear();
                    var wanted = (Job)System.Enum.Parse(typeof(Job), with);
                    foreach (string name in Asked(wanted).Item1) { var one = Townsman.Find(name); if (one != null && one.InCastle) { Put(one.Position, one.transform.forward, 2.2f); break; } }
                    bag.Insert(0, wanted);
                    Invent(Time.time);
                    if (offers.Count == 0) return "nobody for " + with;
                    Put(offers[0].who.Position, offers[0].who.transform.forward, 2.2f);
                    return offers[0].who.Title + " asks for " + with;
                case "works": // works,Hen: he does that job by himself, for as long as it takes
                    works = true; workAt = Time.time + 1.2f; workSince = Time.time; return Test("job," + with);
                case "jobs": return "step '" + step + "', helped " + helped + " (" + (mine != null ? (Time.time - workSince).ToString("0") + " s so far" : lasted.ToString("0") + " s") + "), job " + (mine != null ? mine.job.ToString() : "none") + ", offers " + string.Join(" ", offers.Select(o => o.job + ":" + o.who.Title)) + ", aim";
                case "at": return At(with, part.Length > 2 ? float.Parse(part[2], System.Globalization.CultureInfo.InvariantCulture) : 4);
                case "say":
                    var words = new StringBuilder("raided " + Raided + (Raided ? " " + sort + " left " + raiders.Count(r => r.Raids) + " gate " + CastleGate.Whole.ToString("0.00") + (CastleGate.Broken ? " broken" : "") : "") + ", cart ready " + Cart.Instance.Ready + ", king " + King.Instance.Doing + " at " + King.Instance.Position.ToString("0") + ", people " + Town.Present.Count + ", sentries " + Sentry.All.Count + ", fighting " + Sentry.All.Count(s => s.Fights) + ", men:");
                    foreach (var g in Guard.All) words.Append("\n      ").Append(g.name).Append(" ").Append(g.Duty).Append(": ").Append(g.Leisure).Append(", ").Append(g.Doing).Append(g.InPlace ? " in place" : "").Append(", ").Append(Walker.Flat(g.Position - Cart.Instance.transform.position).magnitude.ToString("0")).Append(" m");
                    return words.ToString();
                default: return "?";
            }
        }

        bool works;
        string step;
        Vector3 aimed;
        float workAt, workSince, lasted;

        /// Every few seconds to where the job sends him, and the button held.
        void Work(float now)
        {
            if (mine != null) lasted = now - workSince;
            if (now < workAt) return;
            bool quick = mine != null && (mine.job == Job.Wood || mine.job == Job.Recruits);
            workAt = now + (quick ? 1.5f : 3.4f);
            if (mine != null)
            {
                if (mine.job == Job.Tale) return; // he stands with the child
                Put(aimed, Walker.Flat(player.position - aimed) + Vector3.forward * 0.01f, mine.job == Job.Horse || mine.job == Job.Child || mine.job == Job.Hen || mine.job == Job.Letter ? 1.4f : mine.job == Job.Recruits ? 1.7f : 0.6f);
                if (mine.job == Job.Recruits) { Controls.Hold(Act.Strike, 0.2f); return; }
            }
            else if (offers.Count > 0) Put(offers[0].who.Position, offers[0].who.transform.forward, 2);
            Controls.Hold(Act.Use, quick ? 0.5f : 3);
        }

        string At(string who, float far)
        {
            Vector3 place, way;
            var spots = CastleSpots.Instance;
            var folk = Townsman.Find(who.Replace('_', ' '));
            if (who == "king") { place = King.Instance.Position; way = King.Instance.transform.forward; }
            else if (who == "gate") { place = CastleGate.Place; way = CastleGate.Inward; }
            else if (who == "cart") { place = Cart.Instance.transform.position; way = Quaternion.Euler(0, 40, 0) * Cart.Instance.transform.forward; }
            else if (who == "sentry") { var one = Sentry.All.OrderBy(s => (s.Position - player.position).sqrMagnitude).FirstOrDefault(); if (one == null) return "none"; place = one.Position; way = one.transform.forward; }
            else if (who == "round") { var one = Sentry.All.FirstOrDefault(s => s.Rounds); if (one == null) return "none"; place = one.Position; way = one.transform.forward; }
            else if (who == "raider") { var one = raiders.FirstOrDefault(r => r.Raids); if (one == null) return "none"; place = one.Position; way = one.transform.forward; }
            else if (System.Enum.TryParse(who, out Ease ease)) { var one = Guard.All.FirstOrDefault(g => g.DoesNow(ease.ToString())); if (one == null) return "nobody does that"; place = one.Position; way = Quaternion.Euler(0, 35, 0) * one.transform.forward; }
            else if (System.Enum.TryParse(who, out Nook nook)) { int i = spots.Nearest(nook, player.position); if (i < 0) return "no such place"; place = spots[i].look; way = -spots.Way(i); }
            else if (folk != null) { place = folk.Position; way = folk.transform.forward; }
            else return "who is " + who + "?";
            Put(place, way, far);
            return "before " + who;
        }

        enum Ease { None, Fire_, Seat_, Spar_, Dummy_, Grind_, Walk_, Watch_, Horse_, Doze_, Chat_ }

        void Put(Vector3 place, Vector3 way, float far)
        {
            Vector3 stand = place;
            bool found = false;
            for (int i = 0; i < 12; i++)
            {
                stand = place + Quaternion.Euler(0, (i + 1) / 2 * (i % 2 * 2 - 1) * 30, 0) * Walker.Flat(way).normalized * far;
                if (Creature.OnGround(stand, 1, out stand) && !Physics.Linecast(stand + Vector3.up * 1.6f, place + Vector3.up * 1.6f, ~0, QueryTriggerInteraction.Ignore)) { found = true; break; }
            }
            for (int i = 0; !found && i < 24; i++) found = Creature.OnGround(place + Quaternion.Euler(0, i * 30, 0) * Walker.Flat(way).normalized * (far - (i / 12) * 2), 1.5f, out stand);
            if (!found) return;
            var body = player.GetComponent<CharacterController>();
            body.enabled = false;
            player.SetPositionAndRotation(stand + Vector3.up * 1.1f, Quaternion.LookRotation(Walker.Flat(place - stand)));
            body.enabled = true;
        }
    }
}
