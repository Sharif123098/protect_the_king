using System;
using System.Collections.Generic;
using UnityEngine;

namespace ProtectTheKing
{
    /// One blow as it lands: where, which way it goes, with what, and whether it is the commander's own.
    public readonly struct Blow
    {
        public readonly Vector3 place, way;
        public readonly Weapon weapon;
        public readonly bool mine;
        public readonly float damage;
        public Blow(Vector3 place, Vector3 way, Weapon weapon, float damage, bool mine) { this.place = place; this.way = way.sqrMagnitude > 1e-6f ? way.normalized : Vector3.forward; this.weapon = weapon; this.damage = damage; this.mine = mine; }
    }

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
        /// Hidden, but its body lies or stands there in the open: the commander can strike it.
        public bool Open { get; set; }
        /// How high its body reaches above its feet, for shots. 0: as its girth tells.
        public float Height { get; set; }
        /// The part of a guard's blow that hurts it. The commander's own blows always count in full.
        public float FromGuards { get; set; } = 1;
        /// Looks at a blow before it hurts and says how much more or less it does: an unguarded back, a head.
        public Func<Blow, float> Judges;
        public Vector3 Position => transform.position;
        /// The body of a creature, or null.
        public CreatureBody Body { get { if (!asked) { asked = true; body = GetComponent<CreatureBody>(); } return body; } }
        CreatureBody body;
        bool asked;
        /// The commander's blade or shot can meet it. What hides only looks like a tree or like nothing.
        public bool Strikeable(bool mine) => Alive && (!Hidden || mine && Open);

        /// How far its body reaches from its middle, in metres. Who fights it keeps that much more distance.
        public float Girth => girth;

        /// The blow that lands right now goes exactly where it was aimed.
        public static bool Aimed;

        /// From when until when it is open: its blow has come down and it has not found its balance yet, or it reels.
        public float OpenFrom { get; private set; } = -1;
        public float OpenUntil { get; private set; } = -1;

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
        public void Stagger(Vector3 from) { if (!Alive) return; OpenFrom = Time.time; OpenUntil = OpenFrom + 1.2f; Staggered?.Invoke(from); }
        public void WindUp(Life victim, float landsIn) { if (!Alive) return; OpenFrom = Time.time + landsIn + 0.05f; OpenUntil = OpenFrom + 0.8f; Winding?.Invoke(this, victim, landsIn); }

        /// The simple blow of a guard, or of anything that does not know where it strikes.
        public void TakeHit(float damage, Vector3 from)
        {
            Vector3 way = Position - from;
            way.y = 0;
            TakeHit(new Blow(Position + Vector3.up * 1.1f - (way.sqrMagnitude > 0.01f ? way.normalized : Vector3.zero) * (girth * 0.7f), way, Weapon.Sword, damage, false), from);
        }

        /// A blow at a place on its body, going some way. mine: the commander's own.
        public void TakeHit(float damage, Vector3 place, Vector3 way, Weapon weapon, bool mine) => TakeHit(new Blow(place, way, weapon, damage, mine), place - way.normalized * 3);

        void TakeHit(in Blow blow, Vector3 from)
        {
            if (!Alive) return;
            float damage = blow.damage * (blow.mine ? 1 : FromGuards);
            if (Judges != null) damage *= Judges(blow);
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
