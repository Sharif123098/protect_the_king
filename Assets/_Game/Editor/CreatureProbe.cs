using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Reflection;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace ProtectTheKing.EditorTools
{
    /// For the play tests: walks up to lairs, strikes creatures, and measures how they come.
    static class CreatureProbe
    {
        sealed class Track { public float met, reached, top, from, hunted; public Vector3 was; public bool out_; public string end; }
        static readonly Dictionary<Creature, Track> tracks = new Dictionary<Creature, Track>();
        static readonly StringBuilder done = new StringBuilder();
        static float lastTime;
        static int looks, inBeast, inMan, inCart; // how often one of them stood in somebody
        static string F(float v) => v.ToString("0.0", CultureInfo.InvariantCulture);
        static Transform Player => GameObject.FindWithTag("Player").transform;

        public static string Do(string with)
        {
            var part = with.Split(',');
            float number = part.Length > 1 && float.TryParse(part[1], NumberStyles.Float, CultureInfo.InvariantCulture, out var n) ? n : 0;
            switch (part[0])
            {
                case "list": return "lairs:\n" + string.Join("\n", Ambushes.Instance.Lairs.Select(l => "   at " + l.At + " off " + F(l.Off) + " " + l.Sort + " x" + l.Size + " " + l.Temper + " " + l.Scene + (l.Found ? " found" : "") + (l.Roused ? " roused" : "") + (l.Cleared ? " cleared" : "") + (l.Passed ? " passed" : "") + " left " + l.Left));
                case "near": return "around: " + string.Join("; ", Creature.All.Where(c => c.Lives).Select(c => c.Kind + " " + c.State + " wary " + F(c.Wary) + (c.Asleep ? " asleep" : "") + " at " + F(Vector3.Distance(c.Position, Player.position)) + " m, king " + F(Walker.Flat(c.Position - King.Instance.Position).magnitude) + " m, hp " + F(c.Threat.Health)));
                case "visit": return Visit(number, part.Length > 2 ? part[2] : "");
                case "close": var near = Closest(true); if (near == null) return "nobody"; Put(near.Position - near.transform.forward * number, near); return "stands " + F(number) + " m behind a " + near.Kind + ", wary " + F(near.Wary);
                case "face": var seen = Closest(false); if (seen == null) return "nobody"; Aim(seen, part.Length > 1 ? part[1] : "chest"); return "looks at " + seen.Kind + " " + seen.State + ", " + F(Vector3.Distance(seen.Position, Player.position)) + " m, hp " + F(seen.Threat.Health);
                case "strike": Sword.Instance.Strike(); return "strikes";
                case "hit": // hit,part,weapon,damage[,no farther than]
                    var one = Closest(false);
                    if (one == null || part.Length > 4 && Vector3.Distance(one.Position, Player.position) > float.Parse(part[4], CultureInfo.InvariantCulture)) return "nobody";
                    float before = one.Threat.Health;
                    Vector3 place = Spot(one, part[1]), way = (place - Camera.main.transform.position).normalized;
                    one.Threat.TakeHit(float.Parse(part[3], CultureInfo.InvariantCulture), place, way, (Weapon)System.Enum.Parse(typeof(Weapon), part[2]), true);
                    return one.Kind + " hit: " + F(before) + " -> " + F(one.Threat.Health);
                case "away": // away,metres: alone on the road behind the column, his back to it
                    var road = RoyalPath.Instance; int back = Mathf.Max(3, King.Instance.PathIndex - Mathf.RoundToInt(number / 2));
                    Place(road[back], road[back - 3] + Vector3.up * 1.2f);
                    return "alone, " + F(Vector3.Distance(Player.position, King.Instance.Position)) + " m behind the king";
                case "champion": // champion,kind,metres
                    var crowned = Ambushes.Instance.Champion((Kind)System.Enum.Parse(typeof(Kind), part[1]), Player.position + Walker.Flat(Player.forward).normalized * float.Parse(part[2], CultureInfo.InvariantCulture), "Old Test");
                    return crowned == null ? "nobody" : crowned.ChampionName + ", " + crowned.Kind + ", hp " + F(crowned.Threat.Health) + " at " + F(Vector3.Distance(crowned.Position, Player.position));
                case "stage": // stage,kind,metres: one of them alone before him
                    var actor = Creature.All.FirstOrDefault(c => c.Kind.ToString() == part[1] && c.Lives) ?? Object.FindObjectsByType<Creature>(FindObjectsInactive.Include).FirstOrDefault(c => c.Kind.ToString() == part[1] && c.Spare);
                    if (actor == null) return "nobody";
                    Vector3 stand = Player.position + Walker.Flat(Player.forward).normalized * float.Parse(part[2], CultureInfo.InvariantCulture);
                    Creature.OnGround(stand, 3, out stand);
                    actor.Lurk(stand, Player.position - stand, new Band { sprung = true }, Hiding.Fog);
                    actor.SetOut();
                    Aim(actor, "chest");
                    return "on stage: " + actor.Kind;
                case "move": // move,name
                    var mover = Closest(false);
                    if (mover == null) return "nobody";
                    mover.Practise((CreatureMove)System.Enum.Parse(typeof(CreatureMove), part[1]));
                    Aim(mover, "chest");
                    return mover.Kind + " does " + part[1] + " at " + F(Vector3.Distance(mover.Position, Player.position)) + " m";
                case "parry": Closest(false)?.Threat.Stagger(Player.position); return "parried";
                case "me": var own = Commander.Instance.GetComponent<Life>(); return "commander health " + F(own.Share * 100) + "%";
                case "track": tracks.Clear(); looks = inBeast = inMan = inCart = 0; done.Clear(); lastTime = 0; EditorApplication.update -= Frame; EditorApplication.update += Frame; return "tracks";
                case "report": EditorApplication.update -= Frame; foreach (var t in tracks) if (t.Value.out_) Close(t.Key, t.Value, "still there"); return "APPROACHES\n" + done + "   overlaps: " + inBeast + " in others, " + inMan + " in men, " + inCart + " in the carriage, of " + looks;
                case "targets": if (part.Length > 1) { Aims.Clear(); return "counts anew"; } return Aims.Report();
                case "aim": Aims.Only = part.Length > 1 ? (Quarry)System.Enum.Parse(typeof(Quarry), part[1]) : (Quarry?)null; return "all want " + (Aims.Only?.ToString() ?? "whom they like");
                case "gaze": var shown = Creature.All.Where(c => c.Lives && (c.Trick != null || c.State == CreatureState.Attacking)).OrderBy(c => c.Trick != null ? 0 : 1).ThenBy(c => (c.Position - Player.position).sqrMagnitude).FirstOrDefault(); if (shown == null) return "nobody"; Aim(shown.Position + Vector3.up * 0.7f); return "looks at " + shown.Kind + " " + (shown.Trick ?? shown.State.ToString()) + ", " + F(Vector3.Distance(shown.Position, Player.position)) + " m";
                case "jump": var high = Creature.All.FirstOrDefault(c => c.Trick == "Perch"); if (high == null) return "nobody up there"; typeof(Creature).GetMethod("Jump", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(high, new object[] { Cart.Instance, Vector3.zero }); return "lets go";
                case "leap": EditorApplication.update -= Leap; EditorApplication.update += Leap; leapAt = 0; return "waits for the leap";
                case "sweep": int swept = 0; foreach (var c in Creature.All.ToArray()) if (c.Lives && (c.Trick != null || c.State != CreatureState.Hidden)) { c.Threat.TakeHit(99999, c.Position + Vector3.forward); swept++; } return "swept away " + swept;
                case "tricks": return "tricks: " + string.Join("; ", Creature.All.Where(c => c.Trick != null).Select(c => c.Kind + " " + c.Trick + " at " + F(Vector3.Distance(c.Position, Player.position)) + " m, king " + F(Walker.Flat(c.Position - King.Instance.Position).magnitude) + " m, hp " + F(c.Threat.Health)));
                case "beside": // beside,metres,degrees from the road ahead: stands near the one that does a trick and looks at it
                    var odd = Creature.All.Where(c => c.Trick != null).OrderBy(c => (c.Position - King.Instance.Position).sqrMagnitude).FirstOrDefault();
                    if (odd == null) return "no trick";
                    if (part.Length > 2) Place(odd.Position + Quaternion.Euler(0, float.Parse(part[2], CultureInfo.InvariantCulture), 0) * King.Instance.Heading * number, odd.Position + Vector3.up * 0.5f);
                    else { var along = RoyalPath.Instance; Place(along[Mathf.Clamp(along.Nearest(odd.Position) + Mathf.RoundToInt(number / 2), 0, along.Count - 1)], odd.Position + Vector3.up * 0.5f); }
                    return "beside " + odd.Kind + " " + odd.Trick;
                case "renown": return "renown " + Renown.Points + " rank " + Renown.Rank + ", arrows " + Arsenal.Instance.Arrows + ", shots " + Arsenal.Instance.Shots;
                default: return "unknown " + with;
            }
        }

        static Creature Closest(bool hidden) => Creature.All.Where(c => c.Lives && c.Threat.Open && (!hidden || c.State == CreatureState.Hidden)).OrderBy(c => (c.Position - Player.position).sqrMagnitude).FirstOrDefault();

        /// Stands at a distance from the next lair where somebody lives in the open.
        static string Visit(float away, string sort)
        {
            var king = King.Instance;
            var lair = Ambushes.Instance.Lairs.Where(l => l.Left > 0 && !l.Roused && !l.Passed && l.At > king.PathIndex && (sort == "" || l.Sort.ToString() == sort || l.Scene.ToString() == sort)).OrderBy(l => l.At).FirstOrDefault();
            if (lair == null) return "no lair";
            if (!Creature.All.Any(c => c.Home == lair)) typeof(Ambushes).GetMethod("People", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(Ambushes.Instance, new object[] { king, lair });
            Vector3 way = Walker.Flat(RoyalPath.Instance[lair.At] - lair.Place).normalized;
            Place(lair.Place + (way.sqrMagnitude > 0.1f ? way : Vector3.forward) * away, lair.Place + Vector3.up * 0.7f);
            return "visits " + lair.Sort + " x" + lair.Left + " " + lair.Temper + " " + lair.Scene + " at " + lair.At + " off " + F(lair.Off);
        }

        static void Put(Vector3 where, Creature at) { Place(where, at.Position + Vector3.up * 0.8f); }

        static void Place(Vector3 where, Vector3 look)
        {
            if (Creature.OnGround(where, 4, out var ground)) where = ground;
            var body = Player.GetComponent<CharacterController>();
            body.enabled = false;
            Player.position = where + Vector3.up * 1.05f;
            body.enabled = true;
            Aim(look);
        }

        static Vector3 Spot(Creature who, string part)
        {
            return who.GetComponent<CreatureBody>().Spot((BodyPart)System.Enum.Parse(typeof(BodyPart), part, true));
        }

        static void Aim(Creature who, string part) => Aim(Spot(who, part));

        static void Aim(Vector3 at)
        {
            var eye = Camera.main.transform;
            Vector3 to = at - eye.position;
            Player.rotation = Quaternion.LookRotation(Walker.Flat(to) + Vector3.forward * 0.001f);
            typeof(PlayerMovement).GetField("look", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(Player.GetComponent<PlayerMovement>(), -Mathf.Atan2(to.y, Walker.Flat(to).magnitude) * Mathf.Rad2Deg);
        }

        static double leapAt;
        static int leapShots;

        /// Stands before the carriage when the one on the bough lets go, and takes three pictures of its way down, slowly.
        static void Leap()
        {
            if (!Application.isPlaying || Cart.Instance == null) { EditorApplication.update -= Leap; return; }
            var one = Creature.All.FirstOrDefault(c => c.Trick == "Perch" || c.Trick == "Leap" || c.Trick == "Roof" && leapAt > 0);
            if (one == null) { if (leapAt > 0) { Time.timeScale = 1; EditorApplication.update -= Leap; } return; }
            var cart = Cart.Instance.transform;
            if (leapAt == 0)
            {
                if (one.Trick == "Perch" && Walker.Flat(one.Position - cart.position).magnitude > 3) return;
                leapAt = Time.time; leapShots = 0; Time.timeScale = 0.1f;
                Place(cart.position + cart.forward * 7.5f + cart.right * 4.5f, cart.position + Vector3.up * 3.6f);
            }
            Aim(Vector3.Lerp(one.Position, cart.position + Vector3.up * 3, 0.5f));
            float t = one.Trick == "Perch" ? -1 : one.Trick == "Leap" ? 0.3f : 0.9f;
            if (t < 0 || leapShots == 0 && Walker.Flat(one.Position - cart.position).magnitude > 8) return;
            if (leapShots == 0 && one.Trick == "Leap" && one.Position.y - cart.position.y < 5) Take(1);
            else if (leapShots == 1 && one.Trick == "Roof") { Take(2); leapAt = Time.time; }
            else if (leapShots == 2 && Time.time > leapAt + 0.5) { Take(3); Time.timeScale = 1; EditorApplication.update -= Leap; }

            void Take(int n) { leapShots = n; typeof(PlayTest).GetMethod("Shoot", BindingFlags.NonPublic | BindingFlags.Static).Invoke(null, new object[] { "me" }); }
        }

        static void Frame()
        {
            if (!Application.isPlaying || King.Instance == null) { EditorApplication.update -= Frame; return; }
            float now = Time.time, dt = now - lastTime;
            if (dt < 0.1f) return;
            lastTime = now;
            foreach (var c in Creature.All)
            {
                if (!tracks.TryGetValue(c, out var t)) tracks[c] = t = new Track { was = c.Position };
                float speed = Walker.Flat(c.Position - t.was).magnitude / dt;
                t.was = c.Position;
                bool open = c.State == CreatureState.Attacking && !c.Threat.Hidden;
                if (open && !t.out_) { t.out_ = true; t.met = now; t.reached = 0; t.top = 0; t.from = Walker.Flat(c.Position - King.Instance.Position).magnitude; }
                if (!t.out_) continue;
                if (c.Lives && !c.OffGround)
                {
                    looks++;
                    if (Creature.All.Any(o => o != c && o.Lives && !o.OffGround && (o.Position - c.Position).magnitude < (o.Room + c.Room) * 0.7f)) inBeast++;
                    if (Life.All.Any(l => l.Standing && !(l.Who == Who.King && King.Instance.Rides) && (l.Position - c.Position).magnitude < (c.Room + 0.34f) * 0.7f)) inMan++;
                    if (Cart.Instance != null && Cart.Instance.Carries && Cart.Gap(c.Position) <= 0.01f) inCart++;
                }
                if (speed < 15) t.top = Mathf.Max(t.top, speed);
                float gap = Cart.Instance != null && Cart.Instance.Carries ? Cart.Gap(c.Position) : Walker.Flat(c.Position - King.Instance.Position).magnitude;
                if (t.reached == 0 && gap < 2.4f) t.reached = now;
                if (!c.Lives) Close(c, t, "dead");
            }
        }

        static void Close(Creature c, Track t, string end)
        {
            t.out_ = false;
            done.AppendLine("   " + c.Kind + ": seen at " + F(t.from) + " m from the king, " + (t.reached > 0 ? "at him after " + F(t.reached - t.met) + " s" : "never at him") + ", lived " + F(Time.time - t.met) + " s, fastest " + F(t.top) + " m/s, " + end);
        }
    }
}
