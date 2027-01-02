using UnityEngine;

namespace ProtectTheKing
{
    /// What pulls the carriage: the two horses, or the steam engine from the shop. It knows no fear and climbs better, its steam lasts longer but comes back more slowly, and the whole forest hears it.
    /// It is only changed at home. There the horses wait at their rail with either of them, so the stable has its work; on the road with the engine they are not there and cost nothing.
    public sealed partial class Cart
    {
        const float WhistleHeard = 34; // metres
        Engine engine;
        Goods pull = Goods.First(Shelf.Pull);
        bool settledPull, onEngine, ran;
        float engineYaw, pitch, hotter, hot, whistleAt;

        /// The engine pulls.
        internal bool Steams => engine != null && engine.There;
        /// From how far one hears the king come.
        internal float Loud => Mathf.Abs(speed) > 0.4f ? pull.Loud : Goods.First(Shelf.Pull).Loud;
        /// For tests.
        internal string TellEngine() => "steams " + Steams + ", hot " + hot.ToString("0.00") + ", steam " + wind.ToString("0.00") + ", rim " + (engine != null ? engine.Turns : 0).ToString("0.00") + " m/s, road " + speed.ToString("0.00") + ", heard " + Loud + " m, hitch " + Hitched.ToString("0") + ", feet " + feet.ToString("0.00") + ", on engine " + onEngine + ", horses there " + horses[0].gameObject.activeSelf;
        float Hitched => Mathf.DeltaAngle(transform.eulerAngles.y, horseYaw);

        /// For pictures in the editor: the engine as it stands in a bend, its wheels turned so far.
        internal void Rehearse(float hitch, float rolled, int number = 1)
        {
            engine = Engine.On(body);
            engine.Show(number);
            foreach (var horse in horses) horse.gameObject.SetActive(false);
            engine.Root.localRotation = Quaternion.Euler(0, hitch, 0);
            engine.Roll(rolled, 0, 0, 1);
            Engine.Seat(coachman);
        }

        /// Takes what was chosen in the shop: when the world begins, and later only at home.
        void Choose()
        {
            if (settledPull && !Campaign.AtCastle) return;
            settledPull = true;
            int number = Purse.Worn(Shelf.Pull).Number;
            if (number > 0 || engine != null) { engine = Engine.On(body); engine.Show(number); engine.Carry(lamp, Purse.Worn(Shelf.Front).Number > 0); }
            pull = Goods.Of(Shelf.Pull, Steams ? number : 0);
            if (Campaign.AtCastle) return;
            hot = hotter = Steams ? 1 : 0;
            foreach (var horse in horses) horse.gameObject.SetActive(!Steams);
        }

        /// The fire is lit, and some time later there is steam.
        internal void Stoke() { if (!Steams || hotter > 0) return; hotter = 1; Sounds.Play(Noise.FireUp, engine.Root.position + Vector3.up, 0.8f); }
        /// What pulls it stands there and can go.
        internal bool Pulled => Steams ? hot >= 1 : !loose[0] && !loose[1];

        /// Everything for the road at once. The horses stay at the rail; what was not at home is put away.
        void FireNow()
        {
            hot = hotter = 1;
            for (int i = 0; i < 2; i++) if (loose[i]) horses[i].transform.SetParent(null, true); else horses[i].gameObject.SetActive(false);
        }

        /// The horses cry, or the engine lets off steam or whistles.
        void Cry(float loud, int horse = 0, bool whistles = false)
        {
            if (!Steams) { Sounds.Play(Noise.HorseCall, horses[horse].transform.position + Vector3.up * 2, loud); return; }
            if (hot <= 0) return;
            if (!whistles) { engine.Jet(0.5f + loud * 0.3f); Sounds.Play(Noise.Steam, engine.Root.TransformPoint(EngineShape.Cock), loud); return; }
            Whistle(loud);
        }

        /// Something great goes about near them.
        internal void Fright() { if (Steams) return; Scare(); Cry(1); }

        /// One hears it far away, and not only our men do.
        internal void Whistle(float loud = 1.6f)
        {
            if (!Steams || Time.time < whistleAt) return;
            whistleAt = Time.time + 6;
            Vector3 at = engine.Root.TransformPoint(EngineShape.Whistle);
            Sounds.Play(Noise.Whistle, at, loud);
            MistField.Smoke(at, Vector3.up * 2.6f, 0.7f, 1.2f, 5.9f, 2.2f);
            if (Carries) Creature.Heard(at, WhistleHeard);
        }

        /// Every frame: it stands on the road before the hinge, leans with the ground under its great wheels, and works.
        void Steam(Vector3 hinge, float dt)
        {
            float ahead = EngineShape.Driver.z;
            if (Carries && Time.time >= nextTread)
            {
                nextTread = Time.time + 0.1f;
                Vector3 at = hinge + Quaternion.Euler(0, horseYaw, 0) * Vector3.forward * ahead;
                if (Physics.Raycast(at + Vector3.up * 1.6f, Vector3.down, out var hit, 3.4f, ~(1 << 2), QueryTriggerInteraction.Ignore) && hit.normal.y > 0.6f && !(hit.collider is CharacterController)) treads = Mathf.Clamp(hit.point.y - transform.position.y, -1.4f, 1.4f);
            }
            Vector3 foot = body.TransformPoint(new Vector3(0, 0, CartBody.Hitch));
            pitch = Mathf.Lerp(pitch, -Mathf.Atan2(treads - (foot.y - transform.position.y), ahead) * Mathf.Rad2Deg, 1 - Mathf.Exp(-5 * dt));
            engine.Root.SetPositionAndRotation(foot, Quaternion.Euler(pitch + jolt * 0.2f, horseYaw, body.localEulerAngles.z + jolt * 0.35f));
            hot = Mathf.MoveTowards(hot, hotter, dt / 9);
            float moved = Carries && Time.deltaTime > 0 ? speed * dt : 0, slips = Stuck && !gripped && hot > 0 ? dt * 3.2f * Mathf.Max(0, Mathf.Sin(heaveAt * Mathf.PI * 2)) : 0;
            if (engine.Roll(moved, slips, hot, dt)) Sounds.Play(Noise.Chuff, engine.Root.TransformPoint(EngineShape.Chimney), Mathf.Lerp(0.6f, 1.25f, Mathf.Abs(engine.Turns) / 4.5f));
            bool runs = Mathf.Abs(speed) > 1;
            if (ran && Mathf.Abs(speed) < 0.35f) { ran = false; Cry(0.9f); } // it stops, and lets off its steam
            else if (runs) ran = true;
            if (Carries) foreach (var horse in horses) if (horse.gameObject.activeSelf && (horse.transform.position - transform.position).sqrMagnitude > 2500) horse.gameObject.SetActive(false); // their rail is out of sight
        }
        float nextTread, treads;

        /// Whoever stands on the engine goes with it as soon as he is over its plate. before: where the carriage looked in the last frame, turned: how far the commander is turned now.
        void GoAlong(float before, ref float turned)
        {
            float was = engineYaw;
            engineYaw = horseYaw;
            if (!Steams) { onEngine = false; return; }
            bool on = CartBody.FromHinge(feet, Hitched).y > 0.35f;
            if (on && onEngine)
            {
                feet = CartBody.ToDeck(CartBody.FromHinge(feet, Mathf.DeltaAngle(before, was)), Hitched);
                turned = Mathf.DeltaAngle(was, horseYaw);
            }
            onEngine = on;
        }

        /// A place on the deck in the world, for his middle.
        Vector3 Stands(Vector2 at)
        {
            if (!onEngine) return body.TransformPoint(new Vector3(at.x, (OnRoof ? SaloonShape.Deck : CartBody.Floor) + 1, at.y));
            var local = CartBody.FromHinge(at, Hitched);
            return engine.Root.TransformPoint(new Vector3(local.x, CartBody.Floor + 1, local.y));
        }

        /// Up the steps to the balcony, over the plate into the cab, and onto the seat.
        void ClimbCab(Transform man, float dt)
        {
            float side = -CartBody.Side;
            Vector3 foot = new Vector3(side - 0.35f, 0, 2.45f), up = new Vector3(-0.6f, CartBody.Floor, 2.35f), over = new Vector3(0, CartBody.Floor, CartBody.Hitch + 0.2f), cab = new Vector3(-0.1f, CartBody.Floor, CartBody.Hitch + 1.5f);
            float k = Mathf.Clamp01(climbs) * 4;
            Vector3 a = k < 1 ? bench : k < 2 ? foot : k < 3 ? up : over, b = k < 1 ? foot : k < 2 ? up : k < 3 ? over : cab;
            float part = k >= 4 ? 1 : k - Mathf.Floor(k);
            man.localPosition = Vector3.Lerp(a, b, part) + Vector3.up * (k >= 1 && k < 2 ? 0.15f * Mathf.Sin(part * Mathf.PI) : 0);
            Vector3 way = Walker.Flat(b - a);
            if (way.sqrMagnitude > 0.02f) man.localRotation = Quaternion.Slerp(man.localRotation, Quaternion.LookRotation(way), 1 - Mathf.Exp(-9 * dt));
        }
    }
}
