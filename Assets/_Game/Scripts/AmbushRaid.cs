using UnityEngine;

namespace ProtectTheKing
{
    /// Creatures that try to get into the castle while the king is at home. CastleLife decides when, where and how many.
    public sealed partial class Ambushes
    {
        /// How hard they are at home, 0 to 1: the more the king has done, the more they want him.
        static float AtHome => Mathf.Clamp01((CastleLife.Raided ? 0.1f : 0) + Campaign.Done * 0.12f);

        /// One of a raid, on its way at once. Null when there are enough of them already.
        internal Creature Raider(Kind kind, Vector3 place, Vector3 towards, Band band)
        {
            var creature = Take(kind);
            if (creature == null) return null;
            foreach (var other in lairs) other.dwellers.Remove(creature);
            creature.Lurk(place, towards - place, band, kind == Kind.Stalker || kind == Kind.Wraith ? Hiding.Usual : Hiding.Fog);
            creature.Raid();
            if (kind != Kind.Stalker) creature.SetOut();
            return creature;
        }
    }

    public sealed partial class Creature
    {
        const float Smells = 23; // so near somebody has to be before it forgets the way to the king

        bool raids;
        float beatsAt, knocksAt;
        int crack; // which piece of the gate it beats on

        internal void Raid() { raids = true; crack = Random.Range(0, 5); beatsAt = knocksAt = 0; }
        internal bool Raids => raids && Lives && State != CreatureState.Fleeing;

        /// Before the gate it beats on the wood; inside it runs towards the king, until somebody is near enough to be hunted. True when that is all it does now.
        bool Raiding(King king, float now)
        {
            if (walker == null || State != CreatureState.Attacking || Kind == Kind.Stalker && !CastleLife.Loud && !CastleLife.Presses(this)) return false;
            if (knocksAt > 0 && now >= knocksAt) { knocksAt = 0; CastleGate.Strike(Kind == Kind.Zombie ? 7 : Kind == Kind.Stalker ? 11 : 5, Position); }
            Vector3 inward = CastleGate.Inward;
            bool outside = CastleGate.Shut && Vector3.Dot(Position - CastleGate.Place, inward) < 0;
            var near = Life.Nearest(Position, outside ? 5 : Smells);
            if (outside)
            {
                if (near != null && Vector3.Dot(near.Position - CastleGate.Place, inward) < 0) return false; // somebody is out here
                bool first = crack < 5;
                Vector3 right = new Vector3(inward.z, 0, -inward.x), spot = CastleGate.Place - inward * (first ? 1.15f : 3.5f) + right * ((crack - 2) * 0.95f);
                if (OnGround(spot, 2, out var ground)) spot = ground;
                float far = Walker.Flat(spot - Position).magnitude;
                if (far > 0.9f) { walker.Face(Vector3.zero); walker.GoTo(spot, Kind == Kind.Zombie ? Self.pace : Rush * 0.9f, 0.4f); if (far > 2.4f || now < beatsAt) return true; }
                walker.Stop();
                walker.Face(inward);
                if (now < beatsAt) return true;
                beatsAt = now + Random.Range(1.5f, 3.2f);
                body.Play(CreatureMove.Attack);
                knocksAt = now + 0.45f;
                if (Random.value < 0.3f) Cry(attacks);
                return true;
            }
            if (near != null) return false;
            goal = king.Position;
            body.LookAhead();
            walker.Face(Vector3.zero);
            walker.GoTo(goal, Kind == Kind.Zombie ? Self.pace * 1.2f : Rush * 0.85f, 2);
            return true;
        }
    }
}
