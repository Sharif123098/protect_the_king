using UnityEngine;

namespace ProtectTheKing
{
    /// What a kind of man is worth in numbers, for the escort designer (see Scores). Everything comes from the numbers he really fights with.
    public sealed partial class Guard
    {
        const float UsualDamage = 17;

        /// The health of each kind. EscortBuilder gives it to the men of the world.
        public static float HealthOf(Duty duty) => duty == Duty.Rider ? 160 : duty == Duty.Axeman ? 130 : duty == Duty.Halberd ? 120 : duty == Duty.Archer || duty == Duty.Gunner || duty == Duty.Alchemist || duty == Duty.Drummer ? 85 : 100;

        /// The harm he does in a second of fighting, in his own way: blade, bow, gun, lance, fire or dog.
        internal static float HitsFor(Duty duty)
        {
            ref readonly var m = ref strengths[Mathf.Min((int)duty, strengths.Length - 1)];
            float blade = m.Hit / (BlowEvery * m.Every);
            switch (duty)
            {
                case Duty.Archer: return UsualDamage * 1.55f / 4;
                case Duty.Crossbow: return UsualDamage * 3.1f / 6.35f;
                case Duty.Gunner: return UsualDamage * 4 / 8.25f;
                case Duty.Rider: return UsualDamage * (1.4f + Gallop * 0.75f * 0.24f) / 3.6f; // once in every ride past the enemy
                case Duty.Alchemist: return UsualDamage * 0.55f * 8 / 10.25f; // the fire burns on for a while
                case Duty.Hound: return UsualDamage * blade + Hound.Bite / 2.05f;
                default: return UsualDamage * blade;
            }
        }

        /// How much it takes to bring him down.
        internal static float BearsOf(Duty duty) => HealthOf(duty) / strengths[Mathf.Min((int)duty, strengths.Length - 1)].Takes / (duty == Duty.Shield ? 0.7f : 1);

        /// Metres.
        internal static float ReachOf(Duty duty) => duty == Duty.Archer ? BowRange : duty == Duty.Crossbow ? BoltRange : duty == Duty.Gunner ? GunRange : duty == Duty.Alchemist ? FarthestThrow : duty == Duty.Rider ? LanceReach : duty == Duty.Halberd ? Reach + LongReach : Reach;
        internal static float RunsOf(Duty duty) => duty == Duty.Rider ? Gallop : Run;
        internal static float NoseOf(Duty duty) => duty == Duty.Hound ? 25 : duty == Duty.Scout ? 14 : 9;
        /// The share of his health that a monk gives a wounded man in a second.
        internal static float MonkHeals => BlessGuard / 8.5f;
        /// How much faster men strike near a drum or the colours.
        internal static float CheersOf(Duty duty) => duty == Duty.Drummer ? 1 / DrumBeat - 1 : 1 / Mathf.Lerp(NearColours, NearRally, 0.4f) - 1;

        /// The bell of the carriage: nobody needs a moment to grasp that there is danger.
        internal static void Wake() { float now = Time.time; foreach (var g in All) if (g.noticeAt > now) g.noticeAt = now; }
    }
}
