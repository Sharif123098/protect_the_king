using System;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace ProtectTheKing
{
    /// What the commander chooses at the resting places. It stays with him until this journey ends.
    public enum Boon { StrongArm, ThickHide, KingsMail, LightFeet, FullQuiver, Healer, OldComrades, OwlEyes, LastBreath, Dreaded, LuckyHand, FriendOfTheDead }

    /// What a blessing, a curse or a boon changes.
    public enum Power { Arm, Skin, Mail, Swift, Wrath, Lifted, Tread, Luck }

    /// How much stronger or weaker everything is just now through boons, blessings and curses. 1: as usual. The others only read these numbers.
    public static class Boons
    {
        /// Multiplies the commander's damage.
        public static float Arm => now[(int)Power.Arm];
        /// What is left of a blow against the commander, and against the king.
        public static float Skin => now[(int)Power.Skin];
        public static float Mail => now[(int)Power.Mail];
        /// How fast the commander runs.
        public static float Swift => now[(int)Power.Swift];
        /// How hard the creatures strike, and how much they bear.
        public static float Wrath => now[(int)Power.Wrath];
        /// How thick the fog is.
        public static float Lifted { get; private set; } = 1;
        /// How fast the king travels.
        public static float Tread => now[(int)Power.Tread];
        /// How much is found.
        public static float Luck => now[(int)Power.Luck];

        const int Powers = 8;
        struct Spell { public Power what; public float by, until; public string ends; }
        static readonly float[] now = new float[Powers];
        static readonly List<Spell> spells = new List<Spell>();

        internal static void Clear() { spells.Clear(); for (int i = 0; i < Powers; i++) now[i] = 1; Lifted = 1; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void NewGame() => Clear();

        /// For so many seconds. ends: what is said when it is over, or null.
        public static void Cast(Power what, float by, float seconds, string ends = null) => spells.Add(new Spell { what = what, by = by, until = Time.time + seconds, ends = ends });

        /// Takes back what was cast with this strength.
        internal static void Lift(Power what, float by) { for (int i = spells.Count - 1; i >= 0; i--) if (spells[i].what == what && spells[i].by == by) { spells.RemoveAt(i); return; } }

        /// Some times a second.
        internal static void Reckon(float dt)
        {
            for (int i = 0; i < Powers; i++) now[i] = 1;
            float trinkets = Saga.Relics;
            now[(int)Power.Arm] = Mathf.Pow(1.13f, Saga.Has(Boon.StrongArm)) * (1 + 0.01f * trinkets);
            now[(int)Power.Skin] = Mathf.Pow(0.83f, Saga.Has(Boon.ThickHide));
            now[(int)Power.Mail] = Mathf.Pow(0.82f, Saga.Has(Boon.KingsMail)) * (1 - 0.01f * trinkets);
            now[(int)Power.Swift] = Mathf.Pow(1.1f, Saga.Has(Boon.LightFeet));
            now[(int)Power.Wrath] = Mathf.Pow(0.91f, Saga.Has(Boon.Dreaded));
            now[(int)Power.Lifted] = Mathf.Pow(0.84f, Saga.Has(Boon.OwlEyes));
            now[(int)Power.Luck] = Mathf.Pow(1.4f, Saga.Has(Boon.LuckyHand));
            for (int i = spells.Count - 1; i >= 0; i--)
            {
                var s = spells[i];
                if (Time.time < s.until) { now[(int)s.what] *= s.by; continue; }
                spells.RemoveAt(i);
                if (s.ends != null) CommandScreen.Say(s.ends);
            }
            now[(int)Power.Wrath] = Mathf.Clamp(now[(int)Power.Wrath], 0.5f, 1.5f);
            now[(int)Power.Skin] = Mathf.Max(0.4f, now[(int)Power.Skin]);
            Lifted = Mathf.MoveTowards(Lifted, Mathf.Clamp(now[(int)Power.Lifted], 0.45f, 1.3f), dt * 0.12f); // fog takes its time
        }
    }

    /// What happened on this journey and what is remembered of the earlier ones. A defeat takes one back to what was true at the last resting place.
    public static class Saga
    {
        sealed class Page
        {
            public readonly int[] boons = new int[12];
            public int pieces, traitor, rests, asked, helped, told, tale;
            public bool owed, finale;
            public Page(Page like = null)
            {
                if (like == null) return;
                Array.Copy(like.boons, boons, 12);
                pieces = like.pieces; traitor = like.traitor; rests = like.rests; asked = like.asked; helped = like.helped; told = like.told; tale = like.tale; owed = like.owed; finale = like.finale;
            }
        }

        static Page page = new Page(), kept;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void NewGame() { page = new Page(); kept = null; }

        public const int AllPieces = 3;
        /// Pieces of the broken seal found so far.
        public static int Pieces { get => page.pieces; internal set => page.pieces = value; }
        /// Resting places reached.
        public static int Rests { get => page.rests; internal set => page.rests = value; }
        /// A boon waits to be chosen.
        internal static bool Owed { get => page.owed; set => page.owed = value; }
        internal static bool Finale { get => page.finale; set => page.finale = value; }
        /// People who were helped.
        internal static int Helped { get => page.helped; set => page.helped = value; }
        public static int Has(Boon boon) => page.boons[(int)boon];
        /// All boons together.
        internal static int Learned { get { int n = 0; foreach (int one in page.boons) n += one; return n; } }
        internal static void Take(Boon boon) => page.boons[(int)boon]++;

        /// A new world has been loaded: a new journey, or on from the last resting place.
        internal static void Open(bool again)
        {
            if (again && kept != null) page = new Page(kept);
            else { page = new Page { traitor = Random.Range(0, Traitors.Length), told = Random.Range(0, 1000) }; kept = null; }
        }

        /// What is true now is true again after a defeat.
        internal static void Keep() => kept = new Page(page);

        /// A new journey begins: nothing is kept of the last one.
        internal static void Fresh() { page = new Page { traitor = Random.Range(0, Traitors.Length), told = Random.Range(0, 1000) }; kept = new Page(page); }

        /// For the saved game: what was true at the last resting place.
        internal static string Write()
        {
            var p = kept ?? page;
            return string.Join(",", p.boons) + "," + p.pieces + "," + p.traitor + "," + p.rests + "," + p.asked + "," + p.helped + "," + p.told + "," + (p.owed ? 1 : 0) + "," + (p.finale ? 1 : 0) + "," + p.tale;
        }

        internal static void Restore(string words)
        {
            var parts = (words ?? "").Split(',');
            Fresh();
            if (parts.Length != 20 && parts.Length != 21) return; // 20: before the roads became longer
            var n = Array.ConvertAll(parts, w => int.TryParse(w, out int v) ? v : 0);
            Array.Copy(n, kept.boons, 12);
            kept.pieces = n[12]; kept.traitor = Mathf.Clamp(n[13], 0, Traitors.Length - 1); kept.rests = n[14]; kept.asked = n[15]; kept.helped = n[16]; kept.told = n[17]; kept.owed = n[18] == 1; kept.finale = n[19] == 1; kept.tale = n.Length > 20 ? n[20] : Mathf.Min(6, n[14] / 2);
        }

        // ---- Between the journeys

        const string BestKey = "ptk.best", WonKey = "ptk.won", RelicKey = "ptk.relics";
        static int relics = -1;
        public static int Best => PlayerPrefs.GetInt(BestKey, 0);
        public static int Won => PlayerPrefs.GetInt(WonKey, 0);
        static int Found => relics >= 0 ? relics : relics = PlayerPrefs.GetInt(RelicKey, 0);
        /// How many of the old relics have been found in all journeys together. Each makes the commander a hundredth stronger.
        public static int Relics { get { int n = 0; for (int i = Found; i > 0; i &= i - 1) n++; return n; } }
        public static int AllRelics => RelicNames.Length;

        static readonly string[] RelicNames =
        {
            "the horn of Aldric the Old", "a ring that is always cold", "the last arrow of Ysmay", "a king's milk tooth in silver", "the hermit's lamp", "a feather of the white raven", "the drowned bell's tongue", "a glove of the first captain",
            "the map without a north", "a nun's iron rosary"
        };

        /// One that nobody has found yet, or null.
        internal static string FindRelic()
        {
            int missing = RelicNames.Length - Relics;
            if (missing <= 0) return null;
            int which = Random.Range(0, missing);
            for (int i = 0; i < RelicNames.Length; i++)
            {
                if ((Found & 1 << i) != 0 || which-- > 0) continue;
                relics = Found | 1 << i;
                PlayerPrefs.SetInt(RelicKey, relics);
                PlayerPrefs.Save();
                return RelicNames[i];
            }
            return null;
        }

        /// The journey is over. True when nobody has ever earned as much renown.
        internal static bool Close(bool won)
        {
            bool best = Renown.Points > Best;
            if (best) PlayerPrefs.SetInt(BestKey, Renown.Points);
            if (won) PlayerPrefs.SetInt(WonKey, Won + 1);
            PlayerPrefs.Save();
            return best;
        }

        // ---- Who wants the king dead

        readonly struct Traitor
        {
            public readonly string Name, Mark, Why, Slip;
            public Traitor(string name, string mark, string why, string slip) { Name = name; Mark = mark; Why = why; Slip = slip; }
        }

        static readonly Traitor[] Traitors =
        {
            new Traitor("Duke Edric, the king's brother", "a wolf", "My brother always said that I sat on his chair.", "Only my brother knew by which road we would come."),
            new Traitor("Lord Varn, the chancellor", "a raven", "Varn counts my gold. Lately he counts my days.", "Varn begged me to travel with few guards."),
            new Traitor("Lady Isaude, the queen's sister", "a thorn rose", "Isaude has a son, and I have none.", "It was Isaude who sent the cook that died of our soup."),
            new Traitor("Father Osmund, the high priest", "a snake", "I closed Osmund's crypts. He never forgave me.", "Osmund prays at night, and not to our god."),
            new Traitor("Sir Haldor, the marshal", "a bear", "I took the army from Haldor after the winter war.", "Haldor's riders should have met us an hour ago.")
        };
        static Traitor Him => Traitors[page.traitor];
        internal static string Mark => Him.Mark;
        internal static string Name => Him.Name;

        /// What is said at the resting place reached now: somebody speaks, one line after the other.
        internal static string[] Tale()
        {
            // The way out and the way home together carry seven parts of the story, however long they are; between them he thinks of other things, or says nothing.
            int which = page.told % 2;
            var king = King.Instance;
            float way = king == null ? 0 : (Game.Homeward ? 0.5f : 0) + king.Progress * 0.5f;
            if (page.tale > 6 || way * 7 < page.tale + (page.tale == 0 ? 0 : page.tale == 6 ? 0.75f : 0.4f)) return page.rests % 2 == 0 ? new[] { Aside() } : Array.Empty<string>();
            switch (++page.tale)
            {
                case 1: return new[] { which == 0 ? "King: \"There was poison in the well last week, captain. That water was meant for me.\"" : "King: \"They found my double this morning, dead in my bed.\"", "King: \"Somebody broke my seal to forge my hand. Find its three pieces, captain.\"" };
                case 2: return new[] { which == 0 ? "King: \"These beasts do not hunt. They are sent.\"" : "King: \"The dead rise where a seal like mine is burned. Somebody pays for this.\"", page.pieces > 0 ? "King: \"" + Cap(Mark) + " on the seal... I know that mark. Let me think.\"" : "King: \"Look beside the road, captain. Whoever carried the seal did not get far.\"" };
                case 3: return new[] { "King: \"" + Him.Why + "\"", which == 0 ? "King: \"But that is no proof. I will accuse nobody without proof.\"" : "King: \"No. Forget that I said that.\"" };
                case 4: return new[] { which == 0 ? "A guard: \"I saw a rider behind us. He wore no colours, but he looked for ours.\"" : "A guard: \"There were hoof marks beside the last grave. Fresh ones.\"", "King: \"Half of the way. He gets nervous now.\"" };
                case 5: return new[] { "King: \"" + Him.Slip + "\"", page.pieces >= 2 ? "King: \"One more piece, captain, and I have him.\"" : "King: \"With the seal I could prove it. Without it I am an old man who tells tales.\"" };
                case 6: return new[] { page.pieces >= 3 ? "King: \"The seal is whole. It is " + Him.Name + ".\"" : "King: \"I hear his voice in my sleep, and still I may not name him.\"", "King: \"He knows that we come. He will not let us reach the gate.\"" };
                default: return new[] { "King: \"I see the towers. Stay close to me, captain.\"" };
            }
        }

        /// What else goes through the king's head.
        static string Aside()
        {
            // First what belongs to this errand, then whatever a king thinks of on a long road. The order is another one in every game.
            var lines = Game.Homeward ? Campaign.Now.OnTheWayHome : Campaign.Now.OnTheWay;
            int n = page.rests / 2, own = (n + page.told) % 3;
            if (own != 0) return "King: \"" + lines[(page.told + n) % lines.Length] + "\"";
            string thought = Thoughts[(page.told * 7 + n) % Thoughts.Length];
            if (Cart.Instance != null && Cart.Instance.Steams && thought.StartsWith("The horses")) thought = "This engine has a name. I asked the coachman. She is called Duchess, after my sister. She smokes as well.";
            return "King: \"" + thought + "\"";
        }

        static readonly string[] Thoughts =
        {
            "At home they think that a king sleeps in a bed.", "My father had this road mended every spring. I have forgotten it for ten years.", "Count the lamps with me, captain. No, do not. There are fewer than last year.",
            "I know a song with forty verses. You are lucky that I only know the first three.", "Who lights all these candles? I have never met one of them.", "The horses have names. I asked the coachman. The left one is called Duke, after my brother.",
            "If I were not king, I would be a baker. Warm in winter, and everybody is glad to see you.", "Somebody carved a heart into that tree. In this forest. Imagine that.", "My foot is asleep. That makes one of us.",
            "They say that the fog came with the first king. They also say that he will take it with him one day.", "How far is it still? No, do not tell me. Tell me that it is not far.", "I once walked this road barefoot, for a bet. I won a goose.",
            "Listen. Even the owls whisper tonight.", "Your men do not complain. That worries me more than if they did.", "I have written my will nine times. Every time I leave you something better, captain.", "When I was a boy, this was a long way. Then it was short. Now it is long again.",
            "One does not see the kingdom from the throne. One sees a door.", "I dreamed of the sea last night. I have never been there.", "That smell. Wet leaves and cold iron. I shall remember it when I am old. Older.", "Do you believe that they are born like that, or that they were like us once?"
        };

        static string Cap(string words) => char.ToUpper(words[0]) + words.Substring(1);

        /// How it ends.
        internal static string Ending() =>
            page.pieces >= AllPieces ? "The seal is whole. " + Him.Name + " is led away in chains, and the realm can sleep."
            : page.pieces > 0 ? "You laid " + page.pieces + " of 3 pieces of the seal on the table. " + Cap(Mark) + ", but no proof. Somebody at the feast smiles."
            : "Nobody will ever know who sent the beasts. He still sits at the king's table.";

        // ---- The boons

        static readonly (string name, string words)[] Texts =
        {
            ("Strong arm", "Your blows, arrows and shots hurt more."), ("Thick hide", "Blows hurt you less."), ("The king's mail", "Blows hurt the king less."), ("Light feet", "You run faster."),
            ("Full quiver", "Arrows and powder come back by themselves."), ("Healer's hands", "Your wounds close, even in a fight."), ("Old comrades", "The wounds of your guards close faster."), ("Owl's eyes", "The fog is thinner for you."),
            ("Last breath", "Once on every stretch you come back from the brink of death."), ("Dreaded", "The creatures fear you and strike weaker."), ("Lucky hand", "You find more, and it is worth more."), ("Friend of the dead", "Ghosts mean you no harm.")
        };
        internal static string NameOf(Boon boon) => Texts[(int)boon].name;
        internal static string WordsOf(Boon boon) => Texts[(int)boon].words;

        /// Three different ones. Those that do not grow are offered only once.
        internal static Boon[] Offer()
        {
            var three = new Boon[3];
            for (int i = 0; i < 3;)
            {
                var one = (Boon)Random.Range(0, 12);
                bool again = Array.IndexOf(three, one, 0, i) >= 0 || Has(one) > 0 && (one == Boon.LastBreath || one == Boon.FriendOfTheDead || one == Boon.FullQuiver && Has(one) > 1) || Has(one) > 2;
                if (!again) three[i++] = one;
            }
            return three;
        }
    }
}
