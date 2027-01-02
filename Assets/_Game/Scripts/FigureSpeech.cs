using System.Collections.Generic;
using UnityEngine;

namespace ProtectTheKing
{
    /// What the hands say along with the words.
    enum Tone { Plain, Asks, Heart, Denies, There, Stress, Counts, Pleads, Mourns }

    /// Faces that live: who speaks moves his mouth, everybody blinks, and the hands fit to what is being said.
    public sealed partial class Figure
    {
        const float FaceSeen = 13;

        static readonly List<Figure> all = new List<Figure>();

        float speaksUntil, blinkAt, mouthNow, lidsNow, faceSeed;
        int mouthAt, lidsAt; // the two forms that FigureBody gives a face, or -1
        bool faced;

        void OnEnable() { all.Add(this); blinkAt = Time.time + Random.Range(0.5f, 4f); faceSeed = Random.Range(0, 90f); }

        /// His mouth moves for so long.
        internal void Speaks(float seconds) => speaksUntil = Time.time + seconds;

        /// Whoever stands where a voice comes from.
        internal static void SpeaksAt(Vector3 place, float seconds)
        {
            Figure best = null;
            float least = 1.6f * 1.6f;
            foreach (var one in all)
            {
                Vector3 off = one.transform.position - place;
                float far = off.x * off.x + off.z * off.z;
                if (far < least && Mathf.Abs(off.y) < 3 && !one.dead && one.role != Role.Dummy) { least = far; best = one; }
            }
            if (best != null) best.Speaks(seconds);
        }

        /// For pictures: a face as it looks for a moment.
        internal void Grimace(float mouth, float lids)
        {
            foreach (var (form, much) in new[] { ("Mouth", mouth), ("Lids", lids) }) { int at = skin.sharedMesh.GetBlendShapeIndex(form); if (at >= 0) skin.SetBlendShapeWeight(at, much * 100); }
        }

        /// Says a line of the story: mouth, hands and head.
        internal void Tell(string words, float seconds)
        {
            Speaks(seconds);
            Play(Gesture.Talk);
            if (motion != null) motion.Says(ToneOf(words), Mathf.Clamp(seconds, 1.8f, 7));
        }

        static readonly (Tone tone, string[] signs)[] signs =
        {
            (Tone.Pleads, new[] { "please", "beg ", "help", "come back", "save ", "mercy", "promise" }),
            (Tone.Mourns, new[] { "dead", "died", "grave", "buried", "sick", "fever", "lost", "sorry", "forgive", "alone", "weep", "tears" }),
            (Tone.There, new[] { "there", "forest", "road", "behind", "over the", "castle", "village", "mountain", "outside", "captain" }),
            (Tone.Counts, new[] { "two ", "three", "four", "five", "seven", "eight", "ten ", "first", "every ", "nights", "days" }),
            (Tone.Heart, new[] { " my ", "my ", "heart", "love", "thank", "i will", "i have", "wife", "god " })
        };

        static Tone ToneOf(string words)
        {
            string low = words.ToLowerInvariant();
            if (low.StartsWith("no") && (low.Length < 3 || !char.IsLetter(low[2])) || low.Contains("never") || low.Contains("nobody") || low.Contains("nothing")) return Tone.Denies;
            if (low.EndsWith("?")) return Tone.Asks;
            foreach (var (tone, any) in signs) foreach (string sign in any) if (low.Contains(sign)) return tone;
            return low.EndsWith("!") ? Tone.Stress : Tone.Plain;
        }

        /// Called when he has been posed. Only near faces move, and a form is only told when it changes.
        void Mimic(float away)
        {
            if (!faced) { faced = true; mouthAt = near != null ? near.GetBlendShapeIndex("Mouth") : -1; lidsAt = near != null ? near.GetBlendShapeIndex("Lids") : -1; }
            if (mouthAt < 0 || rough) return;
            float now = Time.time, mouth = 0, lids = 0;
            if (dead) { lids = fallen > 0.5f ? 1 : 0; mouth = 0.35f * lids; }
            else if (away < FaceSeen)
            {
                if (now < speaksUntil || motion.Talks)
                {
                    // Syllables of different width, words, and a breath between two thoughts.
                    float word = Mathf.Clamp01(Mathf.PerlinNoise(now * 1.35f, faceSeed) * 3.4f - 0.75f), syllable = Mathf.Abs(Mathf.Sin(now * 13.5f + 3 * Mathf.PerlinNoise(faceSeed, now * 2)));
                    mouth = word * syllable * (0.45f + 0.55f * Mathf.PerlinNoise(now * 5, faceSeed + 7));
                }
                else if (motion.Strained) mouth = 0.3f + 0.15f * Mathf.Sin(now * 5); // out of breath
                if (now > blinkAt)
                {
                    float t = (now - blinkAt) / 0.17f;
                    lids = t < 1 ? 1 - Mathf.Abs(t * 2 - 1) : 0;
                    if (t >= 1) blinkAt = now + (Random.value < 0.15f ? 0.12f : Random.Range(1.8f, 6)); // at times twice in a row
                }
            }
            if (Mathf.Abs(mouth - mouthNow) > 0.015f || mouth == 0 && mouthNow > 0) skin.SetBlendShapeWeight(mouthAt, (mouthNow = mouth) * 100);
            if (lidsAt < 0) return;
            if (Mathf.Abs(lids - lidsNow) > 0.015f || lids == 0 && lidsNow > 0) skin.SetBlendShapeWeight(lidsAt, (lidsNow = lids) * 100);
        }
    }

    sealed partial class FigureMotion
    {
        Tone tone;

        /// He speaks with his hands just now.
        internal bool Talks => act == (int)Gesture.Talk && actTime > 0.3f && actTime < actLength - 0.5f;

        /// What he says decides what the hands do. Right after Play(Talk).
        internal void Says(Tone what, float seconds) { tone = what; if (act == (int)Gesture.Talk) actLength = seconds; }

        /// t: how long he speaks already; k: how much of it shows; still: 0 while he walks.
        void Speaking(ref Pose p, float t, float l, float k, float still)
        {
            bool free = holding == 0;
            float beat = Mathf.Pow(Mathf.Abs(Mathf.Sin(t * 3.1f)), 3), slow = Mathf.Sin(t * 1.3f + seed), first = Ease(0.1f, 0.55f, t) * (1 - Ease(1.7f, 2.4f, t)), later = Ease(2, 2.7f, t), a = k * still;
            switch (tone)
            {
                case Tone.Asks: // an open hand that waits for the answer
                    if (free) p.right.To(new Arm(0.25f + 0.02f * slow, -0.1f + 0.03f * beat, 0.34f, 0.8f, -0.9f, -0.4f, 0.75f, 0.35f, 0.5f), a * (1 - 0.35f * later));
                    p.left.To(new Arm(-0.24f, -0.15f, 0.3f, -0.8f, -0.9f, -0.4f, -0.75f, 0.35f, 0.5f), a * later * 0.9f);
                    p.neck += new Vector3(-3 + 3 * beat, 3 * slow, 9 * flip) * k; p.spine.x += 5 * k; p.shrug += 0.014f * later * k;
                    break;
                case Tone.Heart: // the hand on the breast, then it gives
                    if (free)
                    {
                        var heart = new Arm(-0.025f, 0.05f + 0.006f * beat, 0.185f, 0.9f, -0.8f, 0, -0.9f, 0.35f, 0.1f);
                        heart.To(new Arm(0.15f, -0.06f, 0.37f, 0.9f, -0.9f, -0.3f, 0.5f, 0.5f, 0.6f), later * (1 - Ease(l - 1.4f, l - 0.7f, t)));
                        p.right.To(heart, a);
                    }
                    p.neck += new Vector3(6 * first + 2 * beat, 3 * slow, 4 * flip) * k; p.spine.x += (5 * first + 2) * k;
                    break;
                case Tone.Denies: // shakes the head, one hand wipes it away
                {
                    float shakes = Mathf.Sin(t * 7.5f) * (1 - Ease(1.3f, 1.8f, t)) * Ease(0.05f, 0.3f, t), wipes = Ease(0.3f, 0.75f, t) * (1 - Ease(1.6f, 2.3f, t)), goes = Ease(0.7f, 1.15f, t);
                    if (free) p.right.To(new Arm(Mathf.Lerp(-0.06f, 0.33f, goes), -0.06f, 0.34f, 0.9f, -0.7f, -0.2f, 0.5f, 0.1f, 0.8f), a * wipes);
                    p.neck += new Vector3(3 + 2 * beat * later, 15 * shakes, 0) * k; p.spine.y += (-5 * wipes + 9 * wipes * goes) * k;
                    break;
                }
                case Tone.There: // shows where, and looks along his arm for a moment
                {
                    float shows = Ease(0.2f, 0.7f, t) * (1 - Ease(1.9f, 2.6f, t));
                    if (free) p.right.To(new Arm(0.43f, 0.1f + 0.015f * beat, 0.4f, 0.8f, -0.6f, -0.2f, 0.75f, 0.15f, 0.7f), a * shows);
                    p.left.To(new Arm(-0.19f, -0.1f + 0.05f * beat, 0.31f, -0.9f, -0.9f, -0.4f, -0.5f, 0.6f, 0.5f), a * later * 0.9f);
                    p.neck += new Vector3(2 * beat, 24 * shows * (1 - Ease(1.1f, 1.6f, t)), 0) * k; p.spine.y += 9 * shows * k;
                    break;
                }
                case Tone.Stress: // beats every word into the air
                    if (free) p.right.To(new Arm(0.14f, 0.03f - 0.13f * beat, 0.33f + 0.03f * beat, 0.9f, -0.8f, -0.3f, -0.2f, 0.55f - 0.4f * beat, 0.8f), a);
                    p.neck.x += 7 * beat * k; p.spine += new Vector3(5 * beat, 3 * slow, 0) * k; p.drop += 0.01f * beat * k;
                    break;
                case Tone.Counts: // one hand lies open, the other counts on it
                {
                    float tap = Mathf.Pow(Mathf.Abs(Mathf.Sin(t * 2.6f)), 2), over = 0.02f * Mathf.Floor(t * 2.6f / Mathf.PI) % 0.06f;
                    p.left.To(new Arm(-0.06f, -0.1f, 0.3f, -0.9f, -0.8f, -0.4f, 0.1f, 0.9f, 0.4f), a);
                    if (free) p.right.To(new Arm(0.02f - over, -0.035f + 0.075f * tap, 0.31f, 0.9f, -0.7f, -0.2f, -0.5f, -0.5f, 0.6f), a);
                    p.neck += new Vector3(8 * first + 5 * (1 - tap), 2 * slow, 0) * k; p.look = new Vector2(0, 24 * first); p.looking = 0.6f * first * k;
                    break;
                }
                case Tone.Pleads: // both hands, one in the other, and the whole man leans after them
                    p.right.To(new Arm(0.03f, 0.0f + 0.03f * beat, 0.28f + 0.05f * beat, 0.9f, -0.9f, -0.2f, -0.4f, 0.8f, 0.5f), free ? a : 0);
                    p.left.To(new Arm(-0.03f, -0.01f + 0.03f * beat, 0.27f + 0.05f * beat, -0.9f, -0.9f, -0.2f, 0.4f, 0.8f, 0.5f), a);
                    p.spine.x += (9 + 4 * beat) * k; p.neck += new Vector3(-6, 0, 7 * flip) * k; p.drop += 0.025f * a; p.shrug += 0.012f * k;
                    break;
                case Tone.Mourns: // looks down, and finds the words slowly
                    if (free) p.right.To(new Arm(0.045f, -0.19f, 0.215f, 0.9f, -0.5f, -0.7f, -0.35f, 0.75f, 0.4f), a);
                    p.left.To(new Arm(-0.045f, -0.205f, 0.23f, -0.9f, -0.5f, -0.7f, 0.35f, 0.75f, 0.4f), a);
                    p.neck += new Vector3(11, 5 * Mathf.Sin(t * 2.1f), 4 * flip) * k; p.spine.x += 7 * k; p.shrug += 0.008f * (1 + slow) * k;
                    p.look = new Vector2(8 * flip, 26); p.looking = (0.75f * (1 - later) + 0.35f * Ease(l - 1.6f, l - 1, t)) * k;
                    break;
            }
        }
    }
}
