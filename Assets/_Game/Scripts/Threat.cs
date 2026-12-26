using System;
using System.Collections.Generic;
using UnityEngine;

namespace ProtectTheKing
{
    /// Anything the guards may fight: the creatures of the jungle and the training dummies.
    public sealed class Threat : MonoBehaviour
    {
        public static readonly List<Threat> All = new List<Threat>();

        [SerializeField] float health = 100;
        [SerializeField] bool scaresKing = true;
        [SerializeField] string title = "Enemy";
        [SerializeField] float girth = 0.4f;

        public string Title => title;
        public float Health { get; private set; }
        public float Full => health;
        public bool Alive => Health > 0;
        /// The king stops for these. Training dummies do not frighten him.
        public bool ScaresKing => scaresKing && Alive;
        /// Nobody has noticed it yet: neither guards, scouts nor the king know that it is there.
        public bool Hidden { get; set; }
        public Vector3 Position => transform.position;

        /// How far its body reaches from its middle, in metres. Who fights it keeps that much more distance.
        public float Girth => girth;

        public event Action<Vector3> Struck; // from where
        public event Action Fell;
        /// Its blow was parried so well that it reels. From where.
        public event Action<Vector3> Staggered;
        /// It begins a blow against someone, which lands in so many seconds. Guards raise their shields.
        public static event Action<Threat, Life, float> Winding;

        public void Setup(string name, float full, bool scares, float wide = 0.4f) { title = name; health = full; scaresKing = scares; girth = wide; Health = full; }

        void Awake() => Health = health;
        void OnEnable() => All.Add(this);
        void OnDisable() => All.Remove(this);
        public void Restore() => Health = health;
        public void Stagger(Vector3 from) { if (Alive) Staggered?.Invoke(from); }
        public void WindUp(Life victim, float landsIn) { if (Alive) Winding?.Invoke(this, victim, landsIn); }

        public void TakeHit(float damage, Vector3 from)
        {
            if (!Alive) return;
            Health = Mathf.Max(0, Health - damage);
            Struck?.Invoke(from);
            if (!Alive) Fell?.Invoke();
        }

        /// The nearest living threat, or null. Pass onlyScary for what should stop the king.
        public static Threat Nearest(Vector3 position, float reach, bool onlyScary = false)
        {
            Threat best = null;
            float closest = reach * reach;
            foreach (var t in All)
            {
                if (!t.Alive || t.Hidden || (onlyScary && !t.scaresKing)) continue;
                float d = (t.Position - position).sqrMagnitude;
                if (d < closest) { closest = d; best = t; }
            }
            return best;
        }
    }
}
