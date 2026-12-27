using System;
using UnityEngine;

namespace ProtectTheKing
{
    /// What the player has won for the king's escort so far: more places in it, and new kinds of men. It is remembered from game to game.
    /// Each of them costs one reward film. Only the reward of a film may open anything (ArmyDesigner), nothing else.
    public static class Unlocks
    {
        /// So many men march from the beginning, and so many at the very most.
        public const int FreeSlots = 15, MostSlots = 25;
        const string SlotKey = "ptk.slots", KindKey = "ptk.kinds";

        /// Something has been opened.
        public static event Action Changed;

        static int slots = -1, kinds; // kinds: one bit for each Duty

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void NewGame() => slots = -1;

        static void Remember()
        {
            if (slots >= 0) return;
            slots = Mathf.Clamp(PlayerPrefs.GetInt(SlotKey, 0), 0, MostSlots - FreeSlots);
            kinds = PlayerPrefs.GetInt(KindKey, 0);
        }

        /// So many men may march. Torchbearers and outer guards serve from the beginning, everybody else has to be won.
        public static int Slots { get { Remember(); return FreeSlots + slots; } }
        public static bool MoreSlots => Slots < MostSlots;
        /// One more place would be of use: there are men who could fill it.
        public static bool SlotHelps => MoreSlots && ArmyPlan.Could > Slots;
        public static bool Open(Duty duty) { Remember(); return duty == Duty.Torch || duty == Duty.Outer || (kinds & 1 << (int)duty) != 0; }

        internal static void OpenSlot()
        {
            if (!MoreSlots) return;
            slots++;
            Keep();
        }

        internal static void OpenKind(Duty duty)
        {
            if (Open(duty)) return;
            kinds |= 1 << (int)duty;
            Keep();
        }

        static void Keep()
        {
            PlayerPrefs.SetInt(SlotKey, slots);
            PlayerPrefs.SetInt(KindKey, kinds);
            PlayerPrefs.Save();
            Changed?.Invoke();
        }

        /// Reads anew what is saved.
        internal static void Again() => slots = -1;

        /// Everything as on the first day, for tests.
        internal static void Forget()
        {
            PlayerPrefs.DeleteKey(SlotKey);
            PlayerPrefs.DeleteKey(KindKey);
            PlayerPrefs.Save();
            slots = -1;
        }
    }
}
