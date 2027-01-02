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
                case "folk": return FolkTest(part); // see TownTest.cs
                case "forsaken": foreach (var g in Guard.All.ToArray()) g.enabled = false; foreach (var s in garrison) if (s != null) s.enabled = false; bold = with == "bold"; return "nobody defends the king"; // what comes gets through to him
                case "over": EndRaid(false); return "the raid is over";
                case "job": // job,Hen: that one is asked for next, and he stands before who asks
                    if (chore != null) DropChore();
                    offers.Clear();
                    var wanted = (Job)System.Enum.Parse(typeof(Job), with);
                    foreach (string name in Asked(wanted).Item1) { var one = Townsman.Find(name); if (one != null && Belongs(one)) { Put(one.Position, one.transform.forward, 2.2f); break; } }
                    bag.Insert(0, wanted);
                    Invent(Time.time);
                    if (offers.Count == 0) return "nobody for " + with;
                    Put(offers[0].who.Position, offers[0].who.transform.forward, 2.2f);
                    return offers[0].who.Title + " asks for " + with;
                case "works": // works,Hen: he does that job by himself, for as long as it takes
                    works = true; workAt = Time.time + 1.2f; workSince = Time.time; return Test("job," + with);
                case "give": // give,Cook: he stands before him with a bucket, and hands it over when it is said again
                    var cook = Townsman.Find(with);
                    if (cook == null) return "no " + with;
                    if (Burden.Now != null) { Burden.Give(cook.Figure, Held.Bucket); return "gives"; }
                    Put(cook.Position, cook.transform.forward, 1.5f);
                    Burden.Take(Cargo.Bucket);
                    return "stands there";
                case "water": return Townsman.TestWater();
                case "load": Burden.Take((Cargo)System.Enum.Parse(typeof(Cargo), with)); if (Burden.Now != null && part.Length > 2) Burden.Now.Lift = part[2] == "up" ? 1 : 0; return "carries " + with;
                case "join": // the king goes there and the commander beside him, who joins in when `works` is set
                    if (chore != null) DropChore();
                    offers.Clear();
                    works = true; workAt = Time.time + 1; workSince = Time.time;
                    return King.Instance.TestDeed(with, part.Length > 2 ? part[2] : "") + ", joins";
                case "tale": return drama.StartTale(with, part.Length > 2 ? part[2] : ""); // tale,Thief,1: that story, in that way
                case "act": drama.acting = with != "off"; drama.pretends = int.TryParse(with, out int card) ? card : 0; return "acts by himself, card " + drama.pretends; // act,2: he does what the story wants, and picks the third card
                case "echo": return drama.TestEcho(with); // echo,bread: what comes of it later
                case "tales": return drama.Tells;
                case "order": return drama.Order(int.Parse(with)); // order,40: what would be told next, only written down
                case "omen": if (!System.Enum.TryParse(with, out RaidSort sign)) return "no such raid"; Portend(sign); return "signs of " + sign + ", here in " + (comesAt - Time.time).ToString("0") + " s"; // omen,Diggers: from the first bark on
                case "trick": trick = (Trick)System.Enum.Parse(typeof(Trick), with); return "trick " + trick;
                case "jobs": return "step '" + step + "', helped " + helped + " (" + (mine != null ? (Time.time - workSince).ToString("0") + " s so far" : lasted.ToString("0") + " s") + "), job " + (mine != null ? mine.job.ToString() : joined ? "with the king" : "none") + (Lingers ? " at " + (here != null ? here.Goal.ToString() : "no place") : "") + ", king " + King.Instance.Doing + ", skill " + skill.ToString("0.00") + ", offers " + string.Join(" ", offers.Select(o => o.job + ":" + o.who.Title)) + ", aim";
                case "at": return At(with, part.Length > 2 ? float.Parse(part[2], System.Globalization.CultureInfo.InvariantCulture) : 4);
                case "say":
                    var words = new StringBuilder("raided " + Raided + (Raided ? " " + sort + " left " + raiders.Count(r => r.Raids) + " way " + wayIn + " trick " + trick + (sneakAt > 0 ? digUntil > 0 ? " digging" : " sly" : "") + " near king " + (raiders.Any(r => r.Raids) ? raiders.Where(r => r.Raids).Min(r => Walker.Flat(r.Position - King.Instance.Position).magnitude).ToString("0") : "-") + " bold " + bold + " gate " + CastleGate.Whole.ToString("0.00") + (CastleGate.Broken ? " broken" : "") : "") + ", cart ready " + Cart.Instance.Ready + ", king " + (King.Instance.GetComponent<Life>().Share * 100).ToString("0") + "% " + King.Instance.Doing + " at " + King.Instance.Position.ToString("0") + ", people " + Town.Present.Count + ", sentries " + Sentry.All.Count + ", fighting " + Sentry.All.Count(s => s.Fights) + ", men:");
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
            if (mine != null || joined) lasted = now - workSince;
            if (now < workAt) return;
            bool quick = mine != null && (mine.job == Job.Wood || mine.job == Job.Recruits);
            workAt = now + (quick ? 1.5f : 3.4f);
            if (joined) { if (Walker.Flat(player.position - aimed).sqrMagnitude > 4) Seat(King.Instance.AsidePlace, King.Instance.WorksOn); return; }
            if (chore == null && King.Instance.Busy != Activity.None && offers.Count == 0) { Seat(King.Instance.AsidePlace, King.Instance.WorksOn); return; }
            if (mine != null && mine.job >= Job.Bell)
            {
                Vector3 off = Walker.Flat(player.position - aimed);
                if (mine.job == Job.Dress) { if (off.sqrMagnitude > 4) Put(aimed, Walker.Flat(player.position - aimed) + Vector3.forward * 0.01f, 1.3f); }
                else if (off.sqrMagnitude > 1.2f) Seat(aimed, Near_(aimed));
                workAt = now + 1.1f;
                return;
            }
            if (mine != null)
            {
                if (mine.job == Job.Tale) return; // he stands with the child
                Put(aimed, Walker.Flat(player.position - aimed) + Vector3.forward * 0.01f, mine.job == Job.Horse || mine.job == Job.Child || mine.job == Job.Hen || mine.job == Job.Letter ? 1.4f : mine.job == Job.Recruits ? 1.7f : 0.6f);
                if (mine.job == Job.Recruits) { Controls.Hold(Act.Strike, 0.2f); return; }
            }
            else if (offers.Count > 0) Put(offers[0].who.Position, offers[0].who.transform.forward, 2);
            if (away && mine == null && offers.Count == 0) return; // else he would ride home
            Controls.Hold(Act.Use, quick ? 0.5f : 3);
        }

        /// What one looks at from a place: the thing of that activity.
        Vector3 Near_(Vector3 at) { Vector3 best = at + player.forward; float least = 1; for (int i = 0; here != null && i < here.Count; i++) { float d = Walker.Flat(here[i].at - at).sqrMagnitude; if (d < least) { least = d; best = here[i].look; } else if (Walker.Flat(here[i].aside - at).sqrMagnitude < 0.2f) return here[i].look; } return best; }

        /// Exactly there, with the eyes on something.
        void Seat(Vector3 at, Vector3 look)
        {
            if (!Creature.OnGround(at, 1.2f, out var stand)) stand = at;
            Vector3 way = Walker.Flat(look - stand);
            if (way.sqrMagnitude < 0.01f) way = player.forward;
            var body = player.GetComponent<CharacterController>();
            body.enabled = false;
            player.SetPositionAndRotation(stand + Vector3.up * 1.1f, Quaternion.LookRotation(way));
            body.enabled = true;
            typeof(PlayerMovement).GetField("look", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)?.SetValue(player.GetComponent<PlayerMovement>(), Mathf.Clamp(Mathf.Atan2(stand.y + 1.7f - look.y, way.magnitude) * Mathf.Rad2Deg * 0.7f, -30, 40)); // he looks at it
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
            else if (who == "hole") { place = hole; way = Vector3.forward; }
            else if (who == "raider") { var one = raiders.FirstOrDefault(r => r.Raids); if (one == null) return "none"; place = one.Position; way = one.transform.forward; }
            else if (System.Enum.TryParse(who, out Ease ease)) { var one = Guard.All.FirstOrDefault(g => g.DoesNow(ease.ToString())); if (one == null) return "nobody does that"; place = one.Position; way = Quaternion.Euler(0, 35, 0) * one.transform.forward; }
            else if (System.Enum.TryParse(who, out Nook nook)) { int i = spots.Nearest(nook, player.position); if (i < 0) return "no such place"; place = spots[i].look; way = -spots.Way(i); }
            else if (folk != null) { place = folk.Position; way = folk.transform.forward; }
            else return "who is " + who + "?";
            Put(place, way, far);
            return "before " + who;
        }

        enum Ease { None, Fire_, Seat_, Spar_, Dummy_, Grind_, Walk_, Watch_, Horse_, Doze_, Chat_ }

        internal void Put(Vector3 place, Vector3 way, float far)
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
