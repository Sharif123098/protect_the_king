using UnityEngine;

namespace ProtectTheKing
{
    /// What the blows of the men do to its temper: a weak one hardly stops it, and whoever has hurt it has it on his own neck.
    public sealed partial class Creature
    {
        float turnedAt = -9;

        /// A guard's blow that is too weak to break off what it is doing. The stronger the man, the more often it feels him.
        bool Shrugs() => !hit.mine && Random.value < (Kind == Kind.Thief ? 0.5f : 1) * Mathf.Lerp(0.8f, 0.15f, Mathf.InverseLerp(0.1f, 0.4f, hit.damage / Mathf.Max(1, full)));

        /// Turns on the man who has struck it, unless it is in the middle of a blow or knows only one goal.
        internal void TurnOn(Life man)
        {
            float now = Time.time;
            if (State != CreatureState.Attacking || man == null || !man.Standing || man == prey || now < turnedAt + 3 || landsAt > 0 || now < downUntil || Kind == Kind.Rootfiend || prey != null && prey.Who == Who.Commander) return;
            if (Random.value > (bound ? 0.35f : 0.7f)) return;
            turnedAt = now;
            prey = grudge = man;
            grudgeUntil = now + Random.Range(4f, 7f);
        }
    }
}
