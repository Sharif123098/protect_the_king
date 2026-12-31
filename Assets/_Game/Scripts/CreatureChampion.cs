using System;
using UnityEngine;

namespace ProtectTheKing
{
    /// The great ones that have a name. Any kind can be one: bigger, crowned and glowing, with two blows of their own, a heart that lies open after them, and friends who come when it calls.
    public sealed partial class Creature
    {
        static readonly float[] lives = { 430, 950, 1300, 800, 560 }, sizes = { 1.14f, 1.45f, 1.4f, 1.55f, 1.65f };
        const float Meets = 14, Glows = 2.6f; // metres at which it rises; seconds that its heart lies open

        /// One of the great ones, and what it is called.
        public bool IsChampion { get; private set; }
        public string ChampionName { get; private set; }
        /// A champion that has been brought down, whoever did it.
        public bool Slain => IsChampion && State == CreatureState.Dead;
        /// A champion has just been brought down.
        public static event Action<Creature> ChampionFell;
        /// A champion has seen them and comes.
        public static event Action<Creature> ChampionRose;
        /// Its heart lies open right now: every blow counts for much more.
        public bool Exposed => Time.time < glowUntil;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void NewGame() { ChampionFell = null; ChampionRose = null; Holder = null; heldUntil = 0; heldLast = -99; free = null; Crushing = false; }

        float glowUntil, greatAt;
        bool called;
        BodyPart heart;
        Vector3 throne;

        /// Makes a great one of it. Call right after Lurk.
        internal void Crown(string name)
        {
            IsChampion = true;
            ChampionName = name;
            heart = UnityEngine.Random.value < 0.6f ? BodyPart.Chest : UnityEngine.Random.value < 0.5f ? BodyPart.Belly : BodyPart.Head;
            full = lives[(int)Kind] * Ambushes.Toughness;
            Threat.Setup(name, full, true, Self.girth * 1.3f);
            Threat.FromGuards = Ambushes.Thickness * 0.55f; // they hold it, the commander brings it down
            before = Threat.Health;
            called = false;
            glowUntil = 0;
            visits = 999;
            sprint = 0;
            throne = Position;
            brisk = Mathf.Max(brisk, 1);
            body.Crown(sizes[(int)Kind] * UnityEngine.Random.Range(0.95f, 1.05f), heart);
            Await(Kind == Kind.Rootfiend);
        }

        /// Stands in its place and lets them come.
        void Await(bool hides)
        {
            State = CreatureState.Hidden;
            Threat.Hidden = true;
            Threat.Open = !hides;
            Met = false;
            prey = null;
            landsAt = busyUntil = wary = 0;
            body.Mood = CreatureMood.Lurk;
            body.Hide(hides);
            body.SetEyes(!hides);
            body.Behave(manner = hides ? Manner.None : Kind == Kind.Wraith ? Manner.Weep : Manner.Stand, true);
            if (walker != null) walker.Stop();
            Begin(Act.Wait, 0);
        }

        void Reign(float now)
        {
            var near = Life.Nearest(Position, 26);
            if (near != null && Kind != Kind.Rootfiend) { body.LookAt(near.Position + Vector3.up * 1.4f); if (walker != null) walker.Face(near.Position - Position); }
            if (now > groanAt) { groanAt = now + UnityEngine.Random.Range(5f, 10f); if (near != null) Cry(calls, 1.8f); }
            if (walker != null && Walker.Flat(throne - Position).sqrMagnitude > 9) walker.GoTo(throne, Pace, 1.5f);
            if (wary < 1 && (band == null || !band.sprung) && Life.Nearest(Position, Meets) == null) return;
            prey = near;
            Challenge();
        }

        /// A waiting champion rises and comes for them.
        public void Challenge()
        {
            if (!IsChampion || State != CreatureState.Hidden) return;
            Reveal();
        }

        void Roar()
        {
            body.Behave(manner = Manner.None);
            Cry(calls, 3);
            Feel.Shake(0.35f);
            if (Kind != Kind.Rootfiend) { body.Play(CreatureMove.Scream); busyUntil = Time.time + body.Length(CreatureMove.Scream) * 0.85f; }
            greatAt = Time.time + UnityEngine.Random.Range(5f, 9f);
            ChampionRose?.Invoke(this);
        }

        void Uncrown() { IsChampion = false; ChampionName = null; glowUntil = 0; }
    }
}
