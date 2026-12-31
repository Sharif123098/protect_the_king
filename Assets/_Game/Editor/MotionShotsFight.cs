using System;
using System.Linq;
using UnityEngine;

namespace ProtectTheKing.EditorTools
{
    /// Film strips of blows, feints and of men who are struck.
    static partial class MotionShots
    {
        static Strip Still(string name, float every, float angle) => new Strip { name = name, way = _ => (0, 0), from = 2, every = every, angle = angle };

        [BridgeCommand("blowfilm")]
        public static string Blows()
        {
            var men = new[] { Duty.Outer, Duty.Outer, Duty.Outer, Duty.Outer, Duty.Shield, Duty.Shield, Duty.Axeman, Duty.Axeman, Duty.Halberd };
            return Film("Temp/ptk_blowfilm.png", men.Select((m, i) => Still("blow " + m, 0.11f, i % 2 == 0 ? 60 : 115)).ToArray(), (put, palette, i) => Acting(put, palette, men[i], i, (f, n) => f.Play(Gesture.Attack), i % 4 + 1));
        }

        /// Blows made for a mark: high and low, near and far, from all sides; and shields and blades against blows from all sides.
        [BridgeCommand("aimfilm")]
        public static string Aimed()
        {
            Vector3 At(Figure f, float x, float y, float z) => f.transform.TransformPoint(x, y, z);
            var what = new (Duty man, string name, float every, Action<Figure> does)[]
            {
                (Duty.Shield, "from the right at the head", 0.09f, f => f.Strike(At(f, 0, 1.65f, 1.15f), 80, false, 0.42f, 1)), (Duty.Shield, "down at one that creeps", 0.09f, f => f.Strike(At(f, 0.1f, 0.4f, 1.1f), 20, false, 0.42f, 1)),
                (Duty.Banner, "from the left at the belly", 0.09f, f => f.Strike(At(f, -0.1f, 1.05f, 1.1f), -80, false, 0.42f, 1)), (Duty.Axeman, "axe, over the shoulder", 0.11f, f => f.Strike(At(f, 0, 1.3f, 1.1f), 45, false, 0.6f, 1.8f)),
                (Duty.Outer, "stab from above", 0.09f, f => f.Strike(At(f, 0, 0.5f, 1.9f), 1, true, 0.4f, 1)), (Duty.Outer, "stab at the chest", 0.09f, f => f.Strike(At(f, 0.1f, 1.3f, 1.9f), 0.4f, true, 0.4f, 1)),
                (Duty.Shield, "wards a claw from above", 0.09f, f => { f.Ward(At(f, 0.2f, 2.2f, 1), true, 0.9f); f.Meet(1.6f); }), (Duty.Banner, "wards one from the left", 0.09f, f => { f.Ward(At(f, -0.9f, 1.4f, 0.7f), true, 0.9f); f.Meet(1.2f); }),
                (Duty.Outer, "tired and hurt", 0.2f, f => { f.Tired = 1; f.Sinks = true; }),
                (Duty.Outer, "drinks", 0.3f, f => { f.Sinks = true; f.Play(Gesture.Quaff); }), (Duty.Torch, "drinks with the other hand", 0.3f, f => { f.Sinks = true; f.Play(Gesture.Quaff); }),
                (Duty.Outer, "struck down running", 0.14f, f => f.Topple(f.transform.forward * 3.5f, At(f, 0.1f, 0.5f, 0.1f), -f.transform.forward, 3, false)), (Duty.Shield, "thrown back", 0.14f, f => f.Topple(Vector3.zero, At(f, 0.1f, 1.4f, 0.1f), -f.transform.forward, 4, true))
            };
            return Film("Temp/ptk_aimfilm.png", what.Select((w, i) => Still(w.name, w.every, i % 2 == 0 ? 60 : 110)).ToArray(), (put, palette, i) => Acting(put, palette, what[i].man, i, (f, n) => what[i].does(f), 1));
        }

        [BridgeCommand("hurtfilm")]
        public static string Hurts()
        {
            var what = new (Duty man, string name, float every, Action<Figure> does)[]
            {
                (Duty.Outer, "feint", 0.1f, f => f.Play(Gesture.Feint)), (Duty.Axeman, "taunt", 0.2f, f => f.Play(Gesture.Taunt)), (Duty.Outer, "dodge", 0.08f, f => f.Play(Gesture.Dodge)),
                (Duty.Outer, "struck from before", 0.08f, f => { f.Jolt(-f.transform.forward, 1.2f); f.Play(Gesture.Hit); }), (Duty.Scout, "struck from his left", 0.08f, f => { f.Jolt(f.transform.right, 1.2f); f.Play(Gesture.Hit); }),
                (Duty.Shield, "a light one in his own blow", 0.1f, f => { f.Play(Gesture.Attack); f.Jolt(-f.transform.right, 0.6f); }),
                (Duty.Axeman, "falls, struck from before", 0.17f, f => { f.Jolt(-f.transform.forward, 1.4f); f.Play(Gesture.Die); }), (Duty.Outer, "falls, struck from the side", 0.17f, f => { f.Jolt(f.transform.right, 1.4f); f.Play(Gesture.Die); })
            };
            return Film("Temp/ptk_hurtfilm.png", what.Select((w, i) => Still(w.name, w.every, i % 2 == 0 ? 60 : 110)).ToArray(), (put, palette, i) => Acting(put, palette, what[i].man, i, (f, n) => what[i].does(f), 1));
        }

        /// He stands ready, and at two seconds he does it; before that as often as it takes to come to another blow.
        static (Transform, Action<float>, int, Stands, float, float) Acting(Func<string, GameObject> put, Material[] palette, Duty duty, int man, Action<Figure, int> does, int times)
        {
            var figure = put("Man").AddComponent<Figure>();
            figure.Setup(Role.Guard, duty, man);
            figure.Build(palette);
            figure.SetStance(Stance.Wary);
            float t = 0;
            int done = 0;
            return (figure.transform, dt => { t += dt; if (done < times && t >= (done == times - 1 ? 1.98f : 0.02f + done * 0.01f)) does(figure, done++); figure.Rehearse(dt); }, 0, null, 3.6f, 1);
        }
    }
}
