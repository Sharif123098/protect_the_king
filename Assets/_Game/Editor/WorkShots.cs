using System;
using UnityEngine;

namespace ProtectTheKing.EditorTools
{
    /// Pictures of people at work: do the hands touch what they work on, do the feet stand where they push?
    static partial class MotionShots
    {
        static readonly Strip[] works =
        {
            new Strip { name = "push", way = _ => (0, 0), from = 2.5f, every = 0.31f, angle = 75 },
            new Strip { name = "wheel", way = _ => (0, 0), from = 2.5f, every = 0.31f, angle = 215 },
            new Strip { name = "pull", way = _ => (0, 0), from = 2.5f, every = 0.31f, angle = 75 },
            new Strip { name = "haul", way = _ => (0, 0), from = 2, every = 0.2f, angle = 60 },
            new Strip { name = "winch", way = _ => (0, 0), from = 2, every = 0.27f, angle = 60 },
            new Strip { name = "ring", way = _ => (0, 0), from = 2, every = 0.3f, angle = 60 },
            new Strip { name = "lift", way = _ => (0, 0), from = 1, every = 0.35f, angle = 60 },
            new Strip { name = "climb", way = _ => (0, 0), from = 1, every = 0.2f, angle = 120 },
            new Strip { name = "dig", way = _ => (0, 0), from = 2, every = 0.42f, angle = 70 },
            new Strip { name = "pick", way = _ => (0, 0), from = 2, every = 0.28f, angle = 70 },
            new Strip { name = "chop", way = _ => (0, 0), from = 3, every = 0.28f, angle = 70 },
            new Strip { name = "hammer", way = _ => (0, 0), from = 2, every = 0.14f, angle = 60 },
            new Strip { name = "saw", way = _ => (0, 0), from = 2, every = 0.16f, angle = 60 },
            new Strip { name = "bandage", way = _ => (0, 0), from = 2, every = 0.17f, angle = 60 },
            new Strip { name = "light", way = _ => (0, 0), from = 0.2f, every = 0.25f, angle = 60 },
            new Strip { name = "stow and push", way = _ => (0, 0), from = 0.05f, every = 0.16f, angle = 150 },
            new Strip { name = "eat", way = _ => (0, 0), from = 0.3f, every = 0.25f, angle = 40 }
        };

        [BridgeCommand("workfilm")]
        public static string Works() => Film("Temp/ptk_workfilm.png", works, (put, palette, i) =>
        {
            var go = put("Man");
            var figure = go.AddComponent<Figure>();
            bool folk = i == 2 || i == 3 || i == 4 || i == 5 || i == 6 || i == 8 || i == 9 || i == 11 || i == 12 || i == 16;
            figure.Setup(folk ? Role.Worker : Role.Guard, i == 0 || i == 10 ? Duty.Axeman : i == 1 ? Duty.Outer : i == 14 ? Duty.Torch : i == 15 ? Duty.Gunner : i == 7 ? Duty.Hound : Duty.Shield, i * 3 % 9);
            figure.Build(palette);
            var stage = put("Stage").transform;
            Transform Box(Vector3 at, Vector3 size, Quaternion? turn = null)
            {
                var box = GameObject.CreatePrimitive(PrimitiveType.Cube).transform;
                box.SetParent(stage, false);
                box.localPosition = at; box.localScale = size; box.localRotation = turn ?? Quaternion.identity;
                box.GetComponent<Renderer>().sharedMaterial = palette[0];
                return box;
            }
            float t = 0;
            Action<float> with = null;
            Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
            switch (i)
            {
                case 0: case 15: Box(V(-0.14f, 1, 0.77f), V(0.05f, 2, 0.05f)); Box(V(0.14f, 1, 0.77f), V(0.05f, 2, 0.05f)); figure.Work(Labour.Push, V(-0.14f, 1.3f, 0.74f), V(0.14f, 1.27f, 0.74f)); break;
                case 1:
                    var wheel = put("Wheel"); wheel.AddComponent<MeshFilter>().sharedMesh = CartBody.Wheel("Shot Wheel", CartBody.RearWheel, true); wheel.AddComponent<MeshRenderer>().sharedMaterial = palette[0];
                    wheel.transform.SetPositionAndRotation(V(-0.06f, 0.62f, 0.58f), Quaternion.Euler(0, 90, 0));
                    figure.Work(Labour.Wheel, V(-0.49f, 0.86f, 0.5f), V(0.15f, 1.15f, 0.5f)); break;
                case 2: Box(V(0, 1, 1.5f), V(0.03f, 0.03f, 1.7f)); figure.Work(Labour.Pull, V(0.02f, 1, 0.85f), V(0.02f, 1, 0.7f)); break;
                case 3: Box(V(0, 1.6f, 0.45f), V(0.03f, 2.4f, 0.03f)); figure.Work(Labour.Haul, V(0, 1.85f, 0.45f), V(0, 1.15f, 0.45f)); break;
                case 4:
                    var crank = put("Crank").transform; crank.position = V(0, 1, 0.55f);
                    Box(V(0, 1, 0.62f), V(0.9f, 0.05f, 0.05f)); Box(V(0, 0, 0.22f), V(0.5f, 0.04f, 0.04f)).SetParent(crank, false);
                    figure.Work(Labour.Winch, crank, V(-0.16f, 0, 0.22f), V(0.16f, 0, 0.22f)); with = dt => crank.localRotation = Quaternion.Euler(figure.WorkBeat * 360, 0, 0); break;
                case 5:
                    var rope = put("Rope").transform; Box(V(0, 0.9f, 0), V(0.035f, 2, 0.035f)).SetParent(rope, false);
                    figure.Work(Labour.Ring, rope, V(0, 0.13f, 0), V(0, 0, 0)); with = dt => rope.position = V(0, 1.3f + 0.27f * Mathf.Cos(figure.WorkBeat * Mathf.PI * 2), 0.36f); break;
                case 6:
                    var load = put("Load").transform; Box(V(0, 0, 0), V(0.4f, 0.3f, 0.3f)).SetParent(load, false);
                    figure.Work(Labour.Lift, load, V(-0.22f, -0.05f, 0), V(0.22f, -0.05f, 0)); with = dt => load.position = V(0, Mathf.Lerp(0.17f, 1.05f, Mathf.SmoothStep(0, 1, (t - 1.6f) / 1.6f)), 0.46f); break;
                case 7:
                    for (int r = 0; r < 14; r++) Box(V(0, r * 0.3f, 0.4f), V(0.45f, 0.035f, 0.035f)); foreach (float x in new[] { -0.23f, 0.23f }) Box(V(x, 2, 0.4f), V(0.04f, 4.2f, 0.05f));
                    figure.Work(Labour.Climb, V(0, 0, 0.4f), V(0, 4, 0.4f)); with = dt => { if (t > 0.6f) go.transform.position += Vector3.up * (0.62f * dt); }; break;
                case 8: Box(V(0, 0.0f, 0.95f), V(0.5f, 0.05f, 0.4f)); figure.Hold(Held.Spade); figure.Work(Labour.Dig, V(0, 0, 0.85f), V(0, 0.02f, 0.85f)); break;
                case 9: Box(V(0, 0.2f, 1.2f), V(0.6f, 0.4f, 0.5f)); figure.Hold(Held.Pick); figure.Work(Labour.Pick, V(0, 0.4f, 1), V(0, 0.4f, 1)); break;
                case 10: Box(V(0, 0.24f, 1.15f), V(1.6f, 0.42f, 0.42f)); figure.Work(Labour.Chop, V(0, 0.45f, 1.05f), V(0, 0.45f, 1.05f)); break;
                case 11: Box(V(0, 0.39f, 0.62f), V(0.3f, 0.78f, 0.24f)); figure.Hold(Held.Hammer); figure.Work(Labour.Hammer, V(-0.13f, 0.84f, 0.58f), V(0.02f, 0.8f, 0.6f)); break;
                case 12: Box(V(0, 0.7f, 0.85f), V(1.2f, 0.2f, 0.2f)); figure.Hold(Held.Saw); figure.Work(Labour.Saw, V(-0.24f, 0.83f, 0.8f), V(0.06f, 0.9f, 0.5f)); break;
                case 13: Box(V(0, 0.12f, 0.47f), V(1.2f, 0.22f, 0.32f)); figure.Work(Labour.Bandage, V(-0.05f, 0.27f, 0.45f), V(0.05f, 0.27f, 0.45f)); break;
                case 16: figure.Hold(Held.Bread); with = dt => { if (t - dt < 0.3f && t >= 0.3f) figure.Play(Gesture.Eat); }; break;
                case 14: Box(V(0, 0.55f, 0.75f), V(0.3f, 1.1f, 0.3f)); figure.Work(Labour.Light, V(0, 1.15f, 0.72f), V(0, 1.15f, 0.72f)); break;
            }
            return (go.transform, dt => { t += dt; with?.Invoke(dt); figure.Rehearse(dt); }, 2, figure.Stands, i == 7 ? 4.6f : 3.4f, 1);
        });

        static readonly Strip[] newer =
        {
            new Strip { name = "load", way = _ => (0, 0), from = 0.3f, every = 0.42f, angle = 70 },
            new Strip { name = "carry", way = t => (1.2f, 0), from = 1, every = 0.2f, angle = 60 },
            new Strip { name = "fish", way = _ => (0, 0), from = 0.2f, every = 0.5f, angle = 75 },
            new Strip { name = "help up", way = _ => (0, 0), from = 0.9f, every = 0.36f, angle = 40 },
            new Strip { name = "lean walk", way = _ => (0.95f, 0), from = 2, every = 0.25f, angle = 12 },
            new Strip { name = "lean back", way = _ => (0.95f, 0), from = 2, every = 0.25f, angle = 200 },
            new Strip { name = "drink", way = _ => (0, 0), from = 0.4f, every = 0.5f, angle = 100 }
        };

        /// Loading, fishing, helping a wounded man, and water for the horse.
        [BridgeCommand("workfilm2")]
        public static string NewWorks() => Film("Temp/ptk_workfilm2.png", newer, (put, palette, i) =>
        {
            var go = put("Man");
            var figure = go.AddComponent<Figure>();
            figure.Setup(i == 2 ? Role.King : i < 3 || i == 6 ? Role.Worker : Role.Guard, Duty.Outer, 3);
            figure.Build(palette);
            float t = 0;
            Action<float> with = null;
            Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
            if (i < 2)
            {
                var load = put("Load").transform; load.gameObject.AddComponent<MeshFilter>().sharedMesh = TownThings.Of(Held.Crate); load.gameObject.AddComponent<MeshRenderer>().sharedMaterial = palette[0];
                Vector3 C(Vector3 at) => at - V(-0.2f, 0.09f, 0.06f);
                Vector3 belly = V(0, 1.02f, 0.36f);
                if (i == 0) load.position = C(V(0, 0.12f, 0.5f));
                figure.Work(Labour.Load, load, V(-0.41f, 0.06f, 0.06f), V(0.01f, 0.06f, 0.06f), 0.7f);
                with = dt =>
                {
                    if (i == 1) { load.SetPositionAndRotation(go.transform.TransformPoint(C(belly)), go.transform.rotation); return; }
                    float up = Mathf.SmoothStep(0, 1, (t - 1) / 1.15f), far = Mathf.SmoothStep(0, 1, (t - 3) / 1.1f);
                    load.position = C(Vector3.Lerp(Vector3.Lerp(V(0, 0.12f, 0.5f), belly, up), V(0, 1.09f, 0.72f), far) + V(0, 0.16f, 0) * Mathf.Sin(far * Mathf.PI));
                };
            }
            else if (i == 2) { figure.Hold(Held.Rod); float[] at = { 0.02f, 0.05f, 0.08f, 0.1f, 0.4f, 0.815f, 0.836f, 0.853f }; with = dt => { float s = Mathf.Clamp((t - 0.2f) / 0.5f, 0, at.Length - 1.001f); int n = (int)s; figure.Work(Labour.Fish, V(0, -0.5f, 5), V(0, -0.5f, 5), 1, 1 + Mathf.Lerp(at[n], at[n + 1], s - n)); }; }
            else if (i < 6)
            {
                var two = put("Hurt");
                var hurt = two.AddComponent<Figure>();
                hurt.Setup(Role.Guard, i == 5 ? Duty.Axeman : Duty.Shield, 1);
                hurt.Build(palette);
                two.transform.position = V(0.47f, 0, 0.03f);
                if (i == 3) { hurt.Play(Gesture.Die); for (int k = 0; k < 90; k++) hurt.Rehearse(Dt); }
                bool rose = i != 3;
                with = dt =>
                {
                    if (!rose && t > 1) { rose = true; hurt.Rise(2.3f); }
                    if (i > 3) two.transform.SetPositionAndRotation(go.transform.TransformPoint(0.47f, 0, 0.03f), go.transform.rotation);
                    if (rose) hurt.Work(Labour.Leaned, go.transform, V(-0.17f, 1.43f, 0.05f), V(0, 1.1f, 0.2f), 0.5f);
                    hurt.Rehearse(dt);
                    bool up = i > 3 || t > 2.8f;
                    figure.Work(Labour.Support, up ? hurt.Hand(false) : hurt.Chest(V(-0.2f, 0.12f, 0.05f)), up ? hurt.Waist(V(0.06f, 0.1f, -0.15f)) : hurt.Chest(V(-0.12f, 0.02f, -0.12f)), 0.6f);
                };
            }
            else
            {
                var child = put("Horse"); var horse = child.AddComponent<Horse>(); horse.Setup(1, false); horse.Build(palette[0]);
                Vector3 mouth = V(0, 0.72f, 0.5f);
                child.transform.SetPositionAndRotation(V(1.62f, 0, 0.75f), Quaternion.Euler(0, -90, 0));
                var load = put("Bucket").transform; load.gameObject.AddComponent<MeshFilter>().sharedMesh = TownThings.Of(Held.Bucket); load.gameObject.AddComponent<MeshRenderer>().sharedMaterial = palette[0];
                load.SetPositionAndRotation(mouth + V(0, 0.34f, 0), Quaternion.Euler(14, 0, 0));
                figure.Work(Labour.Load, load, V(-0.145f, -0.28f, 0), V(0.145f, -0.28f, 0), 0.7f);
                with = dt => { horse.Drink(mouth + V(0, 0.06f, 0)); horse.Rehearse(dt); };
            }
            return (go.transform, dt => { t += dt; with?.Invoke(dt); figure.Rehearse(dt); }, 2, figure.Stands, i == 6 ? 5 : i > 3 ? 2.9f : 3.4f, 1);
        });

        /// The stuck carriage with all who push, from six sides.
        [BridgeCommand("pushshots")]
        public static string Pushers() => FigureShots.Render("Temp/ptk_push.png", 12, 38, (i, put, eye, palette) =>
        {
            var cart = put("Cart").AddComponent<Cart>();
            cart.Build(palette, 0);
            Duty[] kinds = { Duty.Axeman, Duty.Shield, Duty.Outer, Duty.Gunner, Duty.Halberd };
            var men = new Figure[5];
            for (int k = 0; k < 5; k++)
            {
                var go = put("Man " + k);
                go.transform.SetPositionAndRotation(cart.StandAt(k, out var way), Quaternion.LookRotation(way));
                men[k] = go.AddComponent<Figure>();
                men[k].Setup(Role.Guard, kinds[k], k * 2 + 1);
                men[k].Build(palette);
            }
            float phase = i < 6 ? 0.42f : 0.98f; // at the strongest, and between two heaves
            for (float t = 0; t < 3; t += Dt)
                for (int k = 0; k < 5; k++) { var kind = cart.WorkAt(k, out var l, out var r); men[k].Work(kind, cart.Hull, l, r, 1, t * 0.4f + phase - 0.2f + 1); men[k].Rehearse(Dt); }
            float[] turns = { 180, 215, 130, 255, 100, 178 };
            var at = new Vector3(i % 6 == 4 ? 1.2f : i % 6 == 3 ? -1.2f : 0, 0.95f, i % 6 == 3 || i % 6 == 4 ? -1.9f : -2.9f);
            eye.transform.position = at + Quaternion.Euler(0, turns[i % 6], 0) * Vector3.forward * (i % 6 == 5 ? 3.4f : 4.4f) + Vector3.up * (i % 6 == 5 ? 3.4f : 0.5f);
            eye.transform.LookAt(at);
            return null;
        });
    }
}
