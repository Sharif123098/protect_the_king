using UnityEngine;

namespace ProtectTheKing
{
    /// The long closed carriage behind the closed engine: its sliding doors, and the ladder to the deck on its roof, from where the commander keeps watch and shoots over everybody's heads.
    public sealed partial class Cart
    {
        const float LadderTime = 1.5f, HatchReach = 1.15f; // seconds, metres
        float rung = -1; // 0 to 1: how far he is on the ladder, -1: not on it
        bool rises;
        Vector2 rungFrom;

        bool Saloon => engine != null && engine.Saloon;
        /// The commander stands on the roof. Nothing on the ground reaches him there, but he does not guard the door either.
        internal bool OnRoof { get; private set; }
        /// Where one stands on the roof, in the space of the Hull.
        internal float RoofHigh => Saloon ? SaloonShape.Deck + 0.02f : 3.36f;

        /// Up the ladder from the room of the guard, or down again.
        internal void TakeLadder(bool up)
        {
            if (!Saloon || !Seated || Driving || rung >= 0 || OnRoof == up) return;
            rises = up;
            rung = 0;
            rungFrom = feet;
            OnRoof = false;
            Sounds.Play(Noise.CartRoll, body.TransformPoint(new Vector3(0.9f, SaloonShape.Deck, -2.1f)), 0.5f);
        }

        /// He leaves the carriage altogether.
        void LeaveRoof() { OnRoof = false; rung = -1; }

        /// What he can do on the roof. True when nothing else counts up there.
        bool Aloft(bool pressed)
        {
            if (rung >= 0) return true;
            if (!OnRoof) return false;
            if (Vector2.Distance(feet, SaloonShape.Landing) > HatchReach) return true;
            Prompt = Controls.Tell(Act.Use, "climb down");
            if (Prompts.Offer(Prompt) && pressed) TakeLadder(false);
            return true;
        }

        /// Where his middle is on the ladder now: to its foot, straight up through the hatch, and a step aside.
        Vector3 OnLadder(float dt)
        {
            rung += dt / LadderTime;
            float k = Mathf.Clamp01(rung), high = rises ? k : 1 - k;
            Vector2 foot = SaloonShape.Foot, landing = SaloonShape.Landing, below = rises ? rungFrom : foot, above = rises ? landing : rungFrom;
            const float low = CartBody.Floor + 1, top = SaloonShape.Deck + 1;
            var at = high < 0.15f ? Flat(Vector2.Lerp(below, foot, high / 0.15f), low) : high < 0.8f ? Flat(foot, Mathf.Lerp(low, top, (high - 0.15f) / 0.65f)) : Flat(Vector2.Lerp(foot, above, Mathf.SmoothStep(0, 1, (high - 0.8f) / 0.2f)), top);
            if (rung >= 1)
            {
                rung = -1;
                OnRoof = rises;
                feet = rises ? landing : foot;
            }
            return body.TransformPoint(at);
        }
        static Vector3 Flat(Vector2 at, float y) => new Vector3(at.x, y, at.y);

        /// The outer doors open before whoever comes or goes, and for robbers who have a hold of the carriage. At home they stand open for those who load it.
        void SlideDoors(float dt)
        {
            if (!Saloon) return;
            bool stands = !Carries, outside = CanSit && player != null, ahead = outside && transform.InverseTransformPoint(player.position).z > 0.6f, comes = Seated && climbed < 1;
            bool tail = stands || gripped || Forced || outside && !ahead || comes && feet.y < 0, sides = stands || ahead || comes && feet.y > 0;
            if (engine.Slide(tail, sides, rung >= 0, dt)) Sounds.Play(Noise.CartRoll, transform.position + Vector3.up * 1.8f, 0.45f);
        }
    }
}
