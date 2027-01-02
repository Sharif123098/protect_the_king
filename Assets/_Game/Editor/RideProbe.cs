using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace ProtectTheKing.EditorTools
{
    /// Measures how smoothly the carriage drives: how much its speed swings while nobody has asked for another one, and how jerkily it turns. Words: ride begin, ride tell.
    static class RideProbe
    {
        static bool on;
        static readonly List<float> speeds = new List<float>();
        static Vector3 was;
        static float yaw, horses, turned, horsesTurned, jerk, horsesJerk, time, path, steps, next;
        static string trace;

        internal static string Do(string what)
        {
            var cart = Cart.Instance;
            if (what == "begin") { on = true; speeds.Clear(); was = cart.transform.position; yaw = cart.transform.eulerAngles.y; horses = Yaw(cart); turned = horsesTurned = jerk = horsesJerk = time = path = steps = next = 0; trace = ""; return "watching the ride"; }
            on = false;
            if (time <= 0 || speeds.Count == 0) return "RIDE nothing";
            float mean = speeds.Average(), swing = Mathf.Sqrt(speeds.Average(v => (v - mean) * (v - mean))), change = 0;
            for (int i = 1; i < speeds.Count; i++) change += Mathf.Abs(speeds[i] - speeds[i - 1]);
            return "RIDE " + time.ToString("0") + " s, " + path.ToString("0") + " m, speed " + mean.ToString("0.00") + " from " + speeds.Min().ToString("0.00") + " to " + speeds.Max().ToString("0.00") + ", swing " + swing.ToString("0.00") + ", up and down " + (change / time).ToString("0.00") + " m/s per s"
                + "; jerk of turning: carriage " + (jerk / time).ToString("0") + ", what pulls it " + (horsesJerk / time).ToString("0") + " deg/s per s; speeds" + trace;
        }

        static float Yaw(Cart cart) => cart.transform.Find("Body/Shafts") is Transform shafts ? shafts.eulerAngles.y : 0;

        internal static void Frame()
        {
            var cart = Cart.Instance;
            float dt = Time.deltaTime;
            if (!on || cart == null || dt <= 0) return;
            time += dt; steps += dt;
            if (steps < 0.1f) return; // ten times a second: what an eye sees, not what a single frame does
            Vector3 at = cart.transform.position;
            float went = Walker.Flat(at - was).magnitude, y = cart.transform.eulerAngles.y, h = Yaw(cart), t = Mathf.DeltaAngle(yaw, y) / steps, ht = Mathf.DeltaAngle(horses, h) / steps;
            speeds.Add(went / steps); path += went;
            if (speeds.Count > 1) { jerk += Mathf.Abs(t - turned); horsesJerk += Mathf.Abs(ht - horsesTurned); }
            turned = t; horsesTurned = ht; was = at; yaw = y; horses = h;
            if (time > next) { next += 0.5f; trace += " " + (went / steps).ToString("0.0"); }
            steps = 0;
        }
    }
}
