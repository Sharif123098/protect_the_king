using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Reflection;
using UnityEngine;

namespace ProtectTheKing.EditorTools
{
    /// The same fights again and again, since no two are alike: one enemy from the back, one from the front, three from several sides. Word: fight series,back,front,three,4 (each four times). Tells the averages at the end.
    static class FightSeries
    {
        const float Quiet = 4; // seconds
        static float Longest => now == "strong" || now == "gang" || now == "champion" ? 40 : 24;

        static readonly List<string> left = new List<string>();
        static readonly Dictionary<string, List<float[]>> told = new Dictionary<string, List<float[]>>();
        static readonly List<Creature> sent = new List<Creature>();
        /// The last one has been told: the test can end.
        internal static bool Over { get; private set; }
        static string now;
        static int again;
        static float at, from, kingHurt, seized, seizedAt;
        static Life counted;

        internal static string Start(string words)
        {
            var with = words.Split(',').Skip(1).ToList();
            int times = int.TryParse(with[with.Count - 1], out int n) ? n : 1;
            left.Clear(); told.Clear();
            for (int i = 0; i < times; i++) foreach (var w in with) if (!int.TryParse(w, out _)) left.Add(w);
            now = null;
            Over = false;
            at = Time.time;
            King.Instance.Halt(true); // always at the same place
            again = 0;
            // Nothing else comes on the way: lairs would mix in.
            foreach (var c in Creature.All.ToArray()) if (c.State != CreatureState.Asleep) c.Sleep();
            ((System.Collections.IList)typeof(Ambushes).GetField("lairs", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(Ambushes.Instance)).Clear();
            return left.Count + " fights";
        }

        /// Kind, degrees from the way the king looks, metres.
        static (Kind, float, float)[] Of(string what)
        {
            switch (what)
            {
                case "back": return new[] { (Kind.Zombie, 180f, 14f) };
                case "front": return new[] { (Kind.Zombie, 0f, 16f) };
                case "strong": return new[] { (Kind.Rootfiend, 90f, 13f) };
                case "stalker": return new[] { (Kind.Stalker, 0f, 18f) };
                case "champion": return new[] { (Kind.Stalker, 20f, 16f) };
                case "gang": return new[] { (Kind.Thief, 60f, 15f), (Kind.Thief, 120f, 14f), (Kind.Thief, 200f, 16f), (Kind.Thief, 290f, 15f) };
                case "three": return new[] { (Kind.Zombie, 70f, 13f), (Kind.Zombie, 180f, 15f), (Kind.Zombie, 290f, 14f) };
                default: return new[] { (Kind.Zombie, 90f, 13f) };
            }
        }

        internal static string Frame()
        {
            if (now == null && left.Count == 0 || Time.time < at) return null;
            var king = King.Instance;
            if (king == null || Journey.Over) return null;
            if (now == null)
            {
                now = left[0];
                left.RemoveAt(0);
                Mend();
                var life = king.GetComponent<Life>();
                if (counted != life) { counted = life; foreach (var one in Life.All) if (one.Who != Who.Guard) { bool his = one.Who == Who.King; one.Softens = (d, f) => { if (his) kingHurt += d; return 0; }; } }
                kingHurt = seized = 0;
                FightProbe.Begin();
                from = Time.time;
                sent.Clear();
                var gang = now == "gang" ? new Band() : null;
                foreach (var (kind, turn, far) in Of(now))
                {
                    var one = (Creature)typeof(Ambushes).GetMethod("Take", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(Ambushes.Instance, new object[] { kind, false });
                    if (one == null) continue;
                    bool found = false;
                    Vector3 place = default;
                    for (int i = 0; i < 40 && !found; i++) found = Creature.OnGround(king.Position + Quaternion.Euler(0, turn + Random.Range(-10f, 10f) * i * 0.25f, 0) * king.Heading * (far + Random.Range(-1f, 2f)), 4, out place);
                    if (!found) continue;
                    one.Lurk(place, king.Position - place, gang ?? new Band(), kind == Kind.Rootfiend ? Hiding.Usual : Hiding.Fog);
                    if (now == "champion") { one.Crown("Old Test"); one.Challenge(); } else one.SetOut();
                    if (gang == null) one.Swear(); // robbers choose for themselves who goes for the king
                    sent.Add(one);
                }
                return "sent " + now + ": " + string.Join(", ", sent.Select(c => c.Kind + " " + Walker.Flat(c.Position - king.Position).magnitude.ToString("0") + " m")) + " against " + Guard.All.Count;
            }
            if (Ambushes.KingTaken && Time.time >= seizedAt) { seized++; seizedAt = Time.time + 0.1f; }
            bool over = Time.time > from + 1 && !sent.Any(c => c.Lives);
            if (!over && Time.time < from + Longest) return null;
            if (FightProbe.Fought < 6 && again < 6) { again++; left.Insert(0, now); foreach (var c in sent) if (c.State != CreatureState.Asleep) c.Sleep(); now = null; at = Time.time + Quiet; return "it went off again, once more"; }
            if (Ambushes.KingAway) typeof(Ambushes).GetMethod("Restored", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(Ambushes.Instance, null);
            var numbers = FightProbe.Numbers().Concat(new[] { kingHurt, seized / 10f, sent.Sum(c => c.Threat.Alive ? 100 * (1 - c.Threat.Health / c.Threat.Full) : 100), Time.time - from }).ToArray();
            if (!told.TryGetValue(now, out var list)) told[now] = list = new List<float[]>();
            list.Add(numbers);
            string words = "FIGHT " + now + (over ? "" : " NOT WON") + ": " + (Time.time - from).ToString("0.0", CultureInfo.InvariantCulture) + " s, men down " + numbers[18] + ", harm " + numbers[17].ToString("0") + ", at the king least " + numbers[1] + ", king struck for " + kingHurt.ToString("0") + ", in their hands " + (seized / 10f).ToString("0.0", CultureInfo.InvariantCulture) + " s | " + FightProbe.Doings(12);
            foreach (var c in sent) if (c.State != CreatureState.Asleep) c.Sleep();
            now = null;
            at = Time.time + Quiet;
            if (left.Count > 0) return words;
            Over = true;
            var names = FightProbe.Names.Concat(new[] { "king struck for", "king in their hands s", "harm done to them %", "seconds" }).ToArray();
            foreach (var pair in told) words += "\nMEAN of " + pair.Value.Count + " " + pair.Key + ": " + string.Join(", ", names.Select((n, i) => n + " " + pair.Value.Average(v => v[i]).ToString("0.0", CultureInfo.InvariantCulture)));
            return words;
        }

        static void Mend()
        {
            for (int i = Guard.Fallen.Count - 1; i >= 0; i--) Guard.Fallen[i].Life.Heal(999);
            foreach (var life in Life.All) life.Heal(999);
            foreach (var g in Guard.All) if (g.Order != Order.ProtectKing) g.Give(Order.ProtectKing);
        }
    }
}
