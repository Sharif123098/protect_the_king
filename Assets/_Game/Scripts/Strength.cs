using System;
using UnityEngine;

namespace ProtectTheKing
{
    /// Every kind of man fights in his own way: how hard and how often he strikes, what he can bear, and which creature he is made for.
    public sealed partial class Guard
    {
        readonly struct Strong
        {
            /// Of a blow, of the time between two blows, and of what a blow against him takes. 1 is usual.
            public readonly float Hit, Every, Takes;
            /// Against these he is better by Edge, against those worse by half as much. -1: nobody.
            public readonly int For, Against;
            public readonly float Edge;
            public Strong(float hit, float every, float takes, int for_ = -1, float edge = 1, int against = -1) { Hit = hit; Every = every; Takes = takes; For = for_; Edge = edge; Against = against; }
        }
        const int Crawlers = (int)Kind.Crawler, Stalkers = (int)Kind.Stalker, Fiends = (int)Kind.Rootfiend, Wraiths = (int)Kind.Wraith, Dead = (int)Kind.Zombie;

        /// In the order of Duty.
        static readonly Strong[] strengths =
        {
            new Strong(0.8f, 1.2f, 0.72f, Dead, 1.25f), // Shield: bears much, strikes seldom
            new Strong(0.85f, 1.05f, 1.2f, Crawlers, 1.25f), // Outer: brave, but one alone is not enough
            new Strong(0.6f, 1.15f, 1.2f, Wraiths, 2.2f), // Torch: what is not of this world fears his fire
            new Strong(0.8f, 0.62f, 1.15f, Crawlers, 1.3f, Fiends), // Scout: two quick knives
            new Strong(0.7f, 1.1f, 0.9f), // Banner
            new Strong(0.7f, 1, 1.15f, Crawlers, 1.3f, Fiends), // Archer
            new Strong(0.7f, 1.1f, 1.1f, Stalkers, 1.45f, Wraiths), // Gunner
            new Strong(2.1f, 1.45f, 1, Fiends, 1.7f, Crawlers), // Axeman: slow, but it falls like a tree
            new Strong(1.1f, 0.9f, 0.9f, Dead, 1.4f), // Rider
            new Strong(0.7f, 1.1f, 1.1f, Fiends, 1.3f, Wraiths), // Crossbow
            new Strong(1.25f, 1.25f, 0.95f, Stalkers, 1.6f), // Halberd
            new Strong(0.8f, 0.8f, 1, Crawlers, 1.2f), // Hound
            new Strong(0.6f, 1.2f, 1.1f, Dead, 1.6f), // Monk
            new Strong(0.6f, 1.1f, 1.1f), // Drummer
            new Strong(0.7f, 1.1f, 1.1f, Fiends, 1.35f), // Alchemist
        };

        ref readonly Strong Might => ref strengths[Mathf.Min((int)duty, strengths.Length - 1)];

        /// How good he is with a blade, and how long he needs for a blow.
        float Skill => Might.Hit;
        float Slowness => Might.Every * Courage(Position);

        /// How well his arms suit this enemy.
        float Edge(Threat t)
        {
            ref readonly var m = ref Might;
            if (t == null || m.For < 0 || t.Body == null) return 1;
            int kind = (int)t.Body.Kind;
            return kind == m.For ? m.Edge : kind == m.Against ? 1 / (1 + (m.Edge - 1) * 0.6f) : 1;
        }

        /// What a creature's blow takes from a man on foot in the dark: more than its nature says, so that nobody shrugs it off.
        const float Toll = 1.15f;

        float Bears(float hurt, Vector3 from)
        {
            struckFrom = from;
            struckBy = hurt = Soften(hurt, from) * Might.Takes * Toll;
            return hurt;
        }

        /// For tests and pictures.
        internal static string TellStrengths()
        {
            var words = new System.Text.StringBuilder();
            foreach (Duty d in Enum.GetValues(typeof(Duty)))
            {
                var m = strengths[(int)d];
                words.Append("\n  ").Append(d).Append(": per second ").Append((m.Hit / m.Every).ToString("0.00")).Append(", takes ").Append(m.Takes.ToString("0.00")).Append(m.For < 0 ? "" : ", x" + m.Edge.ToString("0.00") + " vs " + (Kind)m.For);
            }
            return words.ToString();
        }
    }
}
