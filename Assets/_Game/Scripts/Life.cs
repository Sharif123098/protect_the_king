using System;
using System.Collections.Generic;
using UnityEngine;

namespace ProtectTheKing
{
    public enum Who { King, Guard, Commander }

    /// The health of the king, a guard or the commander. Creatures hurt them through this and nothing else.
    public sealed class Life : MonoBehaviour
    {
        /// Everyone the creatures may hunt, fallen ones included.
        public static readonly List<Life> All = new List<Life>();
        /// Somebody was hurt: how much, and from where.
        public static event Action<Life, float, Vector3> Hurt;
        public static event Action<Life> Fell;
        public static event Action<Life> Rose;

        [SerializeField] Who who;
        [SerializeField] float full = 100;

        /// Shield, blade or friends catch part of a blow: gets the damage and where it comes from, returns what is left of it.
        public Func<float, Vector3, float> Softens;

        /// The share of a blow that hides and mail let through, whatever Softens has left of it.
        [NonSerialized] public float Skin = 1;

        public Who Who => who;
        public float Full => full;
        public float Health { get; private set; }
        /// Health from 0 to 1.
        public float Share => full > 0 ? Health / full : 0;
        public bool Standing => Health > 0;
        /// When he was hurt last, in game time.
        public float HurtAt { get; private set; } = -100;
        /// On the ground at his feet, also for the commander.
        public Vector3 Position => who == Who.Commander ? transform.position + Vector3.down : transform.position;

        public void Setup(Who what, float health) { who = what; full = Health = health; }

        void Awake() => Health = full;
        void OnEnable() => All.Add(this);
        void OnDisable() => All.Remove(this);

        public void TakeHit(float damage, Vector3 from)
        {
            if (!Standing || Journey.Over) return;
            HurtAt = Time.time;
            if (Softens != null) damage = Softens(damage, from);
            damage *= Skin;
            if (damage <= 0) return;
            Health = Mathf.Max(0, Health - damage);
            Hurt?.Invoke(this, damage, from);
            if (!Standing) Fell?.Invoke(this);
        }

        public void Heal(float amount)
        {
            if (amount <= 0) return;
            bool down = !Standing;
            Health = Mathf.Min(full, Health + amount);
            if (down && Standing) Rose?.Invoke(this);
        }

        /// The nearest who still stands, or null.
        public static Life Nearest(Vector3 position, float reach)
        {
            Life best = null;
            float closest = reach * reach;
            foreach (var l in All)
            {
                if (!l.Standing) continue;
                float d = (l.Position - position).sqrMagnitude;
                if (d < closest) { closest = d; best = l; }
            }
            return best;
        }
    }
}
