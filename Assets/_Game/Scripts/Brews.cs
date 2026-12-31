using UnityEngine;

namespace ProtectTheKing
{
    /// The potions. They are saved by these names, so names stay as they are.
    enum Brew { Healing, Light, Seer, Swift, Stone, Courage, Hush, Frost }

    /// What the potions do, as a few numbers that everybody else only reads. They come and go softly. BrewBelt carries, drinks and throws them.
    static class Brews
    {
        internal const int Kinds = 8, AtOnce = 2; // so many may work at the same time

        internal readonly struct Kind
        {
            public readonly string Name, Words, Starts, Ends;
            /// Seconds. 0: it is done at once.
            public readonly float Lasts;
            public readonly Color Colour;
            internal Kind(string name, float lasts, int colour, string words, string starts, string ends) { Name = name; Lasts = lasts; Words = words; Starts = starts; Ends = ends; Colour = new Color32((byte)(colour >> 16), (byte)(colour >> 8), (byte)colour, 255); }
        }

        static readonly Kind[] all =
        {
            new Kind("Healing potion", 0, 0xD8463C, "Heals the man who needs it most, or yourself. It even brings back the fallen.", "The wounds close", null),
            new Kind("Owl light", 75, 0xF0C060, "The fog draws back, and you see far into the night.", "The night opens before you", "The night closes again"),
            new Kind("Seer's eye", 60, 0xB07AE0, "Shows where enemies hide, straight through fog and trees.", "You see where they hide", "The signs fade"),
            new Kind("Hare's blood", 60, 0x8FCB4E, "You walk, run, strike and load much faster.", "Your feet are light", "Your feet grow heavy again"),
            new Kind("Stone skin", 45, 0xA9A59B, "Blows do only half as much to you and to the king.", "Your skin is like stone", "The stone crumbles off you"),
            new Kind("Lion's heart", 60, 0xE58A34, "Every man strikes faster and bears much more.", "Your men lift their heads", "The men are only men again"),
            new Kind("Grey hush", 90, 0x6F9BD8, "Enemies hear and see you late. Good for creeping past them.", "All sounds die away", "They can hear you again"),
            new Kind("Frost flask", 0, 0x86D3DC, "Throw it: enemies where it bursts freeze for some seconds.", null, null)
        };
        internal static ref readonly Kind Of(Brew brew) => ref all[(int)brew];

        static readonly float[] until = new float[Kinds];

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        internal static void Clear() { for (int i = 0; i < Kinds; i++) until[i] = 0; Clearly = 0; Changed = false; }

        internal static float Left(Brew brew) => Mathf.Max(0, until[(int)brew] - Time.time);
        internal static bool On(Brew brew) => until[(int)brew] > Time.time;
        internal static int Working { get { int n = 0; foreach (float one in until) if (one > Time.time) n++; return n; } }

        internal static void Begin(Brew brew)
        {
            float lasts = Of(brew).Lasts;
            until[(int)brew] = Time.time + lasts;
            if (brew == Brew.Stone) { Boons.Cast(Power.Skin, 0.5f, lasts); Boons.Cast(Power.Mail, 0.5f, lasts); }
            else if (brew == Brew.Swift) Boons.Cast(Power.Swift, 1.3f, lasts);
        }

        // ---- What others read

        /// 0 to 1: how clearly the commander sees by the owl light. Changed: it is another than in the last frame.
        internal static float Clearly { get; private set; }
        internal static bool Changed { get; private set; }

        /// Once in a frame, by the belt.
        internal static void Flow(float dt)
        {
            float before = Clearly;
            Clearly = Mathf.MoveTowards(Clearly, On(Brew.Light) ? 1 : 0, dt / 3); // slowly, or it would be a flash
            Changed = Clearly != before;
        }

        /// How thick the fog is to his eyes. He sees some 40 m, even in the blind fog. Further would only make a phone draw more.
        internal static float Through(float thick) => Clearly <= 0 ? thick : Mathf.Lerp(thick, Mathf.Min(thick, Mathf.Clamp(thick * 0.4f, 5.2f, 6.5f)), Clearly * Clearly * (3 - 2 * Clearly));
        /// A moon that shines for him alone: so strong is it at least, even where no other light comes. And a little cold light on everything.
        internal static float Moon => 1.05f * Clearly;
        internal static Color Dawn(float share) => new Color(0.105f, 0.12f, 0.142f) * (share * Clearly);

        /// How fast the commander walks and how fast his hands are.
        internal static float Feet => On(Brew.Swift) ? 1.25f : 1;
        internal static float Hands => On(Brew.Swift) ? 1.35f : 1;
        /// How long a man needs for a blow, as a share of the usual.
        internal static float Heart => On(Brew.Courage) ? 0.72f : 1;
        /// How far enemies hear and see.
        internal static float Hush => (On(Brew.Hush) ? 0.42f : 1) * Missions.Loud;
    }

    public sealed partial class Creature
    {
        /// Frozen stiff for some seconds: it neither walks nor strikes, and blows go deeper.
        internal void Chill(float seconds)
        {
            if (!Lives) return;
            LetWheel();
            if (State == CreatureState.Attacking) Flinch(0.1f);
            drift = wish = Vector3.zero;
            downUntil = busyUntil = Mathf.Max(downUntil, Time.time + (IsChampion ? seconds * 0.45f : seconds));
            chilledUntil = downUntil;
        }

        float chilledUntil;
        internal bool Chilled => Lives && Time.time < chilledUntil;
    }
}
