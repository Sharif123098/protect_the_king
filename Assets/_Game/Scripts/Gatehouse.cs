using System;
using UnityEngine;
using Random = UnityEngine.Random;

namespace ProtectTheKing
{
    /// What everybody may know and do about the outer gate while the king is at home. The life there is in GateLife.cs, who comes and knocks in GateVisitors.cs, the watchtower in Tower.cs.
    public static class Gatehouse
    {
        /// The gate stands open, or is opening, while the king is at home.
        public static bool Open => CastleLife.Home && Campaign.AtCastle && CastleGate.Instance != null && !CastleGate.Shut;
        /// Seconds without a break. Nothing happens by itself: whoever sends enemies decides.
        public static float OpenFor => Open && openSince > 0 ? Time.time - openSince : 0;
        /// True: somebody opened it, false: shut it.
        public static event Action<bool> Turned;
        /// It has stood open for a minute, and again every 45 seconds after that.
        public static event Action LeftOpen;

        /// Somebody saw them in time and blew the horn: the gate is being shut and the guards stand behind it.
        public static bool Warned => WarnedAt > 0 && Time.time < WarnedAt + 90;
        public static float WarnedAt { get; private set; }
        /// The last alarm had no reason.
        public static bool AlarmFalse { get; private set; }
        /// The horn was blown, because of something at that place.
        public static event Action<Vector3> Alarmed;

        /// Who was let in, and whether he is what he says. False: a thief, or worse.
        public static event Action<string, bool> StrangerLetIn;
        /// How much the men at the gate think of the commander, -5 to 5.
        public static int Trust => GateParley.Trust;

        internal static Vector3 ComesFrom;
        internal static int Coming;
        internal static float ComesAt, ToldAt;
        static float openSince, toldOpen;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void NewGame() { Turned = null; LeftOpen = null; Alarmed = null; StrangerLetIn = null; Begin(); }

        internal static void Begin() { openSince = toldOpen = WarnedAt = ComesAt = ToldAt = 0; AlarmFalse = false; Coming = 0; Sentry.MusterUntil = 0; }

        /// Slowly, with winch and chain. The one at the winch does it.
        public static void SetOpen(bool open, string by = null)
        {
            if (CastleGate.Instance == null || !CastleLife.Home || CastleGate.Shut == !open && !(open && CastleGate.Half)) return;
            CastleGate.Set(open, false);
            Turned?.Invoke(open);
        }

        /// One wing alone, 0 left or 1 right, seen from outside.
        public static void SetLeaf(int side, bool open)
        {
            if (CastleGate.Instance == null || !CastleLife.Home || CastleGate.LeafOpen(side) == open) return;
            bool shut = CastleGate.Shut;
            CastleGate.SetLeaf(side, open);
            if (CastleGate.Shut != shut) Turned?.Invoke(shut);
        }

        /// Attackers will reach the gate in so many seconds: from the tower one can see them come.
        public static void Approach(Vector3 from, int many, float arrives)
        {
            ComesFrom = from;
            Coming = Mathf.Max(1, many);
            ToldAt = Time.time;
            ComesAt = Time.time + arrives;
        }

        /// They are on their way, or here.
        internal static bool Danger => CastleLife.Raided || Coming > 0 && Time.time < ComesAt + 6;

        /// Horn and bell. seen: where it was seen.
        public static void Alarm(Vector3 seen)
        {
            float now = Time.time;
            AlarmFalse = !Danger;
            if (!AlarmFalse && !Warned) { WarnedAt = now; if (now < ComesAt) ComesAt += 15; } // they hear it too, and take longer (CastleDrama)
            Sentry.MusterUntil = now + (AlarmFalse ? 22 : 60);
            Sounds.Play(Noise.Horn, CastleGate.Place + Vector3.up * 20, 2.4f);
            if (King.Instance != null) Sounds.Play(Noise.Bell, King.Instance.Position + Vector3.up * 20, 1.2f);
            if (Open && !CastleLife.Raided) SetOpen(false, "horn");
            Alarmed?.Invoke(seen);
        }

        /// A few times a second, from GateLife.
        internal static void Count(float now)
        {
            if (!Open) { openSince = 0; return; }
            if (openSince == 0) { openSince = now; toldOpen = now + 60; }
            if (now < toldOpen) return;
            toldOpen = now + 45;
            LeftOpen?.Invoke();
        }

        /// True when somebody else makes something of it.
        internal static bool LetIn(string who, bool honest) { StrangerLetIn?.Invoke(who, honest); return StrangerLetIn != null; }
    }
}
