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
