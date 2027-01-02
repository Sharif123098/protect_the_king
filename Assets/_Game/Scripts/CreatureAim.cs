using System.Text;
using UnityEngine;

namespace ProtectTheKing
{
    /// Whom one of them has come for.
    public enum Quarry { King, Commander, Torch, Guard, Horses }

    /// What they came for and whom they struck, counted for the tests.
    public static class Aims
    {
        public static readonly int[] Drawn = new int[5], Blows = new int[5], Hits = new int[5];
        public static readonly float[] Harm = new float[5];
        /// Blows of those who want the king that went at somebody else.
        public static int Strayed;

        // Twelve of twenty want the king. A pack of cards rather than dice: every night has the same share, in another order.
        const int Cards = 20;
        /// For tests: everybody wants this one.
        public static Quarry? Only;
        static readonly Quarry[] pack = new Quarry[Cards];
        static int left;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void NewGame() { Only = null; Clear(); }
        public static void Clear() { left = Strayed = 0; System.Array.Clear(Drawn, 0, 5); System.Array.Clear(Blows, 0, 5); System.Array.Clear(Hits, 0, 5); System.Array.Clear(Harm, 0, 5); }

        // How each kind likes King, Commander, Torch, Guard, Horses. It takes the card it likes best out of three, so the share of all together stays the same.
        static readonly float[,] likes = { { 0, 0, 0, 0, 0 }, { 0.5f, 1.5f, 0.4f, 1.2f, 0 }, { 1.4f, 0, 0, 0.4f, 1 }, { 0.6f, 0.9f, 2, 0, 0 }, { 1, 0, 0, 0.7f, 0 } };

        internal static Quarry Next(Kind kind)
        {
            if (Only != null) return Only.Value;
            // Robbers come to fight: they know that nobody gets at a king past his men. Who takes him is decided later, see Snatches.
            if (kind == Kind.Thief) { float dice = Random.value; return dice < 0.55f ? Quarry.Guard : dice < 0.9f ? Quarry.Commander : Quarry.Torch; }
            if (left == 0)
            {
                for (int i = 0; i < Cards; i++) pack[i] = i < 12 ? Quarry.King : i < 15 ? Quarry.Commander : i < 17 ? Quarry.Torch : i < 19 ? Quarry.Guard : Quarry.Horses;
                for (int i = Cards - 1; i > 0; i--) { int j = Random.Range(0, i + 1); (pack[i], pack[j]) = (pack[j], pack[i]); }
                left = Cards;
            }
            int best = left - 1;
            float most = -1;
            for (int i = left - 1; i >= 0 && i >= left - 3; i--)
            {
                float worth = likes[(int)kind, (int)pack[i]] + Random.value * 0.6f;
                if (worth > most) { most = worth; best = i; }
            }
            left--;
            (pack[best], pack[left]) = (pack[left], pack[best]);
            return pack[left];
        }

        public static string Report()
        {
            var words = new StringBuilder("AIMS");
            void Row(string name, float[] many) { float all = 0; foreach (float n in many) all += n; words.Append("\n   ").Append(name).Append(' ').Append(all.ToString("0")).Append(':'); for (int i = 0; i < 5; i++) words.Append(' ').Append((Quarry)i).Append(' ').Append(many[i].ToString("0")).Append(" (").Append((all > 0 ? many[i] / all * 100 : 0).ToString("0")).Append("%)"); }
            Row("drawn", System.Array.ConvertAll(Drawn, n => (float)n));
            Row("blows", System.Array.ConvertAll(Blows, n => (float)n));
            Row("met", System.Array.ConvertAll(Hits, n => (float)n));
            Row("harm", Harm);
            return words.Append("\n   strayed ").Append(Strayed).ToString();
        }
    }

    /// Whom it wants, and how it keeps its distance from everybody else.
    public sealed partial class Creature
    {
        static readonly float[] widths = { 0.36f, 0.62f, 0.95f, 0.42f, 0.36f }; // how much room a body of each kind needs round its middle
        const float ManWide = 0.34f;

        Quarry aim;
        Life quarry; // whom it drew; kept until he falls
        float grudgeUntil, resentAt;
        Vector3 elbow;

        /// It has come for the king and for nobody else.
        bool bound => quarry != null && (aim == Quarry.King || aim == Quarry.Horses);
        /// It goes for the horses before his carriage rather than for its walls.
        bool Harries(Life who) => aim == Quarry.Horses && Walled(who);

        void Forget() { quarry = null; grudgeUntil = resentAt = 0; elbow = Vector3.zero; }

        static Quarry SortOf(Life who) => who.Who == Who.King ? Quarry.King : who.Who == Who.Commander ? Quarry.Commander : who.TryGetComponent<Guard>(out var guard) && guard.Duty == Duty.Torch ? Quarry.Torch : Quarry.Guard;
        Quarry Counted(Life who) => Harries(who) ? Quarry.Horses : SortOf(who);

        /// Draws whom it wants. Where there is nobody of that sort it takes the next best.
        void Elect(King king)
        {
            aim = Aims.Next(Kind);
            var his = king.GetComponent<Life>();
            if (aim == Quarry.Horses && !Walled(his)) aim = Quarry.King;
            if (aim == Quarry.Commander)
            {
                quarry = Commander.Instance != null ? Commander.Instance.GetComponent<Life>() : null;
                if (quarry == null || !quarry.Standing || (quarry.Position - Position).sqrMagnitude > 2500) aim = Quarry.Guard;
            }
            if (aim == Quarry.Torch && (quarry = Man(Duty.Torch)) == null) aim = Quarry.Guard;
            if (aim == Quarry.Guard && (quarry = Man(null)) == null) aim = Quarry.King;
            if (aim == Quarry.King || aim == Quarry.Horses) quarry = his;
            Aims.Drawn[(int)aim]++;
        }

        /// The man who suits it best: near, alone, wounded, with his back turned.
        Life Man(Duty? duty)
        {
            Life best = null;
            float least = 60;
            foreach (var guard in Guard.All)
            {
                if (guard.Life == null || !guard.Life.Standing || (duty != null ? guard.Duty != duty : guard.Duty == Duty.Torch || guard.Duty == Duty.Shield)) continue;
                Vector3 to = Walker.Flat(Position - guard.Position);
                if (to.sqrMagnitude > 45 * 45) continue; // his post is too far out
                float worth = to.magnitude * 0.5f + guard.Life.Share * 5 - (Company(guard.Life) ? 0 : 5) - (Vector3.Dot(guard.transform.forward, to) < 0 ? 2 : 0) + Random.Range(0f, 5f);
                foreach (var other in All) if (other != this && other.quarry == guard.Life && other.Lives) worth += 4;
                if (worth < least) { least = worth; best = guard.Life; }
            }
            return best;
        }

        /// Whom it drew when it set out, or for a while whoever has hurt it. Null when it cannot get at him just now.
        Life Wanted(King king)
        {
            if (IsChampion) return null; // the great ones fight whoever stands before them
            float now = Time.time;
            if (grudge != null && now < grudgeUntil && grudge.Standing && (grudge.Position - Position).sqrMagnitude < 200) return grudge;
            if (quarry == null || !quarry.Standing) Elect(king);
            if (quarry == null || quarry == shunned && now < shunUntil) return null;
            float far = raids ? 26 : 55;
            return Walker.Flat(quarry.Position - Position).sqrMagnitude < far * far ? quarry : null;
        }

        /// Whoever hurts it is answered: by those who came for the king only now and then, and never for long.
        void Resent(Vector3 from)
        {
            float now = Time.time;
            if (now < grudgeUntil || now < resentAt) return;
            resentAt = now + (bound ? 5 : 2); // not at every scratch
            if (Random.value > (bound ? hit.mine ? 0.5f : 0.3f : 0.8f)) return;
            var who = hit.mine ? Commander.Instance != null ? Commander.Instance.GetComponent<Life>() : null : Life.Nearest(from, 2.5f);
            if (who == null || who.Who == Who.King) return;
            grudge = who;
            grudgeUntil = now + (bound ? Random.Range(2.5f, 4f) : Random.Range(5f, 9f));
        }

        /// Somebody stands between it and the one it wants, near enough to be struck.
        Life InTheWay(Life target, float reach)
        {
            var close = Life.Nearest(Position, reach);
            if (close == null || close == target || Walled(close)) return null;
            return Vector3.Dot(Walker.Flat(target.Position - Position).normalized, Walker.Flat(close.Position - Position).normalized) > (bound ? 0.6f : 0.35f) ? close : null;
        }

        // ---- Room

        float Wide => widths[(int)body.Kind] * (IsChampion ? 1.4f : 1);

        /// Up in a tree, or on a roof it is in nobody's way.
        bool Aloft => stage == Stage.Perch || stage == Stage.Leap || stage == Stage.Roof || stage == Stage.Fall || stage == Stage.Hang || OnBoard || body.Buried && State == CreatureState.Hidden;

        /// Five times a second: nobody stands in another one or in a man. It makes room gently, and gives way to bigger ones.
        void Spread()
        {
            elbow = Vector3.zero;
            if (Aloft || State == CreatureState.Hidden && stage != Stage.March || !Lives) { if (walker != null && walker.enabled) walker.Drift(Vector3.zero); return; }
            Vector3 here = Position;
            float own = Wide;
            foreach (var other in All)
            {
                if (other == this || !other.Lives || other.Aloft) continue;
                float need = own + other.Wide;
                Make(other.Position, need, other.Wide > own ? 1 : 0.6f, GetInstanceID() > other.GetInstanceID());
            }
            foreach (var life in Life.All) if (life.Standing && !Walled(life) && !Aboard(life)) Make(life.Position, own + ManWide, 1.7f, true);
            elbow = Vector3.ClampMagnitude(elbow * 3.2f, 2.4f);
            if (walker != null) walker.Drift(elbow);

            void Make(Vector3 there, float need, float part, bool right)
            {
                Vector3 off = here - there;
                if (Mathf.Abs(off.y) > 2) return;
                off.y = 0;
                float d = off.sqrMagnitude;
                if (d >= need * need) return;
                d = Mathf.Sqrt(d);
                elbow += (d > 0.05f ? off / d : transform.right * (right ? 1 : -1)) * ((need - d) * part);
            }
        }

        /// Every frame, near the carriage: it rolls on, and nothing stands within it.
        void KeepOff(float dt)
        {
            var cart = Cart.Instance;
            if (cart == null || Aloft || (cart.transform.position - Position).sqrMagnitude > 64) return;
            Vector3 off = Walker.Flat(Cart.Outside(Position, Wide * 0.85f) - Position);
            if (off.sqrMagnitude < 0.0004f) return;
            off = Vector3.ClampMagnitude(off, Mathf.Max(3.5f, cart.Speed * 1.6f) * dt);
            if (walker != null) walker.Nudge(off); else transform.position += off;
        }
    }
}
