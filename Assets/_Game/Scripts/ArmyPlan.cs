using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEngine;

namespace ProtectTheKing
{
    /// Who marches in the escort and where each man has his home, as drawn up by the player in the menu. The world musters the men by it, and their duties turn around these places.
    public static class ArmyPlan
    {
        /// One man: what he does, and his home in metres to the right and ahead of the middle of the king's carriage.
        [Serializable]
        public struct Place
        {
            public Duty duty;
            public float right, ahead;
            public Place(Duty duty, float right, float ahead) { this.duty = duty; this.right = right; this.ahead = ahead; }
            public Vector2 At => new Vector2(right, ahead);
        }

        /// So many men march at least. How many at most, the player has earned: see Slots.
        public const int Fewest = 10;
        /// So many men may march now: fifteen, and one more for each place he has opened.
        public static int Slots => Unlocks.Slots;
        /// How far from the carriage a home may lie.
        public const float Wide = 14, Front = 30, Back = -18;
        /// The carriage with its horses fills this much ground around its middle: nobody can stand there.
        public const float CartSide = 1.75f, CartNose = 6.8f, CartTail = -3.7f;

        /// The most and the fewest of each kind, in the order of Duty. The world holds Most of each ready.
        public static readonly int[] Most = { 4, 6, 4, 3, 1, 4, 4, 4, 3, 3, 4, 2, 2, 1, 2 }, Least = { 1, 0, 1, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 };
        public const int Kinds = 15;
        /// The first so many kinds serve the king from the beginning, the others have to be won for him.
        public const int FreeKinds = 9;

        static readonly string[][] names =
        {
            new[] { "Aldric", "Bram", "Tancred", "Ulric" }, new[] { "Edmund", "Falk", "Garrick", "Hale", "Wystan", "Yorick" }, new[] { "Cedric", "Doran", "Lambert", "Piers" },
            new[] { "Ivo", "Jarek", "Kester" }, new[] { "Osric" }, new[] { "Konrad", "Leofric", "Rafe", "Sewal" }, new[] { "Merek", "Norbert", "Gervase", "Hugo" },
            new[] { "Oswin", "Penn", "Torben", "Wulf" }, new[] { "Quentin", "Roland", "Baldwin" },
            new[] { "Anselm", "Corbin", "Drogo" }, new[] { "Eckhart", "Gunther", "Ortwin", "Volker" }, new[] { "Hob", "Tam" }, new[] { "Brother Luke", "Brother Simon" }, new[] { "Perkin" }, new[] { "Zacharias", "Balthasar" }
        };
        static readonly string[] kinds = { "Shield guard", "Outer guard", "Torchbearer", "Scout", "Banner bearer", "Archer", "Musketeer", "Axeman", "Lancer", "Crossbowman", "Halberdier", "Hound keeper", "Monk", "Drummer", "Alchemist" };

        /// The name of the k-th man of a kind.
        public static string NameOf(Duty duty, int k) => names[(int)duty][k];
        public static string KindOf(Duty duty) => kinds[(int)duty];

        /// The order in which they stand here is also their number as Guards.
        static Place[] now;
        public static Place[] Now
        {
            get
            {
                if (now == null) now = Read(PlayerPrefs.GetString(Key, "")) ?? Usual();
                return now;
            }
        }

        /// His home: metres to the right and ahead of the carriage. number: Guard.Number.
        public static Vector2 Home(int number) => number >= 0 && number < Now.Length ? Now[number].At : Vector2.zero;

        const string Key = "ptk.army";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void NewGame() => now = null;

        /// Takes over a plan and remembers it. False if it breaks the rules.
        public static bool Set(Place[] plan)
        {
            if (Fault(plan) != null) return false;
            now = (Place[])plan.Clone();
            PlayerPrefs.SetString(Key, Write(now));
            PlayerPrefs.Save();
            return true;
        }

        /// What is wrong with a plan, in words for the player, or null.
        public static string Fault(Place[] plan)
        {
            if (plan == null || plan.Length < Fewest) return "The king does not travel with fewer than " + Fewest + " men";
            if (plan.Length > Slots) return "Only " + Slots + " men may march";
            for (int i = 0; i < Kinds; i++)
            {
                int n = Count(plan, (Duty)i);
                if (n < Least[i]) return "The king needs at least " + Least[i] + ": " + kinds[i];
                if (n > 0 && !Unlocks.Open((Duty)i)) return "He does not serve the king yet: " + kinds[i];
                if (n > Most[i]) return "Only " + Most[i] + " of this kind serve the king: " + kinds[i];
            }
            return null;
        }

        public static int Count(IList<Place> plan, Duty duty) { int n = 0; foreach (var one in plan) if (one.duty == duty) n++; return n; }

        /// The nearest place that is allowed: not in the carriage, and not too far off.
        public static Vector2 Allowed(Vector2 at)
        {
            at.x = Mathf.Clamp(at.x, -Wide, Wide);
            at.y = Mathf.Clamp(at.y, Back, Front);
            if (Mathf.Abs(at.x) >= CartSide || at.y >= CartNose || at.y <= CartTail) return at;
            float side = CartSide - Mathf.Abs(at.x), nose = CartNose - at.y, tail = at.y - CartTail;
            if (side <= nose && side <= tail) at.x = at.x < 0 ? -CartSide : CartSide;
            else at.y = nose < tail ? CartNose : CartTail;
            return at;
        }

        /// As the marshal draws them up when nobody tells him otherwise. The first fifteen are a whole escort, the others make it stronger one by one.
        static readonly Place[] marshals =
        {
            new Place(Duty.Shield, -2, 1.1f), new Place(Duty.Shield, 2, 0.6f), new Place(Duty.Banner, 0.4f, 8.2f), new Place(Duty.Torch, -1.3f, 10.2f), new Place(Duty.Torch, 1.4f, -5),
            new Place(Duty.Outer, -8.5f, 7), new Place(Duty.Outer, 9, 4), new Place(Duty.Outer, -7.5f, -6), new Place(Duty.Scout, -2, 26), new Place(Duty.Scout, 2.6f, 21),
            new Place(Duty.Archer, -1.6f, -7), new Place(Duty.Archer, 2.4f, -8), new Place(Duty.Gunner, 2.3f, 4), new Place(Duty.Axeman, -2.4f, -2.2f), new Place(Duty.Rider, -1.8f, 16),
            new Place(Duty.Outer, 8, -8), new Place(Duty.Gunner, -2.3f, 4.6f), new Place(Duty.Axeman, 2.5f, -2.6f), new Place(Duty.Rider, 1.6f, -12), new Place(Duty.Torch, 5.4f, 9.4f),
            new Place(Duty.Shield, 0.2f, -4.6f), new Place(Duty.Outer, -10.5f, 0.6f), new Place(Duty.Archer, -3.4f, 7.4f), new Place(Duty.Axeman, 2.2f, 12.6f), new Place(Duty.Scout, -5.2f, 20)
        };
        public static Place[] Usual() => Usual(Unlocks.FreeSlots);
        public static Place[] Usual(int men) => Best(marshals, men);
        /// The first so many of a plan.
        public static Place[] Best(Place[] plan, int men) { var some = new Place[Mathf.Clamp(men, 1, plan.Length)]; Array.Copy(plan, some, some.Length); return some; }

        /// Cuts a plan to what is allowed: who does not serve the king yet, and whoever is one too many. Those furthest from the carriage go first.
        static Place[] Cut(Place[] plan)
        {
            var men = new List<Place>(plan);
            men.RemoveAll(p => !Unlocks.Open(p.duty));
            for (int i = 0; i < Kinds; i++) while (Count(men, (Duty)i) > Most[i]) Drop(men, (Duty)i);
            while (men.Count > Slots && Drop(men, null)) { }
            return men.ToArray();
        }

        static bool Drop(List<Place> men, Duty? only)
        {
            int last = -1;
            float most = -1;
            for (int i = 0; i < men.Count; i++)
            {
                var duty = men[i].duty;
                float far = men[i].At.sqrMagnitude;
                if (only.HasValue && duty != only.Value || far <= most || Count(men, duty) <= Least[(int)duty]) continue;
                most = far;
                last = i;
            }
            if (last >= 0) men.RemoveAt(last);
            return last >= 0;
        }

        public static string Write(Place[] plan)
        {
            var words = new StringBuilder();
            foreach (var one in plan) words.Append((int)one.duty).Append(',').Append(one.right.ToString("0.0", CultureInfo.InvariantCulture)).Append(',').Append(one.ahead.ToString("0.0", CultureInfo.InvariantCulture)).Append(';');
            return words.ToString();
        }

        /// Null if the words are no plan. One with too many men, from the time when nineteen marched, is cut to what is allowed.
        public static Place[] Read(string words)
        {
            var men = words.Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries);
            var plan = new Place[men.Length];
            for (int i = 0; i < men.Length; i++)
            {
                var parts = men[i].Split(',');
                if (parts.Length != 3 || !int.TryParse(parts[0], out int duty) || duty < 0 || duty >= Kinds || !float.TryParse(parts[1], NumberStyles.Float, CultureInfo.InvariantCulture, out float right) || !float.TryParse(parts[2], NumberStyles.Float, CultureInfo.InvariantCulture, out float ahead)) return null;
                var at = Allowed(new Vector2(right, ahead));
                plan[i] = new Place((Duty)duty, at.x, at.y);
            }
            if (Fault(plan) != null) plan = Cut(plan);
            return Fault(plan) == null ? plan : null;
        }
    }
}

